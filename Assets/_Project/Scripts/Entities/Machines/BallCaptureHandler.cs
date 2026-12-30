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

    // A ball closer than this is already in its place (loaded game): it has no side
    private const float CenteredDistance = 0.1f;

    [Header("Capture Animation Settings")]
    [SerializeField] private float _captureMoveDuration = 0.4f;
    [SerializeField] private Ease _captureEase = Ease.OutQuad;
    [SerializeField] private float _disableCollisionDuration = 0.5f;

    private BallEntity _capturedBall;
    private Vector3 _localHoldPosition; // In the space of the machine: something can push it while it holds a ball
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

    /// <summary>
    /// Side the ball came from, seen from the place where the machine holds it. The ball leaves on the other side.
    /// </summary>
    public Vector2 EntryDirection { get; set; }

    private Vector3 HoldPosition => transform.TransformPoint(_localHoldPosition);

    private void Awake()
    {
        _machineColliders = GetComponentsInChildren<Collider2D>(true);
    }

    /// <summary>
    /// Attempts to capture a ball. Locks its physics and tweens its position to the target.
    /// Refuses a ball that something else already moves (craft, bumper, other machine), and any ball while this component is off.
    /// </summary>
    public bool Capture(BallEntity ball, Vector3 targetPosition, System.Action onComplete = null)
    {
        if (!enabled || CapturedBall != null || ball == null || ball.IsProcessing || ball.IsUnmovable) return false;
        if (ball.Behavior is BlackBallBehavior black && black.IsRaging) return false;

        _localHoldPosition = transform.InverseTransformPoint(targetPosition);
        IsCentering = true;

        // Force input drop only if the player is holding this specific ball
        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.ForceDrop(ball);
        }

        Vector3 start = ball.transform.position;
        EntryDirection = FindEntryDirection(ball.Passport.TruePosition - (Vector2)targetPosition, ball.Passport.TrueVelocity);

        CapturedBall = ball;
        ball.Lock();

        // Move the ball fluidly to the machine, wherever the machine goes in the meantime
        DOVirtual.Float(0f, 1f, _captureMoveDuration, progress => ball.transform.position = Vector3.LerpUnclamped(start, HoldPosition, progress))
            .SetTarget(ball.transform)
            .SetEase(_captureEase)
            .OnComplete(() =>
            {
                IsCentering = false;
                onComplete?.Invoke();
            });

        return true;
    }

    /// <summary>
    /// Finds the side a ball comes from.
    /// </summary>
    /// <param name="offset">Where the ball is, from the place where the machine holds it.</param>
    private Vector2 FindEntryDirection(Vector2 offset, Vector2 velocity)
    {
        bool isMoving = velocity.sqrMagnitude > 0.05f;

        // A ball that comes to the machine keeps its line
        if (isMoving && (offset.magnitude < CenteredDistance || Vector2.Angle(-velocity, offset) < 45f)) return -velocity.normalized;

        // A ball that rests there, passes along the machine or is pushed by it: only its place tells the side
        Vector2 local = transform.InverseTransformDirection(offset);
        Vector2 side = Mathf.Abs(local.x) >= Mathf.Abs(local.y) ? new Vector2(Mathf.Sign(local.x), 0f) : new Vector2(0f, Mathf.Sign(local.y));
        return transform.TransformDirection(side);
    }

    /// <summary>
    /// Moves the place where the machine holds its ball. The ball follows once it has reached the machine.
    /// </summary>
    public void CarryTo(Vector3 position)
    {
        _localHoldPosition = transform.InverseTransformPoint(position);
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
    /// <param name="onEjected">Called at the end, with the new ball.</param>
    public void TransformCapturedBall(BallDataSO newData, float duration, Vector2 exitDirection, float ejectionForce, System.Action<BallEntity> onEjected = null)
    {
        BallEntity oldBall = CapturedBall;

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
            BallEntity newBall = BallPoolManager.Instance.SpawnBall(newData, HoldPosition);
            newBall.transform.localScale = Vector3.zero;
            Capture(newBall, HoldPosition);

            // Scale it up
            _transformTween = newBall.transform.DOScale(Vector3.one, duration * 0.5f)
                .SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    ClearReference();
                    Eject(newBall, exitDirection, ejectionForce);
                    onEjected?.Invoke(newBall);
                });
        });
    }

    /// <summary>
    /// Slides a locked ball out of the machine, then gives it back to physics with an impulse.
    /// The ball carries the whole ejection: it goes on if the machine disappears.
    /// It leaves on the other side if a wall of the zone is in the way.
    /// </summary>
    public void Eject(BallEntity ball, Vector2 direction, float ejectionForce)
    {
        // The ball goes through the walls of the machine
        ball.Collider.enabled = true;
        foreach (Collider2D machineCollider in _machineColliders)
        {
            ball.IgnoreCollisionFor(machineCollider, EjectionDuration + _disableCollisionDuration);
        }

        Vector3 exit = HoldPosition + (Vector3)direction * EjectionDistance;
        GameZone zone = GameZone.Instance;
        if (zone != null && zone.Clamp(exit, ball.ColliderRadius) != exit)
        {
            direction = -direction;
            exit = zone.Clamp(HoldPosition + (Vector3)direction * EjectionDistance, ball.ColliderRadius);
        }

        // Tween to exit position smoothly
        ball.transform.DOMove(exit, EjectionDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                ball.Throw(direction * ejectionForce);

                // Temporarily increase mass to easily push other balls out of the way
                ball.SetTemporaryHeavyMass(HeavyMassDuration);
            });
    }

    private void LateUpdate()
    {
        // A ball shakes while it duplicates
        if (CapturedBall != null && !IsCentering && !CapturedBall.IsDuplicating)
        {
            // Physics takes every write for a move, even with the same position
            Transform ball = CapturedBall.transform;
            Vector3 position = HoldPosition;
            if (ball.position != position) ball.position = position;
            CapturedBall.Rb.linearVelocity = Vector2.zero;
        }
    }
}
