using UnityEngine;

/// <summary>
/// Machine that captures any ball and clicks it once, on its beat.
/// The ball leaves on the other side. If the click makes it duplicate, it splits during one beat and its child leaves downwards.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class ClickerMachine : GridMachine
{
    [Header("Clicker Settings")]
    [SerializeField] private float _ejectionForce = 6.0f;
    [SerializeField] private Vector2 _localCenterOffset = new Vector2(0f, -0.2f);

    [Header("Parts")]
    [SerializeField]
    [Tooltip("The hand that clicks. It goes up during the wind-up and hits on the beat.")]
    private Transform _hand;
    [SerializeField] private Transform _target;
    [SerializeField]
    [Tooltip("Arrow of the child ball.")]
    private Transform _exitArrow;

    // Time for the two halves of a duplication to stop overlapping
    private const float SiblingIgnoreDuration = 0.5f;

    private const float HandRise = 0.18f;
    private const float HandDrop = 0.42f;
    private const float TargetSqueeze = 0.1f;
    private const float TargetReturn = 0.3f;
    private const float ArrowPush = 0.1f;
    private const float ArrowDuration = 0.35f;

    // The ball splits: it leaves once it is whole again
    private bool _isSplitting;
    private float _splitTime = Mathf.NegativeInfinity;
    private Vector3 _handRest;
    private Vector3 _arrowRest;

    public override Vector3 CapturePosition => transform.TransformPoint(_localCenterOffset);

    protected override bool IsReady => _captureHandler.HoldsBall && !_isSplitting;

    protected override void Awake()
    {
        base.Awake();
        _handRest = _hand.localPosition;
        _arrowRest = _exitArrow.localPosition;
    }

    public override void ReleaseCapturedBall()
    {
        _isSplitting = false;
        base.ReleaseCapturedBall();
    }

    public override bool OnDragStart()
    {
        // A ball that splits is too fragile to be let go
        return !_isSplitting && base.OnDragStart();
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || !_isRunning) return;
        if (partId != "CENTER" || !collider.gameObject.TryGetComponent(out BallEntity ball)) return;

        // The yellow balls are the cables of the machine. The green one in the hand comes to be its pearl
        if (ball.Behavior is YellowBallBehavior || ball.IsBeingDragged && CanTakeByHand(ball)) return;

        // Only allow entry from the local left/right sides (angle <= 45 degrees from local X-axis)
        Vector2 offset = ball.transform.position - CapturePosition;
        if (offset.magnitude > 0.1f)
        {
            Vector2 localOffset = transform.InverseTransformDirection(offset);
            if (Mathf.Abs(localOffset.x) < Mathf.Abs(localOffset.y)) return;
        }

        _captureHandler.Capture(ball, CapturePosition);
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// Clicks the ball. It leaves at once, or after its duplication.
    /// </summary>
    protected override void Strike()
    {
        BallEntity ball = _captureHandler.CapturedBall;
        if (!ball.CountClick())
        {
            _captureHandler.EjectCapturedBall(_ejectionForce);
            return;
        }

        // The split takes exactly one beat: the two balls leave on the next one
        Vector2 childDirection = -transform.up;
        float speed = ball.DuplicationDuration / PowerTickManager.Instance.BeatDuration;
        _isSplitting = ball.DuplicateInMachine(childDirection, speed, child => EjectChild(child, childDirection));

        // The ball ended its life
        if (!_isSplitting) _captureHandler.ClearReference();
    }

    protected override void Update()
    {
        base.Update();
        if (!_isSplitting || _captureHandler.CapturedBall != null && _captureHandler.CapturedBall.IsDuplicating) return;

        _isSplitting = false;
        _captureHandler.EjectCapturedBall(_ejectionForce);
    }

    /// <summary>
    /// Ejects the child of the captured ball. Works even if the parent or the machine is already gone.
    /// </summary>
    private void EjectChild(BallEntity child, Vector2 direction)
    {
        BallEntity parent = _captureHandler.CapturedBall;
        if (parent != null)
        {
            // Both start from the same spot: overlapping resolution must not deflect them sideways
            parent.IgnoreCollisionFor(child.Collider, SiblingIgnoreDuration);
            child.IgnoreCollisionFor(parent.Collider, SiblingIgnoreDuration);
        }

        _splitTime = Time.time;
        _captureHandler.Eject(child, direction, _ejectionForce);
    }

    protected override void ShowMotion()
    {
        _hand.localPosition = _handRest + Vector3.up * (HandRise * WindUp - HandDrop * Hit);
        _target.localScale = Vector3.one * (1f - TargetSqueeze * Hit + TargetSqueeze * Fall(TimeSinceStrike, TargetReturn));
        _exitArrow.localPosition = _arrowRest + Vector3.down * (ArrowPush * Fall(Time.time - _splitTime, ArrowDuration));
    }
}
