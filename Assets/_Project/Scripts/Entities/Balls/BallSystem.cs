using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs every active ball in one loop: its physics at each physics step, its jelly at each frame.
/// Unity calls this script once instead of calling each ball, which counts with thousands of balls.
/// It comes after the other scripts, so what they ask of a ball is done in the same physics step.
/// Sits next to the BallPoolManager.
/// </summary>
[DefaultExecutionOrder(100)]
public class BallSystem : MonoBehaviour
{
    private static readonly List<BallEntity> _balls = new List<BallEntity>();

    /// <summary>
    /// Every active ball.
    /// </summary>
    public static IReadOnlyList<BallEntity> Balls => _balls;

    /// <summary>
    /// Speed a free ball never passes.
    /// </summary>
    public static float MaxBallSpeed { get; private set; } = Mathf.Infinity;

    [Tooltip("Speed a free ball never passes, even hit by an object dragged very fast. Keep it above the bumper (22) and the First Ball leaving the black hole (24).")]
    [SerializeField] private float _maxBallSpeed = 25f;

    [Header("Rolling")]
    [Tooltip("Brake of a ball that something threw. The Linear Damping of its Rigidbody2D is for a ball at rest: it keeps the piles and the cables in place.")]
    [SerializeField] private float _rollingBrake = 1.1f;
    [Tooltip("A thrown ball slower than this is at rest again.")]
    [SerializeField] private float _restSpeed = 0.8f;
    [Tooltip("Part of its speed a thrown ball gives back in a hit.")]
    [SerializeField, Range(0f, 1f)] private float _bounciness = 0.6f;

    private static PhysicsMaterial2D _rollingMaterial;

    /// <summary>
    /// Brake of a ball that something threw.
    /// </summary>
    public static float RollingBrake { get; private set; } = 1.1f;

    /// <summary>
    /// A thrown ball slower than this is at rest again.
    /// </summary>
    public static float RestSpeed { get; private set; } = 0.8f;

    /// <summary>
    /// Only the thrown balls bounce: in a pile, it would never stop.
    /// </summary>
    public static PhysicsMaterial2D RollingMaterial
    {
        get
        {
            if (_rollingMaterial == null) _rollingMaterial = new PhysicsMaterial2D("Rolling Ball") { bounciness = 0.6f, friction = 0.3f, bounceCombine = PhysicsMaterialCombine2D.Maximum };
            return _rollingMaterial;
        }
    }

    private void Awake()
    {
        MaxBallSpeed = _maxBallSpeed;
        RollingBrake = _rollingBrake;
        RestSpeed = _restSpeed;
        RollingMaterial.bounciness = _bounciness;
    }

    /// <summary>
    /// Starts to run a ball.
    /// </summary>
    public static void Add(BallEntity ball)
    {
        ball.SystemIndex = _balls.Count;
        _balls.Add(ball);
    }

    /// <summary>
    /// Stops running a ball. The last ball of the list takes its place, so the cost does not depend on the number of balls.
    /// </summary>
    public static void Remove(BallEntity ball)
    {
        int last = _balls.Count - 1;
        _balls[ball.SystemIndex] = _balls[last];
        _balls[ball.SystemIndex].SystemIndex = ball.SystemIndex;
        _balls.RemoveAt(last);
    }

    private void FixedUpdate()
    {
        float time = Time.time;
        float deltaTime = Time.deltaTime;
        for (int i = 0; i < _balls.Count; i++)
        {
            _balls[i].Step(time, deltaTime, _maxBallSpeed);
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        float visibility = 1f - CameraController.Simplicity;
        for (int i = 0; i < _balls.Count; i++)
        {
            _balls[i].Jelly.Animate(deltaTime, visibility);
        }
    }
}
