using System;
using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// The moving part of a piston: a plate on a spring, pushed down by the balls that hit it.
/// There is no joint. The script moves a kinematic body along a rail, so the plate never bends, turns or leaves its limits.
/// While a ball presses, the ball and the plate move as one body: the heavier and the faster it is, the deeper it goes.
/// At the lowest point, the spring throws it back as fast as it came. A ball that falls again, like the brown one, never stops.
/// The component is only enabled while the plate moves, so a piston at rest costs nothing.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(200)] // After BallSystem: the balls already have the velocity of this physics step
public class PistonHead : MonoBehaviour
{
    [Header("Spring")]
    [Tooltip("Weight of the plate. A ball lighter than it barely pushes it: a normal ball weighs 1, the brown one 5.")]
    [SerializeField] private float _mass = 8f;
    [Tooltip("Force that brings the plate back, for each unit of depth.")]
    [SerializeField] private float _stiffness = 1100f;
    [Tooltip("Brake of the spring. A low value makes the plate shake longer.")]
    [SerializeField] private float _damping = 45f;

    [Header("Throw")]
    [Tooltip("Speed a ball leaves with, compared to the speed it came with. A bit over 1, so a ball that keeps falling on the plate does not lose height.")]
    [SerializeField] private float _bounciness = 1.1f;
    [Tooltip("Speed the plate never throws faster than. A ball that keeps falling ends up at this speed. At 20, the brown ball of a piston against a wall stays on its side of the first zone, even if the piston does not touch the wall.")]
    [SerializeField] private float _maxThrowSpeed = 20f;

    [Header("Rail")]
    [Tooltip("How far the plate can go down.")]
    [SerializeField] private float _stroke = 0.95f;
    [Tooltip("How far the plate can go up past its rest position, when the spring throws it back.")]
    [SerializeField] private float _overshoot = 0.12f;
    [Tooltip("Height of the face that receives the balls, from the center of this object.")]
    [SerializeField] private float _faceHeight = 0.637f;

    [Header("Look")]
    [Tooltip("Everything that is drawn on the plate. It slides between two physics steps, the colliders do not.")]
    [SerializeField] private Transform _visual;
    [SerializeField] private Polyline _coil;
    [Tooltip("Height of the lower end of the coil, from the center of the machine.")]
    [SerializeField] private float _coilBase = 1.05f;
    [Tooltip("Height of the upper end of the coil, from the center of this object.")]
    [SerializeField] private float _coilTop = 0.04f;

    // A ball this close to the plate is still carried by it
    private const float CarryDistance = 0.15f;

    // Part of the distance between a carried ball and the plate that is closed at each physics step.
    // Slow enough for the ball to land on the plate without a bounce
    private const float GapClosing = 0.25f;

    // The spring needs a bit of room to throw, even after a light hit
    private const float MinThrowDepth = 0.05f;

    // Under these values, the plate is at rest
    private const float StillDepth = 0.002f;
    private const float StillSpeed = 0.05f;

    private readonly List<BallEntity> _carriedBalls = new List<BallEntity>();
    private Rigidbody2D _rb;
    private Vector3 _restPosition;
    private float _depth;
    private float _lastDepth;
    private float _speed;

    // Speed to give back to the balls, and depth the throw starts from. The depth is 0 while the plate still goes down
    private float _throwSpeed;
    private float _throwDepth;

    /// <summary>
    /// Raised when a ball hits the face of the plate, with the force of the impact: the weight of the ball x its speed.
    /// A plate that is already down gets less of it, and nothing at the end of its rail.
    /// </summary>
    public event Action<float> Hit;

    /// <summary>
    /// How deep the plate is: 0 at rest, 1 at the end of its rail.
    /// </summary>
    public float Depth => _depth / _stroke;

    /// <summary>
    /// True from a hit to the lowest point of the plate. It is false as soon as the spring throws it back.
    /// </summary>
    public bool IsPressed => _throwSpeed > 0f && _throwDepth == 0f;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _restPosition = transform.localPosition;
    }

    /// <summary>
    /// Makes the plate solid and free to move, or part of the machine while the player drags it.
    /// </summary>
    public void SetFree(bool isFree)
    {
        _rb.simulated = isFree;
        if (isFree) return;

        Rest();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!TryGetPresser(collision, out BallEntity ball)) return;

        Carry(ball);

        // TrueVelocity is one physics step late, which would cost a falling ball some height at each bounce
        // The hand of the player does not hit harder than a ball that flies
        float impactSpeed = Mathf.Min(-Vector2.Dot(collision.relativeVelocity, transform.up), BallSystem.MaxBallSpeed);
        if (impactSpeed <= 0f) return;

        // Physics just stopped the ball: it gets its speed back, and shares it with the plate at the next step
        ball.Passport.RequestVelocity(ball.Passport.TrueVelocity, PhysicsPriority.Machine, VelocityMode.Override);

        float throwSpeed = Mathf.Min(impactSpeed * _bounciness, _maxThrowSpeed);
        if (throwSpeed > _throwSpeed)
        {
            _throwSpeed = throwSpeed;
            _throwDepth = 0f;
        }

        Hit?.Invoke(ball.Weight * impactSpeed * Mathf.Clamp01(1f - Depth));
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        // A ball that was at rest on the plate can start to push it
        if (TryGetPresser(collision, out BallEntity ball)) Carry(ball);
    }

    /// <summary>
    /// Finds the ball of a collision, if it touches the face of the plate. The sides are plain walls.
    /// </summary>
    private bool TryGetPresser(Collision2D collision, out BallEntity ball)
    {
        if (!collision.gameObject.TryGetComponent(out ball)) return false;

        Vector2 towardsBall = (ball.Rb.position - collision.GetContact(0).point).normalized;
        return Vector2.Dot(towardsBall, transform.up) > 0.7f;
    }

    private void Carry(BallEntity ball)
    {
        if (!_carriedBalls.Contains(ball)) _carriedBalls.Add(ball);
        enabled = true;
    }

    private void FixedUpdate()
    {
        float deltaTime = Time.deltaTime;
        Vector2 down = -transform.up;

        // The plate alone, slowed down by its spring
        float mass = _mass;
        float momentum = _mass * _speed - (_stiffness * _depth + _damping * _speed) * deltaTime;

        // Each ball that goes down faster than the plate gives it its weight and its speed
        int pressers = 0;
        for (int i = _carriedBalls.Count - 1; i >= 0; i--)
        {
            BallEntity ball = _carriedBalls[i];
            if (!IsCarried(ball))
            {
                _carriedBalls.RemoveAt(i);
                continue;
            }

            float ballSpeed = NextSpeed(ball, down, deltaTime);
            if (ballSpeed * mass <= momentum) continue;

            mass += ball.Weight;
            momentum += ball.Weight * ballSpeed;
            pressers++;
        }

        float depth = Mathf.Clamp(_depth + momentum / mass * deltaTime, -_overshoot, _stroke);

        bool isThrowing = _throwDepth > 0f;
        bool isReleased = false;
        if (isThrowing)
        {
            // A quarter of a swing, from the lowest point to the rest position. It gets there at the speed of the throw
            float angle = Mathf.Acos(Mathf.Clamp(_depth / _throwDepth, -1f, 1f)) + _throwSpeed / _throwDepth * deltaTime;
            isReleased = angle >= Mathf.PI * 0.5f;
            depth = isReleased ? 0f : _throwDepth * Mathf.Cos(angle);
        }
        else if (_throwSpeed > 0f && (depth <= _depth || depth >= _stroke))
        {
            _throwDepth = Mathf.Max(depth, _depth, MinThrowDepth);
        }

        _speed = isReleased ? -_throwSpeed : (depth - _depth) / deltaTime;
        _lastDepth = _depth;
        _depth = depth;

        // The balls that press follow the plate exactly, so physics has no impact to solve and nothing shakes
        if (pressers > 0 || isThrowing) MoveBalls(down, deltaTime);

        if (isReleased)
        {
            _throwSpeed = 0f;
            _throwDepth = 0f;
        }

        if (pressers == 0 && Mathf.Abs(_depth) < StillDepth && Mathf.Abs(_speed) < StillSpeed)
        {
            Rest();
        }
        else
        {
            _rb.MovePosition(transform.parent.TransformPoint(_restPosition + Vector3.down * _depth));
        }
    }

    private void MoveBalls(Vector2 down, float deltaTime)
    {
        foreach (BallEntity ball in _carriedBalls)
        {
            float ballSpeed = NextSpeed(ball, down, deltaTime);
            if (ballSpeed < _speed) continue;

            float speed = _speed + Mathf.Max(0f, GapTo(ball)) * GapClosing / deltaTime;
            ball.Passport.RequestVelocity(down * (speed - ballSpeed), PhysicsPriority.Machine, VelocityMode.Add);
        }
    }

    /// <summary>
    /// Speed a ball would have along the rail after this physics step, without the plate.
    /// </summary>
    private static float NextSpeed(BallEntity ball, Vector2 down, float deltaTime)
    {
        return Vector2.Dot(ball.Rb.linearVelocity + ball.Rb.totalForce * (deltaTime / ball.Rb.mass), down);
    }

    /// <summary>
    /// A ball is carried as long as it is in the game and close to the face of the plate.
    /// </summary>
    private bool IsCarried(BallEntity ball)
    {
        return ball != null && ball.isActiveAndEnabled && !ball.IsProcessing && GapTo(ball) < CarryDistance;
    }

    private float GapTo(BallEntity ball)
    {
        return Vector2.Dot(ball.Rb.position - _rb.position, transform.up) - _faceHeight - ball.Collider.radius;
    }

    private void Rest()
    {
        _depth = 0f;
        _lastDepth = 0f;
        _speed = 0f;
        _throwSpeed = 0f;
        _throwDepth = 0f;
        _carriedBalls.Clear();
        transform.localPosition = _restPosition;
        Draw(0f);
        enabled = false;
    }

    private void LateUpdate()
    {
        if (!CameraController.IsInView(transform.position, 2f)) return;

        // Unity does not smooth a body that is the child of another one, so the visual does it like the balls do
        Draw(Mathf.Lerp(_lastDepth, _depth, (Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }

    /// <summary>
    /// Draws the plate at a depth, and spreads the points of the coil between the box and the plate.
    /// </summary>
    private void Draw(float depth)
    {
        Vector3 position = _restPosition + Vector3.down * depth;
        _visual.localPosition = position - transform.localPosition;

        float top = position.y + _coilTop;
        int last = _coil.Count - 1;
        for (int i = 0; i <= last; i++)
        {
            _coil.SetPointPosition(i, new Vector3(_coil[i].point.x, Mathf.Lerp(_coilBase, top, (float)i / last)));
        }
    }
}
