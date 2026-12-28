using System;
using UnityEngine;

/// <summary>
/// The brown ball: a heavy ball pulled by the nearest wall, like a magnet. The closer it gets, the harder the wall pulls.
/// It slams, barely bounces, then stays on the wall.
/// </summary>
[Serializable]
public class BrownBallBehavior : BallBehavior
{
    [Header("Magnet")]
    [Tooltip("Force that pulls the ball when it is far from the walls.")]
    [SerializeField] private float _attractionForce = 80f;
    [Tooltip("Force that pulls the ball when it is about to touch the wall.")]
    [SerializeField] private float _contactForce = 900f;
    [Tooltip("Distance to the wall from which the force starts to grow.")]
    [SerializeField] private float _magnetRange = 9f;

    [Header("Wall Bounce")]
    [Tooltip("Part of its speed that the ball keeps after it hits a wall.")]
    [SerializeField] private float _wallBounce = 0.3f;
    [Tooltip("Under this speed after a bounce, the ball stops on the wall.")]
    [SerializeField] private float _stickSpeed = 1f;

    [Header("Core")]
    [Tooltip("Heavy core that moves inside the ring: it leans towards the wall, and keeps going when the ball stops.")]
    [SerializeField] private Transform _core;
    [SerializeField] private float _maxCoreOffset = 0.07f;
    [SerializeField] private float _coreStiffness = 500f;
    [SerializeField] private float _coreDamping = 14f;

    // The ball touches the wall under this distance. The magnet only holds it there: pushing would never let it sleep
    private const float TouchDistance = 0.03f;

    private PhysicsPriority _physicsPriority = PhysicsPriority.Behavior;

    private Vector2 _coreOffset;
    private Vector2 _coreSpeed;
    private Vector2 _lastVelocity;

    /// <summary>
    /// Initial setup for the behavior.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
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
        if (ball.IsBeingDragged || ball.IsProcessing) return;

        // find the nearest side of the zone (Vector 3 direction)
        Vector2 direction = GameZone.Instance.GetNearestSide(ball.Rb.position, out float distance);
        float gap = distance - ball.ColliderRadius;
        float closeness = Mathf.Clamp01(1f - gap / _magnetRange);

        // WE DONT REPLACE THE ACTUAL VELOCITY, WE JUST ADD A FORCE TO THE BALL
        if (gap > TouchDistance)
        {
            float force = Mathf.Lerp(_attractionForce, _contactForce, closeness * closeness);
            ball.Passport.ApplyExternalForce(direction * force, _physicsPriority, ForceMode2D.Force);
        }

        MoveCore(ball, direction * (_maxCoreOffset * closeness), fixedDeltaTime);
    }

    /// <summary>
    /// The wall does not throw the ball back: it only bounces a little, then stays there.
    /// </summary>
    public override float GetWallBounceSpeed(float impactSpeed, float wallSpeed)
    {
        float speed = impactSpeed * _wallBounce;
        return speed < _stickSpeed ? 0f : speed;
    }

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
