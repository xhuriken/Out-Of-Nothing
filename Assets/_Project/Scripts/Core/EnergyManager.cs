using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the electricity: on each PowerTick it updates the networks and moves the energy, on each frame it draws the arcs.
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

    // Time between two looks at what no node tells: the view of the camera and the state of the networks
    private const float ArcRefreshPeriod = 0.04f;

    // _nodes[i] is the node i of the topology
    private readonly List<IEnergyNode> _nodes = new List<IEnergyNode>();
    private readonly EnergyTopology _topology = new EnergyTopology();

    // _networks[i] is the network i of the topology. The list only grows: networks are filled again, not replaced.
    private readonly List<EnergyNetwork> _networks = new List<EnergyNetwork>();

    private ElectricLinks _links;
    private int _shownLinksVersion;
    private float _nextArcRefresh;

    // What ReadNodes() saw. The moves add up until the arcs are drawn again.
    private bool _isDragging;
    private bool _haveNodesMoved;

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
        PowerTickManager.Instance.OnPostPowerTick += HandlePowerTick;
    }

    private void OnDisable()
    {
        if (PowerTickManager.Instance != null) PowerTickManager.Instance.OnPostPowerTick -= HandlePowerTick;
    }

    /// <summary>
    /// Registers a new node (Ball or Machine) into the energy system. It is linked on the next PowerTick.
    /// </summary>
    public void RegisterNode(IEnergyNode node)
    {
        if (IndexOf(node) >= 0) return;

        _nodes.Add(node);
        _topology.Add(GetKind(node), node.Position, node.ConnectionRadius, node.PhysicalRadius);
        if (_enableLogs) Debug.Log($"[EnergyManager] Registered new node. Total nodes: {_nodes.Count}");
    }

    /// <summary>
    /// Unregisters a node. Its arcs break at once, the networks follow on the next PowerTick.
    /// </summary>
    public void UnregisterNode(IEnergyNode node)
    {
        int index = IndexOf(node);
        if (index < 0) return;

        // The last node takes the free place, like in the topology
        _nodes[index] = _nodes[_nodes.Count - 1];
        _nodes.RemoveAt(_nodes.Count - 1);
        _topology.RemoveAt(index);

        node.CurrentNetwork = null;
        node.LastTransfer = 0f;
        if (_enableLogs) Debug.Log($"[EnergyManager] Unregistered node. Total nodes: {_nodes.Count}");
    }

    private int IndexOf(IEnergyNode node)
    {
        for (int i = 0; i < _nodes.Count; i++)
        {
            if (ReferenceEquals(_nodes[i], node)) return i;
        }
        return -1;
    }

    private static EnergyTopology.Kind GetKind(IEnergyNode node)
    {
        if (node is IEnergyStorage) return EnergyTopology.Kind.Cable;
        return node is IEnergyProducer ? EnergyTopology.Kind.Generator : EnergyTopology.Kind.Consumer;
    }

    /// <summary>
    /// Gives the positions of the nodes to the topology.
    /// </summary>
    private void ReadNodes()
    {
        _isDragging = false;
        for (int i = 0; i < _nodes.Count; i++)
        {
            IEnergyNode node = _nodes[i];
            Vector2 position = node.Position;
            bool isDragged = node.IsBeingDragged;

            _isDragging |= isDragged;
            _haveNodesMoved |= position != _topology.GetNode(i).Position;
            _topology.Move(i, position, isDragged);
        }
    }

    #region Networks
    private void HandlePowerTick()
    {
        ReadNodes();
        if (_topology.Step()) FillNetworks();

        for (int i = 0; i < _topology.NetworkCount; i++) _networks[i].Distribute();
    }

    private void FillNetworks()
    {
        foreach (EnergyNetwork network in _networks) network.Clear();
        while (_networks.Count < _topology.NetworkCount) _networks.Add(new EnergyNetwork());

        for (int rank = 0; rank < _nodes.Count; rank++)
        {
            int index = _topology.GetNodeByDistance(rank);
            _networks[_topology.GetNode(index).Network].AddNode(_nodes[index]);
        }

        if (_enableLogs) Debug.Log($"[EnergyManager] Networks changed. Nodes: {_nodes.Count}, networks: {_topology.NetworkCount}, links: {_topology.LinkCount}");
    }
    #endregion

    #region Arcs
    private void LateUpdate()
    {
        ReadNodes();

        bool refresh = Time.time >= _nextArcRefresh;
        if (refresh) _nextArcRefresh = Time.time + ArcRefreshPeriod;

        // In the meantime, the arcs only follow what changes. The graphics card moves them by itself
        if (!refresh && !_isDragging && !_haveNodesMoved && !_links.IsAnimating && _shownLinksVersion == _topology.LinksVersion) return;

        _haveNodesMoved = false;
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

            DrawLink(link, _networks[first.Network].IsActive);
        }
    }

    /// <summary>
    /// Shows the links the dragged nodes would get here.
    /// </summary>
    private void DrawPreview()
    {
        int count = _topology.FindPreviewLinks();
        for (int i = 0; i < count; i++)
        {
            EnergyTopology.Link link = _topology.GetPreviewLink(i);
            DrawLink(link, IsPowered(link.A) && IsPowered(link.B));
        }
    }

    private void DrawLink(in EnergyTopology.Link link, bool isActive)
    {
        ref readonly EnergyTopology.Node first = ref _topology.GetNode(link.A);
        ref readonly EnergyTopology.Node second = ref _topology.GetNode(link.B);

        // Two arcs next to each other must not move together
        int seed = link.A * 31 + link.B * 7;

        // The arc starts on the side the energy comes from: the nearest to a generator, and never a machine that takes it
        bool isReversed = first.Kind == EnergyTopology.Kind.Consumer || first.DistanceToSource > second.DistanceToSource;
        if (isReversed) _links.Add(_nodes[link.B], second, _nodes[link.A], first, isActive, seed);
        else _links.Add(_nodes[link.A], first, _nodes[link.B], second, isActive, seed);
    }

    private bool IsPowered(int index)
    {
        // A machine in the player's hand has no network: only a generator still has energy to give
        ref readonly EnergyTopology.Node node = ref _topology.GetNode(index);
        if (node.IsDetached) return node.Kind == EnergyTopology.Kind.Generator;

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
