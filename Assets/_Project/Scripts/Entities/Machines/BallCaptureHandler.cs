using DG.Tweening;
using UnityEngine;

/// <summary>
/// Reusable helper component to handle ball capturing, lock state, and ejection opposite to the entry direction.
/// </summary>
public class BallCaptureHandler : MonoBehaviour
{
    // The new ball opens on its way out, just after its slide
    private const float BirthDuration = 0.3f;

    // Way out of the machine
    public const float EjectionDistance = 1.2f;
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
    /// True if a ball is in its place, ready for the machine.
    /// </summary>
    public bool HoldsBall => CapturedBall != null && !IsCentering;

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
    /// <param name="onComplete">Called once the ball is in its place.</param>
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
    /// Gives the captured ball back to the game, in its original state.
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
    /// Ejects the captured ball on the other side of its entry.
    /// </summary>
    public void EjectCapturedBall(float ejectionForce)
    {
        if (CapturedBall == null) return;

        BallEntity ball = CapturedBall;
        ClearReference();
        Eject(ball, -EntryDirection, ejectionForce);
    }

    /// <summary>
    /// Makes a new ball, which is born on its way out of the machine.
    /// </summary>
    /// <param name="place">Where the ball starts.</param>
    /// <param name="direction">Where it goes.</param>
    /// <param name="ejectionForce">Its speed once it is out.</param>
    public void EjectNew(BallDataSO data, Vector3 place, Vector2 direction, float ejectionForce)
    {
        BallEntity ball = BallPoolManager.Instance.SpawnBall(data, place);
        if (ball == null) return;

        ball.Lock();
        ball.Appear(BirthDuration);
        Eject(ball, direction, ejectionForce);
    }

    /// <summary>
    /// Slides a locked ball out of the machine, then gives it back to physics with an impulse.
    /// The ball carries the whole ejection: it goes on if the machine disappears.
    /// It leaves on the other side if a wall of the zone is in the way.
    /// </summary>
    /// <param name="delay">Time the ball still waits in the machine, in seconds.</param>
    /// <param name="shift">What the ball slides aside on its way out, when its exit is not in front of its place.</param>
    /// <returns>The direction the ball really takes.</returns>
    public Vector2 Eject(BallEntity ball, Vector2 direction, float ejectionForce, float delay = 0f, Vector2 shift = default)
    {
        Vector3 start = ball.transform.position + (Vector3)shift;

        // The ball goes through the walls of the machine
        ball.Collider.enabled = true;
        foreach (Collider2D machineCollider in _machineColliders)
        {
            ball.IgnoreCollisionFor(machineCollider, delay + EjectionDuration + _disableCollisionDuration);
        }

        Vector3 exit = start + (Vector3)direction * EjectionDistance;
        GameZone zone = GameZone.Instance;
        if (zone != null && zone.Clamp(exit, ball.ColliderRadius) != exit)
        {
            direction = -direction;
            exit = zone.Clamp(start + (Vector3)direction * EjectionDistance, ball.ColliderRadius);
        }

        // Tween to exit position smoothly
        ball.transform.DOMove(exit, EjectionDuration)
            .SetEase(Ease.OutQuad)
            .SetDelay(delay)
            .OnComplete(() =>
            {
                ball.Throw(direction * ejectionForce);

                // Temporarily increase mass to easily push other balls out of the way
                ball.SetTemporaryHeavyMass(HeavyMassDuration);
            });
        return direction;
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
