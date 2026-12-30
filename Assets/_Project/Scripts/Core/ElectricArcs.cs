using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws electric arcs, between the energy nodes or inside a machine. Their alpha fades with the distance.
/// All the arcs are in one mesh, so a thousand of them cost one draw. The mesh only holds their two ends:
/// the shader (ElectricArc.shader) bends them and moves them at each frame, so an arc that stays in place costs nothing here.
/// The sparks too: the mesh holds the beat on which they leave, and the shader only needs the time.
/// Its owner (the EnergyManager, a piston) clears it, adds the arcs to draw, then shows them.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ElectricArcs : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Number of points along an arc.")]
    [SerializeField] private int _segmentCount = 20;
    [Tooltip("How far an arc leaves the straight line.")]
    [SerializeField] private float _reach = 0.3f;
    [Tooltip("Width with the glow. The threads are thinner, see the material.")]
    [SerializeField] private float _width = 0.4f;
    [Tooltip("Thickness of the thread at its two ends, compared to its middle. Under 1, the arc ends in a point.")]
    [SerializeField, Min(0f)] private float _endThickness = 2.6f;

    [Header("Strike and break")]
    [Tooltip("Time a new arc takes to go from one node to the other, in seconds.")]
    [SerializeField, Min(0.01f)] private float _strikeDuration = 0.07f;
    [Tooltip("Time a lost arc takes to break in its middle and go back to its two nodes, in seconds.")]
    [SerializeField, Min(0.01f)] private float _breakDuration = 0.1f;
    [Tooltip("Width a new arc adds when it strikes. It is lit too, and both go away before its end.")]
    [SerializeField, Min(0f)] private float _strikeWidth = 1f;

    [Header("Colors")]
    [Tooltip("Color of the energy, the same as on the gauges. The material makes it dark or gray when there is none.")]
    [SerializeField] private Color _activeColor = new Color(1f, 0.92f, 0f, 1f);

    /// <summary>
    /// What changes with the arc. All the points of an arc hold the same.
    /// </summary>
    private struct ArcVertex
    {
        public Vector3 Start; // z: seed
        public Color32 Color;
        public Vector3 End; // z: part of the width
        public Vector4 Sparks; // xz: beats on which its last two sparks leave, yw: beats they take, negative from the second end to the first
        public Vector2 Energy; // The energy before them, like a spark. y is 0 if it came everywhere at once, and x is ahead of the clock for a lit arc
    }

    private static readonly VertexAttributeDescriptor[] VertexLayout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3),
        // The place of a point in its arc never changes: it has its own buffer, written once
        new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4, 1),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 2)
    };

    // Its owner only adds arcs that are on the screen, so Unity has nothing to measure
    private static readonly Bounds AlwaysVisible = new Bounds(Vector3.zero, Vector3.one * 100000f);

    private const MeshUpdateFlags NoCheck = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

    // How far an arc goes under a body
    private const float Overlap = 0.12f;

    // Seeds stay small, so the shader keeps its precision
    private const int SeedCount = 1024;

    /// <summary>
    /// Beats without any spark after which an arc turns gray: two measures. ElectricArc.cginc has the same.
    /// </summary>
    public const float GrayBeats = 8f;

    /// <summary>
    /// A beat so old that nothing is left of it.
    /// </summary>
    public const float LongAgo = -1000f;

    // The energy of a lit arc never ends
    private static readonly Vector2 AlwaysLit = new Vector2(1000000f, 0f);

    private static readonly Vector4 NoSparks = new Vector4(LongAgo, 0f, LongAgo, 0f);

    // The shader reads it under this name
    private static readonly int ArcClockId = Shader.PropertyToID("_ArcClock");

    private Mesh _mesh;
    private MeshRenderer _renderer;
    private Material[] _materials;
    private Material[] _farMaterials;
    private bool _isFar;
    private ArcVertex[] _vertices = new ArcVertex[0];
    private MaterialPropertyBlock _properties;
    private double _shownBeat;

    /// <summary>
    /// Number of arcs added since the last Clear().
    /// </summary>
    public int Count { get; private set; }

    /// <summary>
    /// Time a new arc takes to go from one node to the other.
    /// </summary>
    public float StrikeDuration => _strikeDuration;

    /// <summary>
    /// Time a lost arc takes to break.
    /// </summary>
    public float BreakDuration => _breakDuration;

    private int VerticesPerArc => _segmentCount * 2;
    private int IndicesPerArc => (_segmentCount - 1) * 6;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _renderer.enabled = false;
        _materials = _renderer.sharedMaterials;
        _farMaterials = new[] { _materials[_materials.Length - 1] };
        _mesh = new Mesh { name = "Electric Arcs", bounds = AlwaysVisible };
        _mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = _mesh;

        // The colors of a mesh go to the shader as they are, and the project works in linear space
        _activeColor = _activeColor.linear;

        // Only sparks need the time
        _properties = new MaterialPropertyBlock();
        enabled = false;
    }

    private void LateUpdate()
    {
        SetClock(PowerTickManager.Instance.BeatTime);
    }

    private void OnDestroy()
    {
        Destroy(_mesh);
    }

    /// <summary>
    /// Removes all the arcs, to add those of this frame.
    /// </summary>
    public void Clear()
    {
        Count = 0;
    }

    /// <summary>
    /// Adds the arc between two bodies. It goes a bit under them, so it touches even a round corner: the arcs are drawn behind the bodies, which hide the rest.
    /// </summary>
    /// <param name="start">Edge of the first body.</param>
    /// <param name="end">Edge of the second body.</param>
    /// <param name="strength">From 0 to 1: a weak arc is transparent, then thin.</param>
    /// <param name="sparks">Its last two sparks. xz: beats on which they leave, counted from the one given to Show(), yw: beats they take, negative from the second body to the first.</param>
    /// <param name="energy">The energy before them, like a spark, or with 0 for y if it came everywhere at once. After GrayBeats without any, the arc is gray and straight.</param>
    /// <param name="seed">Gives the arc its own path. It must be the same at each frame.</param>
    /// <param name="growth">Part of the arc that is there, from 0 to 1.</param>
    /// <param name="isBreaking">True if the arc is lost: it leaves from its middle. Else it strikes from the first node.</param>
    public void Add(Vector2 start, Vector2 end, float strength, Vector4 sparks, Vector2 energy, int seed, float growth, bool isBreaking)
    {
        Vector2 overlap = (end - start).normalized * Overlap;
        start -= overlap;
        end += overlap;
        float width = Mathf.Clamp01(strength / 0.2f);

        if (isBreaking)
        {
            float half = growth * 0.5f;
            width *= growth;
            Add(start, Vector2.Lerp(start, end, half), strength, width, NoSparks, energy, seed);
            FadeTip(isSecondEnd: true);
            Add(Vector2.Lerp(end, start, half), end, strength, width, NoSparks, energy, seed + 1);
            FadeTip(isSecondEnd: false);
            return;
        }

        // The lightning is lit, then goes dark while it settles
        if (growth < 1f && energy.x > -GrayBeats)
        {
            energy = new Vector2(1f - growth, 0f);
            width *= 1f + _strikeWidth * (1f - growth);
        }
        Add(start, Vector2.Lerp(start, end, growth), strength, width, sparks, energy, seed);
        if (growth < 1f) FadeTip(isSecondEnd: true);
    }

    /// <summary>
    /// Fades the last arc towards an end that touches nothing, so it does not look cut with scissors.
    /// </summary>
    private void FadeTip(bool isSecondEnd)
    {
        const float Length = 0.4f; // Part of the arc
        int first = (Count - 1) * VerticesPerArc;
        for (int i = 0; i < VerticesPerArc; i++)
        {
            float place = i / 2 / (_segmentCount - 1f);
            float fade = Mathf.Clamp01((isSecondEnd ? 1f - place : place) / Length);
            ref Color32 color = ref _vertices[first + i].Color;
            color.a = (byte)(color.a * fade);
        }
    }

    /// <summary>
    /// Adds a lit arc between two places.
    /// </summary>
    /// <param name="strength">From 0 to 1: a weak arc is thin and transparent.</param>
    /// <param name="seed">Gives the arc its own path. It must be the same at each frame.</param>
    public void Add(Vector2 start, Vector2 end, float strength, int seed)
    {
        Add(start, end, strength, strength, NoSparks, AlwaysLit, seed);
    }

    private void Add(Vector2 start, Vector2 end, float strength, float widthFactor, Vector4 sparks, Vector2 energy, int seed)
    {
        Color color = _activeColor;
        color.a *= strength;

        int first = Count * VerticesPerArc;
        if (first + VerticesPerArc > _vertices.Length) Grow();

        new Span<ArcVertex>(_vertices, first, VerticesPerArc).Fill(new ArcVertex
        {
            Start = new Vector3(start.x, start.y, seed & (SeedCount - 1)),
            Color = color,
            End = new Vector3(end.x, end.y, widthFactor),
            Sparks = sparks,
            Energy = energy
        });
        Count++;
    }

    /// <summary>
    /// Sends the arcs to the graphics card.
    /// </summary>
    public void Show()
    {
        _renderer.enabled = Count > 0;
        if (Count == 0) return;

        // The last material draws the arcs. The one before, if any, bends what is behind them: it needs a copy of the screen, so it leaves once its shader has faded it out
        bool isFar = CameraController.Simplicity >= 1f;
        if (isFar != _isFar)
        {
            _isFar = isFar;
            _renderer.sharedMaterials = isFar ? _farMaterials : _materials;
        }

        int vertexCount = Count * VerticesPerArc;
        _mesh.SetVertexBufferData(_vertices, 0, 0, vertexCount, 0, NoCheck);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count * IndicesPerArc) { bounds = AlwaysVisible, vertexCount = vertexCount }, NoCheck);
    }

    /// <summary>
    /// Sends arcs with sparks to the graphics card. The sparks then move by themselves.
    /// </summary>
    /// <param name="beat">Beat of this frame, see PowerTickManager.BeatTime. Those of the arcs count from it, so they keep their precision in a long game.</param>
    public void Show(double beat)
    {
        Show();
        _shownBeat = beat;
        SetClock(beat);
        enabled = Count > 0;
    }

    private void SetClock(double beat)
    {
        _properties.SetFloat(ArcClockId, (float)(beat - _shownBeat));
        _renderer.SetPropertyBlock(_properties);
    }

    /// <summary>
    /// Doubles the room for the arcs. The triangles and the place of the points are the same for every arc, so they are only written here.
    /// </summary>
    private void Grow()
    {
        int capacity = Mathf.Max(64, _vertices.Length / VerticesPerArc * 2);
        Array.Resize(ref _vertices, capacity * VerticesPerArc);

        var places = new Vector4[_vertices.Length];
        var indices = new int[capacity * IndicesPerArc];
        int index = 0;
        for (int vertex = 0; vertex < places.Length; vertex += 2)
        {
            int point = vertex % VerticesPerArc / 2;
            float place = point / (_segmentCount - 1f);
            // The two ends stay on their nodes
            float reach = _reach * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(place * Mathf.PI)));
            places[vertex] = new Vector4(place, _width / 2f, reach, _endThickness);
            places[vertex + 1] = new Vector4(place, -_width / 2f, reach, _endThickness);

            if (point == _segmentCount - 1) continue;

            indices[index++] = vertex;
            indices[index++] = vertex + 2;
            indices[index++] = vertex + 1;
            indices[index++] = vertex + 1;
            indices[index++] = vertex + 2;
            indices[index++] = vertex + 3;
        }

        _mesh.SetVertexBufferParams(_vertices.Length, VertexLayout);
        _mesh.SetVertexBufferData(places, 0, 0, places.Length, 1, NoCheck);
        _mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
        _mesh.SetIndexBufferData(indices, 0, 0, indices.Length, NoCheck);
    }
}
