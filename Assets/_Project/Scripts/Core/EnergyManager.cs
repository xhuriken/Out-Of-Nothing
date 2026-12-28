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
    [SerializeField] private ElectricArc _arcPrefab;

    // _nodes[i] is the node i of the topology
    private readonly List<IEnergyNode> _nodes = new List<IEnergyNode>();
    private readonly EnergyTopology _topology = new EnergyTopology();

    // _networks[i] is the network i of the topology. The list only grows: networks are filled again, not replaced.
    private readonly List<EnergyNetwork> _networks = new List<EnergyNetwork>();

    // The first arcs show the links, in the same order. The next ones show the preview.
    private readonly List<ElectricArc> _arcs = new List<ElectricArc>();
    private Material _arcMaterial;
    private int _shownArcCount;
    private int _shownLinksVersion;
    private float _nextArcRefresh;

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

        // White, because each arc carries its own color
        _arcMaterial = new Material(_arcPrefab.GetComponent<LineRenderer>().sharedMaterial) { color = Color.white };
    }

    /// <summary>
    /// Clears the shared instance, so that nothing calls a destroyed manager while a scene closes.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Destroy(_arcMaterial);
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
    /// Unregisters a node. Its arcs disappear at once, the networks follow on the next PowerTick.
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

    /// <summary>
    /// Does nothing: moves are read on every tick. To delete with its last call, in SaveManager.LoadGame().
    /// </summary>
    public void MarkTopologyDirty() { }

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
    /// Gives the positions of the nodes to the topology. Returns true if the player holds at least one of them.
    /// </summary>
    private bool ReadNodes()
    {
        bool isDragging = false;
        for (int i = 0; i < _nodes.Count; i++)
        {
            bool isDragged = _nodes[i].IsBeingDragged;
            _topology.Move(i, _nodes[i].Position, isDragged);
            isDragging |= isDragged;
        }
        return isDragging;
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
        bool isDragging = ReadNodes();

        bool refresh = Time.time >= _nextArcRefresh || _shownLinksVersion != _topology.LinksVersion;
        if (refresh)
        {
            _nextArcRefresh = Time.time + _arcPrefab.RefreshPeriod;
            _shownLinksVersion = _topology.LinksVersion;
        }

        DrawLinks(refresh);
        int arcCount = _topology.LinkCount;
        if (isDragging) arcCount += DrawPreview(arcCount);

        for (int i = arcCount; i < _shownArcCount; i++) _arcs[i].Hide();
        _shownArcCount = arcCount;
    }

    private void DrawLinks(bool refresh)
    {
        for (int i = 0; i < _topology.LinkCount; i++)
        {
            EnergyTopology.Link link = _topology.GetLink(i);
            ref readonly EnergyTopology.Node first = ref _topology.GetNode(link.A);
            ref readonly EnergyTopology.Node second = ref _topology.GetNode(link.B);

            // The preview draws the arcs of the nodes in the player's hand
            if (first.IsDragged || second.IsDragged) GetArc(i).Hide();
            else GetArc(i).Draw(first, second, _networks[first.Network].IsActive, refresh);
        }
    }

    /// <summary>
    /// Shows the links the dragged nodes would get here, with the arcs that follow firstArc. Returns their number.
    /// </summary>
    private int DrawPreview(int firstArc)
    {
        int count = _topology.FindPreviewLinks();
        for (int i = 0; i < count; i++)
        {
            EnergyTopology.Link link = _topology.GetPreviewLink(i);
            bool isActive = IsPowered(link.A) && IsPowered(link.B);
            GetArc(firstArc + i).Draw(_topology.GetNode(link.A), _topology.GetNode(link.B), isActive, true);
        }
        return count;
    }

    private bool IsPowered(int index)
    {
        // A machine in the player's hand has no network: only a generator still has energy to give
        ref readonly EnergyTopology.Node node = ref _topology.GetNode(index);
        if (node.IsDetached) return node.Kind == EnergyTopology.Kind.Generator;

        EnergyNetwork network = _nodes[index].CurrentNetwork;
        return network != null && network.HasProducers;
    }

    private ElectricArc GetArc(int index)
    {
        if (index == _arcs.Count)
        {
            ElectricArc arc = Instantiate(_arcPrefab, transform);
            arc.Initialize(_arcMaterial);
            _arcs.Add(arc);
        }
        return _arcs[index];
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
