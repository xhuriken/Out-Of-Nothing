using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Particles of the balls: the drops of the clicks and of the splits, the flames and the smoke of the rockets.
/// They belong to the game and not to the ball that throws them, so they live on when the ball dies, and a ball costs no particle system.
/// Each kind has one system for all the balls. Sits on a child of the BallPoolManager.
/// </summary>
public class BallParticles : MonoBehaviour
{
    [Header("Drops")]
    [Tooltip("Its start size, speed and lifetime go from the smallest drop to the biggest one.")]
    [SerializeField] private ParticleSystem _click;
    [Tooltip("For a duplication or an explosion.")]
    [SerializeField] private ParticleSystem _split;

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

    private const int ClickCount = 5;
    private const int SplitCount = 10;

    // Angle of the drops that one half of a split throws ahead of it. The farther from its way, the slower
    private const float HalfFan = 130f;

    // From this size, from 0 to 1, a drop has a hole like a ball. The second one is the part of its radius the ring takes
    private const float HoleSize = 0.6f;
    private const float RingPart = 0.36f;

    // Time of its way a drop has already done when it shows, or its tail would be seen inside the ring
    private const float HeadStart = 0.02f;

    // Two drops that follow each other never have the same size, and there is always a big one
    private const float SizeStep = 0.618f;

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
    /// Throws the drops of a click.
    /// </summary>
    /// <param name="radius">Radius of the rim of the ball: the drops leave from there.</param>
    public static void EmitClick(Vector2 center, float radius, Color color)
    {
        if (_instance != null && IsSeen(center)) ThrowClick(_instance._click, center, radius, color);
    }

    /// <summary>
    /// Throws the drops of an explosion, or of a half of a duplication.
    /// </summary>
    /// <param name="side">Where the half goes: it only throws its half of the drops, on this side. Zero for all around.</param>
    public static void EmitSplit(Vector2 center, float radius, Color color, Vector2 side = default)
    {
        if (_instance != null && IsSeen(center)) ThrowSplit(_instance._split, center, radius, color, side);
    }

    /// <summary>
    /// Throws the drops of a click from a given system: the balls of the menus have their own ones, over the dust.
    /// </summary>
    /// <param name="center">In the space of the system, like the radius.</param>
    public static void ThrowClick(ParticleSystem drops, Vector2 center, float radius, Color color)
    {
        Throw(drops, ClickCount, center, radius, color, 0f, 360f);
    }

    /// <summary>
    /// Throws the drops of a split from a given system.
    /// </summary>
    public static void ThrowSplit(ParticleSystem drops, Vector2 center, float radius, Color color, Vector2 side = default)
    {
        if (side == Vector2.zero) Throw(drops, SplitCount, center, radius, color, 0f, 360f);
        else Throw(drops, SplitCount / 2, center, radius, color, Mathf.Atan2(side.y, side.x) * Mathf.Rad2Deg, HalfFan);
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
    /// The farther the view, the fewer balls throw their drops: they are too small to be seen.
    /// </summary>
    private static bool IsSeen(Vector2 center) => Random.value >= CameraController.Simplicity && CameraController.IsInView(center, Reach);

    /// <summary>
    /// Throws drops from the rim of a ball, spread evenly but never at the same places. The small ones are faster, the big ones live longer.
    /// </summary>
    private static void Throw(ParticleSystem drops, int count, Vector2 center, float radius, Color color, float middle, float fan)
    {
        ParticleSystem.MainModule main = drops.main;
        bool isRound = fan == 360f;
        if (isRound) middle = Random.value * 360f;
        float bulk = Random.value;
        for (int i = 0; i < count; i++)
        {
            bulk = Mathf.Repeat(bulk + SizeStep, 1f);
            float size = main.startSize.Evaluate(0f, bulk);
            float turn = ((i + Random.Range(0.2f, 0.8f)) / count - 0.5f) * fan;
            float force = isRound ? 1f : Mathf.Cos(turn * Mathf.Deg2Rad);
            Vector2 way = Quaternion.Euler(0f, 0f, middle + turn) * Vector3.right;
            Vector2 velocity = way * (force * main.startSpeed.Evaluate(0f, 1f - bulk));

            // The shader reads the shape of the drop in the alpha
            color.a = bulk < HoleSize ? 1f : RingPart;
            drops.Emit(new ParticleSystem.EmitParams
            {
                position = center + way * (radius + size * 0.5f) + velocity * HeadStart,
                velocity = velocity,
                startSize = size,
                startLifetime = main.startLifetime.Evaluate(0f, bulk),
                startColor = color
            }, 1);
        }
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
