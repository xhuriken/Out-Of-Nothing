using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sparks that fly around a heavy body and get cold: some fall to it, the others leave. All of them are in one mesh, so they cost one draw.
/// The sparks are in world space: the object must stay at the origin.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SparkShower : MonoBehaviour
{
    private struct Spark
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Age;
        public float Life;
        public float Width;
        public Color Tint; // Transparent for one that gets cold
    }

    private const int MaxCount = 500;

    // Seconds of way that a spark leaves behind it
    private const float TrailDuration = 0.11f;

    // From the hottest to the coldest
    private static readonly Color[] Colors =
    {
        new Color(1f, 0.95f, 0.81f), new Color(1f, 0.77f, 0.24f), new Color(1f, 0.54f, 0.07f), new Color(0.83f, 0.24f, 0.02f)
    };

    private readonly List<Spark> _sparks = new List<Spark>(MaxCount);
    private readonly List<Vector3> _points = new List<Vector3>(MaxCount * 3);
    private readonly List<Color> _colors = new List<Color>(MaxCount * 3);
    private readonly List<int> _triangles = new List<int>(MaxCount * 3);
    private Mesh _mesh;

    /// <summary>
    /// The place that pulls the sparks.
    /// </summary>
    public Vector2 Center { get; set; }

    /// <summary>
    /// Strength of the pull at one unit. It gets weaker with the square of the distance. 0 for none.
    /// </summary>
    public float Pull { get; set; }

    /// <summary>
    /// The sparks that come this close to the center are gone.
    /// </summary>
    public float EndRadius { get; set; }

    private void Awake()
    {
        _mesh = new Mesh { name = "Sparks", bounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
        _mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = _mesh;
        transform.position = Vector3.zero;
    }

    private void OnDestroy()
    {
        Destroy(_mesh);
    }

    /// <summary>
    /// Adds a spark. Nothing happens when there are already too many.
    /// </summary>
    /// <param name="tint">Its color, when it is not hot.</param>
    public void Emit(Vector2 position, Vector2 velocity, float life, float width, Color tint = default)
    {
        if (_sparks.Count < MaxCount) _sparks.Add(new Spark { Position = position, Velocity = velocity, Life = life, Width = width, Tint = tint });
    }

    /// <summary>
    /// Adds sparks that leave a place in every direction.
    /// </summary>
    /// <param name="drift">Speed that all of them share.</param>
    public void Burst(Vector2 position, Vector2 drift, float speed, int count, float width)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = drift * Random.Range(0.4f, 1f) + Random.insideUnitCircle * speed;
            Emit(position, velocity, Random.Range(0.3f, 0.9f), width * Random.Range(0.5f, 1f));
        }
    }

    private void LateUpdate()
    {
        if (_sparks.Count == 0 && _points.Count == 0) return;

        _points.Clear();
        _colors.Clear();
        _triangles.Clear();
        float deltaTime = Time.deltaTime;
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            Spark spark = _sparks[i];
            Vector2 offset = Center - spark.Position;
            float distance = Mathf.Max(offset.magnitude, 0.5f);
            spark.Velocity += offset / distance * (Pull / (distance * distance) * deltaTime);
            spark.Position += spark.Velocity * deltaTime;
            spark.Age += deltaTime;
            if (spark.Age >= spark.Life || distance < EndRadius)
            {
                // The last one takes its place: the order does not matter
                _sparks[i] = _sparks[_sparks.Count - 1];
                _sparks.RemoveAt(_sparks.Count - 1);
                continue;
            }
            _sparks[i] = spark;
            Draw(spark);
        }

        _mesh.Clear(true);
        _mesh.SetVertices(_points);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_triangles, 0, false);
    }

    /// <summary>
    /// A thin triangle, with its point behind.
    /// </summary>
    private void Draw(in Spark spark)
    {
        float age = spark.Age / spark.Life;
        Vector2 side = Vector2.Perpendicular(spark.Velocity).normalized * (spark.Width * (1f - 0.5f * age));
        Color color = spark.Tint.a > 0f ? spark.Tint : Colors[Mathf.Min((int)(age * Colors.Length), Colors.Length - 1)];
        color.a = Mathf.Min(1f, (1f - age) * 2.2f);

        for (int i = 0; i < 3; i++)
        {
            _triangles.Add(_points.Count);
            _points.Add(i == 0 ? spark.Position + side : i == 1 ? spark.Position - side : spark.Position - spark.Velocity * TrailDuration);
            _colors.Add(color);
        }
    }
}
