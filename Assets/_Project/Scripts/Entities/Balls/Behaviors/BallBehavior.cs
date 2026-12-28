using System;
using UnityEngine;

/// <summary>
/// Base contract for ball behaviors using Unity physics.
/// Now a MonoBehaviour to follow standard Unity component logic.
/// </summary>
public abstract class BallBehavior : MonoBehaviour
{
    /// <summary>
    /// Core physics loop, executed before each physics step.
    /// </summary>
    public virtual void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime) { }

    /// <summary>
    /// Default click logic. Can be overridden for specific behaviors.
    /// </summary>
    public virtual void OnClick(BallEntity ball)
    {
        ball.PerformDefaultClick();
    }

    /// <summary>
    /// Default duplication logic. Can be overridden for specific behaviors.
    /// </summary>
    public virtual void OnDuplicate(BallEntity ball)
    {
        ball.PerformDefaultDuplicate();
    }

    public virtual void OnDragStart(BallEntity ball) { }

    public virtual void OnDragEnd(BallEntity ball) { }

    /// <summary>
    /// Triggered when a bumper throws the ball.
    /// </summary>
    public virtual void OnBumped(BallEntity ball) { }

    /// <summary>
    /// Triggered when the ball collides with another physics object.
    /// </summary>
    public virtual void OnBallCollisionEnter(BallEntity ball, Collision2D collision) { }

    /// <summary>
    /// Speed of the ball after it hits a wall of the zone. By default the wall decides.
    /// </summary>
    /// <param name="impactSpeed">Speed of the ball before the impact.</param>
    /// <param name="wallSpeed">Speed the wall gives back.</param>
    public virtual float GetWallBounceSpeed(float impactSpeed, float wallSpeed) => wallSpeed;

    /// <summary>
    /// Triggered when a machine throws the ball.
    /// </summary>
    public virtual void OnThrown(BallEntity ball) { }

    public virtual void OnEnableBehavior(BallEntity ball) { }

    public virtual void OnDisableBehavior(BallEntity ball) { }

    public virtual void OnDrawGizmosBehavior(BallEntity ball) { }

    /// <summary>
    /// Initial setup for the behavior.
    /// </summary>
    public virtual void Initialize(BallEntity ball) { }
}