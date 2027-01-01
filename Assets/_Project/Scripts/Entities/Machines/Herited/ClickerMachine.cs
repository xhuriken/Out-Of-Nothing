using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// Machine that captures any ball and clicks it once, on its beat.
/// It goes in by the left or the right, and leaves straight by the middle of the other side. If the click makes it duplicate, it splits during one beat and its child leaves downwards.
/// It clicks a ball in a way that leaves a mark: the two halves are cut (see BallCut), and it refuses to split them again. They go through it for free.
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

    /// <summary>
    /// The machine has just refused to click a cut ball.
    /// </summary>
    public static event System.Action Refused;

    /// <summary>
    /// A Clicker clicks a ball.
    /// </summary>
    public static event System.Action Struck;

    // The hand comes down without touching the ball, says no, and goes back
    public const float RefuseDuration = 0.65f;
    private const float RefuseMove = 0.15f;
    private const float RefuseDrop = 0.09f;
    private const float RefuseShake = 0.11f;
    private const float RefuseTurns = 2f;

    // It shines red at once, and the light fades once the ball is gone
    private static readonly Color RefuseColor = new Color(1.6f, 0.1f, 0.06f);
    private const float GlowRise = 0.08f;
    private const float GlowFall = 0.35f;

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

    // When it started to refuse its ball. Infinity without a refusal
    private float _refuseTime = Mathf.Infinity;
    private float _glowTime = Mathf.Infinity;
    private float _glow;
    private Vector3 _handRest;
    private Vector3 _arrowRest;

    public override Vector3 CapturePosition => transform.TransformPoint(_localCenterOffset);

    protected override bool IsReady => _captureHandler.HoldsBall && !_isSplitting && !RefusesBall;
    protected override int WindUpBeats => HoldsPurple ? TeleportWindUpBeats : base.WindUpBeats;

    // A cut purple ball still travels: it only does not split
    private bool RefusesBall => _captureHandler.CapturedBall != null && _captureHandler.CapturedBall.Cut.IsCut && !HoldsPurple;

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
        _refuseTime = Mathf.Infinity;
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
        if (!IsWorking) return;
        if (partId != "CENTER" || !collider.gameObject.TryGetComponent(out BallEntity ball)) return;

        // The yellow balls are the cables of the machine. With Alt, the green one in the hand comes to be its pearl
        if (ball.Behavior is YellowBallBehavior || ball.IsBeingDragged && GameInputManager.HandlesModules && CanTakeByHand(ball)) return;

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
        Vector2 childDirection = -transform.up;
        Struck?.Invoke();
        if (ball.Cut.IsCut || !ball.CountMachineClick(childDirection))
        {
            SendBall();
            return;
        }

        // The split takes exactly one beat: the two balls leave on the next one
        float speed = ball.DuplicationDuration / PowerTickManager.Instance.BeatDuration;
        _isSplitting = ball.DuplicateInMachine(childDirection, speed, child => EjectChild(child, childDirection));

        // The ball ended its life
        if (!_isSplitting) _captureHandler.ClearReference();
    }

    protected override void Update()
    {
        base.Update();
        ShowTeleportation();
        Refuse();
        ShowRefusal();
        if (!_isSplitting || _captureHandler.CapturedBall != null && _captureHandler.CapturedBall.IsDuplicating) return;

        _isSplitting = false;
        SendBall();
    }

    /// <summary>
    /// Lets a cut ball go after a short no, without waiting for its beat nor for its energy.
    /// </summary>
    private void Refuse()
    {
        if (!RefusesBall || _isSplitting || !IsWorking || !_captureHandler.HoldsBall)
        {
            _refuseTime = Mathf.Infinity;
            return;
        }

        if (float.IsInfinity(_refuseTime)) _refuseTime = _glowTime = Time.time;
        if (Time.time - _refuseTime < RefuseDuration) return;

        _refuseTime = Mathf.Infinity;
        SendBall();
        Refused?.Invoke();
    }

    /// <summary>
    /// The machine shines red as long as it says no.
    /// </summary>
    private void ShowRefusal()
    {
        float glow = GetRefusalGlow(Time.time - _glowTime);
        if (glow == _glow) return;

        _glow = glow;
        foreach ((ShapeRenderer shape, Color color) in _shapes) shape.Color = GetRefusedColor(color, glow);
    }

    public static Color GetRefusedColor(Color color, float glow) => Color.Lerp(color, RefuseColor * color.maxColorComponent, glow);

    /// <param name="time">Since the start of the refusal, in seconds.</param>
    /// <returns>0 without light, 1 for the whole light.</returns>
    public static float GetRefusalGlow(float time)
    {
        if (!(time > 0f)) return 0f;
        return Mathf.Clamp01(time / GlowRise) * (1f - Mathf.SmoothStep(0f, 1f, (time - RefuseDuration) / GlowFall));
    }

    /// <summary>
    /// Where the hand is while it says no.
    /// </summary>
    /// <param name="time">Since the start, in seconds. Out of the refusal, the hand does not move.</param>
    public static Vector3 GetRefusal(float time)
    {
        if (!(time > 0f && time < RefuseDuration)) return Vector3.zero;

        float down = Mathf.SmoothStep(0f, 1f, time / RefuseMove) * Mathf.SmoothStep(0f, 1f, (RefuseDuration - time) / RefuseMove);
        float shaken = Mathf.Clamp01((time - RefuseMove) / (RefuseDuration - 2f * RefuseMove));
        float side = Mathf.Sin(shaken * RefuseTurns * 2f * Mathf.PI) * Mathf.Sin(shaken * Mathf.PI);
        return new Vector3(RefuseShake * side, -RefuseDrop * down);
    }

    public override bool PassesBalls => true;

    public override bool FindResult(BallDataSO ball, Vector2 entry, out BallThrow next)
    {
        next = default;
        Vector2 exit = Vector2.Dot(entry, transform.right) > 0f ? -transform.right : transform.right;
        next = new BallThrow(ball, (Vector2)transform.position + exit * BallCaptureHandler.EjectionDistance, exit, _ejectionForce);
        return true;
    }

    /// <summary>
    /// The ball leaves by the middle of the other side, straight, whatever its way in. A purple one vanishes with the balls around.
    /// </summary>
    private void SendBall()
    {
        BallEntity ball = _captureHandler.CapturedBall;
        if (ball == null) return;

        if (ball.Behavior is PurpleBallBehavior purple)
        {
            _captureHandler.ClearReference();
            purple.Travel(ball, CapturePosition, _teleportRadius);
            return;
        }
        Vector2 exit = Vector2.Dot(_captureHandler.EntryDirection, transform.right) > 0f ? -transform.right : transform.right;
        _captureHandler.ClearReference();
        _captureHandler.Eject(ball, exit, _ejectionForce, shift: transform.position - CapturePosition);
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
        _hand.localPosition = _handRest + Vector3.up * (HandRise * WindUp - HandDrop * Hit) + GetRefusal(Time.time - _refuseTime);
        _target.localScale = Vector3.one * (1f - TargetSqueeze * Hit + TargetSqueeze * Fall(TimeSinceStrike, TargetReturn));
        _exitArrow.localPosition = _arrowRest + Vector3.down * (ArrowPush * Fall(Time.time - _splitTime, ArrowDuration));
    }
}
