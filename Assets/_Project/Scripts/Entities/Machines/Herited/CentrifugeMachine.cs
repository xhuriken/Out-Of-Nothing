using UnityEngine;

/// <summary>
/// Machine that takes a blue ball and a yellow ball, spins them until they merge, and ejects a green ball.
/// The first ball waits inside, turning slowly. The green ball leaves on the beat, always on the side of the arrow.
/// Any other ball takes a free place and spoils the mix: a BallShit comes out instead.
/// </summary>
public class CentrifugeMachine : GridMachine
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
    [SerializeField]
    [Tooltip("Strong enough for the green ball to open its circle clear of the machine.")]
    private float _ejectionForce = 14f;

    [Header("Visuals")]
    [SerializeField] private Transform _rotor;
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

    private float _angle;
    private float _spin;

    private bool HasInput => _blueHolder.CapturedBall != null || _yellowHolder.CapturedBall != null;

    // What the two balls inside give
    private BallDataSO _result;

    // The two balls merge more and more, slowly at first
    private float Fusion => ArmProgress * ArmProgress;

    protected override int WindUpBeats => 2;
    protected override bool IsReady => _blueHolder.HoldsBall && _yellowHolder.HoldsBall;

    protected override void Awake()
    {
        base.Awake();
        _captureHandler = _blueHolder;
    }

    /// <summary>
    /// Gives the two balls back to the pool.
    /// </summary>
    protected override void OnDisable()
    {
        BallEntity yellow = _yellowHolder.CapturedBall;
        if (yellow != null && BallPoolManager.Instance != null) BallPoolManager.Instance.ReleaseBall(yellow);
        base.OnDisable();
    }

    /// <summary>
    /// Lets the two balls go, even in the middle of the fusion.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        base.ReleaseCapturedBall();

        // The yellow ball is a cable again
        BallEntity yellow = _yellowHolder.CapturedBall;
        if (yellow != null && yellow.Behavior is YellowBallBehavior cable) EnergyManager.Instance?.RegisterNode(cable);
        _yellowHolder.ReleaseCapturedBall();
    }

    #region Input

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (!IsWorking || IsAttracted) return;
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
            else _yellowHolder.Capture(ball, GetSlotPosition(YellowSlot));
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

    protected override void OnArmed()
    {
        bool isRight = _blueHolder.CapturedBall.Data == _blueBallData && _yellowHolder.CapturedBall.Data == _yellowBallData;
        _result = isRight ? _greenBallData : _ballShitData;
    }

    /// <summary>
    /// One of the balls left the game, or the energy did: the balls wait again with their own color.
    /// </summary>
    protected override void OnDisarmed()
    {
        if (_blueHolder.CapturedBall != null) Tint(_blueHolder.CapturedBall, 0f);
        if (_yellowHolder.CapturedBall != null) Tint(_yellowHolder.CapturedBall, 0f);
    }

    /// <summary>
    /// Mixes the color of a ball with the one of the result. The pool gives the ball its own color back.
    /// </summary>
    private void Tint(BallEntity ball, float amount)
    {
        // Something took it out of the game in this frame
        if (ball == null) return;

        Color color = Color.Lerp(ball.Data.color, _result.color, amount);
        ball.Renderer.ColorInner = color * 0.7f;
        ball.Renderer.ColorOuter = color;
    }

    public override bool FindResult(BallDataSO ball, Vector2 entry, out BallThrow next)
    {
        next = new BallThrow(_greenBallData, (Vector2)transform.position + (Vector2)transform.right * BallCaptureHandler.EjectionDistance, transform.right, _ejectionForce);
        return ball == _blueBallData || ball == _yellowBallData;
    }

    public override float FindRate(BallDataSO ball, System.Func<BallDataSO, float> comes) => Mathf.Min(Count(_blueHolder, _blueBallData, comes), Count(_yellowHolder, _yellowBallData, comes));

    /// <summary>
    /// A ball that already waits inside counts too.
    /// </summary>
    private static float Count(BallCaptureHandler holder, BallDataSO ball, System.Func<BallDataSO, float> comes)
    {
        bool isThere = holder.CapturedBall != null && holder.CapturedBall.Data == ball;
        return isThere ? Mathf.Max(1f, comes(ball)) : comes(ball);
    }

    /// <summary>
    /// Replaces the two balls by a new one, which is born in the center and leaves on the side of the arrow.
    /// </summary>
    protected override void Strike()
    {
        // The holders let the balls go by themselves
        BallPoolManager.Instance.ReleaseBall(_blueHolder.CapturedBall);
        BallPoolManager.Instance.ReleaseBall(_yellowHolder.CapturedBall);
        _blueHolder.EjectNew(_result, transform.position, transform.right, _ejectionForce);
    }

    #endregion

    #region Visuals

    protected override void ShowMotion()
    {
        _rotor.localScale = Vector3.one * Pop;
    }

    /// <summary>
    /// Turns the rotor and the balls on it. Comes after the balls, which can change their own color.
    /// </summary>
    private void LateUpdate()
    {
        if (IsArmed)
        {
            Tint(_blueHolder.CapturedBall, Fusion);
            Tint(_yellowHolder.CapturedBall, Fusion);
        }

        float targetSpin = HasInput ? Mathf.Lerp(_waitingSpin, _fusionSpin, Fusion) : 0f;
        _spin = Mathf.MoveTowards(_spin, targetSpin, _spinAcceleration * Time.deltaTime);

        // The rotor waits for a ball on its way to its slot
        if (!_yellowHolder.IsCentering && !_blueHolder.IsCentering && _spin > 0f)
        {
            _angle = (_angle + _spin * Time.deltaTime) % 360f;
            _rotor.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }

        if (_blueHolder.CapturedBall != null) _blueHolder.CarryTo(GetSlotPosition(BlueSlot));
        if (_yellowHolder.CapturedBall != null) _yellowHolder.CarryTo(GetSlotPosition(YellowSlot));
    }

    /// <summary>
    /// Place of a ball on the rotor. The balls get closer to the center during the fusion.
    /// </summary>
    private Vector3 GetSlotPosition(float slotAngle)
    {
        float radius = _orbitRadius * (1f - Fusion);
        return transform.position + transform.rotation * Quaternion.Euler(0f, 0f, _angle + slotAngle) * Vector3.right * radius;
    }

    #endregion
}
