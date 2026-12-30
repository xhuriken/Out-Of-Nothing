using System.Collections;
using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// Machine that captures any ball, consumes energy to click it once,
/// and then ejects it. If the ball duplicates, it waits for mitosis
/// and ejects the parent ball normally and the child ball downwards.
/// A purple ball does not leave: the machine turns purple, then the ball vanishes with every ball in the circle.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class ClickerMachine : MachineEntity, IEnergyConsumer
{
    [Header("Clicker Settings")]
    [SerializeField] private Transform _targetCenterTransform;
    [SerializeField] private float _ejectionForce = 6.0f;
    [SerializeField] private Vector2 _localCenterOffset = new Vector2(0f, -0.2f);

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 0.5f;
    [SerializeField] private float _consumptionPerAction = 10f;

    [Header("Teleportation")]
    [SerializeField]
    [Tooltip("The free balls this close leave with a purple ball.")]
    private float _teleportRadius = 3f;
    [SerializeField]
    [Tooltip("Grows up to the radius above before the teleportation.")]
    private Disc _teleportCircle;

    [Header("Animation Settings")]
    [SerializeField] private Animator _animator;
    [SerializeField] private string _clickTriggerName = "Click";
    [SerializeField] private float _animationSpeed = 1.0f;

    // Time for the two halves of a duplication to stop overlapping
    private const float SiblingIgnoreDuration = 0.5f;

    private const float CircleAlpha = 0.8f;
    private const float ColorFading = 4f;

    // Colors of the machine, which turns purple before a teleportation
    private readonly List<(ShapeRenderer shape, Color color)> _shapes = new List<(ShapeRenderer, Color)>();
    private Color _teleportColor;
    private float _teleportCharge;
    private float _teleportChargeSpeed;

    private bool _isProcessingAction;

    public override Vector3 CapturePosition => (_targetCenterTransform != null ? _targetCenterTransform.position : transform.position) + transform.TransformDirection(_localCenterOffset);

    public float InputTransferSpeed
    {
        get
        {
            if (CurrentEnergy >= MaxStorage - 0.0001f) return 0f;
            return _inputTransferSpeed;
        }
    }
    public float ConsumptionPerAction => _consumptionPerAction;
    public override bool IsDemanding => true;

    protected override void Awake()
    {
        base.Awake();
        if (_targetCenterTransform == null)
        {
            _targetCenterTransform = transform;
        }
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        // Its black parts stay black, and the gauge has its own colors
        foreach (ShapeRenderer shape in GetComponentsInChildren<ShapeRenderer>())
        {
            if (shape == _teleportCircle || shape.Color.maxColorComponent < 0.05f || shape.TryGetComponent(out EnergyGauge _)) continue;
            _shapes.Add((shape, shape.Color));
        }
    }

    private void Update()
    {
        // Back to normal when nothing is about to leave
        float speed = _teleportChargeSpeed > 0f ? _teleportChargeSpeed : -ColorFading;
        float charge = Mathf.Clamp01(_teleportCharge + speed * Time.deltaTime);
        if (charge == _teleportCharge) return;

        _teleportCharge = charge;
        foreach ((ShapeRenderer shape, Color color) in _shapes)
        {
            shape.Color = Color.Lerp(color, _teleportColor * color.maxColorComponent, charge);
        }

        // The circle grows with the charge, and fades at full size once the balls are gone
        _teleportCircle.gameObject.SetActive(charge > 0f);
        _teleportCircle.Radius = speed > 0f ? _teleportRadius * Mathf.Sqrt(charge) : _teleportRadius;
        Color circleColor = _teleportColor;
        circleColor.a = CircleAlpha * charge;
        _teleportCircle.Color = circleColor;
    }

    protected override void OnDisable()
    {
        StopAction();
        base.OnDisable();
    }

    public override void ReleaseCapturedBall()
    {
        StopAction();
        base.ReleaseCapturedBall();
    }

    private void StopAction()
    {
        StopAllCoroutines();
        EndAction();
    }

    private void EndAction()
    {
        if (_animator != null)
        {
            _animator.speed = 1f; // Reset animator speed
        }

        _isProcessingAction = false;
        _teleportChargeSpeed = 0f;
    }

    public override bool OnDragStart()
    {
        // Prevent drag only if we are processing the click animation/action
        if (_isProcessingAction)
        {
            return false;
        }
        return base.OnDragStart();
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || !_isRunning) return;

        // Capture any BallEntity when entering the CENTER trigger
        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball))
        {
            // Forbid Yellow Balls
            if ((ball.Data != null && ball.Data.id == "YellowBall") || ball.Behavior is YellowBallBehavior)
            {
                return;
            }

            // Only allow entry from the local left/right sides (angle <= 45 degrees from local X-axis)
            Vector2 offset = (Vector2)ball.transform.position - (Vector2)CapturePosition;
            if (offset.magnitude > 0.1f)
            {
                Vector2 localOffset = transform.InverseTransformDirection(offset);
                if (Mathf.Abs(localOffset.x) < Mathf.Abs(localOffset.y))
                {
                    return;
                }
            }

            if (_captureHandler.CapturedBall == null && !_isProcessingAction)
            {
                _captureHandler.Capture(ball, CapturePosition);
            }
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    protected override void OnTickExecuted()
    {
        if (IsBeingDragged || !_isRunning) return;

        // Action check on global tick when a ball is captured
        if (_captureHandler.CapturedBall != null && !_isProcessingAction && !_captureHandler.IsCentering)
        {
            if (CurrentEnergy >= _consumptionPerAction - 0.0001f)
            {
                StartAction();
            }
        }
    }

    private void StartAction()
    {
        // Deduct energy
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);

        _isProcessingAction = true;
        StartCoroutine(PerformClickerSequence(_captureHandler.CapturedBall));
    }

    private IEnumerator PerformClickerSequence(BallEntity ball)
    {
        yield return ClickAndEject(ball);
        EndAction();
    }

    /// <summary>
    /// Clicks the captured ball once and ejects it, with its child if it duplicates.
    /// Stops there if the ball leaves the machine in the meantime.
    /// </summary>
    private IEnumerator ClickAndEject(BallEntity ball)
    {
        float efficiency = NetworkEfficiency;

        var purple = ball.Behavior as PurpleBallBehavior;

        // 1. Wait 1 second after entering and centering before the click happens, scaled by efficiency.
        // Not for a purple ball: its teleportation has a second of its own
        if (purple == null) yield return new WaitForSeconds(1.0f / efficiency);
        if (_captureHandler.CapturedBall != ball) yield break;

        if (_animator != null && ShowsMotion)
        {
            _animator.speed = efficiency * _animationSpeed;
            _animator.SetTrigger(_clickTriggerName);
        }

        bool mustDuplicate = ball.CountClick();
        if (purple != null)
        {
            _teleportColor = ball.Data.color;
            _teleportChargeSpeed = efficiency;
        }

        // 2. Wait 1 second after clicking before duplicating or ejecting, scaled by efficiency
        yield return new WaitForSeconds(1.0f / efficiency);
        if (_captureHandler.CapturedBall != ball) yield break;

        if (mustDuplicate)
        {
            // Expel child ball downwards
            Vector2 childDirection = -transform.up;
            if (!ball.DuplicateInMachine(childDirection, efficiency, child => EjectChild(child, childDirection)))
            {
                _captureHandler.ClearReference();
                yield break;
            }

            while (ball.IsDuplicating) yield return null;
            if (_captureHandler.CapturedBall != ball) yield break;
        }

        if (purple != null)
        {
            _captureHandler.ClearReference();
            purple.Travel(ball, CapturePosition, _teleportRadius);
            yield break;
        }

        // Expel parent ball in opposite direction of entry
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

        _captureHandler.Eject(child, direction, _ejectionForce);
    }
}
