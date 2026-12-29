using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Particles of the balls: the bursts of the clicks and of the splits, the flames and the smoke of the rockets.
/// They belong to the game and not to the ball that throws them, so they live on when the ball dies, and a ball costs no particle system.
/// Each kind has one system for all the balls. Sits on a child of the BallPoolManager.
/// </summary>
public class BallParticles : MonoBehaviour
{
    [Header("Bursts")]
    [SerializeField] private ParticleSystem _click;
    [SerializeField] private int _clickCount = 3;
    [Tooltip("For a duplication or an explosion.")]
    [SerializeField] private ParticleSystem _split;
    [SerializeField] private int _splitCount = 6;

    [Header("Rockets")]
    [SerializeField] private ParticleSystem _flames;
    [Tooltip("Flames a rocket leaves on each unit of its way.")]
    [SerializeField] private float _flameDensity = 9f;
    [SerializeField] private ParticleSystem _smoke;
    [Tooltip("Smoke a rocket leaves on each unit of its way.")]
    [SerializeField] private float _smokeDensity = 2.5f;
    [Tooltip("Part of the flames and of the smoke that is left from far away.")]
    [SerializeField, Range(0f, 1f)] private float _farDensity = 0.35f;

    // No particle goes farther than this from the ball that throws it
    private const float Reach = 3f;

    private struct Rocket
    {
        public Transform Ball;
        public Vector2 LastPosition;
    }

    private static BallParticles _instance;

    private readonly List<Rocket> _rockets = new List<Rocket>();

    private void Awake()
    {
        _instance = this;
        enabled = false;
    }

    /// <summary>
    /// Throws the particles of a click.
    /// </summary>
    public static void EmitClick(Vector2 position, Color color)
    {
        if (_instance != null) EmitBurst(_instance._click, _instance._clickCount, position, color);
    }

    /// <summary>
    /// Throws the particles of a duplication or of an explosion.
    /// </summary>
    public static void EmitSplit(Vector2 position, Color color)
    {
        if (_instance != null) EmitBurst(_instance._split, _instance._splitCount, position, color);
    }

    /// <summary>
    /// Throws flames in a direction.
    /// </summary>
    public static void EmitFlames(Vector2 position, Vector2 direction, int count)
    {
        if (_instance != null) Emit(_instance._flames, count, position, direction);
    }

    /// <summary>
    /// Throws smoke in a direction.
    /// </summary>
    public static void EmitSmoke(Vector2 position, Vector2 direction, int count)
    {
        if (_instance != null) Emit(_instance._smoke, count, position, direction);
    }

    /// <summary>
    /// Leaves flames and smoke behind a ball from now on.
    /// </summary>
    public static void StartTrail(Transform ball)
    {
        if (_instance == null) return;

        StopTrail(ball);
        _instance._rockets.Add(new Rocket { Ball = ball, LastPosition = ball.position });
        _instance.enabled = true;
    }

    /// <summary>
    /// Stops the trail of a ball. What it already left fades by itself.
    /// </summary>
    public static void StopTrail(Transform ball)
    {
        if (_instance == null) return;

        List<Rocket> rockets = _instance._rockets;
        for (int i = rockets.Count - 1; i >= 0; i--)
        {
            if (rockets[i].Ball == ball) rockets.RemoveAt(i);
        }
    }

    /// <summary>
    /// The farther the view, the fewer balls throw their particles: they are too small to be seen.
    /// </summary>
    private static void EmitBurst(ParticleSystem particles, int count, Vector2 position, Color color)
    {
        if (Random.value < CameraController.Simplicity || !CameraController.IsInView(position, Reach)) return;

        particles.transform.position = position;
        particles.Emit(new ParticleSystem.EmitParams { startColor = color }, count);
    }

    private static void Emit(ParticleSystem particles, int count, Vector2 position, Vector2 direction)
    {
        // Without direction, for a ball that does not move, they stay on the spot
        particles.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.forward, direction));
        particles.Emit(count);
    }

    /// <summary>
    /// Follows what is on the screen and not physics, or a gap would show between the ball and its flames.
    /// </summary>
    private void LateUpdate()
    {
        float detail = Mathf.Lerp(1f, _farDensity, CameraController.Simplicity);
        for (int i = 0; i < _rockets.Count; i++)
        {
            Rocket rocket = _rockets[i];
            Vector2 position = rocket.Ball.position;
            Vector2 way = position - rocket.LastPosition;
            _rockets[i] = new Rocket { Ball = rocket.Ball, LastPosition = position };

            float length = way.magnitude;
            if (length == 0f || !CameraController.IsInView(position, length + Reach)) continue;

            EmitAlong(_flames, length * _flameDensity * detail, position, way);
            EmitAlong(_smoke, length * _smokeDensity * detail, position, way);
        }
        enabled = _rockets.Count > 0;
    }

    private static void EmitAlong(ParticleSystem particles, float count, Vector2 end, Vector2 way)
    {
        // Half a particle is one chance out of two to get one
        int whole = Mathf.FloorToInt(count + Random.value);
        for (int i = 0; i < whole; i++) Emit(particles, 1, end - way * Random.value, -way);
    }
}
