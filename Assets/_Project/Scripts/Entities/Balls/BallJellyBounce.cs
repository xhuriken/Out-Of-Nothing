using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// Handles the squishy jelly-like bounce feedback upon collision.
/// Each ball has one damped spring. BallSystem moves the springs of all the balls in one loop.
/// </summary>
public class BallJellyBounce : MonoBehaviour
{
    [Header("Jelly Collision Settings")]
    [SerializeField] private float _minCollisionVelocity = 0.1f;
    [SerializeField] private float _maxCollisionVelocity = 15f;

    [Header("Punch Intensity")]
    [SerializeField] private float _minJellyPunch = 0.001f;
    [SerializeField] private float _maxJellyPunch = 0.25f;

    [Header("Punch Duration")]
    [SerializeField] private float _minJellyDuration = 0.05f;
    [SerializeField] private float _maxJellyDuration = 1f;

    [Header("Optimization")]
    [SerializeField] private float _collisionCooldown = 0.05f;

    [Header("Target transform configuration")]
    [Required]
    [SerializeField] [Tooltip("Child that gets squished. Never the root: the collider of the ball must keep its shape.")]
    private Transform _targetTransform;

    // Shape of one bounce, for a bounce that lasts 1 second: full squash at 0.16, 21% of it on the
    // other side at 0.61, still after 1. A shorter bounce is the same curve, played faster.
    private const float SpringSpeed = 7f;
    private const float SpringDamping = 3.5f;
    private const float KickPerPunch = 1.945f; // Kick that gives a squash of 1 at the peak

    // Squash too small to be seen: the spring stops there
    private const float StillSquash = 0.0005f;

    private float _lastCollisionTime;
    private Vector2 _lastVelocity;

    // The spring, as a vector that turns and shrinks: y is the current squash, x the push it still holds
    private Vector2 _spring;
    private float _springDuration;

    private BallEntity _ball;
    private Rigidbody2D _rb;

    private void Awake()
    {
        _ball = GetComponent<BallEntity>();
        _rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        // Reset last velocity to prevent false-positive impacts upon spawning from object pools
        _lastVelocity = _rb.linearVelocity;
    }

    /// <summary>
    /// Looks for an impact since the last physics step and pushes the spring.
    /// </summary>
    public void DetectImpact(Vector2 currentVelocity, float time)
    {
        // Calculate the change in velocity (delta V) to detect impacts and sudden forces
        Vector2 velocityChange = currentVelocity - _lastVelocity;
        _lastVelocity = currentVelocity;

        // Fast square magnitude comparison to avoid unnecessary square root operations
        float impactSqr = velocityChange.sqrMagnitude;
        if (impactSqr < _minCollisionVelocity * _minCollisionVelocity) return;
        if (time - _lastCollisionTime < _collisionCooldown) return;

        // Skip jelly bounce if the ball is currently attracted by a black hole
        if (_ball.IsAttracted) return;

        _lastCollisionTime = time;

        // The direction of the velocity change perfectly aligns with the force vector applied to the ball.
        // We use this to correctly orient the squash animation.
        Bounce(Mathf.Sqrt(impactSqr), velocityChange);
    }

    /// <summary>
    /// Adds an impact to the spring. Impacts add up without snapping the animation.
    /// </summary>
    private void Bounce(float impact, Vector2 direction)
    {
        // 1. Align the Y axis to the collision normal.
        _targetTransform.rotation = Quaternion.LookRotation(Vector3.forward, direction);

        // 2. Proportionally map the impact to intensity and duration
        float t = Mathf.InverseLerp(_minCollisionVelocity, _maxCollisionVelocity, impact);
        float kick = Mathf.Lerp(_minJellyPunch, _maxJellyPunch, t) * KickPerPunch;
        float duration = Mathf.Lerp(_minJellyDuration, _maxJellyDuration, t);

        // 3. The strongest of the running bounce and the new one sets the rhythm
        float runningKick = _spring.magnitude;
        _springDuration = (_springDuration * runningKick + duration * kick) / (runningKick + kick);

        _spring.x += kick;
        _spring = Vector2.ClampMagnitude(_spring, _maxJellyPunch * KickPerPunch);
    }

    /// <summary>
    /// Moves the spring and squishes the visual (stretch X, squash Y). Does nothing when the ball is still.
    /// </summary>
    /// <param name="visibility">Part of the squash that shows: 1 in the normal view, 0 from so far that nobody sees it. The spring stops there.</param>
    public void Animate(float deltaTime, float visibility)
    {
        if (_spring == Vector2.zero) return;

        // Exact solution of the spring, stable for any frame time
        float step = deltaTime / _springDuration;
        float angle = SpringSpeed * step;
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        float remaining = Mathf.Exp(-SpringDamping * step);
        _spring = new Vector2(_spring.x * cos - _spring.y * sin, _spring.x * sin + _spring.y * cos) * remaining;

        if (visibility == 0f || _spring.sqrMagnitude < StillSquash * StillSquash) _spring = Vector2.zero;

        // Impacts in a row never squash more than the strongest one
        float squash = Mathf.Clamp(_spring.y, -_maxJellyPunch, _maxJellyPunch) * visibility;
        _targetTransform.localScale = new Vector3(1f + squash, 1f - squash, 1f);
    }

    /// <summary>
    /// Stops the bounce and gives the visual its normal shape.
    /// </summary>
    public void ResetJellyState()
    {
        _spring = Vector2.zero;
        _lastVelocity = Vector2.zero; // A ball that is stopped does not hit anything
        _targetTransform.localScale = Vector3.one;
        _targetTransform.localRotation = Quaternion.identity;
    }

    private void OnDisable()
    {
        ResetJellyState();
        _lastCollisionTime = 0f;
    }
}
