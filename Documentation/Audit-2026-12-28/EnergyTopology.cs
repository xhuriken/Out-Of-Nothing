using System;
using UnityEngine;

/// <summary>
/// Which energy nodes are linked, in which network, and how far from a generator.
/// Plain arrays and a hash grid: no Physics2D, no collider, no allocation once warmed up.
/// Call Step() once per PowerTick. It returns true only when a link appeared or disappeared.
/// </summary>
public sealed class EnergyTopology
{
    public enum Kind : byte { Cable, Generator, Consumer }

    private const float MoveEpsilon = 0.02f;   // ignore physics micro-movements
    private const float KeepMargin = 0.1f;     // an existing link breaks a bit further than it forms

    public int Count { get; private set; }
    public Vector2[] Position = new Vector2[64];
    public float[] LinkRadius = new float[64];
    public float[] BodyRadius = new float[64];
    public Kind[] Type = new Kind[64];
    public bool[] Detached = new bool[64];     // machine being dragged
    public int[] NetworkOf = new int[64];
    public int[] DistanceToSource = new int[64];
    public int NetworkCount { get; private set; }

    public int LinkCount { get; private set; }
    public int[] LinkA = new int[256];
    public int[] LinkB = new int[256];

    private Vector2[] _seen = new Vector2[64];
    private int[] _cellX = new int[64], _cellY = new int[64], _next = new int[64], _nearest = new int[64], _queue = new int[64], _start = new int[65];
    private float[] _nearestSqr = new float[64];
    private int[] _heads = new int[128], _newA = new int[256], _newB = new int[256], _adjacent = new int[512];
    private bool _forced = true;

    /// <summary>Call after adding, removing or detaching a node.</summary>
    public void Resize(int count)
    {
        while (Position.Length < count) Grow();
        Count = count;
        LinkCount = 0;
        _forced = true;
    }

    public void ForceNextStep() => _forced = true;

    public bool Step()
    {
        if (!_forced && !AnyNodeMoved()) return false;

        BuildGrid();
        FindNearestForConsumers();
        int found = CollectLinks();
        Array.Copy(Position, _seen, Count);

        bool same = !_forced && SameLinks(found);
        _forced = false;
        if (same) return false;

        (LinkA, _newA) = (_newA, LinkA);
        (LinkB, _newB) = (_newB, LinkB);
        LinkCount = found;
        BuildNetworks();
        return true;
    }

    private bool AnyNodeMoved()
    {
        for (int i = 0; i < Count; i++)
            if ((Position[i] - _seen[i]).sqrMagnitude > MoveEpsilon * MoveEpsilon) return true;
        return false;
    }

    private void BuildGrid()
    {
        float link = 0f, body = 0f;
        for (int i = 0; i < Count; i++) { link = Mathf.Max(link, LinkRadius[i]); body = Mathf.Max(body, BodyRadius[i]); }
        float inverse = 1f / Mathf.Max(0.01f, link + body + KeepMargin);

        Array.Fill(_heads, -1);
        for (int i = 0; i < Count; i++)
        {
            _cellX[i] = Mathf.FloorToInt(Position[i].x * inverse);
            _cellY[i] = Mathf.FloorToInt(Position[i].y * inverse);
            int bucket = Bucket(_cellX[i], _cellY[i]);
            _next[i] = _heads[bucket];
            _heads[bucket] = i;
        }
    }

    private int Bucket(int x, int y) => ((x * 73856093) ^ (y * 19349663)) & (_heads.Length - 1);

    private bool CanLink(int a, int b, out float sqr)
    {
        sqr = (Position[a] - Position[b]).sqrMagnitude;
        if (Detached[a] || Detached[b]) return false;
        if (Type[a] == Type[b] && Type[a] != Kind.Cable) return false;
        float reach = Mathf.Max(LinkRadius[a] + BodyRadius[b], LinkRadius[b] + BodyRadius[a]);
        if (sqr <= reach * reach) return true;
        reach += KeepMargin;
        return sqr <= reach * reach && WereLinked(a, b);
    }

    private bool WereLinked(int a, int b)      // only reached inside the thin margin band
    {
        for (int i = 0; i < LinkCount; i++) if (LinkA[i] == a && LinkB[i] == b) return true;
        return false;
    }

    private void FindNearestForConsumers()
    {
        for (int i = 0; i < Count; i++) { _nearest[i] = -1; _nearestSqr[i] = float.MaxValue; }
        for (int i = 0; i < Count; i++)
        {
            if (Type[i] != Kind.Consumer) continue;
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    for (int j = _heads[Bucket(_cellX[i] + x, _cellY[i] + y)]; j >= 0; j = _next[j])
                    {
                        if (j == i || _cellX[j] != _cellX[i] + x || _cellY[j] != _cellY[i] + y) continue;
                        if (CanLink(Mathf.Min(i, j), Mathf.Max(i, j), out float sqr) && sqr < _nearestSqr[i]) { _nearestSqr[i] = sqr; _nearest[i] = j; }
                    }
        }
    }

    private int CollectLinks()
    {
        int found = 0;
        for (int i = 0; i < Count; i++)
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    for (int j = _heads[Bucket(_cellX[i] + x, _cellY[i] + y)]; j >= 0; j = _next[j])
                    {
                        if (j <= i || _cellX[j] != _cellX[i] + x || _cellY[j] != _cellY[i] + y) continue;
                        if (Type[i] == Kind.Consumer && _nearest[i] != j) continue;
                        if (Type[j] == Kind.Consumer && _nearest[j] != i) continue;
                        if (!CanLink(i, j, out _)) continue;
                        if (found == _newA.Length) { Array.Resize(ref _newA, found * 2); Array.Resize(ref _newB, found * 2); }
                        _newA[found] = i;
                        _newB[found++] = j;
                    }
        return found;
    }

    private bool SameLinks(int found)          // the order can change, so compare a sum of mixed keys
    {
        if (found != LinkCount) return false;
        ulong before = 0, after = 0;
        for (int i = 0; i < found; i++) { before += Mix(LinkA[i], LinkB[i]); after += Mix(_newA[i], _newB[i]); }
        return before == after;
    }

    private static ulong Mix(int a, int b)
    {
        ulong k = ((ulong)(uint)a << 32) | (uint)b;
        k = (k ^ (k >> 30)) * 0xbf58476d1ce4e5b9UL;
        k = (k ^ (k >> 27)) * 0x94d049bb133111ebUL;
        return k ^ (k >> 31);
    }

    private void BuildNetworks()
    {
        Array.Clear(_start, 0, Count + 1);
        for (int i = 0; i < LinkCount; i++) { _start[LinkA[i]]++; _start[LinkB[i]]++; }
        for (int i = 0, sum = 0; i <= Count; i++) { sum += _start[i]; _start[i] = sum; }
        if (_adjacent.Length < LinkCount * 2) _adjacent = new int[LinkCount * 4];
        for (int i = 0; i < LinkCount; i++) { _adjacent[--_start[LinkA[i]]] = LinkB[i]; _adjacent[--_start[LinkB[i]]] = LinkA[i]; }

        NetworkCount = 0;
        for (int i = 0; i < Count; i++) { NetworkOf[i] = -1; DistanceToSource[i] = 999; }
        for (int root = 0; root < Count; root++)
        {
            if (NetworkOf[root] >= 0) continue;
            int read = 0, write = 0;
            _queue[write++] = root;
            NetworkOf[root] = NetworkCount;
            while (read < write)
            {
                int node = _queue[read++];
                for (int k = _start[node]; k < _start[node + 1]; k++)
                    if (NetworkOf[_adjacent[k]] < 0) { NetworkOf[_adjacent[k]] = NetworkCount; _queue[write++] = _adjacent[k]; }
            }
            NetworkCount++;
        }

        int head = 0, tail = 0;                // distance: one BFS started from every generator at once
        for (int i = 0; i < Count; i++) if (Type[i] == Kind.Generator) { DistanceToSource[i] = 0; _queue[tail++] = i; }
        while (head < tail)
        {
            int node = _queue[head++];
            for (int k = _start[node]; k < _start[node + 1]; k++)
                if (DistanceToSource[_adjacent[k]] == 999) { DistanceToSource[_adjacent[k]] = DistanceToSource[node] + 1; _queue[tail++] = _adjacent[k]; }
        }
    }

    private void Grow()
    {
        int size = Position.Length * 2;
        Array.Resize(ref Position, size); Array.Resize(ref LinkRadius, size); Array.Resize(ref BodyRadius, size); Array.Resize(ref Type, size);
        Array.Resize(ref Detached, size); Array.Resize(ref NetworkOf, size); Array.Resize(ref DistanceToSource, size); Array.Resize(ref _seen, size);
        Array.Resize(ref _cellX, size); Array.Resize(ref _cellY, size); Array.Resize(ref _next, size); Array.Resize(ref _nearest, size);
        Array.Resize(ref _queue, size); Array.Resize(ref _nearestSqr, size); _start = new int[size + 1]; _heads = new int[size * 2];
    }
}
