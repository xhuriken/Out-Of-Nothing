using DG.Tweening;
using System;
using UnityEngine;

/// <summary>
/// Specific behavior for the Blue Ball, pausing on collision and when a machine throws it.
/// </summary>
[Serializable]
public class BlueBallBehavior : BallBehavior
{
    [Header("Movement Settings")]
    [SerializeField] private float _pauseDuration = 2f;
    [SerializeField] private float _amplitude = 5f;
    [SerializeField] private float _speed = 2f;

    [Header("Visual Settings")]
    [SerializeField] private float _shrinkScale = 0.9f;
    [SerializeField] private float _tweenDuration = 0.4f;

    // Runtime state variables
    private float _currentPauseTimer;
    private bool _isPaused = true;
    private float _oscillationTime;
    private bool _isSmall;
    private float _originalRadius;

    private readonly PhysicsPriority _priority = PhysicsPriority.Behavior;

    public override void Initialize(BallEntity ball)
    {
        _currentPauseTimer = _pauseDuration;
        _oscillationTime = 0f;
        _originalRadius = ball.Data.radius;
        _isPaused = true;
        _isSmall = false;
    }

    /// <summary>
    /// Applies vertical force or processes pause state.
    /// </summary>
    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        if (ball.IsBeingDragged || ball.IsProcessing) return;

        if (_isPaused)
        {
            HandlePauseState(ball, fixedDeltaTime);
            return;
        }

        // Apply oscillation
        _oscillationTime += fixedDeltaTime;
        float targetVelocityY = Mathf.Cos(_oscillationTime * _speed) * _amplitude;

        // CRITICAL: We take the CURRENT X from physics and OVERRIDE with our calculated Y.
        // We use Override because we want to stick strictly to the sine wave on Y.
        Vector2 currentVelocity = ball.Passport.Rb.linearVelocity;
        ball.Passport.RequestVelocity(new Vector2(currentVelocity.x, targetVelocityY), _priority, VelocityMode.Override);
    }

    private void HandlePauseState(BallEntity ball, float fixedDeltaTime)
    {
        _currentPauseTimer -= fixedDeltaTime;

        // Visual: small during the pause, and back to its size just before the end. It waits for the birth to give the ring to the ball
        bool isSmall = _currentPauseTimer > _tweenDuration;
        if (isSmall != _isSmall && !ball.IsAppearing)
        {
            _isSmall = isSmall;
            ApplyVisualScale(ball, isSmall ? _originalRadius * _shrinkScale : _originalRadius);
        }

        if (_currentPauseTimer <= 0f)
        {
            _isPaused = false;
            _oscillationTime = 0f;
        }
    }

    /// <summary>
    /// Changes the size of the picture only. A collider that changes its size loses all its contacts, and in a pile they all start again at each frame.
    /// </summary>
    private void ApplyVisualScale(BallEntity ball, float targetRadius)
    {
        DOTween.Kill(this);
        DOTween.To(() => ball.Renderer.Radius, x => ball.Renderer.Radius = x, targetRadius, _tweenDuration)
            .SetEase(Ease.OutElastic)
            .SetTarget(this);
    }

    /// <summary>
    /// Triggers the pause state upon collision.
    /// </summary>
    public override void OnBallCollisionEnter(BallEntity ball, Collision2D collision) => Pause();

    public override void OnFenceImpact(BallEntity ball, Vector2 inward) => Pause();

    private void Pause()
    {
        if (!_isPaused)
        {
            _isPaused = true;
            _currentPauseTimer = _pauseDuration;

            // Freeze physics interactions temporarily
            //ball.Rb.bodyType = RigidbodyType2D.Kinematic;

            //restart the position start
            //_positionStart = ball.transform.position;
            //_oscillationTime = 0f;
        }
    }

    /// <summary>
    /// The ball flies where the machine throws it: the wave waits, even if a pause was about to end.
    /// </summary>
    public override void OnThrown(BallEntity ball)
    {
        _isPaused = true;
        _currentPauseTimer = _pauseDuration;
    }

    /// <summary>
    /// The ball gets its normal size back, and its wave starts again from zero.
    /// </summary>
    public override void OnFrozen(BallEntity ball)
    {
        DOTween.Kill(this);
        Initialize(ball);
        ball.Renderer.Radius = _originalRadius;
    }

    /// <summary>
    /// The drag as started ?
    /// </summary>
    public override void OnDragStart(BallEntity ball)
    {
        //_isPaused = true;
    }

    /// <summary>
    /// The drag as ended ?
    /// </summary>
    /// 
    public override void OnDragEnd(BallEntity ball)
    {
        //_isPaused = false;
    }

    public override void OnDisableBehavior(BallEntity ball)
    {
        DOTween.Kill(this);
    }
}