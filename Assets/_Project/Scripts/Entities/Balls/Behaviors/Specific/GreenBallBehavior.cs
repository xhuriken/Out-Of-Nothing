using System;
using UnityEngine;

/// <summary>
/// The green ball: it turns around an invisible center.
/// The place where the player drops it becomes the center, and it opens in a spiral up to its circle.
/// An impact turns it back on the same circle. Only the player, a bumper or a black hole take it off its circle.
/// </summary>
[Serializable]
public class GreenBallBehavior : BallBehavior
{
    [Header("Circle")]
    [SerializeField]
    [Tooltip("Radius of the circle, once the spiral is open.")]
    private float _circleRadius = 2.8f;

    [SerializeField]
    [Tooltip("Speed along the circle.")]
    private float _speed = 4f;

    [SerializeField]
    [Tooltip("Time the spiral takes to open, in seconds.")]
    private float _spiralDuration = 1.5f;

    [Header("Feel")]
    [SerializeField]
    [Tooltip("Turning speed at the start of the spiral, in radians per second.")]
    private float _maxTurnSpeed = 6f;

    [SerializeField]
    [Tooltip("How fast the ball comes back to its circle when something pushed it away.")]
    private float _returnStrength = 8f;

    [SerializeField]
    [Tooltip("Shortest time between two U-turns, in seconds.")]
    private float _uTurnCooldown = 0.1f;

    [SerializeField]
    [Tooltip("Once thrown, the ball opens a new circle when it gets slower than this.")]
    private float _restSpeed = 0.5f;

    // A push reaches the body one physics step late: before this time, a slow ball may not have left yet
    private const float MinFreeTime = 0.1f;

    // A ball that stays against an obstacle gets no new collision: it turns back after this time
    private const float BlockedDuration = 0.15f;

    // Part of the asked speed under which the ball is held by something
    private const float BlockedSpeedRatio = 0.25f;

    private Vector2 _center;
    private float _turn; // 1 = counterclockwise, -1 = clockwise
    private float _spiralTime;
    private float _cooldownTimer;
    private float _blockedTime;
    private Vector2 _askedVelocity;

    // Thrown by something: the ball has no circle until it slows down
    private bool _isFree;
    private float _freeTime;

    /// <summary>
    /// The invisible center the ball turns around.
    /// </summary>
    public Vector2 Center => _center;

    /// <summary>
    /// The way the ball turns: 1 counterclockwise, -1 clockwise, 0 while it has no circle.
    /// </summary>
    public float Turn => _isFree ? 0f : _turn;

    /// <summary>
    /// A new ball is often thrown (shop, duplication): it opens its circle where it stops.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        LeaveCircle();
    }

    /// <summary>
    /// Moves the ball on its spiral, then on its circle.
    /// </summary>
    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        // The black hole is stronger than the circle: the ball falls into it
        if (ball.IsAttracted) LeaveCircle();

        if (_isFree)
        {
            _freeTime += fixedDeltaTime;
            bool isSlow = ball.Rb.linearVelocity.sqrMagnitude < _restSpeed * _restSpeed;
            if (_freeTime > MinFreeTime && isSlow) OpenCircle(ball.Rb.position);
            return;
        }

        _cooldownTimer -= fixedDeltaTime;
        TurnBackIfBlocked(ball.Rb.linearVelocity, fixedDeltaTime);

        // The spiral opens fast, then softly
        _spiralTime = Mathf.Min(_spiralTime + fixedDeltaTime, _spiralDuration);
        float remaining = 1f - _spiralTime / _spiralDuration;
        float radius = _circleRadius * (1f - remaining * remaining);

        Vector2 outward = GetOutward(ball.Rb.position, out float distance);
        float speed = Mathf.Min(_speed, _maxTurnSpeed * distance);
        float correction = Mathf.Clamp((radius - distance) * _returnStrength, -_speed, _speed);

        _askedVelocity = GetForward(outward) * speed + outward * correction;
        ball.Passport.RequestVelocity(_askedVelocity, PhysicsPriority.Behavior, VelocityMode.Override);
    }

    /// <summary>
    /// The place where the player drops the ball becomes the center.
    /// </summary>
    public override void OnDragEnd(BallEntity ball)
    {
        OpenCircle(ball.Rb.position);
    }

    /// <summary>
    /// The craft moves the ball: it opens a new circle where it gets free.
    /// </summary>
    public override void OnFrozen(BallEntity ball)
    {
        LeaveCircle();
    }

    /// <summary>
    /// A bumper throws the ball: it opens a new circle where it stops.
    /// </summary>
    public override void OnBumped(BallEntity ball, Vector2 direction)
    {
        LeaveCircle();
    }

    /// <summary>
    /// An impact sends the ball away from the obstacle, on the same circle.
    /// </summary>
    public override void OnBallCollisionEnter(BallEntity ball, Collision2D collision)
    {
        TurnBackFrom(ball, ball.Rb.position - collision.GetContact(0).point);
    }

    public override void OnFenceImpact(BallEntity ball, Vector2 inward) => TurnBackFrom(ball, inward);

    private void TurnBackFrom(BallEntity ball, Vector2 away)
    {
        if (_isFree || _cooldownTimer > 0f || ball.IsBeingDragged) return;

        Vector2 forward = GetForward(GetOutward(ball.Rb.position, out _));
        if (Vector2.Dot(forward, away) < 0f) TurnBack();
    }

    /// <summary>
    /// Its circle is far away now: it opens a new one.
    /// </summary>
    public override void OnTeleported(BallEntity ball)
    {
        LeaveCircle();
    }

    public override void OnLeavePinball(BallEntity ball, bool isAlive)
    {
        LeaveCircle();
    }

    /// <summary>
    /// Gives a ball of a save its circle back.
    /// </summary>
    public void RestoreCircle(Vector2 center, float turn)
    {
        OpenCircle(center);
        _turn = turn;
        _spiralTime = _spiralDuration;
    }

    private void OpenCircle(Vector2 center)
    {
        _center = center;
        _turn = 1f;
        _spiralTime = 0f;
        _cooldownTimer = 0f;
        _blockedTime = 0f;
        _askedVelocity = Vector2.zero;
        _isFree = false;
    }

    private void LeaveCircle()
    {
        _isFree = true;
        _freeTime = 0f;
    }

    private void TurnBack()
    {
        _turn = -_turn;
        _cooldownTimer = _uTurnCooldown;
        _blockedTime = 0f;
    }

    private void TurnBackIfBlocked(Vector2 velocity, float deltaTime)
    {
        bool isBlocked = Vector2.Dot(velocity, _askedVelocity) < BlockedSpeedRatio * _askedVelocity.sqrMagnitude;
        _blockedTime = isBlocked ? _blockedTime + deltaTime : 0f;
        if (_blockedTime >= BlockedDuration) TurnBack();
    }

    /// <summary>
    /// Gives the direction from the center to the ball.
    /// </summary>
    private Vector2 GetOutward(Vector2 position, out float distance)
    {
        Vector2 offset = position - _center;
        distance = offset.magnitude;
        return distance > 0.001f ? offset / distance : Vector2.up;
    }

    /// <summary>
    /// Gives the direction of travel along the circle.
    /// </summary>
    private Vector2 GetForward(Vector2 outward)
    {
        return Vector2.Perpendicular(outward) * _turn;
    }

    /// <summary>
    /// Shows the circle in the editor.
    /// </summary>
    public override void OnDrawGizmosBehavior(BallEntity ball)
    {
        if (!Application.isPlaying || _isFree) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_center, _circleRadius);
    }
}
