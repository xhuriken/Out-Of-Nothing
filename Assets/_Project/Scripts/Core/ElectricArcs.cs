using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws electric arcs, between the energy nodes or inside a machine: jitter for the electricity effect, and alpha fading with the distance.
/// All the arcs are in one mesh, so a thousand of them cost one draw.
/// It has no update of its own: its owner (the EnergyManager, a piston) clears it, adds the arcs to draw, then shows them.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ElectricArcs : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Number of points along an arc.")]
    [SerializeField] private int _segmentCount = 12;
    [SerializeField] private float _jitterMagnitude = 0.15f;
    [SerializeField] private float _updateFrequency = 0.04f;
    [SerializeField] private float _width = 0.1f;
    [Tooltip("Part of the width along the arc, from one node to the other.")]
    [SerializeField] private AnimationCurve _widthCurve = AnimationCurve.Constant(0f, 1f, 1f);

    [Header("Colors")]
    [SerializeField] private Color _activeColor = new Color(1f, 0.9f, 0f, 1f); // Golden Yellow
    [SerializeField] private Color _waitingColor = new Color(0.5f, 0.5f, 0.5f, 0.6f); // Neutral Gray

    private struct Vertex
    {
        public Vector3 Position;
        public Color32 Color;
    }

    private static readonly VertexAttributeDescriptor[] VertexLayout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)
    };

    // Its owner only adds arcs that are on the screen, so Unity has nothing to measure
    private static readonly Bounds AlwaysVisible = new Bounds(Vector3.zero, Vector3.one * 100000f);

    // Random moves drawn once, that the arcs read from another place at each new shape. A power of two.
    private const int JitterCount = 4096;
    private readonly Vector2[] _jitter = new Vector2[JitterCount];
    private int _firstJitter;

    private Mesh _mesh;
    private MeshRenderer _renderer;
    private Vertex[] _vertices = new Vertex[0];
    private Vector2[] _points;
    private float[] _halfWidths;

    /// <summary>
    /// Time in seconds between two shapes of an active arc.
    /// </summary>
    public float RefreshPeriod => _updateFrequency;

    /// <summary>
    /// Number of arcs added since the last Clear().
    /// </summary>
    public int Count { get; private set; }

    private int VerticesPerArc => _segmentCount * 2;
    private int IndicesPerArc => (_segmentCount - 1) * 6;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _mesh = new Mesh { name = "Electric Arcs", bounds = AlwaysVisible };
        _mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = _mesh;

        // The colors of a mesh go to the shader as they are, and the project works in linear space
        _activeColor = _activeColor.linear;
        _waitingColor = _waitingColor.linear;

        _points = new Vector2[_segmentCount];
        _halfWidths = new float[_segmentCount];
        for (int i = 0; i < _segmentCount; i++) _halfWidths[i] = _widthCurve.Evaluate(i / (_segmentCount - 1f)) * _width / 2f;
        for (int i = 0; i < JitterCount; i++) _jitter[i] = Random.insideUnitCircle * _jitterMagnitude;
    }

    private void OnDestroy()
    {
        Destroy(_mesh);
    }

    /// <summary>
    /// Gives a new shape to the active arcs. Until the next call, they keep the same one when they are drawn again.
    /// </summary>
    public void ChangeShapes()
    {
        _firstJitter = Random.Range(0, JitterCount);
    }

    /// <summary>
    /// Removes all the arcs, to add those of this frame.
    /// </summary>
    public void Clear()
    {
        Count = 0;
    }

    /// <summary>
    /// Adds the arc between two nodes.
    /// </summary>
    /// <param name="from">First node.</param>
    /// <param name="to">Second node.</param>
    /// <param name="isActive">True if energy flows: the arc is golden and trembles. Else it is gray and straight.</param>
    public void Add(in EnergyTopology.Node from, in EnergyTopology.Node to, bool isActive)
    {
        // The arc becomes transparent, then thin, as the nodes move away from each other
        float strength = Mathf.Clamp01(1f - Vector2.Distance(from.Position, to.Position) / (from.LinkRadius + to.LinkRadius));
        Color color = isActive ? _activeColor : _waitingColor;
        color.a *= strength * strength;

        // It goes from the edge of a node to the edge of the other one
        Vector2 direction = (to.Position - from.Position).normalized;
        Add(from.Position + direction * from.BodyRadius, to.Position - direction * to.BodyRadius, color, Mathf.Clamp01(strength / 0.2f), isActive);
    }

    /// <summary>
    /// Adds an active arc between two places.
    /// </summary>
    /// <param name="strength">From 0 to 1: a weak arc is thin and transparent.</param>
    public void Add(Vector2 start, Vector2 end, float strength)
    {
        Color color = _activeColor;
        color.a *= strength;
        Add(start, end, color, strength, true);
    }

    private void Add(Vector2 start, Vector2 end, Color color, float widthFactor, bool isActive)
    {
        if ((Count + 1) * VerticesPerArc > _vertices.Length) Grow();

        PlacePoints(start, end, isActive);
        WriteRibbon(color, widthFactor);
        Count++;
    }

    /// <summary>
    /// Sends the arcs to the graphics card.
    /// </summary>
    public void Show()
    {
        _renderer.enabled = Count > 0;
        if (Count == 0) return;

        // The mesh is in world space, even inside a machine that moves
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        int vertexCount = Count * VerticesPerArc;
        _mesh.SetVertexBufferData(_vertices, 0, 0, vertexCount, 0, MeshUpdateFlags.DontRecalculateBounds);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count * IndicesPerArc) { bounds = AlwaysVisible, vertexCount = vertexCount }, MeshUpdateFlags.DontRecalculateBounds);
    }

    /// <summary>
    /// Calculates the positions of the points between the two ends.
    /// </summary>
    private void PlacePoints(Vector2 start, Vector2 end, bool isActive)
    {
        int last = _segmentCount - 1;
        Vector2 step = (end - start) / last;
        for (int i = 0; i <= last; i++) _points[i] = start + step * i;
        if (!isActive) return;

        // Keep endpoints locked, jitter the middle only if the arc is active (carrying energy)
        int jitter = _firstJitter + Count * _segmentCount;
        for (int i = 1; i < last; i++) _points[i] += _jitter[(jitter + i) & (JitterCount - 1)];
    }

    /// <summary>
    /// Writes two vertices for each point, one on each side of the arc.
    /// </summary>
    private void WriteRibbon(Color32 color, float widthFactor)
    {
        int vertex = Count * VerticesPerArc;
        int last = _segmentCount - 1;
        for (int i = 0; i <= last; i++)
        {
            Vector2 along = (_points[Mathf.Min(i + 1, last)] - _points[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 side = new Vector2(-along.y, along.x) * (_halfWidths[i] * widthFactor);

            _vertices[vertex++] = new Vertex { Position = _points[i] + side, Color = color };
            _vertices[vertex++] = new Vertex { Position = _points[i] - side, Color = color };
        }
    }

    /// <summary>
    /// Doubles the room for the arcs. The triangles are the same for every arc, so they are only written here.
    /// </summary>
    private void Grow()
    {
        int capacity = Mathf.Max(64, _vertices.Length / VerticesPerArc * 2);
        System.Array.Resize(ref _vertices, capacity * VerticesPerArc);

        int[] indices = new int[capacity * IndicesPerArc];
        int index = 0;
        for (int arc = 0; arc < capacity; arc++)
        {
            for (int i = 0; i < _segmentCount - 1; i++)
            {
                int corner = arc * VerticesPerArc + i * 2;
                indices[index++] = corner;
                indices[index++] = corner + 2;
                indices[index++] = corner + 1;
                indices[index++] = corner + 1;
                indices[index++] = corner + 2;
                indices[index++] = corner + 3;
            }
        }

        _mesh.SetVertexBufferParams(_vertices.Length, VertexLayout);
        _mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
        _mesh.SetIndexBufferData(indices, 0, 0, indices.Length);
    }
}
