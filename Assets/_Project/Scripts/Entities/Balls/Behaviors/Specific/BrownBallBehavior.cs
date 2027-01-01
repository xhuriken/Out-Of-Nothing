using System;
using UnityEngine;

/// <summary>
/// The brown ball: a heavy ball that falls towards the nearest wall, from anywhere in the zone.
/// It bounces lower and lower, until it rests against the wall. Thrown past the middle of the zone, it falls on the other side.
/// </summary>
[Serializable]
public class BrownBallBehavior : BallBehavior
{
    [Header("Magnet")]
    [Tooltip("Force that pulls the ball towards the nearest wall. It is the same everywhere, like a weight.")]
    [SerializeField] private float _attractionForce = 210f;
    [Tooltip("Brake of the ball along the wall. Nothing brakes its fall: the Linear Damping of its Rigidbody2D stays at 0.")]
    [SerializeField] private float _sidewaysDamping = 3f;
    [Tooltip("A wall on the side only takes the ball over when it is closer by this distance: thrown along a wall, the ball falls back where it comes from.")]
    [SerializeField] private float _wallChangeDistance = 4f;
    [Tooltip("Part of its speed the ball keeps when it hits a wall. The lower it is, the sooner the ball rests.")]
    [SerializeField, Range(0f, 1f)] private float _wallBounciness = 0.7f;

    [Header("Core")]
    [Tooltip("Heavy core that moves inside the ring: it leans towards the wall, and keeps going when the ball stops.")]
    [SerializeField] private Transform _core;
    [SerializeField] private float _maxCoreOffset = 0.07f;
    [SerializeField] private float _coreStiffness = 500f;
    [SerializeField] private float _coreDamping = 14f;

    private PhysicsPriority _physicsPriority = PhysicsPriority.Behavior;

    // Direction of the wall that pulls the ball, zero when it has to find one
    private Vector2 _side;

    // A machine chose this wall: nothing else changes it before the ball is there
    private bool _isAimed;
    private Vector2 _nextSide;
    private const float ArrivalDistance = 0.3f;

    private Vector2 _coreOffset;
    private Vector2 _coreSpeed;
    private Vector2 _lastVelocity;

    /// <summary>
    /// Initial setup for the behavior.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        ForgetSide();
        _coreOffset = Vector2.zero;
        _coreSpeed = Vector2.zero;
        _lastVelocity = Vector2.zero;
        _core.localPosition = Vector3.zero;
    }

    /// <summary>
    /// Pulls the ball towards the nearest wall.
    /// </summary>
    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        Vector2 direction = FindSide(ball.Rb.position, ball.ColliderRadius);
        Vector2 velocity = ball.Rb.linearVelocity;
        Vector2 sideways = velocity - direction * Vector2.Dot(velocity, direction);

        // WE DONT REPLACE THE ACTUAL VELOCITY, WE JUST ADD A FORCE TO THE BALL
        Vector2 force = direction * _attractionForce - sideways * (_sidewaysDamping * ball.Rb.mass);
        ball.Passport.ApplyExternalForce(force, _physicsPriority, ForceMode2D.Force);

        MoveCore(ball, direction * (_maxCoreOffset * 0.5f), fixedDeltaTime);
    }

    /// <summary>
    /// Finds the wall the ball falls to. It keeps the same one as long as it stays on its half of the zone.
    /// </summary>
    private Vector2 FindSide(Vector2 position, float radius)
    {
        GameZone zone = GameZone.Instance;
        if (zone == null) return Vector2.down; // Test scenes
        if (_isAimed)
        {
            _isAimed = zone.GetDistance(position, _side) > radius + ArrivalDistance;
            return _side;
        }

        Vector2 nearest = zone.GetNearestSide(position, out float distance);
        float fall = zone.GetDistance(position, _side);
        bool isPastTheMiddle = zone.GetDistance(position, -_side) < fall;
        if (_side == Vector2.zero || isPastTheMiddle || fall > distance + _wallChangeDistance) _side = nearest;
        return _side;
    }

    /// <summary>
    /// Chooses the wall the ball falls to on its next throw, even if another one is closer.
    /// It lasts until the ball is there, or until something else moves it.
    /// </summary>
    /// <param name="side">Direction of the wall, as GetNearestSide gives it.</param>
    public void Aim(Vector2 side) => _nextSide = side;

    private void ForgetSide()
    {
        _side = _nextSide = Vector2.zero;
        _isAimed = false;
    }

    /// <summary>
    /// Whatever moved the ball, it falls from its new place.
    /// </summary>
    public override void OnDragEnd(BallEntity ball) => ForgetSide();

    /// <summary>
    /// The machine that throws it may have chosen its wall just before.
    /// </summary>
    public override void OnThrown(BallEntity ball)
    {
        _side = _nextSide;
        _isAimed = _side != Vector2.zero;
        _nextSide = Vector2.zero;
    }

    public override void OnTeleported(BallEntity ball) => ForgetSide();

    public override void OnFrozen(BallEntity ball) => Initialize(ball);

    /// <summary>
    /// The wall takes a part of its speed each time, so it does not bounce forever.
    /// </summary>
    public override float GetWallBounceSpeed(float impactSpeed, float wallSpeed) => impactSpeed * _wallBounciness;

    /// <summary>
    /// Moves the core like a weight on a spring.
    /// </summary>
    private void MoveCore(BallEntity ball, Vector2 target, float deltaTime)
    {
        // What the ball loses in an impact, the core still has
        Vector2 velocity = ball.Rb.linearVelocity;
        Vector2 shock = _lastVelocity - velocity;
        _lastVelocity = velocity;

        bool isStill = shock.sqrMagnitude < 0.01f && _coreSpeed.sqrMagnitude < 0.0001f && (target - _coreOffset).sqrMagnitude < 0.0001f;
        if (isStill || !CameraController.IsInView(ball.Rb.position, ball.ColliderRadius)) return;

        _coreSpeed += shock * 0.15f + ((target - _coreOffset) * _coreStiffness - _coreSpeed * _coreDamping) * deltaTime;
        _coreOffset = Vector2.ClampMagnitude(_coreOffset + _coreSpeed * deltaTime, _maxCoreOffset);
        _core.localPosition = _coreOffset;
    }
}
