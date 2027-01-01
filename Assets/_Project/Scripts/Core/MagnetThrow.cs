using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The flight of the balls that stick together, once the player throws them: they stay in one piece.
/// The heavier the group, the slower it leaves, but it also brakes less: a large one rolls slowly for a long time.
/// </summary>
public class MagnetThrow
{
    // The speed of the group is the one of the hand x its weight to this power. 1 ball: 100%, 5: 57%, 20: 35%, 100: 20%
    private const float Heaviness = -0.35f;

    // The mouse moves by jumps: its speed is the one of the last moments, in seconds
    private const float HandMemory = 0.06f;

    // Under this speed of the hand, the player puts them down
    private const float MinHandSpeed = 6f;
    private const float StillSpeed = 0.4f;
    private const float WallBounce = 0.6f;

    private Vector2 _hand;
    private Vector2 _handSpeed;
    private bool _isHeld;
    private Vector2 _velocity;
    private float _part = 1f;

    /// <summary>
    /// Speed of the whole group.
    /// </summary>
    public float Speed => _velocity.magnitude;

    /// <summary>
    /// Part of the speed of the hand that a group gets.
    /// </summary>
    public static float GetPart(float weight) => Mathf.Pow(Mathf.Max(1f, weight), Heaviness);

    /// <summary>
    /// Follows the hand that holds the group. To be called before each physics step.
    /// </summary>
    public void Follow(Vector2 hand, float deltaTime)
    {
        _velocity = Vector2.zero;
        _handSpeed = _isHeld ? Vector2.Lerp(_handSpeed, (hand - _hand) / deltaTime, 1f - Mathf.Exp(-deltaTime / HandMemory)) : Vector2.zero;
        _hand = hand;
        _isHeld = true;
    }

    /// <summary>
    /// The player lets the group go.
    /// </summary>
    public void Launch(List<BallEntity> balls)
    {
        bool isThrown = _isHeld && _handSpeed.magnitude > MinHandSpeed;
        _isHeld = false;
        _velocity = Vector2.zero;
        if (!isThrown || balls.Count < 2) return;

        float weight = 0f;
        foreach (BallEntity ball in balls) weight += ball.Weight;
        _part = GetPart(weight);
        _velocity = Vector2.ClampMagnitude(_handSpeed, BallSystem.MaxBallSpeed) * _part;
    }

    /// <summary>
    /// The group stops where it is.
    /// </summary>
    public void Stop()
    {
        _velocity = Vector2.zero;
        _isHeld = false;
    }

    /// <summary>
    /// Finds how fast the group goes in the next physics step.
    /// </summary>
    public Vector2 Step(List<BallEntity> balls, float deltaTime)
    {
        if (_velocity == Vector2.zero) return _velocity;

        // What it met in the last step slows it down or turns it
        Vector2 real = Vector2.zero;
        Vector2 center = Vector2.zero;
        foreach (BallEntity ball in balls)
        {
            real += ball.Rb.linearVelocity * (1f + ball.Rb.linearDamping * deltaTime); // Without the brake of each ball alone
            center += ball.Rb.position;
        }
        _velocity = Vector2.ClampMagnitude(real / balls.Count, Speed) * Mathf.Exp(-BallSystem.RollingBrake * Mathf.Sqrt(_part) * deltaTime);

        if (GameZone.Instance != null) Bounce(center / balls.Count, SelectionMagnet.GetReach(balls));
        if (Speed < StillSpeed) _velocity = Vector2.zero;
        return _velocity;
    }

    /// <summary>
    /// The whole group comes back from a wall, and loses a part of its speed there.
    /// </summary>
    private void Bounce(Vector2 center, float reach)
    {
        GameZone zone = GameZone.Instance;
        bool isOnSide = _velocity.x < 0f ? center.x - reach < zone.MinX : center.x + reach > zone.MaxX;
        bool isOnFloor = _velocity.y < 0f ? center.y - reach < zone.MinY : center.y + reach > zone.MaxY;
        if (isOnSide) _velocity.x *= -WallBounce;
        if (isOnFloor) _velocity.y *= -WallBounce;
    }
}
