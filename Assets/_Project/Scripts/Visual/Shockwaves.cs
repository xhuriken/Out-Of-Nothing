using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws the shockwaves of all the balls: a ring that grows and bends what is behind it.
/// All the waves are in one mesh, so they cost one draw, and nothing at all when there is none.
/// Sits on a child of the BallPoolManager.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Shockwaves : MonoBehaviour
{
    [Header("Impacts")]
    [Tooltip("An impact slower than this speed makes no wave.")]
    [SerializeField] private float _minImpactSpeed = 6f;
    [Tooltip("An impact at this speed or faster makes a wave of strength 1.")]
    [SerializeField] private float _maxImpactSpeed = 25f;

    [Header("Look")]
    [Tooltip("Radius of a wave of strength 1.")]
    [SerializeField] private float _radius = 1.4f;
    [SerializeField] private float _duration = 0.55f;
    [Tooltip("Light on the edge of the wave of an impact. Keep it faint: it only shows where the wave is when there is nothing behind to bend.")]
    [SerializeField] private Color _impactLight = new Color(0.2f, 0.2f, 0.2f);

    // More waves than this at the same time would only be noise
    private const int Capacity = 32;

    private struct Wave
    {
        public Vector2 Center;
        public Color32 Color;
        public float Strength; // 0 for a free place
        public float StartTime;
    }

    private struct Vertex
    {
        public Vector3 Position;
        public Color32 Color;
        public Vector4 Wave; // Place in the quad, age, radius
    }

    private static readonly VertexAttributeDescriptor[] VertexLayout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4)
    };

    private static readonly Vector2[] Corners = { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };

    private const MeshUpdateFlags NoCheck = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

    private static Shockwaves _instance;

    private readonly Wave[] _waves = new Wave[Capacity];
    private readonly Vertex[] _vertices = new Vertex[Capacity * 4];
    private Mesh _mesh;
    private MeshRenderer _renderer;

    private void Awake()
    {
        _instance = this;
        _renderer = GetComponent<MeshRenderer>();
        _renderer.enabled = false;
        enabled = false;

        // The mesh is in world space, and only holds waves that are on the screen
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        _mesh = new Mesh { name = "Shockwaves", bounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
        _mesh.MarkDynamic();
        _mesh.SetVertexBufferParams(_vertices.Length, VertexLayout);

        var indices = new ushort[Capacity * 6];
        for (int i = 0; i < Capacity; i++)
        {
            int first = i * 4;
            indices[i * 6] = (ushort)first;
            indices[i * 6 + 1] = (ushort)(first + 1);
            indices[i * 6 + 2] = (ushort)(first + 2);
            indices[i * 6 + 3] = (ushort)first;
            indices[i * 6 + 4] = (ushort)(first + 2);
            indices[i * 6 + 5] = (ushort)(first + 3);
        }
        _mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
        _mesh.SetIndexBufferData(indices, 0, 0, indices.Length, NoCheck);
        GetComponent<MeshFilter>().sharedMesh = _mesh;
    }

    private void OnDestroy()
    {
        Destroy(_mesh);
    }

    /// <summary>
    /// Makes the wave of an impact: it only bends what is behind it. The faster the impact, the stronger the wave.
    /// </summary>
    /// <param name="point">Place of the impact.</param>
    /// <param name="velocity">Velocity of the ball towards what it hits.</param>
    /// <param name="power">Multiplies the strength of the wave: a heavy ball has more.</param>
    public static void EmitImpact(Vector2 point, Vector2 velocity, float power)
    {
        float speed = velocity.magnitude;
        if (_instance == null || speed <= _instance._minImpactSpeed) return;

        Emit(point, Mathf.InverseLerp(_instance._minImpactSpeed, _instance._maxImpactSpeed, speed) * power, _instance._impactLight, velocity / speed);
    }

    /// <summary>
    /// Makes a wave. A strong one also shakes the camera.
    /// </summary>
    /// <param name="center">Where it starts.</param>
    /// <param name="strength">Its size: 1 for the hardest impact of a normal ball.</param>
    /// <param name="color">Light on the edge of the ring.</param>
    /// <param name="direction">Where the impact pushes, none for an explosion.</param>
    public static void Emit(Vector2 center, float strength, Color color, Vector2 direction = default)
    {
        if (_instance == null || !CameraController.IsInView(center, _instance._radius * strength)) return;

        _instance.Add(center, strength, color);
        CameraShake.Shock(strength, direction);
    }

    private void Add(Vector2 center, float strength, Color color)
    {
        // Take the place of the weakest wave: a small impact never hides a big one
        int weakest = 0;
        for (int i = 1; i < Capacity; i++)
        {
            if (_waves[i].Strength < _waves[weakest].Strength) weakest = i;
        }
        if (_waves[weakest].Strength >= strength) return;

        // The colors of a mesh go to the shader as they are, and the project works in linear space
        _waves[weakest] = new Wave { Center = center, Color = color.linear, Strength = strength, StartTime = Time.time };
        enabled = true;
    }

    private void LateUpdate()
    {
        int count = 0;
        for (int i = 0; i < Capacity; i++)
        {
            if (_waves[i].Strength == 0f) continue;

            float age = (Time.time - _waves[i].StartTime) / _duration;
            if (age >= 1f) _waves[i].Strength = 0f;
            else WriteQuad(count++, _waves[i], age);
        }

        _renderer.enabled = count > 0;
        enabled = count > 0;
        if (count == 0) return;

        _mesh.SetVertexBufferData(_vertices, 0, 0, count * 4, 0, NoCheck);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6), NoCheck);
    }

    private void WriteQuad(int index, in Wave wave, float age)
    {
        // The wave starts fast, then slows down
        float radius = _radius * wave.Strength * (1f - (1f - age) * (1f - age) * (1f - age));
        for (int i = 0; i < 4; i++)
        {
            _vertices[index * 4 + i] = new Vertex
            {
                Position = wave.Center + Corners[i] * radius,
                Color = wave.Color,
                Wave = new Vector4(Corners[i].x, Corners[i].y, age, radius)
            };
        }
    }
}
