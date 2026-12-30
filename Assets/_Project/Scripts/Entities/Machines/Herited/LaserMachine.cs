using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Burns balls to make a beam of their color, which heats the Sun. The mirrors bend it.
/// It keeps the color of its first ball until it is empty.
/// Its power depends on the color, and gets weaker with the length of the beam. Energy only keeps it on.
/// </summary>
public class LaserMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField]
    [Tooltip("The balls it burns.")]
    private BallDataSO[] _ballData;
    [SerializeField]
    [Tooltip("Power of each color, in the same order.")]
    private float[] _powers;
    [SerializeField] private int _maxBalls = 6;
    [SerializeField]
    [Tooltip("Time to burn one ball, in seconds.")]
    private float _burnDuration = 5f;

    [Header("Beam")]
    [SerializeField] private float _range = 45f;
    [SerializeField]
    [Tooltip("The power at no distance, for a color of power 1.")]
    private float _nearPower = 1.6f;
    [SerializeField]
    [Tooltip("Power lost for each unit of the beam.")]
    private float _distanceLoss = 0.035f;
    [SerializeField]
    [Tooltip("The part of the power never gets under or over these.")]
    private Vector2 _powerLimits = new Vector2(0.3f, 1.25f);
    [SerializeField]
    [Tooltip("The player turns it with small steps, in degrees. It also stops on a Sun or on a mirror.")]
    private float _turnStep = 5f;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 1f;
    [SerializeField]
    [Tooltip("Energy taken by each tick.")]
    private float _consumptionPerAction = 0.2f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The quad that draws the machine.")]
    private MeshRenderer _screen;
    [SerializeField]
    [Tooltip("One quad for each straight part of the beam.")]
    private MeshRenderer[] _beamParts;

    // Place of the tank and of the tip, with the scale of the screen: 1.55 times the numbers of Laser.shader
    private const float TankPlace = 1.705f;

    private const float BeamStart = 4.3f;
    private const float BeamHalfWidth = 2f;
    private const float EndFade = 5f;

    private const float TurnDuration = 0.08f;
    private const float FadeSpeed = 6f;
    private const float AimBrightness = 0.35f;
    private const float TitleBrightness = 0.3f;
    private const float MaxPower = 5f;
    private const float LookMargin = 2f;
    private static readonly Color EmptyColor = new Color(0.4f, 0.4f, 0.45f);

    private static readonly int BallColorId = Shader.PropertyToID("_BallColor");
    private static readonly int CountId = Shader.PropertyToID("_Count");
    private static readonly int FireId = Shader.PropertyToID("_Fire");
    private static readonly int EnergyId = Shader.PropertyToID("_Energy");
    private static readonly int IsFedId = Shader.PropertyToID("_IsFed");
    private static readonly int ShapeId = Shader.PropertyToID("_Shape");
    private static readonly int FadeId = Shader.PropertyToID("_Fade");

    private static readonly List<LaserMachine> _all = new List<LaserMachine>();

    // Reused by the search of the angles where it stops
    private static readonly List<float> _stops = new List<float>();

    /// <summary>
    /// A mirror on the way of the beam.
    /// </summary>
    private struct Bounce
    {
        public MirrorMachine Mirror;
        public Vector2 Direction; // Of the beam before the mirror
        public float LengthLeft;
    }

    private readonly List<BeamSegment> _path = new List<BeamSegment>();
    private readonly List<Bounce> _bounces = new List<Bounce>();
    private MaterialPropertyBlock _properties;
    private BallDataSO _data; // Null when it is empty
    private float _burnt; // Part of the current ball, from 0 to 1
    private float _length;
    private float _fire;
    private float _aim; // Angle asked by the player
    private bool _isAsleep;

    /// <summary>
    /// Every laser of the game.
    /// </summary>
    public static IReadOnlyList<LaserMachine> All => _all;

    /// <summary>
    /// The Sun that the beam heats, null without one.
    /// </summary>
    public SunMachine Target { get; private set; }

    /// <summary>
    /// Power that the beam gives to its target, 0 when the tank is empty.
    /// </summary>
    public float Power => _data == null ? 0f : _powers[System.Array.IndexOf(_ballData, _data)] * GetDistanceFactor(_length);

    /// <summary>
    /// Balls in the tank.
    /// </summary>
    public int StoredBalls { get; private set; }

    /// <summary>
    /// The color in the tank, null when it is empty.
    /// </summary>
    public BallDataSO StoredData => _data;

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;
    public override Vector3 CapturePosition => transform.TransformPoint(new Vector3(-TankPlace, 0f, 0f));

    /// <summary>
    /// The network is plugged on the tank, not on the barrel.
    /// </summary>
    public override Vector2 Position => CapturePosition;

    private bool IsFiring => !_isAsleep && _isRunning && !IsBeingDragged && !IsAttracted && StoredBalls > 0 && CurrentEnergy >= _consumptionPerAction - 0.001f;

    protected override void Awake()
    {
        base.Awake();
        _properties = new MaterialPropertyBlock();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _all.Add(this);
    }

    protected override void OnDisable()
    {
        _all.Remove(this);
        Target = null;
        base.OnDisable();
    }

    /// <summary>
    /// Fills the tank. For the load of a save.
    /// </summary>
    public void Fill(BallDataSO data, int count)
    {
        bool isKnown = System.Array.IndexOf(_ballData, data) >= 0;
        _data = isKnown && count > 0 ? data : null;
        StoredBalls = _data != null ? Mathf.Min(count, _maxBalls) : 0;
    }

    /// <summary>
    /// Goes out because its Sun is melting or being eaten, and keeps its balls. It fires again once this is over.
    /// </summary>
    public void Sleep()
    {
        _isAsleep = true;
    }

    private float GetDistanceFactor(float length)
    {
        return Mathf.Clamp(_nearPower - length * _distanceLoss, _powerLimits.x, _powerLimits.y);
    }

    #region Balls

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || IsAttracted || !_isRunning || partId != "CENTER" || StoredBalls >= _maxBalls) return;
        if (!collider.gameObject.TryGetComponent(out BallEntity ball) || _captureHandler.CapturedBall != null) return;
        if (_data != null ? ball.Data != _data : System.Array.IndexOf(_ballData, ball.Data) < 0) return;
        if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return;

        _captureHandler.Capture(ball, CapturePosition, Swallow);
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    private void Swallow()
    {
        BallEntity ball = _captureHandler.CapturedBall;
        if (ball == null) return;

        _data = ball.Data;
        StoredBalls++;
        BallPoolManager.Instance.ReleaseBall(ball); // The holder lets it go by itself
    }

    private void Burn()
    {
        _burnt += Time.deltaTime / _burnDuration;
        if (_burnt < 1f) return;

        _burnt = 0f;
        StoredBalls--;
        if (StoredBalls == 0 && _captureHandler.CapturedBall == null) _data = null;
    }

    protected override void OnTickExecuted()
    {
        if (IsFiring) CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
    }

    #endregion

    #region Beam

    private void Update()
    {
        if (_isAsleep && Pulsar.Current == null && Quasar.Current == null) _isAsleep = false;

        // Asleep, the beam fades where it was: there is no Sun anymore to stop it
        if (!_isAsleep) FindPath();
        bool isFiring = IsFiring;
        if (!isFiring) Target = null;
        else Burn();

        float fire = isFiring ? 1f : 0f;
        _fire = Mathf.Lerp(_fire, fire, 1f - Mathf.Exp(-FadeSpeed * Time.deltaTime));
        if (_fire < 0.01f && fire == 0f) _fire = 0f;
        ShowBeam();
        if (IsOnScreen) ShowScreen();
    }

    /// <summary>
    /// Follows the beam from mirror to mirror, to a Sun, a wall or its end.
    /// </summary>
    private void FindPath()
    {
        _path.Clear();
        _bounces.Clear();
        Target = null;
        Vector2 direction = transform.right;
        Vector2 place = (Vector2)transform.position + direction * BeamStart;
        _length = 0f;
        MirrorMachine mirror = null;
        for (int i = 0; i < _beamParts.Length; i++)
        {
            SunMachine sun = SunMachine.FindFirst(place, direction, _range - _length, out float length);
            mirror = MirrorMachine.FindFirst(place, direction, length, mirror, out length);
            float visibleLength = BeaconMachine.CutByWalls(place, direction, length);
            _path.Add(new BeamSegment { Start = place, End = place + direction * visibleLength, Distance = _length });
            _length += visibleLength;
            if (visibleLength < length) return;
            if (mirror == null)
            {
                Target = sun;
                return;
            }

            place += direction * length;
            _bounces.Add(new Bounce { Mirror = mirror, Direction = direction, LengthLeft = _range - _length });
            direction = Vector2.Reflect(direction, mirror.Normal);
        }
    }

    /// <summary>
    /// Goes to the next step, or to a Sun or a mirror if there is one before it.
    /// </summary>
    public override void OnDragRotate(float scrollDelta)
    {
        if (Mathf.Approximately(scrollDelta, 0f)) return;

        Vector2 position = transform.position;
        _stops.Clear();
        foreach (Vector2 target in FindTargets(position, _range, null)) _stops.Add(Vector2.SignedAngle(Vector2.right, target - position));

        _aim = AimSteps.GetNext(_aim, Mathf.Sign(scrollDelta), _turnStep, _stops, 360f);
        DOTween.Kill(transform);
        transform.DORotate(new Vector3(0f, 0f, _aim), TurnDuration).SetTarget(transform);
    }

    public override bool OnDragStart()
    {
        _aim = transform.eulerAngles.z;
        return base.OnDragStart();
    }

    /// <summary>
    /// Finds the angles of a mirror that send the beams on it to a Sun or to another mirror.
    /// </summary>
    public static void FindMirrorStops(MirrorMachine mirror, List<float> stops)
    {
        Vector2 center = mirror.transform.position;
        foreach (LaserMachine laser in _all)
        {
            laser.FindPath();
            foreach (Bounce bounce in laser._bounces)
            {
                if (bounce.Mirror != mirror) continue;

                foreach (Vector2 target in FindTargets(center, bounce.LengthLeft, mirror))
                {
                    // The normal is halfway between the way in, seen backwards, and the way out
                    Vector2 normal = (target - center).normalized - bounce.Direction;
                    if (normal != Vector2.zero) stops.Add(Vector2.SignedAngle(Vector2.up, normal));
                }
            }
        }
    }

    private static IEnumerable<Vector2> FindTargets(Vector2 start, float length, MirrorMachine ignored)
    {
        foreach (SunMachine sun in SunMachine.All)
        {
            if (Vector2.Distance(sun.transform.position, start) <= length + sun.Radius) yield return sun.transform.position;
        }
        foreach (MirrorMachine mirror in MirrorMachine.All)
        {
            if (mirror != ignored && Vector2.Distance(mirror.transform.position, start) <= length) yield return mirror.transform.position;
        }
    }

    #endregion

    #region Visuals

    private Color ShownColor => _data != null ? _data.color : EmptyColor;

    private void ShowBeam()
    {
        // A pale beam helps to aim
        float brightness = IsBeingDragged ? AimBrightness : _fire;
        if (MegaStructureTitle.IsShown) brightness *= TitleBrightness;

        float strength = _data != null ? Mathf.Lerp(0.6f, 1.9f, Power / MaxPower) : 0.7f;
        for (int i = 0; i < _beamParts.Length; i++)
        {
            MeshRenderer part = _beamParts[i];
            part.enabled = brightness > 0f && i < _path.Count && IsInView(_path[i]);
            if (!part.enabled) continue;

            BeamSegment segment = _path[i];
            Vector2 way = segment.End - segment.Start;
            float length = way.magnitude;
            part.transform.SetPositionAndRotation((segment.Start + segment.End) * 0.5f, Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg));
            part.transform.localScale = new Vector3(length, BeamHalfWidth * 2f, 1f);

            bool isLost = i == _path.Count - 1 && Target == null && _length >= _range - 0.01f;
            _properties.Clear();
            _properties.SetVector(BallColorId, ShownColor);
            _properties.SetVector(ShapeId, new Vector4(length, BeamHalfWidth, strength, segment.Distance));
            _properties.SetVector(FadeId, new Vector4(brightness, isLost ? EndFade : 0f, 0f, 0f));
            part.SetPropertyBlock(_properties);
        }

        if (brightness <= 0f) return;
        foreach (Bounce bounce in _bounces) bounce.Mirror.LightUp(ShownColor);
    }

    private static bool IsInView(BeamSegment segment)
    {
        return CameraController.IsInView((segment.Start + segment.End) * 0.5f, Vector2.Distance(segment.Start, segment.End) * 0.5f + LookMargin);
    }

    private void ShowScreen()
    {
        _properties.Clear();
        _properties.SetVector(BallColorId, ShownColor);
        _properties.SetFloat(CountId, StoredBalls);
        _properties.SetFloat(FireId, _fire);
        _properties.SetFloat(EnergyId, Mathf.Clamp01(ShownEnergy / _maxStorage));
        _properties.SetFloat(IsFedId, LastTransfer > EnergyNetwork.Tolerance || CurrentEnergy >= MaxStorage - 0.001f ? 1f : 0f);
        _screen.SetPropertyBlock(_properties);
    }

    #endregion
}
