using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bursts of electricity: lightning that shoots out of a ball, sparks and a flash. They show at every zoom.
/// All the lightning is in one mesh and all the sparks are in one particle system, so many bursts at once stay cheap.
/// Nothing runs when there is none. Sits on a child of the BallPoolManager.
/// </summary>
public class ElectricBursts : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ElectricArcs _arcs;
    [SerializeField] private ParticleSystem _sparks;
    [Tooltip("One particle for each burst.")]
    [SerializeField] private ParticleSystem _flash;

    [Header("Burst of force 1")]
    [SerializeField] private int _boltCount = 12;
    [Tooltip("How far the lightning goes from the edge of the ball.")]
    [SerializeField] private float _boltLength = 2.8f;
    [SerializeField] private float _boltDuration = 0.4f;
    [SerializeField] private int _sparkCount = 60;
    [SerializeField] private float _sparkSpeed = 13f;
    [SerializeField] private float _flashSize = 6f;

    private struct Bolt
    {
        public Transform Source;
        public Vector2 Center;
        public Vector2 Direction;
        public float Radius;
        public float Length;
        public float StartTime;
        public float Duration;
        public int Seed;
    }

    private static ElectricBursts _instance;

    private readonly List<Bolt> _bolts = new List<Bolt>();

    private void Awake()
    {
        _instance = this;
        enabled = false;
    }

    /// <summary>
    /// Makes a burst around a ball. The lightning follows the ball while it moves.
    /// </summary>
    /// <param name="source">The ball.</param>
    /// <param name="radius">Radius of the ball: everything starts from its edge.</param>
    /// <param name="force">From 0 to 1: a weak burst is smaller, shorter and has less of everything.</param>
    public static void Emit(Transform source, float radius, float force)
    {
        if (_instance == null || !CameraController.IsInView(source.position, _instance._flashSize)) return;

        _instance.Add(source, radius, force);
    }

    private void Add(Transform source, float radius, float force)
    {
        Vector2 center = source.position;

        // All around the ball, but not at the same distance from each other
        int count = Mathf.CeilToInt(_boltCount * force);
        float firstAngle = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            _bolts.Add(new Bolt
            {
                Source = source,
                Center = center,
                Direction = GetDirection(firstAngle + (i + Random.Range(-0.35f, 0.35f)) * 360f / count),
                Radius = radius,
                Length = _boltLength * force * Random.Range(0.55f, 1f),
                StartTime = Time.time,
                Duration = _boltDuration * Mathf.Lerp(0.5f, 1f, force) * Random.Range(0.7f, 1f),
                Seed = Random.Range(0, 1024)
            });
        }
        enabled = true;

        int sparkCount = Mathf.CeilToInt(_sparkCount * force);
        float speed = _sparkSpeed * Mathf.Lerp(0.35f, 1f, force);
        for (int i = 0; i < sparkCount; i++)
        {
            Vector2 direction = GetDirection(Random.Range(0f, 360f));
            _sparks.Emit(new ParticleSystem.EmitParams { position = center + direction * radius, velocity = direction * (speed * Random.Range(0.2f, 1f)) }, 1);
        }

        Color color = _flash.main.startColor.color;
        color.a *= force;
        _flash.Emit(new ParticleSystem.EmitParams { position = center, startSize = _flashSize * force, startColor = color }, 1);
    }

    private static Vector2 GetDirection(float angle) => Quaternion.Euler(0f, 0f, angle) * Vector2.right;

    private void LateUpdate()
    {
        _arcs.Clear();
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            Bolt bolt = _bolts[i];
            float age = (Time.time - bolt.StartTime) / bolt.Duration;
            if (age >= 1f)
            {
                _bolts[i] = _bolts[_bolts.Count - 1];
                _bolts.RemoveAt(_bolts.Count - 1);
                continue;
            }

            // A ball that leaves the scene leaves its lightning behind, even if the pool sends it back right after
            if (bolt.Source != null && bolt.Source.gameObject.activeInHierarchy) bolt.Center = bolt.Source.position;
            else bolt.Source = null;
            _bolts[i] = bolt;

            // The tip shoots out, then the tail runs after it
            float left = 1f - age;
            float tip = bolt.Radius + bolt.Length * (1f - left * left * left);
            float tail = bolt.Radius + bolt.Length * age * age * 0.7f;
            _arcs.Add(bolt.Center + bolt.Direction * tail, bolt.Center + bolt.Direction * tip, left, bolt.Seed);
        }

        _arcs.Show();
        enabled = _bolts.Count > 0;
    }
}
