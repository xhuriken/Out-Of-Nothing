using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Machine that takes a blue ball and a yellow ball, spins them until they merge, and ejects a green ball.
/// The first ball waits inside, turning slowly. The green ball always leaves on the side of the arrow.
/// Any other ball takes a free place and spoils the mix: a BallShit comes out instead.
/// </summary>
public class CentrifugeMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField] private BallDataSO _blueBallData;
    [SerializeField] private BallDataSO _yellowBallData;
    [SerializeField] private BallDataSO _greenBallData;
    [SerializeField]
    [Tooltip("What comes out when a ball is not the right one.")]
    private BallDataSO _ballShitData;

    [Header("Holders")]
    [SerializeField] private BallCaptureHandler _blueHolder;
    [SerializeField] private BallCaptureHandler _yellowHolder;

    [Header("Centrifuge Settings")]
    [SerializeField]
    [Tooltip("Speed towards the machine a yellow ball needs to enter. A slower one is a cable: it stays outside.")]
    private float _minYellowSpeed = 1.5f;
    [SerializeField] private float _fusionDuration = 2.2f;
    [SerializeField]
    [Tooltip("Strong enough for the green ball to open its circle clear of the machine.")]
    private float _ejectionForce = 14f;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 0.5f;
    [SerializeField] private float _consumptionPerAction = 40f;

    [Header("Visuals")]
    [SerializeField] private Transform _rotor;
    [SerializeField] private Disc _energyRenderer;
    [SerializeField] private float _orbitRadius = 0.8f;
    [SerializeField]
    [Tooltip("Speed of the rotor while a ball waits for the other one, in degrees per second.")]
    private float _waitingSpin = 70f;
    [SerializeField]
    [Tooltip("Speed of the rotor at the end of the fusion, in degrees per second.")]
    private float _fusionSpin = 900f;
    [SerializeField] private float _spinAcceleration = 700f;

    // The two balls face each other on the rotor
    private const float BlueSlot = 0f;
    private const float YellowSlot = 180f;

    // The capture still moves the green ball during its first 0.4 second: it must not leave before
    private const float GrowDuration = 0.45f;

    // Without energy at all, the fusion still moves a little
    private const float MinEfficiency = 0.1f;

    private const float DashSpeed = 0.5f;

    private float _angle;
    private float _spin;
    private float _dashOffset;
    private Color _gaugeColor;

    private bool _isFusing;
    private float _fusionProgress;
    private float _fusionSpeed;

    // What the two balls inside give
    private BallDataSO _result;

    // The new ball on its way out. The blue holder keeps it until it leaves
    private BallEntity _output;

    private bool IsEjecting => _output != null && _blueHolder.CapturedBall == _output;
    private bool HasInput => (_blueHolder.CapturedBall != null && !IsEjecting) || _yellowHolder.CapturedBall != null;

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    protected override void Awake()
    {
        base.Awake();
        _captureHandler = _blueHolder;
        _gaugeColor = _energyRenderer.Color;
        _result = _greenBallData;
    }

    /// <summary>
    /// Gives the two balls back to the pool.
    /// </summary>
    protected override void OnDisable()
    {
        _isFusing = false;
        BallEntity yellow = _yellowHolder.CapturedBall;
        if (yellow != null && BallPoolManager.Instance != null) BallPoolManager.Instance.ReleaseBall(yellow);
        base.OnDisable();
    }

    /// <summary>
    /// Lets the two balls go, even in the middle of the fusion.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        StopFusion();

        // A yellow ball is a cable again
        BallEntity ball = _yellowHolder.CapturedBall;
        if (ball != null && ball.Behavior is YellowBallBehavior yellow) EnergyManager.Instance?.RegisterNode(yellow);
        _yellowHolder.ReleaseCapturedBall();
        base.ReleaseCapturedBall();
    }

    public override bool OnDragStart()
    {
        if (_isFusing || IsEjecting) return false;
        return base.OnDragStart();
    }

    #region Input

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || IsAttracted || !_isRunning) return;
        if (partId != "CENTER" || !collider.gameObject.TryGetComponent(out BallEntity ball)) return;

        // A second ball of the same color finds its place taken: it bounces on the machine
        if (ball.Data == _blueBallData)
        {
            _blueHolder.Capture(ball, GetSlotPosition(BlueSlot));
        }
        else if (ball.Data == _yellowBallData && IsThrownAtMachine(ball) && _yellowHolder.Capture(ball, GetSlotPosition(YellowSlot)))
        {
            // Inside the machine, the ball is an ingredient: it stops being a cable
            EnergyManager.Instance?.UnregisterNode((YellowBallBehavior)ball.Behavior);
        }
        else if (ball.Data != _yellowBallData && ball.Data != _greenBallData && CanSpoil(ball))
        {
            if (_blueHolder.CapturedBall == null) _blueHolder.Capture(ball, GetSlotPosition(BlueSlot));
            else if (_yellowHolder.CapturedBall == null) _yellowHolder.Capture(ball, GetSlotPosition(YellowSlot));
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// Tells a yellow ball sent to the machine from a cable that rests next to it.
    /// </summary>
    private bool IsThrownAtMachine(BallEntity ball)
    {
        // Only a ball that a save puts back in its place can be this close.
        // Physics has already pushed it out of the machine: its place before that step is the one that counts
        Vector2 toCenter = (Vector2)transform.position - ball.Passport.TruePosition;
        if (toCenter.magnitude < _physicalRadius) return true;

        return Vector2.Dot(ball.Passport.TrueVelocity, toCenter.normalized) >= _minYellowSpeed;
    }

    #endregion

    #region Fusion

    protected override void OnTickExecuted()
    {
        if (_isFusing || IsEjecting || !IsReady(_blueHolder) || !IsReady(_yellowHolder)) return;
        if (CurrentEnergy < _consumptionPerAction - 0.001f) return;

        // The energy is paid: the need to fill the machine again must not slow this fusion down
        _fusionSpeed = Mathf.Max(NetworkEfficiency, MinEfficiency) / _fusionDuration;
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
        bool isRight = _blueHolder.CapturedBall.Data == _blueBallData && _yellowHolder.CapturedBall.Data == _yellowBallData;
        _result = isRight ? _greenBallData : _ballShitData;
        _isFusing = true;
        _fusionProgress = 0f;
    }

    private static bool IsReady(BallCaptureHandler holder) => holder.CapturedBall != null && !holder.IsCentering;

    private void AdvanceFusion(float deltaTime)
    {
        // One of the balls left the game: the other one waits again
        if (_blueHolder.CapturedBall == null || _yellowHolder.CapturedBall == null)
        {
            StopFusion();
            return;
        }

        _fusionProgress += deltaTime * _fusionSpeed;
        if (_fusionProgress >= 1f)
        {
            Merge();
            return;
        }

        Tint(_blueHolder.CapturedBall, _fusionProgress * _fusionProgress);
        Tint(_yellowHolder.CapturedBall, _fusionProgress * _fusionProgress);
    }

    private void StopFusion()
    {
        if (!_isFusing) return;

        _isFusing = false;
        if (_blueHolder.CapturedBall != null) Tint(_blueHolder.CapturedBall, 0f);
        if (_yellowHolder.CapturedBall != null) Tint(_yellowHolder.CapturedBall, 0f);
    }

    /// <summary>
    /// Mixes the color of a ball with the one of the result. The pool gives the ball its own color back.
    /// </summary>
    private void Tint(BallEntity ball, float amount)
    {
        Color color = Color.Lerp(ball.Data.color, _result.color, amount);
        ball.Renderer.ColorInner = color * 0.7f;
        ball.Renderer.ColorOuter = color;
    }

    /// <summary>
    /// Replaces the two balls by a new one, which grows in the center and leaves on the side of the arrow.
    /// </summary>
    private void Merge()
    {
        _isFusing = false;

        // The holders let the balls go by themselves
        BallPoolManager.Instance.ReleaseBall(_blueHolder.CapturedBall);
        BallPoolManager.Instance.ReleaseBall(_yellowHolder.CapturedBall);

        BallEntity output = BallPoolManager.Instance.SpawnBall(_result, transform.position);
        if (output == null) return;

        _output = output;
        _blueHolder.Capture(output, transform.position);
        output.transform.localScale = Vector3.zero;
        output.transform.DOScale(Vector3.one, GrowDuration).SetEase(Ease.OutBack).SetTarget(output).OnComplete(() =>
        {
            _blueHolder.EntryDirection = -transform.right;
            _blueHolder.EjectCapturedBall(_ejectionForce);
            _output = null;
        });
    }

    #endregion

    #region Visuals

    private void Update()
    {
        if (_isRunning && IsOnScreen) UpdateGauge();
    }

    /// <summary>
    /// The gaps between the dashes close as the energy goes up. The gauge is gray when energy is missing.
    /// </summary>
    private void UpdateGauge()
    {
        _energyRenderer.DashSpacing = 1f - Mathf.Clamp01(ShownEnergy / _maxStorage);

        bool isReceiving = LastTransfer > EnergyNetwork.Tolerance;
        float dashPeriod = _energyRenderer.DashSize + _energyRenderer.DashSpacing;
        if (isReceiving && dashPeriod > 0f)
        {
            _dashOffset += Time.deltaTime * DashSpeed;
            _energyRenderer.DashOffset = _dashOffset % dashPeriod;
        }

        bool isFull = CurrentEnergy >= MaxStorage - 0.001f;
        _energyRenderer.Color = isFull || isReceiving ? _gaugeColor : Color.gray;
    }

    /// <summary>
    /// Turns the rotor and the balls on it. Comes after the balls, which can change their own color.
    /// </summary>
    private void LateUpdate()
    {
        if (_isFusing) AdvanceFusion(Time.deltaTime);

        float targetSpin = 0f;
        if (_isFusing) targetSpin = Mathf.Lerp(_waitingSpin, _fusionSpin, _fusionProgress * _fusionProgress);
        else if (HasInput) targetSpin = _waitingSpin;
        _spin = Mathf.MoveTowards(_spin, targetSpin, _spinAcceleration * Time.deltaTime);

        // The rotor waits for a ball on its way to its slot
        bool isCentering = _yellowHolder.IsCentering || (_blueHolder.IsCentering && !IsEjecting);
        if (!isCentering && _spin > 0f)
        {
            _angle = (_angle + _spin * Time.deltaTime) % 360f;
            _rotor.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }

        if (_blueHolder.CapturedBall != null && !IsEjecting) _blueHolder.CarryTo(GetSlotPosition(BlueSlot));
        if (_yellowHolder.CapturedBall != null) _yellowHolder.CarryTo(GetSlotPosition(YellowSlot));
    }

    /// <summary>
    /// Place of a ball on the rotor. The balls get closer to the center during the fusion.
    /// </summary>
    private Vector3 GetSlotPosition(float slotAngle)
    {
        float radius = _isFusing ? _orbitRadius * (1f - _fusionProgress * _fusionProgress) : _orbitRadius;
        return transform.position + transform.rotation * Quaternion.Euler(0f, 0f, _angle + slotAngle) * Vector3.right * radius;
    }

    #endregion
}
