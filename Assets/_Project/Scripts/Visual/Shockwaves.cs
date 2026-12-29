using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws the shockwaves: a ripple bends the picture around an impact. Only the walls of the zone also break it like a window, for a moment.
/// They only show when the camera is closer than the normal view, and get stronger as it comes closer.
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
    [Tooltip("Radius of a wave of strength 1. It grows with the square root of the strength, so the wave of a normal ball is not lost next to the one of a brown ball.")]
    [SerializeField] private float _radius = 1.3f;
    [SerializeField] private float _duration = 0.6f;

    // More waves than this at the same time would only be noise
    private const int Capacity = 32;

    private struct Wave
    {
        public Vector2 Center;
        public Vector2 BreakDirection;
        public Color32 Color;
        public float Strength; // 0 for a free place
        public float StartTime;
        public float Seed;
    }

    private struct Vertex
    {
        public Vector3 Position;
        public Color32 Color;
        public Vector4 Wave; // Place in the quad, age, radius
        public Vector4 Shape; // Direction of the break, seed, strength of the effect
    }

    private static readonly VertexAttributeDescriptor[] VertexLayout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4)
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
    /// Makes the wave of an impact. It does not glow: it only bends what is behind it. The faster the impact, the larger the wave.
    /// </summary>
    /// <param name="point">Place of the impact.</param>
    /// <param name="velocity">Velocity of the ball towards what it hits.</param>
    /// <param name="power">Multiplies the strength of the wave: a heavy ball has more.</param>
    /// <param name="color">Color of the ball, for the light in the cracks.</param>
    /// <param name="breaks">True for a wall of the zone: the picture breaks there.</param>
    public static void EmitImpact(Vector2 point, Vector2 velocity, float power, Color color, bool breaks)
    {
        float speed = velocity.magnitude;
        if (_instance == null || speed <= _instance._minImpactSpeed) return;

        color.a = 0f;
        Emit(point, Mathf.InverseLerp(_instance._minImpactSpeed, _instance._maxImpactSpeed, speed) * power, color, velocity / speed, breaks);
    }

    /// <summary>
    /// Makes a wave. A strong one also shakes the camera.
    /// </summary>
    /// <param name="center">Where it starts.</param>
    /// <param name="strength">Its size: 1 for the hardest impact of a normal ball.</param>
    /// <param name="color">Light of the wave. With an alpha of 0, only the cracks have it.</param>
    /// <param name="direction">Where the impact pushes, none for an explosion.</param>
    /// <param name="breaks">True to also break the picture, in that direction.</param>
    public static void Emit(Vector2 center, float strength, Color color, Vector2 direction = default, bool breaks = false)
    {
        if (_instance == null || CameraController.Proximity == 0f || !CameraController.IsInView(center, _instance.GetRadius(strength))) return;

        _instance.Add(center, strength, color, breaks ? direction : Vector2.zero);
        CameraShake.Shock(strength, direction);
    }

    private void Add(Vector2 center, float strength, Color color, Vector2 breakDirection)
    {
        // Take the place of the weakest wave: a small impact never hides a big one
        int weakest = 0;
        for (int i = 1; i < Capacity; i++)
        {
            if (_waves[i].Strength < _waves[weakest].Strength) weakest = i;
        }
        if (_waves[weakest].Strength >= strength) return;

        // The colors of a mesh go to the shader as they are, and the project works in linear space
        _waves[weakest] = new Wave
        {
            Center = center,
            BreakDirection = breakDirection,
            Color = color.linear,
            Strength = strength,
            StartTime = Time.time,
            Seed = Random.value
        };
        enabled = true;
    }

    private void LateUpdate()
    {
        // The square root makes the waves clear soon after the normal view. A zoom out hides the running ones
        float visibility = Mathf.Sqrt(CameraController.Proximity);
        int count = 0;
        for (int i = 0; i < Capacity; i++)
        {
            if (_waves[i].Strength == 0f) continue;

            float age = (Time.time - _waves[i].StartTime) / _duration;
            if (age >= 1f) _waves[i].Strength = 0f;
            else WriteQuad(count++, _waves[i], age, visibility);
        }

        _renderer.enabled = count > 0;
        enabled = count > 0;
        if (count == 0) return;

        _mesh.SetVertexBufferData(_vertices, 0, 0, count * 4, 0, NoCheck);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6), NoCheck);
    }

    private float GetRadius(float strength) => _radius * Mathf.Sqrt(strength);

    private void WriteQuad(int index, in Wave wave, float age, float visibility)
    {
        float radius = GetRadius(wave.Strength);
        for (int i = 0; i < 4; i++)
        {
            _vertices[index * 4 + i] = new Vertex
            {
                Position = wave.Center + Corners[i] * radius,
                Color = wave.Color,
                Wave = new Vector4(Corners[i].x, Corners[i].y, age, radius),
                Shape = new Vector4(wave.BreakDirection.x, wave.BreakDirection.y, wave.Seed, visibility)
            };
        }
    }
}
