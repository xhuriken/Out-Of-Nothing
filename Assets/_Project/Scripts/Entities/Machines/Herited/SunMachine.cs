using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

/// <summary>
/// THE SUN, the first mega structure. The fusion machine makes its cold body, which the player can still move.
/// The lasers heat it, with any colors. The power depends on the balls they burn and on their distance.
/// Lit, it does not move anymore. With too little power it dies slowly, and is a cold body again. With too much, it turns blue, then blows up everything around.
/// Lit, it burns the balls that touch it, for no points, and slowly pulls the ones right next to it.
/// A ball that stays close without touching it catches fire little by little, and becomes a fire ball.
/// Lit and too close to the black hole, it is eaten: see Quasar. Too close to another lit Sun, they melt together: see Pulsar.
/// The game never shows the right power: the player reads it on the Sun. It is a little different for each Sun.
/// </summary>
public class SunMachine : MachineEntity
{
    [Header("Power")]
    [SerializeField]
    [Tooltip("The least power that keeps it alive.")]
    private float _minPower = 16f;
    [SerializeField]
    [Tooltip("The power above the least one that it can take before it overheats.")]
    private float _powerRange = 8f;
    [SerializeField]
    [Tooltip("The least power of a Sun can be this far from the one above, on both sides.")]
    private float _powerVariation = 2f;

    [Header("Heat, from 0 to 100")]
    [SerializeField] private float _ignitionHeat = 22f;
    [SerializeField]
    [Tooltip("Heat with the least power, then just before it overheats.")]
    private Vector2 _stableHeat = new Vector2(50f, 72f);
    [SerializeField]
    [Tooltip("Heat it gets each second to reach its stable heat.")]
    private float _heatingSpeed = 4f;
    [SerializeField]
    [Tooltip("Heat it gets each second when it overheats, then for each point of power that is too much.")]
    private Vector2 _overheatSpeed = new Vector2(1.2f, 0.8f);
    [SerializeField]
    [Tooltip("Heat it loses each second when it dies, then for each missing point of power.")]
    private Vector2 _coolingSpeed = new Vector2(0.6f, 0.12f);

    [Header("Size")]
    [SerializeField]
    [Tooltip("Radius of the cold body, then of the hottest Sun.")]
    private Vector2 _radius = new Vector2(1f, 2.8f);
    [SerializeField]
    [Tooltip("Everything in this radius is destroyed when it blows up, except the First Ball, the black hole and the shop.")]
    private float _blastRadius = 14f;

    [Header("Balls")]
    [SerializeField]
    [Tooltip("How far from its edge a lit Sun pulls the balls.")]
    private float _pullReach = 3f;
    [SerializeField]
    [Tooltip("Strength of the pull at its edge. A ball gets about a third of it as speed: keep it slow.")]
    private float _pullStrength = 3f;

    [Header("Fire balls")]
    [SerializeField] private BallDataSO _fireBallData;
    [SerializeField]
    [Tooltip("A ball this close to its edge gets hot.")]
    private float _cookReach = 1.6f;
    [SerializeField]
    [Tooltip("Time a ball needs to become a fire ball, in seconds. Half of it just before the Sun blows up.")]
    private float _cookDuration = 15f;
    [SerializeField]
    [Tooltip("Balls it can heat at the same time.")]
    private int _maxCookings = 12;
    [SerializeField]
    [Tooltip("Flames over a ball that gets hot.")]
    private FireLook _flamePrefab;

    [Header("Fusion")]
    [SerializeField]
    [Tooltip("Two lit Suns melt together when their edges are closer than that.")]
    private float _fusionReach = 3.5f;
    [SerializeField] private Pulsar _pulsarPrefab;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The quad that draws the Sun.")]
    private MeshRenderer _renderer;
    [SerializeField]
    [Tooltip("The ground makes its rays, like around the black hole.")]
    private GroundWeight _rays;
    [SerializeField] private SunScreen _screenPrefab;

    /// <summary>
    /// A ball that gets hot next to the Sun.
    /// </summary>
    private class Cooking
    {
        public BallEntity Ball;
        public FireLook Flame;
        public float Time;
        public bool IsClose;
    }

    private const string Title = "THE SUN";
    private const float MaxHeat = 100f;
    private const float HoleSearchInterval = 1f;

    // A ball this close touches it
    private const float TouchMargin = 0.08f;
    private const float BurnDuration = 0.18f;
    private const float BurnPulse = 0.2f;
    private const float FireWave = 1.2f;
    private static readonly Color FireColor = new Color(1f, 0.45f, 0.04f);

    // A cold body looks this hot just before its ignition: the player sees how close he is
    private const float ColdLook = 0.36f;

    // The circle of danger appears from this heat, then the Sun trembles
    private const float DangerHeat = 76f;

    // The sequences, in seconds
    private const float ChargeDuration = 2f;
    private const float SilenceDuration = 0.5f;
    private const float IgnitionDuration = 5f;
    private const float TitleDelay = 1.5f;
    private const float CollapseDuration = 0.9f;

    // Time before the blast of another Sun sets this one off: right next to it, then what the distance adds
    private const float ChainDelay = 0.25f;
    private const float ChainTravel = 0.55f;
    private const float GlowDuration = 2.6f;

    // A new body is white, then it shows this heat and gets cold
    private const float BirthHeat = 0.64f;
    private const float FlashDuration = 0.75f;

    // Parts of the radius: the quad leaves room for the black band, and the rays go farther with the heat
    private const float QuadMargin = 0.3f;
    private const float RaysLength = 1.9f;
    private const float RaysMargin = 1.5f;
    private const float RaysFade = 0.85f;
    private const float IgnitionRays = 16f;

    private static readonly int HeatId = Shader.PropertyToID("_Heat");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int ReachId = Shader.PropertyToID("_Reach");
    private static readonly int WhiteId = Shader.PropertyToID("_White");

    private static readonly List<SunMachine> _all = new List<SunMachine>();
    private readonly List<Cooking> _cookings = new List<Cooking>();

    private MaterialPropertyBlock _properties;
    private CircleCollider2D _collider;
    private SunScreen _screen;
    private bool _isInSequence;
    private bool _isLit;
    private float _charge;
    private float _dark;
    private float _ignitionTime = -1f;
    private float _collapse;
    private float _pulse; // The title hits it
    private BlackHole _hole;
    private float _nextHoleSearch;
    private bool _isEaten;
    private float _glow; // 1 for a body that just left the fusion machine
    private float _flash; // It is white when it appears
    private bool _isDoomed; // Nothing can stop its explosion

    /// <summary>
    /// Every Sun of the game.
    /// </summary>
    public static IReadOnlyList<SunMachine> All => _all;

    /// <summary>
    /// Raised when a Sun blows up.
    /// </summary>
    public static event System.Action Exploded;

    /// <summary>
    /// True once the player saw the title. It only shows the first time.
    /// </summary>
    public static bool HasShownTitle { get; set; }

    /// <summary>
    /// Its heat, from 0 to 100. Saved as the energy of the machine.
    /// </summary>
    public float Heat
    {
        get => CurrentEnergy;
        set => CurrentEnergy = Mathf.Clamp(value, 0f, MaxHeat);
    }

    /// <summary>
    /// True from its ignition to its death.
    /// </summary>
    public bool IsLit
    {
        get => _isLit;
        set => _isLit = value;
    }

    /// <summary>
    /// What this Sun adds to the least power.
    /// </summary>
    public float PowerOffset { get; set; }

    /// <summary>
    /// The least power that keeps this Sun alive.
    /// </summary>
    public float NeededPower => _minPower + PowerOffset;

    public float BlastRadius => _blastRadius;

    /// <summary>
    /// True when it is not lit and not about to be.
    /// </summary>
    public bool IsCold => !_isLit && !_isInSequence;

    /// <summary>
    /// True when the black hole can tear its fire. Not during its big moments.
    /// </summary>
    public bool CanBeEaten => _isLit && !_isInSequence;

    /// <summary>
    /// The heat that shows, from 0 to 1. A cold body fills with light little by little, up to its ignition.
    /// </summary>
    public float ShownHeat => _isLit ? Heat / MaxHeat : Heat / _ignitionHeat * ColdLook;

    /// <summary>
    /// The radius that the player sees.
    /// </summary>
    public float Radius { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _all.Clear();
        HasShownTitle = false;
    }

    public override bool HasSwitch => false;

    protected override void Awake()
    {
        base.Awake();
        _collider = GetComponent<CircleCollider2D>();
        _properties = new MaterialPropertyBlock();
        PowerOffset = Random.Range(-_powerVariation, _powerVariation);
        ReadRadius();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _all.Add(this);
        _screen = Instantiate(_screenPrefab);
    }

    protected override void OnDisable()
    {
        _all.Remove(this);
        if (_screen != null) Destroy(_screen.gameObject);
        for (int i = _cookings.Count - 1; i >= 0; i--) StopCooking(i);
        base.OnDisable();
    }

    /// <summary>
    /// Only a cold Sun moves.
    /// </summary>
    public override bool OnDragStart()
    {
        if (_isLit || _isInSequence) return false;
        return base.OnDragStart();
    }

    /// <summary>
    /// Finds the first Sun on the way of a beam.
    /// </summary>
    /// <param name="distance">Distance to its surface.</param>
    public static SunMachine FindFirst(Vector2 start, Vector2 direction, float maxDistance, out float distance)
    {
        SunMachine first = null;
        distance = maxDistance;
        foreach (SunMachine sun in _all)
        {
            Vector2 offset = (Vector2)sun.transform.position - start;
            float along = Vector2.Dot(offset, direction);
            float across = offset.sqrMagnitude - along * along;
            float room = sun.Radius * sun.Radius - across;
            if (along <= 0f || room <= 0f) continue;

            float way = Mathf.Max(0f, along - Mathf.Sqrt(room));
            if (way >= distance) continue;

            first = sun;
            distance = way;
        }
        return first;
    }

    #region Balls

    /// <summary>
    /// Tells if a Sun is turning this ball into a fire ball.
    /// </summary>
    public static bool IsCooking(BallEntity ball)
    {
        foreach (SunMachine sun in _all)
        {
            foreach (Cooking cooking in sun._cookings)
            {
                if (cooking.Ball == ball) return true;
            }
        }
        return false;
    }

    private void FixedUpdate()
    {
        if (_isLit && !_isEaten) HeatBalls();
        if (_cookings.Count > 0) UpdateCookings();
    }

    private void HeatBalls()
    {
        Vector2 center = transform.position;
        float radius = _collider.radius;
        foreach (BallEntity ball in BallSystem.Balls)
        {
            Vector2 offset = center - (Vector2)ball.transform.position;
            float distance = offset.magnitude - radius - ball.ColliderRadius;
            if (distance > _pullReach || !CanBurn(ball)) continue;

            if (distance <= TouchMargin)
            {
                Burn(ball);
                continue;
            }
            if (!ball.IsBeingDragged) ball.Rb.AddForce(offset.normalized * (_pullStrength * (1f - distance / _pullReach) * ball.Rb.mass));
            if (distance <= _cookReach) Cook(ball);
        }
    }

    private static bool CanBurn(BallEntity ball)
    {
        return !ball.IsProcessing && !ball.IsUnmovable && ball.Pinball == null && !(ball.Behavior is FirstBallBehavior || ball.Behavior is FireBallBehavior);
    }

    /// <summary>
    /// The ball is close for this physics step. The monsters and the dead balls do not catch fire.
    /// </summary>
    private void Cook(BallEntity ball)
    {
        Cooking cooking = _cookings.Find(other => other.Ball == ball);
        if (cooking == null)
        {
            if (_cookings.Count >= _maxCookings || ball.Behavior is BlackBallBehavior || ball.Behavior is BallShitBehavior) return;

            cooking = new Cooking { Ball = ball, Flame = Instantiate(_flamePrefab, ball.transform.position, Quaternion.identity) };
            cooking.Flame.Strength = 0f;
            _cookings.Add(cooking);
        }
        cooking.IsClose = true;
    }

    /// <summary>
    /// A close ball gets hotter, faster next to a Sun that overheats. Away from it, it gets cold at the same speed.
    /// </summary>
    private void UpdateCookings()
    {
        float speed = 1f + Mathf.InverseLerp(_stableHeat.y, MaxHeat, Heat);
        for (int i = _cookings.Count - 1; i >= 0; i--)
        {
            Cooking cooking = _cookings[i];
            BallEntity ball = cooking.Ball;
            cooking.Time += Time.fixedDeltaTime * (cooking.IsClose ? speed : -1f);
            cooking.IsClose = false;

            // A ball back in its pool, or taken by a machine
            if (ball == null || !ball.isActiveAndEnabled || ball.IsProcessing || cooking.Time <= 0f)
            {
                StopCooking(i);
            }
            else if (cooking.Time >= _cookDuration)
            {
                StopCooking(i);
                Ignite(ball);
            }
        }
    }

    private void StopCooking(int index)
    {
        if (_cookings[index].Flame != null) Destroy(_cookings[index].Flame.gameObject);
        _cookings.RemoveAt(index);
    }

    /// <summary>
    /// A fire ball takes the place of the ball.
    /// </summary>
    private void Ignite(BallEntity ball)
    {
        Vector2 place = ball.transform.position;
        Vector2 velocity = ball.Rb.linearVelocity;
        if (ball.IsBeingDragged) GameInputManager.Instance?.ForceDrop(ball);
        BallPoolManager.Instance.ReleaseBall(ball);

        BallEntity fire = BallPoolManager.Instance.SpawnBall(_fireBallData, place);
        if (fire == null) return;

        fire.Rb.linearVelocity = velocity;
        Shockwaves.Emit(place, FireWave, FireColor);
    }

    /// <summary>
    /// The flames follow the balls, after they moved.
    /// </summary>
    private void LateUpdate()
    {
        foreach (Cooking cooking in _cookings)
        {
            if (cooking.Ball == null) continue;

            cooking.Flame.transform.position = cooking.Ball.transform.position;
            cooking.Flame.Strength = Mathf.Clamp01(cooking.Time / _cookDuration);
        }
    }

    /// <summary>
    /// The ball turns white and falls in. It gives nothing: only the black hole gives points.
    /// </summary>
    private void Burn(BallEntity ball)
    {
        if (ball.IsBeingDragged) GameInputManager.Instance?.ForceDrop(ball);
        DOTween.Kill(ball);
        ball.Lock();
        ball.Renderer.ColorInner = Color.white;
        ball.Renderer.ColorOuter = Color.white;
        _pulse = Mathf.Max(_pulse, BurnPulse);

        // The tweens belong to the ball: they stop if something else takes it back
        ball.transform.DOMove(transform.position, BurnDuration * 2f).SetTarget(ball);
        ball.transform.DOScale(Vector3.zero, BurnDuration).SetEase(Ease.InQuad).SetTarget(ball)
            .OnComplete(() => BallPoolManager.Instance?.ReleaseBall(ball));
    }

    #endregion

    #region Heat

    private void Update()
    {
        if (_isEaten) return;

#if UNITY_EDITOR
        LightUpWithKey();
#endif
        if (!_isInSequence)
        {
            Heat = GetNextHeat(Time.deltaTime);
            if (_isLit && Heat <= 0f) _isLit = false;
            else if (!_isLit && Heat >= _ignitionHeat) StartCoroutine(Ignite());
            else if (Heat >= MaxHeat) StartCoroutine(Explode());
            else if (_isLit && !MeetSun()) MeetHole();
        }
        _pulse = Mathf.MoveTowards(_pulse, 0f, _pulse * 7f * Time.deltaTime + 0.01f * Time.deltaTime);
        _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime / FlashDuration);
        if (!_isInSequence) _glow = Mathf.MoveTowards(_glow, 0f, Time.deltaTime / GlowDuration);
        ReadRadius();
        Show();
    }

#if UNITY_EDITOR
    /// <summary>
    /// Lets a developer light every cold Sun with the P key, in the editor only.
    /// </summary>
    private void LightUpWithKey()
    {
        if (!IsCold || IsBeingDragged || Keyboard.current == null || !Keyboard.current.pKey.wasPressedThisFrame) return;

        Heat = _stableHeat.y;
        _isLit = true;
    }
#endif

    /// <summary>
    /// Melts with another lit Sun that is close enough.
    /// </summary>
    /// <returns>True if they start.</returns>
    private bool MeetSun()
    {
        if (Pulsar.Current != null || Quasar.Current != null) return false;

        foreach (SunMachine other in _all)
        {
            if (other == this || !other.CanBeEaten) continue;
            if (Vector2.Distance(transform.position, other.transform.position) - Radius - other.Radius > _fusionReach) continue;

            Instantiate(_pulsarPrefab).Begin(this, other);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Shows itself to the black hole, which eats it if it is too close.
    /// </summary>
    private void MeetHole()
    {
        if (_hole == null)
        {
            if (Time.time < _nextHoleSearch) return;

            _nextHoleSearch = Time.time + HoleSearchInterval;
            _hole = FindAnyObjectByType<BlackHole>();
            if (_hole == null) return;
        }
        _hole.StartQuasar(this);
    }

    /// <summary>
    /// The quasar or the pulsar draws it from now on. The lasers that heated it go out.
    /// </summary>
    public void BeginEaten()
    {
        foreach (LaserMachine laser in LaserMachine.All)
        {
            if (laser.Target == this) laser.Sleep();
        }
        _isEaten = true;
        _isInSequence = true;
        Radius = 0f;
        _collider.enabled = false;
        _renderer.enabled = false;
        _rays.enabled = false;
        if (_screen != null) _screen.gameObject.SetActive(false);
    }

    /// <summary>
    /// It is there again, as a cold body: the lasers must light it once more.
    /// </summary>
    /// <param name="shownHeat">The heat it still shows. It gets cold by itself.</param>
    public void ComeBack(Vector2 place, float shownHeat)
    {
        transform.position = place;
        _isEaten = false;
        _isInSequence = false;
        _isLit = false;
        Heat = Mathf.Min(shownHeat / ColdLook * _ignitionHeat, _ignitionHeat * 0.98f);
        _collider.enabled = true;
        _renderer.enabled = true;
        _rays.enabled = true;
        if (_screen != null) _screen.gameObject.SetActive(true);
    }

    /// <summary>
    /// Adds the power of the lasers that aim at it.
    /// </summary>
    private float GetPower()
    {
        float power = 0f;
        foreach (LaserMachine laser in LaserMachine.All)
        {
            if (laser.Target == this) power += laser.Power;
        }
        return power;
    }

    private float GetNextHeat(float deltaTime)
    {
        float power = GetPower();
        float lack = NeededPower - power;
        float excess = -lack - _powerRange;

        if (!_isLit)
        {
            // Each laser makes it grow a little, but it only starts with enough power
            float target = lack > 0f ? _ignitionHeat * 0.9f * power / NeededPower : _ignitionHeat;
            return Mathf.MoveTowards(Heat, target, _heatingSpeed * deltaTime);
        }

        if (lack > 0f) return Heat - (_coolingSpeed.x + lack * _coolingSpeed.y) * deltaTime;
        if (excess > 0f) return Heat + (_overheatSpeed.x + excess * _overheatSpeed.y) * deltaTime;

        return Mathf.MoveTowards(Heat, Mathf.Lerp(_stableHeat.x, _stableHeat.y, -lack / _powerRange), _heatingSpeed * deltaTime);
    }

    #endregion

    #region Sequences

    /// <summary>
    /// The charge, half a second of black, then the shock. The title comes when everything is calm again.
    /// </summary>
    private IEnumerator Ignite()
    {
        _isInSequence = true;
        for (float time = 0f; time < ChargeDuration; time += Time.deltaTime)
        {
            _charge = time / ChargeDuration;
            CameraShake.Shake(0.7f * _charge * _charge * _charge, 0.2f);
            yield return null;
        }
        _charge = 0f;
        _dark = 1f;
        yield return new WaitForSeconds(SilenceDuration);

        _dark = 0f;
        _isLit = true;
        CameraShake.Shake(1.6f, 1.2f);
        bool hasTitle = !HasShownTitle;
        for (_ignitionTime = 0f; _ignitionTime < IgnitionDuration; _ignitionTime += Time.deltaTime)
        {
            Heat = _stableHeat.x + 21f * Mathf.Exp(-_ignitionTime * 1.1f);
            if (hasTitle && _ignitionTime > TitleDelay)
            {
                hasTitle = false;
                HasShownTitle = true;
                MegaStructureTitle.Show(Title, force =>
                {
                    _pulse = force;
                    CameraShake.Shake(0.55f * force, 0.35f);
                });
            }
            yield return null;
        }
        _ignitionTime = -1f;
        _isInSequence = false;
    }

    /// <summary>
    /// It falls on itself, then everything around is gone. The screen goes on without the Sun.
    /// </summary>
    private IEnumerator Explode()
    {
        _isDoomed = true;
        _isInSequence = true;
        for (float time = 0f; time < CollapseDuration; time += Time.deltaTime)
        {
            _collapse = time / CollapseDuration;
            CameraShake.Shake(0.8f * _collapse, 0.2f);
            yield return null;
        }

        Vector2 center = transform.position;
        CameraShake.Shake(2f, 1.4f);
        SunScreen screen = _screen;
        _screen = null;

        Exploded?.Invoke();

        // Off first: the blast must not find it
        gameObject.SetActive(false);
        screen.Burst(center, _blastRadius);
        Destroy(gameObject);
    }

    /// <summary>
    /// The blast of another Sun reaches it: lit or cold, it turns blue and blows up too.
    /// </summary>
    /// <param name="distance">Part of the way to the end of the blast, from 0 to 1.</param>
    public void SetOff(float distance)
    {
        // The quasar and the pulsar keep theirs
        if (_isEaten || _isDoomed) return;

        _isDoomed = true;
        if (IsBeingDragged) GameInputManager.Instance?.ForceDrop(this);

        // It could be in the middle of its ignition or of its birth
        StopAllCoroutines();
        _charge = 0f;
        _dark = 0f;
        _ignitionTime = -1f;
        transform.localScale = Vector3.one;
        _glow = 0f;
        _isLit = true;
        _isInSequence = true;
        StartCoroutine(ExplodeAfter(ChainDelay + ChainTravel * distance));
    }

    private IEnumerator ExplodeAfter(float delay)
    {
        float heat = Heat;
        for (float time = 0f; time < delay; time += Time.deltaTime)
        {
            Heat = Mathf.Lerp(heat, MaxHeat, time / delay);
            yield return null;
        }
        Heat = MaxHeat;
        yield return Explode();
    }

    /// <summary>
    /// A new body, white with heat. The fusion machine moves it up to EndBirth().
    /// </summary>
    public void BeginBirth()
    {
        _isInSequence = true;
        _collider.enabled = false;
        _glow = 1f;
        _flash = 1f;
    }

    /// <summary>
    /// It is in its place, and gets cold by itself.
    /// </summary>
    public void EndBirth()
    {
        // The blast of another Sun can take it on its way
        if (_isDoomed) return;

        transform.localScale = Vector3.one;
        _collider.enabled = true;
        _isInSequence = false;
    }

    #endregion

    #region Visuals

    /// <summary>
    /// Its radius when it shows this heat, from 0 to 1.
    /// </summary>
    public float GetRadius(float shownHeat) => Mathf.Lerp(_radius.x, _radius.y, Mathf.SmoothStep(0f, 1f, shownHeat / 0.95f));

    private void ReadRadius()
    {
        float heat = ShownHeat;
        float radius = GetRadius(heat);
        _physicalRadius = radius;
        if (!Mathf.Approximately(_collider.radius, radius)) _collider.radius = radius;

        // The ones of the sequences are only for the eyes: nothing must be pushed by them
        radius *= 1f + 0.015f * Mathf.Sin(Time.time * 2.1f) + 0.12f * _pulse;
        radius *= (1f + 0.1f * _charge * Mathf.Sin(_charge * _charge * 46f)) * (1f - 0.22f * _charge) * (1f - 0.965f * _dark);
        radius *= 1f - 0.94f * _collapse * _collapse * _collapse;
        if (_ignitionTime >= 0f) radius *= 1f + 1.25f * Mathf.Exp(-_ignitionTime * 3.1f) * Mathf.Cos(_ignitionTime * 6.5f);
        Radius = radius;
    }

    private void Show()
    {
        float heat = Mathf.Max(ShownHeat, _glow * BirthHeat);
        float danger = _isLit ? Mathf.InverseLerp(DangerHeat, DangerHeat + 8f, Heat) : 0f;
        float shock = _ignitionTime >= 0f ? Mathf.Exp(-_ignitionTime * 1.15f) : 0f;
        float white = Mathf.Max(Mathf.InverseLerp(0.55f, 1f, _charge), _collapse * _collapse, 0.9f * _flash);
        Color light = GetLight(heat);

        // The rays: the ground is drawn to the Sun and takes its light
        float strength = _dark > 0f ? 0f : Mathf.InverseLerp(0.08f, 0.5f, heat) * (1f - _collapse);
        float reach = Radius * RaysLength * strength * (1f - 0.45f * _charge) + RaysMargin + IgnitionRays * shock;
        _rays.Radius = Radius + reach;
        _rays.LightFade = reach * RaysFade;
        _rays.Light = Color.Lerp(light, Color.white, 0.4f * shock);
        _rays.LightStrength = strength * (1.1f + 0.2f * Mathf.Sin(Time.time * 1.7f) + 1.6f * shock + 0.8f * _pulse);

        _screen.Show(transform.position, Radius, _blastRadius, light, danger * (1f - _collapse), _charge, _dark, _ignitionTime);
        if (!CameraController.IsInView(transform.position, Radius)) return;

        float quad = Radius * 1.05f + QuadMargin;
        _renderer.transform.localScale = new Vector3(quad * 2f, quad * 2f, 1f);
        _renderer.transform.localPosition = Random.insideUnitCircle * (0.05f * danger);
        _properties.SetFloat(HeatId, Mathf.Clamp01(heat + 0.04f * _pulse));
        _properties.SetFloat(RadiusId, Radius);
        _properties.SetFloat(ReachId, quad);
        _properties.SetFloat(WhiteId, white);
        _renderer.SetPropertyBlock(_properties);
    }

    /// <summary>
    /// The same colors as in SunInk.hlsl.
    /// </summary>
    private static Color GetLight(float heat)
    {
        Color color = Color.Lerp(new Color(0.1f, 0.06f, 0.06f), new Color(0.72f, 0.1f, 0.03f), heat / 0.25f);
        color = Color.Lerp(color, new Color(1f, 0.55f, 0.05f), (heat - 0.25f) / 0.25f);
        color = Color.Lerp(color, new Color(1f, 0.8f, 0.26f), (heat - 0.5f) / 0.2f);
        color = Color.Lerp(color, new Color(0.25f, 0.58f, 1f), (heat - 0.7f) / 0.16f);
        return Color.Lerp(color, new Color(0.74f, 0.9f, 1f), (heat - 0.86f) / 0.14f);
    }

    #endregion
}
