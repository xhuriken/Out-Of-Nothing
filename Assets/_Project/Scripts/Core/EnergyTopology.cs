using System;
using UnityEngine;

/// <summary>
/// Knows which energy nodes are linked, in which network they are, and how far they are from a generator.
/// Only distances count: no physics, no collider. It allocates nothing once its arrays are large enough.
/// A node only links to those right around it: the energy goes from one to the next, and no arc between them crosses a ball.
/// Only a consumer goes straight to its generator, even over a ball.
/// Links always point to living nodes: removing a node drops its links at once. New links only appear in Step().
/// </summary>
public sealed class EnergyTopology
{
    /// <summary>What a node does in the grid.</summary>
    public enum Kind : byte
    {
        /// <summary>Carries and stores energy, links to everything around it.</summary>
        Cable,

        /// <summary>Gives energy, links to cables and consumers.</summary>
        Generator,

        /// <summary>Takes energy, links only to its nearest generator that is on. Without one, to the nearest node that a generator feeds, or to the nearest one.</summary>
        Consumer
    }

    /// <summary>One node of the grid.</summary>
    public struct Node
    {
        /// <summary>What the node does in the grid.</summary>
        public Kind Kind;

        /// <summary>Position given by the last Move().</summary>
        public Vector2 Position;

        /// <summary>How far the node can reach the body of another one.</summary>
        public float LinkRadius;

        /// <summary>Size of the node itself.</summary>
        public float BodyRadius;

        /// <summary>True while the player holds the node.</summary>
        public bool IsDragged;

        /// <summary>True for a generator that gives nothing. It keeps its links, but the energy does not come from it.</summary>
        public bool IsOff;

        /// <summary>Network of the node, from 0 to NetworkCount - 1. Valid after a Step().</summary>
        public int Network;

        /// <summary>Number of links to the nearest generator that is on, or NoSource. Valid after a Step().</summary>
        public int DistanceToSource;

        /// <summary>True if a generator that is on reached the node in the last Step().</summary>
        public bool IsFed;

        /// <summary>A machine in the player's hand is out of the grid. A cable stays linked while it moves.</summary>
        public readonly bool IsDetached => IsDragged && Kind != Kind.Cable;
    }

    /// <summary>A link between two nodes. A is always the lower index.</summary>
    public readonly struct Link
    {
        /// <summary>Index of the first node.</summary>
        public readonly int A;

        /// <summary>Index of the second node.</summary>
        public readonly int B;

        /// <summary>Creates the link between two nodes, in any order.</summary>
        public Link(int first, int second)
        {
            A = Math.Min(first, second);
            B = Math.Max(first, second);
        }
    }

    /// <summary>Place of a node in the search grid.</summary>
    private struct Cell
    {
        public int X;
        public int Y;
        public int NextInBucket;
    }

    /// <summary>A node that the energy of another one can go through, seen from that other one.</summary>
    private struct Relay
    {
        public Vector2 Offset;
        public float SqrDistance;
        public int Index;
    }

    /// <summary>DistanceToSource of a node that no generator reaches.</summary>
    public const int NoSource = int.MaxValue;

    // Physics always shakes the balls a little: below this distance a node did not move
    private const float MoveTolerance = 0.02f;

    // A link breaks a bit further than it forms, so a node at the limit does not blink
    private const float KeepMargin = 0.1f;

    // A node must be well between two others to cut a link they already have, or the links of a crowd that moves would blink
    private const float CutMargin = 0.1f;

    private Node[] _nodes = new Node[64];
    private Vector2[] _linkedPositions = new Vector2[64];
    private int[] _suppliers = new int[64];

    private Cell[] _cells = new Cell[64];
    private int[] _around = new int[64];
    private Relay[] _relays = new Relay[64];
    private int[] _buckets = new int[128];
    private float _cellSize;

    private Link[] _links = new Link[256];
    private Link[] _foundLinks = new Link[256];
    private Link[] _previewLinks = new Link[16];

    // Neighbours of node i: _neighbours[_firstNeighbour[i]] to _neighbours[_firstNeighbour[i + 1] - 1]
    private int[] _firstNeighbour = new int[65];
    private int[] _neighbours = new int[512];
    private int[] _queue = new int[64];

    // Last search of a path: the nodes with its number were reached, and know the next one on the way to its end
    private int[] _search = new int[64];
    private int[] _next = new int[64];
    private int[] _path = new int[64];
    private int _searchCount;

    private bool _nodesChanged;

    // The current came to a node, or left it: the consumers around can have a better link on the next step
    private bool _feedChanged;

    /// <summary>Number of nodes. Their indices go from 0 to Count - 1.</summary>
    public int Count { get; private set; }

    /// <summary>Number of links between the nodes.</summary>
    public int LinkCount { get; private set; }

    /// <summary>Number of separate networks found by the last Step().</summary>
    public int NetworkCount { get; private set; }

    /// <summary>Changes each time a link appears, disappears or gets another index.</summary>
    public int LinksVersion { get; private set; }

    /// <summary>Returns a node by its index.</summary>
    public ref readonly Node GetNode(int index) => ref _nodes[index];

    /// <summary>Returns a link by its index.</summary>
    public Link GetLink(int index) => _links[index];

    /// <summary>Returns a link found by the last FindPreviewLinks().</summary>
    public Link GetPreviewLink(int index) => _previewLinks[index];

    /// <summary>
    /// Returns a node by its rank from the generators: the nearest nodes first, the unreached ones last.
    /// Only valid right after a Step() that returned true.
    /// </summary>
    public int GetNodeByDistance(int rank) => _queue[rank];

    /// <summary>
    /// Adds a node at the end of the list. It gets its links on the next Step().
    /// </summary>
    public void Add(Kind kind, Vector2 position, float linkRadius, float bodyRadius)
    {
        if (Count == _nodes.Length) Grow();
        _nodes[Count++] = new Node { Kind = kind, Position = position, LinkRadius = linkRadius, BodyRadius = bodyRadius, DistanceToSource = NoSource };
        _nodesChanged = true;
    }

    /// <summary>
    /// Removes a node and its links. The last node takes its index.
    /// </summary>
    public void RemoveAt(int index)
    {
        int last = --Count;
        _nodes[index] = _nodes[last];
        _nodesChanged = true;

        int kept = 0;
        for (int i = 0; i < LinkCount; i++)
        {
            Link link = _links[i];
            if (link.A == index || link.B == index) continue;
            _links[kept++] = new Link(link.A == last ? index : link.A, link.B == last ? index : link.B);
        }
        LinkCount = kept;
        LinksVersion++;
    }

    /// <summary>
    /// Tells where a node is now and if the player holds it.
    /// </summary>
    public void Move(int index, Vector2 position, bool isDragged)
    {
        ref Node node = ref _nodes[index];
        node.Position = position;
        if (node.IsDragged == isDragged) return;

        node.IsDragged = isDragged;
        _nodesChanged = true;
    }

    /// <summary>
    /// Tells if a generator is off.
    /// </summary>
    public void SetOff(int index, bool isOff)
    {
        ref Node node = ref _nodes[index];
        if (node.IsOff == isOff) return;

        node.IsOff = isOff;
        _nodesChanged = true;
    }

    /// <summary>
    /// Updates links, networks and distances. Call it once per tick.
    /// Returns true when the networks must be filled again: a link or a node appeared, disappeared or was picked up, or a generator was turned on or off.
    /// </summary>
    public bool Step()
    {
        if (!_nodesChanged && !_feedChanged && !HasMoved()) return false;

        _feedChanged = false;

        int found = FindLinks(ref _foundLinks, false);
        for (int i = 0; i < Count; i++) _linkedPositions[i] = _nodes[i].Position;
        if (!_nodesChanged && AreCurrentLinks(found)) return false;

        _nodesChanged = false;
        (_links, _foundLinks) = (_foundLinks, _links);
        LinkCount = found;
        LinksVersion++;

        IndexNeighbours();
        FindNetworks();
        FindDistances();
        return true;
    }

    /// <summary>
    /// Finds the links the dragged nodes would have if the player dropped them now. Returns their number.
    /// </summary>
    public int FindPreviewLinks() => FindLinks(ref _previewLinks, true);

    private bool HasMoved()
    {
        for (int i = 0; i < Count; i++)
        {
            if ((_nodes[i].Position - _linkedPositions[i]).sqrMagnitude > MoveTolerance * MoveTolerance) return true;
        }
        return false;
    }

    #region Links
    /// <summary>
    /// Says if two nodes can be linked. This is the only place that knows the rule.
    /// </summary>
    private bool CanLink(int a, int b, bool asIfDropped)
    {
        ref readonly Node first = ref _nodes[a];
        ref readonly Node second = ref _nodes[b];
        if (!asIfDropped && (first.IsDetached || second.IsDetached)) return false;

        // Two generators or two consumers have nothing to exchange
        if (first.Kind == second.Kind && first.Kind != Kind.Cable) return false;

        // The link radius of one node must touch the body of the other
        float reach = Mathf.Max(first.LinkRadius + second.BodyRadius, second.LinkRadius + first.BodyRadius);
        float sqrDistance = (first.Position - second.Position).sqrMagnitude;
        if (sqrDistance <= reach * reach) return true;

        reach += KeepMargin;
        return sqrDistance <= reach * reach && AreLinked(a, b);
    }

    private bool AreLinked(int a, int b)
    {
        for (int i = _firstNeighbour[a]; i < _firstNeighbour[a + 1]; i++)
        {
            if (_neighbours[i] == b) return true;
        }
        return false;
    }

    /// <summary>
    /// Fills the array with every link, or for a preview with those of the dragged nodes. Returns their number.
    /// </summary>
    private int FindLinks(ref Link[] links, bool isPreview)
    {
        // The nodes got new indices since the last step, the known neighbours must follow
        if (_nodesChanged) IndexNeighbours();

        BuildGrid();
        FindSuppliers(isPreview);

        int found = 0;
        for (int a = 0; a < Count; a++)
        {
            if (isPreview && !_nodes[a].IsDragged) continue;

            int inReach = FindInReach(a, isPreview, out int relays);
            for (int i = 0; i < inReach; i++)
            {
                int b = _around[i];
                bool isAlreadySeen = b < a && (!isPreview || _nodes[b].IsDragged);
                if (isAlreadySeen) continue;
                if (_nodes[a].Kind == Kind.Consumer && _suppliers[a] != b) continue;
                if (_nodes[b].Kind == Kind.Consumer && _suppliers[b] != a) continue;

                // The only link of a consumer is already chosen: a ball in the way does not take it
                bool hasConsumer = _nodes[a].Kind == Kind.Consumer || _nodes[b].Kind == Kind.Consumer;
                if (!hasConsumer && HasRelay(a, b, relays, isPreview)) continue;

                if (found == links.Length) Array.Resize(ref links, found * 2);
                links[found++] = new Link(a, b);
            }
        }
        return found;
    }

    /// <summary>
    /// Fills _around with the nodes that can be linked to a node, and _relays with those that can take its links. Returns the number of the first ones.
    /// </summary>
    private int FindInReach(int node, bool asIfDropped, out int relays)
    {
        Vector2 center = _nodes[node].Position;
        int around = FindAround(node);
        int found = 0;
        relays = 0;
        for (int i = 0; i < around; i++)
        {
            int other = _around[i];
            if (!CanLink(node, other, asIfDropped)) continue;
            _around[found++] = other;

            // A consumer has only one link: nothing goes through it
            if (_nodes[other].Kind == Kind.Consumer) continue;
            Vector2 offset = _nodes[other].Position - center;
            _relays[relays++] = new Relay { Offset = offset, SqrDistance = offset.sqrMagnitude, Index = other };
        }
        return found;
    }

    /// <summary>
    /// Says if a node stands between two others: in the circle that has their link as its diameter. It must be able to link to both,
    /// so the energy still goes from one to the other and the networks are the same as with every link.
    /// </summary>
    /// <param name="relays">Number of relays FindInReach() found for the first node.</param>
    private bool HasRelay(int a, int b, int relays, bool asIfDropped)
    {
        Vector2 link = _nodes[b].Position - _nodes[a].Position;
        float margin = CutMargin * link.sqrMagnitude;
        for (int i = 0; i < relays; i++)
        {
            ref readonly Relay relay = ref _relays[i];
            float depth = relay.Offset.x * link.x + relay.Offset.y * link.y - relay.SqrDistance;
            if (depth <= 0f || relay.Index == b || !CanLink(relay.Index, b, asIfDropped)) continue;
            if (depth <= margin && AreLinked(a, b)) continue;

            // The next links often go the same way: this relay will be the first to be tried
            (_relays[0], _relays[i]) = (_relays[i], _relays[0]);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Finds the only node each consumer links to: the nearest generator that is on, then the nearest node that a generator feeds, then the nearest node.
    /// A ball that passes by does not take the place of a generator.
    /// </summary>
    private void FindSuppliers(bool asIfDropped)
    {
        for (int consumer = 0; consumer < Count; consumer++)
        {
            if (_nodes[consumer].Kind != Kind.Consumer) continue;

            _suppliers[consumer] = -1;
            int bestRank = 0;
            float nearestSqrDistance = float.MaxValue;
            int around = FindAround(consumer);
            for (int i = 0; i < around; i++)
            {
                int other = _around[i];
                int rank = _nodes[other].Kind == Kind.Generator && !_nodes[other].IsOff ? 2 : _nodes[other].IsFed ? 1 : 0;
                if (rank < bestRank) continue;

                float sqrDistance = (_nodes[consumer].Position - _nodes[other].Position).sqrMagnitude;
                bool isBetter = rank > bestRank || sqrDistance < nearestSqrDistance;
                if (!isBetter || !CanLink(consumer, other, asIfDropped)) continue;

                bestRank = rank;
                nearestSqrDistance = sqrDistance;
                _suppliers[consumer] = other;
            }
        }
    }

    /// <summary>
    /// Says if the links just found are the current ones. No link is there twice, so the same number is enough.
    /// </summary>
    private bool AreCurrentLinks(int found)
    {
        if (found != LinkCount) return false;
        for (int i = 0; i < found; i++)
        {
            if (!AreLinked(_foundLinks[i].A, _foundLinks[i].B)) return false;
        }
        return true;
    }
    #endregion

    #region Search grid
    /// <summary>
    /// Puts each node in a square cell. Cells are as large as the longest possible link,
    /// so two nodes that can be linked are always in touching cells.
    /// </summary>
    private void BuildGrid()
    {
        float longestLink = 0f;
        float largestBody = 0f;
        for (int i = 0; i < Count; i++)
        {
            longestLink = Mathf.Max(longestLink, _nodes[i].LinkRadius);
            largestBody = Mathf.Max(largestBody, _nodes[i].BodyRadius);
        }
        _cellSize = longestLink + largestBody + KeepMargin;

        Array.Fill(_buckets, -1);
        for (int i = 0; i < Count; i++)
        {
            int x = Mathf.FloorToInt(_nodes[i].Position.x / _cellSize);
            int y = Mathf.FloorToInt(_nodes[i].Position.y / _cellSize);
            int bucket = GetBucket(x, y);
            _cells[i] = new Cell { X = x, Y = y, NextInBucket = _buckets[bucket] };
            _buckets[bucket] = i;
        }
    }

    // The number of buckets is a power of two, so the mask keeps the hash inside the array
    private int GetBucket(int x, int y) => ((x * 73856093) ^ (y * 19349663)) & (_buckets.Length - 1);

    /// <summary>
    /// Fills _around with the nodes a link could reach, from the cell of a node and the eight cells around it. Returns their number.
    /// </summary>
    private int FindAround(int node)
    {
        int found = 0;
        Cell center = _cells[node];
        Vector2 position = _nodes[node].Position;
        for (int y = center.Y - 1; y <= center.Y + 1; y++)
        {
            for (int x = center.X - 1; x <= center.X + 1; x++)
            {
                for (int i = _buckets[GetBucket(x, y)]; i >= 0; i = _cells[i].NextInBucket)
                {
                    // Different cells can share a bucket
                    if (i == node || _cells[i].X != x || _cells[i].Y != y) continue;
                    if ((_nodes[i].Position - position).sqrMagnitude <= _cellSize * _cellSize) _around[found++] = i;
                }
            }
        }
        return found;
    }
    #endregion

    #region Networks
    private void IndexNeighbours()
    {
        if (_neighbours.Length < LinkCount * 2) _neighbours = new int[_links.Length * 2];

        // Count the neighbours of each node, then turn the counts into the end of each range
        Array.Clear(_firstNeighbour, 0, Count + 1);
        for (int i = 0; i < LinkCount; i++)
        {
            _firstNeighbour[_links[i].A]++;
            _firstNeighbour[_links[i].B]++;
        }
        for (int i = 1; i <= Count; i++) _firstNeighbour[i] += _firstNeighbour[i - 1];

        // Fill each range from its end, which brings the index back to the start
        for (int i = 0; i < LinkCount; i++)
        {
            Link link = _links[i];
            _neighbours[--_firstNeighbour[link.A]] = link.B;
            _neighbours[--_firstNeighbour[link.B]] = link.A;
        }
    }

    /// <summary>
    /// Gives the same network number to all the nodes that are linked together.
    /// </summary>
    private void FindNetworks()
    {
        NetworkCount = 0;
        for (int i = 0; i < Count; i++) _nodes[i].Network = -1;

        for (int root = 0; root < Count; root++)
        {
            if (_nodes[root].Network >= 0) continue;

            int read = 0;
            int written = 0;
            _nodes[root].Network = NetworkCount;
            _queue[written++] = root;
            while (read < written)
            {
                int node = _queue[read++];
                for (int i = _firstNeighbour[node]; i < _firstNeighbour[node + 1]; i++)
                {
                    int neighbour = _neighbours[i];
                    if (_nodes[neighbour].Network >= 0) continue;
                    _nodes[neighbour].Network = NetworkCount;
                    _queue[written++] = neighbour;
                }
            }
            NetworkCount++;
        }
    }

    /// <summary>
    /// Walks from all the generators that are on at once. The queue ends up sorted by distance.
    /// </summary>
    private void FindDistances()
    {
        int read = 0;
        int written = 0;
        for (int i = 0; i < Count; i++)
        {
            bool isSource = _nodes[i].Kind == Kind.Generator && !_nodes[i].IsOff;
            _nodes[i].DistanceToSource = isSource ? 0 : NoSource;
            if (isSource) _queue[written++] = i;
        }

        while (read < written)
        {
            int node = _queue[read++];
            for (int i = _firstNeighbour[node]; i < _firstNeighbour[node + 1]; i++)
            {
                int neighbour = _neighbours[i];
                if (_nodes[neighbour].DistanceToSource != NoSource) continue;
                _nodes[neighbour].DistanceToSource = _nodes[node].DistanceToSource + 1;
                _queue[written++] = neighbour;
            }
        }

        for (int i = 0; i < Count; i++)
        {
            bool isFed = _nodes[i].DistanceToSource != NoSource;
            if (!isFed) _queue[written++] = i;
            if (isFed == _nodes[i].IsFed) continue;

            _nodes[i].IsFed = isFed;
            _feedChanged |= _nodes[i].Kind != Kind.Consumer;
        }
    }

    /// <summary>
    /// Finds the shortest way between two nodes, with both of them. Empty if they are not in the same network.
    /// Only valid between a Step() and the next change of the nodes. The next call writes over it.
    /// </summary>
    public ReadOnlySpan<int> FindPath(int from, int to)
    {
        // The search starts from the end, so each node it reaches knows the next one
        _searchCount++;
        int read = 0;
        int written = 0;
        _search[to] = _searchCount;
        _queue[written++] = to;
        while (read < written && _search[from] != _searchCount)
        {
            int node = _queue[read++];
            for (int i = _firstNeighbour[node]; i < _firstNeighbour[node + 1]; i++)
            {
                int neighbour = _neighbours[i];
                if (_search[neighbour] == _searchCount) continue;
                _search[neighbour] = _searchCount;
                _next[neighbour] = node;
                _queue[written++] = neighbour;
            }
        }
        if (_search[from] != _searchCount) return ReadOnlySpan<int>.Empty;

        int length = 0;
        for (int node = from; node != to; node = _next[node]) _path[length++] = node;
        _path[length++] = to;
        return new ReadOnlySpan<int>(_path, 0, length);
    }
    #endregion

    private void Grow()
    {
        int size = _nodes.Length * 2;
        Array.Resize(ref _nodes, size);
        Array.Resize(ref _linkedPositions, size);
        Array.Resize(ref _suppliers, size);
        Array.Resize(ref _cells, size);
        Array.Resize(ref _around, size);
        Array.Resize(ref _relays, size);
        Array.Resize(ref _queue, size);
        Array.Resize(ref _search, size);
        Array.Resize(ref _next, size);
        Array.Resize(ref _path, size);
        Array.Resize(ref _firstNeighbour, size + 1);
        _buckets = new int[size * 2];
    }
}
