using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Priority levels for physics overrides. Higher values override lower ones.
/// </summary>
public enum PhysicsPriority
{
    Default = 0,    // Natural physics / gravity
    Behavior = 10,  // Oscillation, attraction, etc.
    Surface = 20,   // Bounciness / Friction from specific tiles
    Drag = 30,      // Player interaction
    Machine = 40    // Piston capture, transport, etc. (Highest)
}

/// <summary>
/// Defines how a velocity request should be merged with the current state.
/// </summary>
public enum VelocityMode
{
    Override,   // Replaces the velocity entirely
    Add,        // Adds to the existing velocity
    Multiply    // Scales the current velocity (e.g., dampening)
}

/// <summary>
/// Middleman between external logic and the Rigidbody2D.
/// Resolves conflicting movement requests based on priority.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BallPhysicsPassport : MonoBehaviour
{
    private Rigidbody2D _rb;
    private PhysicsPriority _currentMaxPriority = PhysicsPriority.Default;

    private Vector2 _nextVelocity;
    private bool _hasOverrideThisFrame;
    private Vector2 _trueVelocity;
    private bool _isSmoothed;
    private bool _isSwept;

    public Rigidbody2D Rb => _rb;
    public Vector2 TrueVelocity => _trueVelocity;

    /// <summary>
    /// Place of the ball before the physics step. Colliders that overlap it can push it far away during the step.
    /// </summary>
    public Vector2 TruePosition { get; private set; }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _isSmoothed = _rb.interpolation == RigidbodyInterpolation2D.Interpolate;
        _isSwept = _rb.collisionDetectionMode == CollisionDetectionMode2D.Continuous;
    }

    /// <summary>
    /// Submits a request to modify the ball's velocity.
    /// Only the highest priority request per frame is fully honored for 'Override' mode.
    /// </summary>
    public void RequestVelocity(Vector2 velocity, PhysicsPriority priority, VelocityMode mode)
    {
        if (priority < _currentMaxPriority && mode == VelocityMode.Override) return;

        switch (mode)
        {
            case VelocityMode.Override:
                _nextVelocity = velocity;
                _currentMaxPriority = priority;
                _hasOverrideThisFrame = true;
                break;
            case VelocityMode.Add:
                // We add if it's high enough priority or if no override exists
                _rb.linearVelocity += velocity;
                break;
            case VelocityMode.Multiply:
                _rb.linearVelocity *= velocity;
                break;
        }
    }

    /// <summary>
    /// Forces the ball to a kinematic-like state where only the owner can move it.
    /// Useful for Machines (Piston) or specific animations.
    /// </summary>
    public void SetLockState(bool isLocked)
    {
        _rb.bodyType = isLocked ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        if (isLocked)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _nextVelocity = Vector2.zero;
            _hasOverrideThisFrame = false;
        }
    }

    /// <summary>
    /// Applies the requests received since the last physics step. Called by the ball, just before physics moves it.
    /// </summary>
    /// <param name="maxSpeed">The ball leaves with this speed at most, whatever hit it.</param>
    /// <param name="radius">Radius of the collider of the ball.</param>
    public void ApplyRequests(float maxSpeed, float radius)
    {
        // Apply the resolved override if one was requested
        if (_hasOverrideThisFrame)
        {
            _rb.linearVelocity = _nextVelocity;
        }

        // Reset for next frame
        _hasOverrideThisFrame = false;
        _currentMaxPriority = PhysicsPriority.Default;

        // Store the actual physics state so other scripts can read it during collisions
        TruePosition = _rb.position;
        _trueVelocity = _rb.linearVelocity;
        if (_trueVelocity.sqrMagnitude > maxSpeed * maxSpeed)
        {
            _trueVelocity = _trueVelocity.normalized * maxSpeed;
            _rb.linearVelocity = _trueVelocity;
        }
        SmoothOnlyIfMoving();
        SweepOnlyIfFast(radius);
    }

    /// <summary>
    /// Only a ball that does more than its radius in one physics step could jump over another one: only that one looks for the balls on its way.
    /// In a pile, this search (continuous collisions) costs far more than all the rest of the physics.
    /// No ball goes through the walls and the machines at any speed: their own bodies are continuous, and look for the balls.
    /// </summary>
    private void SweepOnlyIfFast(float radius)
    {
        float safeSpeed = radius / Time.fixedDeltaTime;
        bool isFast = _trueVelocity.sqrMagnitude > safeSpeed * safeSpeed;
        if (isFast == _isSwept) return;

        _isSwept = isFast;
        _rb.collisionDetectionMode = isFast ? CollisionDetectionMode2D.Continuous : CollisionDetectionMode2D.Discrete;
    }

    /// <summary>
    /// Only a ball that moves is smoothed between two physics steps: it costs as much for one that rests, like most cables.
    /// </summary>
    private void SmoothOnlyIfMoving()
    {
        bool isMoving = _trueVelocity != Vector2.zero;
        if (isMoving == _isSmoothed) return;

        _isSmoothed = isMoving;
        _rb.interpolation = isMoving ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;
    }

    /// <summary>
    /// Helper to apply impulses directly while respecting the priority system.
    /// </summary>
    public void ApplyImpulse(Vector2 force, PhysicsPriority priority)
    {
        if (priority >= _currentMaxPriority)
        {
            _rb.AddForce(force, ForceMode2D.Impulse);
        }
    }

    /// <summary>
    /// Applies a force to the ball only if the priority is high enough.
    /// Use this for explosions, wind, or external impulses.
    /// </summary>
    /// <param name="force">The force vector to apply.</param>
    /// <param name="priority">The priority of this force.</param>
    /// <param name="mode">The ForceMode2D to use.</param>
    public void ApplyExternalForce(Vector2 force, PhysicsPriority priority, ForceMode2D mode = ForceMode2D.Force)
    {
        // If the ball is locked by a machine (Kinematic), we ignore external forces
        if (_rb.bodyType == RigidbodyType2D.Kinematic)
        {
            return;
        }

        // If the priority is lower than a current override (like a Drag or Machine), we ignore it
        if (priority < _currentMaxPriority)
        {
            return;
        }

        _rb.AddForce(force, mode);
    }

    private void OnDisable()
    {
        _currentMaxPriority = PhysicsPriority.Default;
        _hasOverrideThisFrame = false;
        _trueVelocity = Vector2.zero;
        _nextVelocity = Vector2.zero;
    }
}