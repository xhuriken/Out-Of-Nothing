using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// Machine that captures any ball and clicks it once, on its beat.
/// The ball leaves on the other side. If the click makes it duplicate, it splits during one beat and its child leaves downwards.
/// A purple ball does not leave: the machine turns purple, then the ball vanishes with every ball in the circle.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class ClickerMachine : GridMachine
{
    [Header("Clicker Settings")]
    [SerializeField] private float _ejectionForce = 6.0f;
    [SerializeField] private Vector2 _localCenterOffset = new Vector2(0f, -0.2f);

    [Header("Teleportation")]
    [SerializeField]
    [Tooltip("The free balls this close leave with a purple ball.")]
    private float _teleportRadius = 3f;
    [SerializeField]
    [Tooltip("Grows up to the radius above before the teleportation.")]
    private Disc _teleportCircle;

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

    // The player needs time to see the circle grow
    private const int TeleportWindUpBeats = 2;
    private const float CircleAlpha = 0.8f;
    private const float ColorFading = 4f;

    // Colors of the machine, which turns purple before a teleportation
    private readonly List<(ShapeRenderer Shape, Color Color)> _shapes = new List<(ShapeRenderer Shape, Color Color)>();
    private Color _teleportColor;
    private float _teleportCharge;

    // The ball splits: it leaves once it is whole again
    private bool _isSplitting;
    private float _splitTime = Mathf.NegativeInfinity;
    private Vector3 _handRest;
    private Vector3 _arrowRest;

    public override Vector3 CapturePosition => transform.TransformPoint(_localCenterOffset);

    protected override bool IsReady => _captureHandler.HoldsBall && !_isSplitting;
    protected override int WindUpBeats => HoldsPurple ? TeleportWindUpBeats : base.WindUpBeats;

    private bool HoldsPurple => _captureHandler.CapturedBall != null && _captureHandler.CapturedBall.Behavior is PurpleBallBehavior;

    protected override void Awake()
    {
        base.Awake();
        _handRest = _hand.localPosition;
        _arrowRest = _exitArrow.localPosition;

        // Its black parts stay black
        foreach (ShapeRenderer shape in GetComponentsInChildren<ShapeRenderer>())
        {
            if (shape != _teleportCircle && shape.Color.maxColorComponent >= 0.05f) _shapes.Add((shape, shape.Color));
        }
    }

    public override void ReleaseCapturedBall()
    {
        _isSplitting = false;
        base.ReleaseCapturedBall();
    }

    // A ball that splits is not held by the machine
    protected override bool CanTurnInPlace => !_isSplitting && base.CanTurnInPlace;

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
            SendBall();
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
        ShowTeleportation();
        if (!_isSplitting || _captureHandler.CapturedBall != null && _captureHandler.CapturedBall.IsDuplicating) return;

        _isSplitting = false;
        SendBall();
    }

    /// <summary>
    /// The ball leaves on the other side of its entry. A purple one vanishes with the balls around.
    /// </summary>
    private void SendBall()
    {
        BallEntity ball = _captureHandler.CapturedBall;
        if (ball != null && ball.Behavior is PurpleBallBehavior purple)
        {
            _captureHandler.ClearReference();
            purple.Travel(ball, CapturePosition, _teleportRadius);
            return;
        }
        _captureHandler.EjectCapturedBall(_ejectionForce);
    }

    /// <summary>
    /// The machine turns purple during the wind-up of a teleportation, then takes its colors back.
    /// </summary>
    private void ShowTeleportation()
    {
        bool isCharging = IsArmed && HoldsPurple;
        float charge = isCharging ? ArmProgress : Mathf.MoveTowards(_teleportCharge, 0f, ColorFading * Time.deltaTime);
        if (charge == _teleportCharge) return;

        _teleportCharge = charge;
        if (isCharging) _teleportColor = _captureHandler.CapturedBall.Data.color;
        foreach ((ShapeRenderer shape, Color color) in _shapes)
        {
            shape.Color = Color.Lerp(color, _teleportColor * color.maxColorComponent, charge);
        }

        // The circle grows with the charge, and fades at full size once the balls are gone
        _teleportCircle.gameObject.SetActive(charge > 0f);
        _teleportCircle.Radius = isCharging ? _teleportRadius * Mathf.Sqrt(charge) : _teleportRadius;
        Color circleColor = _teleportColor;
        circleColor.a = CircleAlpha * charge;
        _teleportCircle.Color = circleColor;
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
