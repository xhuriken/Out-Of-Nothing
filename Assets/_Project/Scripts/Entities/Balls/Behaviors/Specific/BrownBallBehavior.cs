using System;
using UnityEngine;

/// <summary>
/// The brown ball: a heavy ball that falls towards the nearest wall, from anywhere in the zone.
/// Nothing touches the wall: it throws the ball back further than the others, and the ball falls again.
/// </summary>
[Serializable]
public class BrownBallBehavior : BallBehavior
{
    [Header("Magnet")]
    [Tooltip("Force that pulls the ball towards the nearest wall. It is the same everywhere, like a weight.")]
    [SerializeField] private float _attractionForce = 210f;
    [Tooltip("Brake of the ball along the wall. Nothing brakes its fall: the Linear Damping of its Rigidbody2D stays at 0.")]
    [SerializeField] private float _sidewaysDamping = 3f;
    [Tooltip("Another wall only takes the ball over when it is closer by this distance. A ball that is thrown past the middle of the zone falls back where it comes from.")]
    [SerializeField] private float _wallChangeDistance = 4f;
    [Tooltip("Speed the wall gives to the ball, whatever the impact. The other balls leave at 15 or more.")]
    [SerializeField] private float _wallBounceSpeed = 25f;

    [Header("Core")]
    [Tooltip("Heavy core that moves inside the ring: it leans towards the wall, and keeps going when the ball stops.")]
    [SerializeField] private Transform _core;
    [SerializeField] private float _maxCoreOffset = 0.07f;
    [SerializeField] private float _coreStiffness = 500f;
    [SerializeField] private float _coreDamping = 14f;

    [Header("Wake")]
    [Tooltip("The ball is so heavy that it bends the background, and leaves it disturbed behind it.")]
    [SerializeField] private TrailRenderer _wake;

    private PhysicsPriority _physicsPriority = PhysicsPriority.Behavior;

    // Direction of the wall that pulls the ball, zero when it has to find one
    private Vector2 _side;

    private Vector2 _coreOffset;
    private Vector2 _coreSpeed;
    private Vector2 _lastVelocity;

    /// <summary>
    /// Initial setup for the behavior.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _side = Vector2.zero;
        _wake.Clear();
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
        if (ball.IsBeingDragged || ball.IsProcessing)
        {
            _side = Vector2.zero;
            return;
        }

        // find the nearest side of the zone (Vector 3 direction)
        Vector2 nearest = GameZone.Instance.GetNearestSide(ball.Rb.position, out float distance);
        if (_side == Vector2.zero || GameZone.Instance.GetDistance(ball.Rb.position, _side) > distance + _wallChangeDistance) _side = nearest;
        Vector2 direction = _side;
        Vector2 velocity = ball.Rb.linearVelocity;
        Vector2 sideways = velocity - direction * Vector2.Dot(velocity, direction);

        // WE DONT REPLACE THE ACTUAL VELOCITY, WE JUST ADD A FORCE TO THE BALL
        Vector2 force = direction * _attractionForce - sideways * (_sidewaysDamping * ball.Rb.mass);
        ball.Passport.ApplyExternalForce(force, _physicsPriority, ForceMode2D.Force);

        MoveCore(ball, direction * (_maxCoreOffset * 0.5f), fixedDeltaTime);
    }

    /// <summary>
    /// The wall always throws the ball back at the same speed, so it goes as far each time.
    /// </summary>
    public override float GetWallBounceSpeed(float impactSpeed, float wallSpeed) => _wallBounceSpeed;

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
