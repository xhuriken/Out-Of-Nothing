using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Smashes a red ball into a yellow or a blue one. Yellow gives an orange ball, blue gives a purple one. It leaves on the side of the arrow.
/// It needs a green ball in its center to run. The balls can come in any order: the first ones wait inside.
/// The two balls turn in opposite ways on the ring, faster and faster, until they crash.
/// The green ball wears out after some fusions.
/// A ball that has nothing to do there takes a free place on the ring: the crash gives a BallShit.
/// </summary>
public class AcceleratorMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _yellowBallData;
    [SerializeField] private BallDataSO _greenBallData;
    [SerializeField] private BallDataSO _orangeBallData;
    [SerializeField] private BallDataSO _blueBallData;
    [SerializeField] private BallDataSO _purpleBallData;
    [SerializeField]
    [Tooltip("What comes out when a ball is not the right one.")]
    private BallDataSO _ballShitData;

    [Header("Holders")]
    [SerializeField] private BallCaptureHandler _motorHolder;
    [SerializeField] private BallCaptureHandler _redHolder;
    [SerializeField]
    [Tooltip("Holds the yellow or the blue ball.")]
    private BallCaptureHandler _partnerHolder;

    [Header("Accelerator Settings")]
    [SerializeField]
    [Tooltip("Number of fusions before the green ball is used up.")]
    private int _motorLifetime = 10;
    [SerializeField]
    [Tooltip("Speed towards the machine a yellow ball needs to enter. A slower one is a cable: it stays outside.")]
    private float _minYellowSpeed = 1.5f;
    [SerializeField] private float _accelerationDuration = 1.8f;
    [SerializeField] private float _inputTransferSpeed = 1f;
    [SerializeField] private float _consumptionPerAction = 40f;

    [Header("Output")]
    [SerializeField] private float _ejectionForce = 14f;

    [Header("Visuals")]
    [SerializeField] private Disc _energyRenderer;
    [SerializeField]
    [Tooltip("Place of the green ball. Its arc shows the fusions left.")]
    private Disc _motorGauge;
    [SerializeField]
    [Tooltip("The ring the balls turn on.")]
    private Disc _rail;
    [SerializeField] private Disc _redTrail;
    [SerializeField] private Disc _partnerTrail;
    [SerializeField]
    [Tooltip("Magnets around the ring, in the order of their angle. They light up when a ball passes.")]
    private Disc[] _magnets;
    [SerializeField]
    [Tooltip("Rings around the place of the crash.")]
    private Transform _detector;
    [SerializeField]
    [Tooltip("Curved lines that fly away from the crash, like the particles of a real one.")]
    private Disc[] _tracks;

    private const float RingRadius = 1f;

    // The balls wait at the top and at the bottom. After three turns and a quarter they crash in front of the arrow
    private const float SlotAngle = 90f;
    private const float TotalAngle = 1170f;

    // The capture still moves the new ball during its first 0.4 second: it must not leave before
    private const float GrowDuration = 0.45f;

    // Without energy at all, the balls still move a little
    private const float MinEfficiency = 0.1f;

    // The green ball turns on a small circle: the machine is alive
    private const float MotorRadius = 0.05f;
    private const float MotorSpin = 240f;

    private const float DashSpeed = 0.5f;
    private const float RailAlpha = 0.25f;
    private const float TrailAlpha = 0.55f;
    private const float TrailTime = 0.08f;
    private const float MaxTrailAngle = 170f;
    private const float CrashWave = 1.4f;
    private const float WornOutWave = 0.7f;

    // The balls get as small as particles
    private const float ParticleScale = 0.5f;

    // The magnets near a ball light up. While the machine waits, a soft light goes around
    private const float MagnetReach = 45f;
    private const float WaitingLight = 0.35f;
    private const float WaitingSpin = 120f;

    private const float TrackDuration = 0.7f;
    private const float TrackLength = 2.4f;
    private const float MinTrackRadius = 0.5f;
    private const float MaxTrackRadius = 2f;
    private const float DetectorPunch = 0.5f;
    private const float DetectorPunchDuration = 0.4f;

    private bool _isAccelerating;
    private float _progress;
    private float _progressSpeed;
    private float _redSide = 1f; // 1 if the red ball waits at the top, -1 at the bottom
    private float _motorAngle;
    private float _dashOffset;
    private Color _gaugeColor;
    private Color _railColor;
    private Color _magnetColor;

    // The tracks of the last crash. A track is an arc: its curve goes to one side or to the other
    private float _crashTime = float.NegativeInfinity;
    private float[] _trackStarts;
    private float[] _trackTurns;

    // The new ball on its way out. The red holder keeps it until it leaves
    private BallEntity _output;

    // What the balls inside give, and what the last ones gave
    private BallDataSO _result;
    private Color _partnerColor;

    private bool HasMotor => _motorHolder.CapturedBall != null;
    private bool IsEjecting => _output != null && _redHolder.CapturedBall == _output;

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    /// <summary>
    /// Fusions already made by the green ball. It stays in the machine when the ball leaves: taking the ball out does not repair it.
    /// </summary>
    public int MotorUses { get; set; }

    public int MotorLifetime => _motorLifetime;

    protected override void Awake()
    {
        base.Awake();
        _captureHandler = _motorHolder;
        _gaugeColor = _energyRenderer.Color;
        _result = _orangeBallData;
        _railColor = _rail.Color;
        _magnetColor = _magnets[0].Color;
        _trackStarts = new float[_tracks.Length];
        _trackTurns = new float[_tracks.Length];
    }

    /// <summary>
    /// Gives all the balls back to the pool.
    /// </summary>
    protected override void OnDisable()
    {
        _isAccelerating = false;
        _detector.DOKill();
        _detector.localScale = Vector3.one;
        if (BallPoolManager.Instance != null)
        {
            if (_redHolder.CapturedBall != null) BallPoolManager.Instance.ReleaseBall(_redHolder.CapturedBall);
            if (_partnerHolder.CapturedBall != null) BallPoolManager.Instance.ReleaseBall(_partnerHolder.CapturedBall);
        }
        base.OnDisable();
    }

    /// <summary>
    /// Lets all the balls go, even in the middle of the acceleration.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        _redHolder.ReleaseCapturedBall();
        ReleasePartner();
        _isAccelerating = false;
        base.ReleaseCapturedBall();
    }

    private void ReleasePartner()
    {
        // A yellow ball is a cable again
        BallEntity partner = _partnerHolder.CapturedBall;
        if (partner != null && partner.Behavior is YellowBallBehavior yellow) EnergyManager.Instance?.RegisterNode(yellow);
        _partnerHolder.ReleaseCapturedBall();
    }

    public override bool OnDragStart()
    {
        if (_isAccelerating || IsEjecting) return false;
        return base.OnDragStart();
    }

    #region Input

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || IsAttracted || !_isRunning) return;
        if (partId != "CENTER" || !collider.gameObject.TryGetComponent(out BallEntity ball)) return;

        if (ball.Data == _greenBallData) _motorHolder.Capture(ball, transform.position);
        else TakeInput(ball);
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// Takes a ball to its place on the ring. A second ball of the same color finds its place taken: it bounces on the machine.
    /// </summary>
    private void TakeInput(BallEntity ball)
    {
        bool isRed = ball.Data == _redBallData;
        bool isYellow = ball.Data == _yellowBallData;
        bool isPartner = ball.Data == _blueBallData || (isYellow && IsThrownAtMachine(ball));
        if (!isRed && !isPartner && !IsWrong(ball)) return;

        // A wrong ball takes any free place
        bool takesRedPlace = isRed || (!isPartner && _partnerHolder.CapturedBall != null);

        // The first ball waits on its own side, the other one takes the place in front of it
        if (_redHolder.CapturedBall == null && _partnerHolder.CapturedBall == null)
        {
            bool isAtTop = transform.InverseTransformPoint(ball.Passport.TruePosition).y >= 0f;
            _redSide = isAtTop == takesRedPlace ? 1f : -1f;
        }

        if (takesRedPlace)
        {
            _redHolder.Capture(ball, GetRingPosition(_redSide));
        }
        else if (_partnerHolder.Capture(ball, GetRingPosition(-_redSide)))
        {
            _partnerColor = ball.Data.color;

            // Inside the machine, a yellow ball is an ingredient: it stops being a cable
            if (isYellow) EnergyManager.Instance?.UnregisterNode((YellowBallBehavior)ball.Behavior);
        }
    }

    /// <summary>
    /// Tells if a ball is not an ingredient. The orange and the purple balls come from here: they do not go back in.
    /// </summary>
    private bool IsWrong(BallEntity ball)
    {
        bool isKnown = ball.Data == _yellowBallData || ball.Data == _greenBallData || ball.Data == _orangeBallData || ball.Data == _purpleBallData;
        return !isKnown && CanSpoil(ball);
    }

    private BallDataSO FindResult()
    {
        if (_redHolder.CapturedBall.Data != _redBallData) return _ballShitData;

        BallDataSO partner = _partnerHolder.CapturedBall.Data;
        if (partner == _yellowBallData) return _orangeBallData;
        return partner == _blueBallData ? _purpleBallData : _ballShitData;
    }

    /// <summary>
    /// Tells a yellow ball sent to the machine from a cable that rests next to it.
    /// </summary>
    private bool IsThrownAtMachine(BallEntity ball)
    {
        // Only a ball that a save puts back in its place can be this close
        Vector2 toCenter = (Vector2)transform.position - ball.Passport.TruePosition;
        if (toCenter.magnitude < _physicalRadius) return true;

        return Vector2.Dot(ball.Passport.TrueVelocity, toCenter.normalized) >= _minYellowSpeed;
    }

    #endregion

    #region Fusion

    protected override void OnTickExecuted()
    {
        if (_isAccelerating || IsEjecting || !IsReady(_motorHolder) || !IsReady(_redHolder) || !IsReady(_partnerHolder)) return;
        if (CurrentEnergy < _consumptionPerAction - 0.001f) return;

        // The energy is paid: the need to fill the machine again must not slow this fusion down
        _progressSpeed = Mathf.Max(NetworkEfficiency, MinEfficiency) / _accelerationDuration;
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
        _result = FindResult();
        _isAccelerating = true;
        _progress = 0f;
    }

    private static bool IsReady(BallCaptureHandler holder) => holder.CapturedBall != null && !holder.IsCentering;

    private void Accelerate(float deltaTime)
    {
        // One of the balls left the game: the others wait again
        if (!HasMotor || _redHolder.CapturedBall == null || _partnerHolder.CapturedBall == null)
        {
            _isAccelerating = false;
            if (_redHolder.CapturedBall != null) _redHolder.CapturedBall.transform.localScale = Vector3.one;
            if (_partnerHolder.CapturedBall != null) _partnerHolder.CapturedBall.transform.localScale = Vector3.one;
            return;
        }

        _progress += deltaTime * _progressSpeed;
        Vector3 scale = Vector3.one * Mathf.Lerp(1f, ParticleScale, _progress * 2f);
        _redHolder.CapturedBall.transform.localScale = scale;
        _partnerHolder.CapturedBall.transform.localScale = scale;
        if (_progress < 1f) return;

        _isAccelerating = false;
        Fuse(_redHolder.CapturedBall, _partnerHolder.CapturedBall, transform.position + transform.right * RingRadius);
        WearMotor();
    }

    /// <summary>
    /// Replaces the two balls by a new one, which grows where they met and leaves on the side of the arrow.
    /// </summary>
    private void Fuse(BallEntity red, BallEntity partner, Vector2 place)
    {
        Shockwaves.Emit(place, CrashWave, _result.color);
        ElectricBursts.Emit(place, red.ColliderRadius, 1f);
        if (ShowsMotion) ShowCrash();

        // The holders let the balls go by themselves
        BallPoolManager.Instance.ReleaseBall(red);
        BallPoolManager.Instance.ReleaseBall(partner);

        BallEntity output = BallPoolManager.Instance.SpawnBall(_result, place);
        if (output == null) return;

        _output = output;
        _redHolder.Capture(output, place);
        output.transform.localScale = Vector3.zero;
        output.transform.DOScale(Vector3.one, GrowDuration).SetEase(Ease.OutBack).SetTarget(output).OnComplete(() =>
        {
            _redHolder.EntryDirection = -transform.right;
            _redHolder.EjectCapturedBall(_ejectionForce);
            _output = null;
        });
    }

    private void WearMotor()
    {
        MotorUses++;
        if (MotorUses < _motorLifetime) return;

        MotorUses = 0;
        Shockwaves.Emit(transform.position, WornOutWave, _greenBallData.color);
        BallPoolManager.Instance.ReleaseBall(_motorHolder.CapturedBall);
    }

    #endregion

    #region Visuals

    private void Update()
    {
        if (!_isRunning || !IsOnScreen) return;

        bool hasMotor = HasMotor;
        float left = 1f - (float)MotorUses / _motorLifetime;
        _motorGauge.Color = hasMotor ? _greenBallData.color : new Color(0.5f, 0.5f, 0.5f, 0.5f);
        ShowArc(_motorGauge, 90f - 360f * (hasMotor ? left : 1f), 90f);

        UpdateGauge();
        ShowAcceleration();
        ShowMagnets();
        ShowTracks();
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
    /// The ring lights up, and each ball leaves an arc of light that gets longer with its speed.
    /// </summary>
    private void ShowAcceleration()
    {
        float heat = _isAccelerating ? _progress * _progress : 0f;
        Color rail = Color.Lerp(_railColor, Color.white, heat);
        rail.a = Mathf.Lerp(RailAlpha, 1f, heat);
        _rail.Color = rail;

        _redTrail.gameObject.SetActive(_isAccelerating);
        _partnerTrail.gameObject.SetActive(_isAccelerating);
        if (!_isAccelerating) return;

        // Speed of the balls in degrees per second: how fast the angle of GetRingAngle changes
        float speed = 3f * TotalAngle * _progress * _progress * _progressSpeed;
        float length = Mathf.Min(speed * TrailTime, MaxTrailAngle);
        ShowTrail(_redTrail, _redBallData.color, _redSide, length);
        ShowTrail(_partnerTrail, _partnerColor, -_redSide, length);
    }

    private void ShowMagnets()
    {
        float waitingAngle = Time.time * WaitingSpin;
        for (int i = 0; i < _magnets.Length; i++)
        {
            float angle = (_magnets[i].AngRadiansStart + _magnets[i].AngRadiansEnd) * 0.5f * Mathf.Rad2Deg;
            Color color = _magnetColor;
            if (_isAccelerating)
            {
                color = Color.Lerp(color, _result.color, _progress * _progress);
                color = Color.Lerp(color, _redBallData.color, GetNearness(angle, GetRingAngle(_redSide)));
                color = Color.Lerp(color, _partnerColor, GetNearness(angle, GetRingAngle(-_redSide)));
            }
            else if (HasMotor)
            {
                color = Color.Lerp(color, _greenBallData.color, WaitingLight * GetNearness(angle, waitingAngle));
            }
            _magnets[i].Color = color;
        }
    }

    private static float GetNearness(float angle, float ballAngle)
    {
        return 1f - Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(angle, ballAngle)) / MagnetReach);
    }

    /// <summary>
    /// Draws new tracks, all around the place of the crash.
    /// </summary>
    private void ShowCrash()
    {
        _detector.DOKill();
        _detector.localScale = Vector3.one;
        _detector.DOPunchScale(Vector3.one * DetectorPunch, DetectorPunchDuration, 5);

        _crashTime = Time.time;
        for (int i = 0; i < _tracks.Length; i++)
        {
            float direction = 360f * (i + Random.value) / _tracks.Length;
            float radius = Random.Range(MinTrackRadius, MaxTrackRadius);
            float turn = Random.value < 0.5f ? 1f : -1f;

            // The arc passes through the crash: its center is on the side of the track
            Vector3 toCenter = Quaternion.Euler(0f, 0f, direction + 90f * turn) * Vector3.right;
            _tracks[i].transform.localPosition = Vector3.right * RingRadius + toCenter * radius;
            _tracks[i].Radius = radius;
            _trackStarts[i] = direction - 90f * turn;
            _trackTurns[i] = turn;
        }
    }

    /// <summary>
    /// The tracks fly away fast, then slow down while their tail catches up.
    /// </summary>
    private void ShowTracks()
    {
        float age = (Time.time - _crashTime) / TrackDuration;
        bool isShown = age < 1f;
        for (int i = 0; i < _tracks.Length; i++)
        {
            _tracks[i].gameObject.SetActive(isShown);
            if (!isShown) continue;

            float head = 1f - (1f - age) * (1f - age) * (1f - age);
            float degreesPerUnit = Mathf.Rad2Deg / _tracks[i].Radius;
            float start = _trackStarts[i] + _trackTurns[i] * TrackLength * age * age * degreesPerUnit;
            float end = _trackStarts[i] + _trackTurns[i] * TrackLength * head * degreesPerUnit;
            ShowArc(_tracks[i], Mathf.Min(start, end), Mathf.Max(start, end));

            Color color = i % 3 == 0 ? Color.white : i % 3 == 1 ? _result.color : _redBallData.color;
            color.a = 1f - age * age;
            _tracks[i].Color = color;
        }
    }

    private void ShowTrail(Disc trail, Color color, float side, float length)
    {
        color.a = TrailAlpha;
        trail.Color = color;

        // A ball from the top turns clockwise: its trail is on the other way
        float head = GetRingAngle(side);
        float tail = head + side * length;
        ShowArc(trail, Mathf.Min(head, tail), Mathf.Max(head, tail));
    }

    private static void ShowArc(Disc disc, float start, float end)
    {
        disc.AngRadiansStart = start * Mathf.Deg2Rad;
        disc.AngRadiansEnd = end * Mathf.Deg2Rad;
    }

    /// <summary>
    /// Moves the balls. Comes after the balls, which can move by themselves.
    /// </summary>
    private void LateUpdate()
    {
        if (_isAccelerating) Accelerate(Time.deltaTime);

        if (HasMotor)
        {
            _motorAngle = (_motorAngle + MotorSpin * (_isAccelerating ? 1f + 3f * _progress : 1f) * Time.deltaTime) % 360f;
            _motorHolder.CarryTo(transform.position + Quaternion.Euler(0f, 0f, _motorAngle) * Vector3.right * MotorRadius);
        }
        if (_redHolder.CapturedBall != null && !IsEjecting) _redHolder.CarryTo(GetRingPosition(_redSide));
        if (_partnerHolder.CapturedBall != null) _partnerHolder.CarryTo(GetRingPosition(-_redSide));
    }

    /// <summary>
    /// Angle of a ball on the ring, in degrees from the arrow. The two balls turn in opposite ways, and always meet in front of it.
    /// </summary>
    /// <param name="side">1 for the ball that starts at the top, -1 for the other one.</param>
    private float GetRingAngle(float side)
    {
        float turned = _isAccelerating ? TotalAngle * _progress * _progress * _progress : 0f;
        return side * (SlotAngle - turned);
    }

    private Vector3 GetRingPosition(float side)
    {
        return transform.position + transform.rotation * Quaternion.Euler(0f, 0f, GetRingAngle(side)) * Vector3.right * RingRadius;
    }

    #endregion
}
