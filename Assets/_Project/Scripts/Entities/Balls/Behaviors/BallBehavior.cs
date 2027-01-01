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
    /// False for a ball that does not split in two balls like itself: a Clicker leaves no slit in it.
    /// </summary>
    public virtual bool CanBeCut => true;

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
    /// Triggered when a craft takes the ball. What the ball was doing ends there: once free, it starts from rest.
    /// </summary>
    public virtual void OnFrozen(BallEntity ball) { }

    /// <summary>
    /// Triggered when a bumper throws the ball.
    /// </summary>
    /// <param name="direction">Where the bumper throws it.</param>
    public virtual void OnBumped(BallEntity ball, Vector2 direction) { }

    /// <summary>
    /// Triggered when the ball collides with another physics object.
    /// </summary>
    public virtual void OnBallCollisionEnter(BallEntity ball, Collision2D collision) { }

    /// <summary>
    /// Triggered when the fence of a pen sends the ball back.
    /// </summary>
    /// <param name="inward">Direction from the fence to the inside.</param>
    public virtual void OnFenceImpact(BallEntity ball, Vector2 inward) { }

    /// <summary>
    /// Speed of the ball after it hits a wall of the zone. By default the wall decides.
    /// </summary>
    /// <param name="impactSpeed">Speed of the ball before the impact.</param>
    /// <param name="wallSpeed">Speed the wall gives back.</param>
    public virtual float GetWallBounceSpeed(float impactSpeed, float wallSpeed) => wallSpeed;

    /// <summary>
    /// False for a ball that brakes the same way when something throws it. By default, a thrown ball rolls far.
    /// </summary>
    public virtual bool CanRoll => true;

    /// <summary>
    /// Speed the ball never passes. By default it is the same for every ball.
    /// </summary>
    /// <param name="commonLimit">Limit of the other balls.</param>
    public virtual float GetMaxSpeed(float commonLimit) => commonLimit;

    /// <summary>
    /// Points the black hole gives for the ball.
    /// </summary>
    public virtual int GetPointValue(BallEntity ball) => ball.Data.pointValue;

    /// <summary>
    /// Triggered when a machine throws the ball.
    /// </summary>
    public virtual void OnThrown(BallEntity ball) { }

    /// <summary>
    /// Triggered when a purple ball took this ball with it, once it is in its new place.
    /// </summary>
    public virtual void OnTeleported(BallEntity ball) { }

    /// <summary>
    /// Triggered when the ball starts to play in a pinball. The core moves it from there.
    /// </summary>
    public virtual void OnEnterPinball(BallEntity ball) { }

    /// <summary>
    /// Triggered when the ball stops playing in a pinball.
    /// </summary>
    /// <param name="isAlive">False if it is about to explode.</param>
    public virtual void OnLeavePinball(BallEntity ball, bool isAlive) { }

    public virtual void OnEnableBehavior(BallEntity ball) { }

    public virtual void OnDisableBehavior(BallEntity ball) { }

    public virtual void OnDrawGizmosBehavior(BallEntity ball) { }

    /// <summary>
    /// Initial setup for the behavior.
    /// </summary>
    public virtual void Initialize(BallEntity ball) { }
}