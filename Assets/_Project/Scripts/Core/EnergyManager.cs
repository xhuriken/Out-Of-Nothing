using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the electricity: on each PowerTick it updates the networks and moves the sparks, on each frame it draws the arcs.
/// Nodes only register and unregister. Their moves are read here, and EnergyTopology says who is linked to whom.
/// </summary>
[DefaultExecutionOrder(-100)]
public class EnergyManager : MonoBehaviour
{
    public static EnergyManager Instance { get; private set; }

    [Header("Debug")]
    [SerializeField] private bool _enableLogs = false;

    [Header("Arc Settings")]
    [SerializeField] private ElectricArcs _arcPrefab;

    // Time between two looks at what no node tells: the view of the camera and the age of the last sparks
    private const float ArcRefreshPeriod = 0.04f;

    // With more dragged nodes than this, their new links are not looked for in each frame
    private const int ManyDragged = 24;
    private const float PreviewPeriod = 0.1f;
    private int _draggedCount;
    private int _previewCount;
    private int _previewNodes;
    private int _previewVersion;
    private float _nextPreview;

    // _nodes[i] is the node i of the topology
    private readonly List<IEnergyNode> _nodes = new List<IEnergyNode>();
    private readonly EnergyTopology _topology = new EnergyTopology();

    // _networks[i] is the network i of the topology. The list only grows: networks are filled again, not replaced.
    private readonly List<EnergyNetwork> _networks = new List<EnergyNetwork>();
    private readonly SparkFlights _flights = new SparkFlights();

    private ElectricLinks _links;
    private int _shownLinksVersion;
    private float _nextArcRefresh;

    // What ReadNodes() saw. The moves add up until the arcs are drawn again.
    private bool _isDragging;
    private bool _haveNodesMoved;

    // Sparks left since the arcs were drawn
    private bool _haveSparksLeft;

    /// <summary>
    /// True if the electricity writes its debug logs. One switch for all of its scripts.
    /// </summary>
    public static bool LogsEnabled => Instance != null && Instance._enableLogs;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _links = new ElectricLinks(Instantiate(_arcPrefab, transform));
    }

    /// <summary>
    /// Clears the shared instance, so that nothing calls a destroyed manager while a scene closes.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        PowerTickManager.Instance.OnPrePowerTick += LandSparks;
        PowerTickManager.Instance.OnPostPowerTick += LaunchSparks;
    }

    private void OnDisable()
    {
        if (PowerTickManager.Instance == null) return;

        PowerTickManager.Instance.OnPrePowerTick -= LandSparks;
        PowerTickManager.Instance.OnPostPowerTick -= LaunchSparks;
    }

    /// <summary>
    /// Registers a new node (Ball or Machine) into the energy system. It is linked on the next PowerTick.
    /// </summary>
    public void RegisterNode(IEnergyNode node)
    {
        if (node.Port.Index >= 0) return;

        node.Port.Index = _nodes.Count;
        _nodes.Add(node);
        _topology.Add(GetKind(node), node.Position, node.ConnectionRadius, node.PhysicalRadius);
        if (_enableLogs) Debug.Log($"[EnergyManager] Registered new node. Total nodes: {_nodes.Count}");
    }

    /// <summary>
    /// Unregisters a node. Its arcs break at once and the sparks on their way to it are lost, the networks follow on the next PowerTick.
    /// </summary>
    public void UnregisterNode(IEnergyNode node)
    {
        int index = node.Port.Index;
        if (index < 0) return;

        // The last node takes the free place, like in the topology
        _nodes[index] = _nodes[_nodes.Count - 1];
        _nodes[index].Port.Index = index;
        _nodes.RemoveAt(_nodes.Count - 1);
        _topology.RemoveAt(index);

        node.Port.Index = -1;
        node.CurrentNetwork = null;
        _flights.Forget(node);
        if (_enableLogs) Debug.Log($"[EnergyManager] Unregistered node. Total nodes: {_nodes.Count}");
    }

    /// <summary>
    /// Gives each link between two nodes.
    /// </summary>
    public void ForEachLink(System.Action<IEnergyNode, IEnergyNode> action)
    {
        for (int i = 0; i < _topology.LinkCount; i++)
        {
            EnergyTopology.Link link = _topology.GetLink(i);
            action(_nodes[link.A], _nodes[link.B]);
        }
    }

    private static EnergyTopology.Kind GetKind(IEnergyNode node)
    {
        if (node is IEnergyStorage) return EnergyTopology.Kind.Cable;
        return node is IEnergyProducer ? EnergyTopology.Kind.Generator : EnergyTopology.Kind.Consumer;
    }

    /// <summary>
    /// Gives the positions of the nodes to the topology, and the generators that are off.
    /// </summary>
    private void ReadNodes()
    {
        _draggedCount = 0;
        for (int i = 0; i < _nodes.Count; i++)
        {
            IEnergyNode node = _nodes[i];
            Vector2 position = node.Position;
            bool isDragged = node.IsBeingDragged;

            if (isDragged) _draggedCount++;
            _haveNodesMoved |= position != _topology.GetNode(i).Position;
            _topology.Move(i, position, isDragged);
            if (_topology.GetNode(i).Kind == EnergyTopology.Kind.Generator) _topology.SetOff(i, !((IEnergyProducer)node).HasSpark);
        }
        _isDragging = _draggedCount > 0;
    }

    #region Networks
    private void LandSparks()
    {
        _flights.Land(PowerTickManager.Instance.CurrentTickCount);
    }

    private void LaunchSparks()
    {
        ReadNodes();
        if (_topology.Step()) FillNetworks();

        int first = _flights.Count;
        for (int i = 0; i < _topology.NetworkCount; i++) _networks[i].Launch(PowerTickManager.Instance.CurrentTickCount, _flights);
        for (int i = first; i < _flights.Count; i++) ShowSpark(_flights[i]);

        if (_enableLogs && _flights.Count > first) Debug.Log($"[EnergyManager] Sparks sent: {_flights.Count - first}, on their way: {_flights.Count}");
    }

    private void FillNetworks()
    {
        foreach (EnergyNetwork network in _networks) network.Clear();
        while (_networks.Count < _topology.NetworkCount) _networks.Add(new EnergyNetwork());

        for (int rank = 0; rank < _nodes.Count; rank++)
        {
            int index = _topology.GetNodeByDistance(rank);
            ref readonly EnergyTopology.Node node = ref _topology.GetNode(index);
            _networks[node.Network].AddNode(_nodes[index], node.DistanceToSource);
        }

        if (_enableLogs) Debug.Log($"[EnergyManager] Networks changed. Nodes: {_nodes.Count}, networks: {_topology.NetworkCount}, links: {_topology.LinkCount}");
    }
    #endregion

    #region Arcs
    /// <summary>
    /// Shows a spark that just left, from node to node. The arcs then move it by themselves.
    /// </summary>
    private void ShowSpark(in SparkFlights.Spark spark)
    {
        System.ReadOnlySpan<int> path = _topology.FindPath(spark.Source.Port.Index, spark.Target.Port.Index);
        double start = (double)PowerTickManager.Instance.CurrentTickCount / PowerTickManager.TicksPerBeat;
        float beatsPerLink = (float)EnergyNetwork.FlightTicks / PowerTickManager.TicksPerBeat / (path.Length - 1);
        for (int i = 1; i < path.Length; i++)
        {
            double beat = start + beatsPerLink * i;
            IEnergyNode node = _nodes[path[i]];
            _links.Pulse(_nodes[path[i - 1]], node, beat - beatsPerLink, beatsPerLink);

            // The last node receives the spark. In the others, a spark that is not there yet must still show
            if (i < path.Length - 1 && node.Port.PassBeat <= start) node.Port.PassBeat = beat;
        }
        _haveSparksLeft = true;
    }

    private void LateUpdate()
    {
        ReadNodes();

        bool refresh = Time.time >= _nextArcRefresh;
        if (refresh) _nextArcRefresh = Time.time + ArcRefreshPeriod;

        // In the meantime, the arcs only follow what changes. The graphics card moves them by itself
        if (!refresh && !_isDragging && !_haveNodesMoved && !_haveSparksLeft && !_links.IsAnimating && _shownLinksVersion == _topology.LinksVersion) return;

        _haveNodesMoved = false;
        _haveSparksLeft = false;
        _shownLinksVersion = _topology.LinksVersion;

        _links.Begin();
        DrawLinks();
        if (_isDragging) DrawPreview();
        _links.End();
    }

    private void DrawLinks()
    {
        for (int i = 0; i < _topology.LinkCount; i++)
        {
            EnergyTopology.Link link = _topology.GetLink(i);
            ref readonly EnergyTopology.Node first = ref _topology.GetNode(link.A);
            ref readonly EnergyTopology.Node second = ref _topology.GetNode(link.B);

            // The preview draws the arcs of the nodes in the player's hand
            if (first.IsDragged || second.IsDragged) continue;

            bool isReversed = IsReversed(first, second);
            int from = isReversed ? link.B : link.A;
            int to = isReversed ? link.A : link.B;
            _links.Add(_nodes[from], _topology.GetNode(from), _nodes[to], _topology.GetNode(to), GetSeed(link));
        }
    }

    /// <summary>
    /// Shows the links the dragged nodes would get here.
    /// </summary>
    private void DrawPreview()
    {
        // The links found before only hold as long as the nodes keep their indices
        bool isOld = Time.time >= _nextPreview || _previewNodes != _nodes.Count || _previewVersion != _topology.LinksVersion;
        if (_draggedCount <= ManyDragged || isOld)
        {
            _previewCount = _topology.FindPreviewLinks();
            _previewNodes = _nodes.Count;
            _previewVersion = _topology.LinksVersion;
            _nextPreview = Time.time + PreviewPeriod;
        }

        for (int i = 0; i < _previewCount; i++)
        {
            EnergyTopology.Link link = _topology.GetPreviewLink(i);
            bool isReversed = IsReversed(_topology.GetNode(link.A), _topology.GetNode(link.B));
            int from = isReversed ? link.B : link.A;
            int to = isReversed ? link.A : link.B;
            _links.AddPreview(_nodes[from], _topology.GetNode(from), _nodes[to], _topology.GetNode(to), IsPowered(from) && IsPowered(to), GetSeed(link));
        }
    }

    /// <summary>
    /// The arc starts on the side the energy comes from: the nearest to a generator, and never a machine that takes it.
    /// </summary>
    private static bool IsReversed(in EnergyTopology.Node first, in EnergyTopology.Node second)
    {
        return first.Kind == EnergyTopology.Kind.Consumer || first.DistanceToSource > second.DistanceToSource;
    }

    /// <summary>
    /// Two arcs next to each other must not move together.
    /// </summary>
    private static int GetSeed(in EnergyTopology.Link link) => link.A * 31 + link.B * 7;

    private bool IsPowered(int index)
    {
        // A machine in the player's hand has no network: only a generator that is on still has energy to give
        if (_topology.GetNode(index).IsDetached) return _nodes[index] is IEnergyProducer { HasSpark: true };

        EnergyNetwork network = _nodes[index].CurrentNetwork;
        return network != null && network.HasProducers;
    }
    #endregion

    /// <summary>
    /// Draws the nodes and their links in the Unity Editor, with one color per network.
    /// </summary>
    private void OnDrawGizmos()
    {
        for (int i = 0; i < _topology.Count; i++)
        {
            SetGizmosColor(_topology.GetNode(i).Network);
            Gizmos.DrawWireSphere(_topology.GetNode(i).Position, _topology.GetNode(i).BodyRadius);
        }

        for (int i = 0; i < _topology.LinkCount; i++)
        {
            EnergyTopology.Link link = _topology.GetLink(i);
            SetGizmosColor(_topology.GetNode(link.A).Network);
            Gizmos.DrawLine(_topology.GetNode(link.A).Position, _topology.GetNode(link.B).Position);
        }
    }

    // Steps of the golden ratio keep the colors of the first networks far from each other
    private static void SetGizmosColor(int network) => Gizmos.color = Color.HSVToRGB(Mathf.Repeat(network * 0.618f, 1f), 1f, 1f);
}
