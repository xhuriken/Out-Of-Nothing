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
    /// Instantly restores a captured ball state without playing slide-in animations.
    /// Used when loading a saved game.
    /// </summary>
    public void RestoreCapturedBall(BallEntity ball, Vector2 entryDir, Vector3 targetPosition)
    {
        CapturedBall = ball;
        EntryDirection = entryDir;
        _lastCapturePosition = targetPosition;
        IsCentering = false;

        if (ball != null)
        {
            ball.Lock();
            ball.transform.position = targetPosition;
        }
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
                float massMultiplier = ball.SetTemporaryHeavyMass(HeavyMassDuration);
                ball.Rb.AddForce(direction * (ejectionForce * massMultiplier), ForceMode2D.Impulse);
            });
    }

    private void LateUpdate()
    {
        // A ball shakes while it duplicates
        if (CapturedBall != null && !IsCentering && !CapturedBall.IsDuplicating)
        {
            CapturedBall.transform.position = _lastCapturePosition;
            CapturedBall.Rb.linearVelocity = Vector2.zero;
        }
    }
}
