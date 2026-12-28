using DG.Tweening;
using UnityEngine;

/// <summary>
/// Reusable helper component to handle ball capturing, lock state, and ejection opposite to the entry direction.
/// </summary>
public class BallCaptureHandler : MonoBehaviour
{
    // Way out of the machine
    private const float EjectionDistance = 1.2f;
    private const float EjectionDuration = 0.15f;
    private const float HeavyMassDuration = 0.4f;

    [Header("Capture Animation Settings")]
    [SerializeField] private float _captureMoveDuration = 0.4f;
    [SerializeField] private Ease _captureEase = Ease.OutQuad;
    [SerializeField] private float _disableCollisionDuration = 0.5f;

    private BallEntity _capturedBall;
    private Vector3 _lastCapturePosition;
    private Collider2D[] _machineColliders;

    // Animation of the ball being turned into another one. It belongs to that ball and ends with it
    private Tween _transformTween;

    /// <summary>
    /// The ball held by the machine. Becomes null by itself if the ball leaves the scene.
    /// </summary>
    public BallEntity CapturedBall
    {
        get => _capturedBall;
        private set
        {
            if (_capturedBall != null) _capturedBall.Removed -= ClearReference;
            _capturedBall = value;
            if (_capturedBall != null) _capturedBall.Removed += ClearReference;
        }
    }

    public bool IsCentering { get; private set; }

    /// <summary>
    /// True while the captured ball is being turned into another one.
    /// </summary>
    public bool IsTransforming => _transformTween.IsActive();

    public Vector2 EntryDirection { get; set; }

    private void Awake()
    {
        _machineColliders = GetComponentsInChildren<Collider2D>(true);
    }

    /// <summary>
    /// Attempts to capture a ball. Locks its physics and tweens its position to the target.
    /// Refuses a ball that something else already moves (craft, bumper, other machine).
    /// </summary>
    public bool Capture(BallEntity ball, Vector3 targetPosition, System.Action onComplete = null)
    {
        if (CapturedBall != null || ball == null || ball.IsProcessing) return false;

        _lastCapturePosition = targetPosition;
        IsCentering = true;

        // Force input drop only if the player is holding this specific ball
        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.ForceDrop(ball);
        }

        // Calculate entry direction based on velocity or spatial offset relative to target capture center
        Vector2 velocity = ball.Passport.TrueVelocity;
        Vector2 offset = (Vector2)ball.transform.position - (Vector2)targetPosition;

        if (velocity.sqrMagnitude > 0.05f)
        {
            // If the ball is moving, it entered from the opposite side of its travel direction
            EntryDirection = -velocity.normalized;
        }
        else if (offset.sqrMagnitude > 0.0001f)
        {
            // Fallback for static/dropped balls: use spatial offset from the capture center
            EntryDirection = offset.normalized;
        }
        else
        {
            EntryDirection = Vector2.right; // Fallback
        }

        CapturedBall = ball;
        ball.Lock();

        // Move the ball fluidly to the center/target position
        ball.transform.DOMove(targetPosition, _captureMoveDuration)
            .SetEase(_captureEase)
            .OnComplete(() =>
            {
                IsCentering = false;
                onComplete?.Invoke();
            });

        return true;
    }

    /// <summary>
    /// Releases the captured ball without transforming it (resets it to original state).
    /// </summary>
    public void ReleaseCapturedBall()
    {
        if (CapturedBall == null) return;

        BallEntity ball = CapturedBall;
        ClearReference();
        ball.Free();
    }

    /// <summary>
    /// Clears the internal reference to the captured ball without changing its state.
    /// Useful if the ball has already been destroyed or recycled.
    /// </summary>
    public void ClearReference()
    {
        CapturedBall = null;
        IsCentering = false;
    }

    /// <summary>
    /// Ejects the currently captured ball in the opposite direction without transforming it.
    /// </summary>
    public void EjectCapturedBall(float ejectionForce)
    {
        if (CapturedBall == null) return;

        BallEntity ball = CapturedBall;
        ClearReference();
        Eject(ball, -EntryDirection, ejectionForce);
    }

    /// <summary>
    /// Turns the captured ball into another one: it shrinks, the new ball grows in its place and leaves the machine.
    /// </summary>
    /// <param name="newData">Type of the new ball.</param>
    /// <param name="duration">Time before the new ball leaves.</param>
    /// <param name="exitDirection">Where the new ball goes.</param>
    /// <param name="ejectionForce">Speed of the new ball once it is out.</param>
    /// <param name="onEjected">Called at the end.</param>
    public void TransformCapturedBall(BallDataSO newData, float duration, Vector2 exitDirection, float ejectionForce, System.Action onEjected = null)
    {
        BallEntity oldBall = CapturedBall;
        Vector3 center = _lastCapturePosition;

        // Sequence: Scale down the old ball, swap it with the new ball at scale 0, scale it up, then eject it!
        Sequence shrinkSeq = DOTween.Sequence().SetTarget(oldBall);
        _transformTween = shrinkSeq;

        // Squeeze/squash slightly, then shrink to 0
        shrinkSeq.Append(oldBall.transform.DOScale(new Vector3(1.2f, 0.8f, 1f), duration * 0.2f).SetEase(Ease.OutQuad));
        shrinkSeq.Append(oldBall.transform.DOScale(Vector3.zero, duration * 0.3f).SetEase(Ease.InBack));

        shrinkSeq.OnComplete(() =>
        {
            // Release the old ball to the pool: the handler lets it go and can capture again
            BallPoolManager.Instance.ReleaseBall(oldBall);

            // Capture the new ball instantly (which locks it and disables collider)
            BallEntity newBall = BallPoolManager.Instance.SpawnBall(newData, center);
            newBall.transform.localScale = Vector3.zero;
            Capture(newBall, center);

            // Scale it up
            _transformTween = newBall.transform.DOScale(Vector3.one, duration * 0.5f)
                .SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    ClearReference();
                    Eject(newBall, exitDirection, ejectionForce);
                    onEjected?.Invoke();
                });
        });
    }

    /// <summary>
    /// Slides a locked ball out of the machine, then gives it back to physics with an impulse.
    /// The ball carries the whole ejection: it goes on if the machine disappears.
    /// </summary>
    public void Eject(BallEntity ball, Vector2 direction, float ejectionForce)
    {
        // The ball goes through the walls of the machine
        ball.Collider.enabled = true;
        foreach (Collider2D machineCollider in _machineColliders)
        {
            ball.IgnoreCollisionFor(machineCollider, EjectionDuration + _disableCollisionDuration);
        }

        // Tween to exit position smoothly
        ball.transform.DOMove(_lastCapturePosition + (Vector3)direction * EjectionDistance, EjectionDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                ball.Unlock();

                // Temporarily increase mass to easily push other balls out of the way
                ball.SetTemporaryHeavyMass(HeavyMassDuration);
                ball.Rb.AddForce(direction * (ejectionForce * ball.Rb.mass), ForceMode2D.Impulse);
            });
    }

    private void LateUpdate()
    {
        // A ball shakes while it duplicates
        if (CapturedBall != null && !IsCentering && !CapturedBall.IsDuplicating)
        {
            // Physics takes every write for a move, even with the same position
            Transform ball = CapturedBall.transform;
            if (ball.position != _lastCapturePosition) ball.position = _lastCapturePosition;
            CapturedBall.Rb.linearVelocity = Vector2.zero;
        }
    }
}
