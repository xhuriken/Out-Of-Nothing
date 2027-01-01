using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A lit Sun too close to the black hole. The hole tears fire off it and pulls it closer, then eats it, and becomes a quasar for a while.
/// The quasar fires one ray that turns around the hole and burns all it touches. A piece of the Sun becomes a shield, which the player holds in the ray
/// to protect the machines, while balls fall from everywhere to the hole. A burnt ball gives nothing.
/// The first time, the ray waits, too weak to burn, and a ghost of the shield shows how to stop it. No words.
/// The black hole creates it, and it goes away by itself. See QuasarScreen for the picture.
/// </summary>
public class Quasar : MonoBehaviour
{
    [Header("Meal")]
    [SerializeField]
    [Tooltip("Distance between the black hole and the edge of a lit Sun from which the hole tears its fire.")]
    private float _reach = 7f;
    [SerializeField]
    [Tooltip("Speed of the Sun to the hole, at this distance then against it.")]
    private Vector2 _pullSpeed = new Vector2(0.05f, 0.6f);
    [SerializeField]
    [Tooltip("Heat the Sun loses each second against the hole.")]
    private float _heatLoss = 3f;

    [Header("Quasar")]
    [SerializeField]
    [Tooltip("Time during which the ray fires, in seconds.")]
    private float _duration = 30f;
    [SerializeField]
    [Tooltip("Speed of the ray when it starts, then at the end, in degrees each second.")]
    private Vector2 _turnSpeed = new Vector2(26f, 58f);
    [SerializeField]
    [Tooltip("Shortest and longest time before the ray turns the other way.")]
    private Vector2 _turnTime = new Vector2(5f, 9f);
    [SerializeField]
    [Tooltip("Time a machine can stay in the ray, in seconds.")]
    private float _machineLife = 0.3f;
    [SerializeField]
    [Tooltip("The Sun makes the hole grow as much as this number of balls.")]
    private float _meals = 60f;

    [Header("Balls")]
    [SerializeField]
    [Tooltip("The balls that fall to the hole.")]
    private BallDataSO[] _balls;
    [SerializeField]
    [Tooltip("Balls each second at the start, then at the end.")]
    private Vector2 _rate = new Vector2(8f, 18f);
    [SerializeField]
    [Tooltip("Speed of the balls at the start, then at the end.")]
    private Vector2 _ballSpeed = new Vector2(8f, 12f);
    [SerializeField]
    [Tooltip("How many times its normal points a ball gives.")]
    private int _bonus = 5;

    [Header("Parts")]
    [SerializeField] private QuasarScreen _screen;
    [SerializeField] private SparkShower _sparks;
    [SerializeField] private ShieldMachine _shieldPrefab;

    /// <summary>
    /// A ball on its way to the hole. It flies above the machines: physics does not move it.
    /// </summary>
    private class FallingBall
    {
        public BallEntity Ball;
        public Vector2 Velocity;
        public float StunEnd; // The shield sent it back
        public float BurnTime = -1f;
    }

    private const string Title = "QUASAR";

    // Radius of the hole in its own units: the picture is made for this size
    private const float UnitRadius = 1.65f;
    private const float MinUnit = 0.7f;

    // The sequences, in seconds
    private const float FireDuration = 3.3f;
    private const float SwellBeat = 0.85f;
    private const int SwellBeatCount = 3;
    private const float DanceDuration = 3.6f;
    private const float TearDuration = 5.2f;
    private const float DarkDuration = 0.7f;
    private const float WarningDuration = 2.2f;
    private const float RayStart = 4f;
    private const float RayStartWithTitle = 8f;
    private const float TitleDelay = 1f;

    // The lesson of the first time, in seconds
    private const float LessonLead = 1.5f;
    private const float LessonDuration = 20f; // It starts anyway after that
    private const float LessonEnd = 0.45f;
    private const float LessonHold = 0.25f;
    private const float GhostLoop = 2.8f;
    private const float GhostTravel = 1.1f;
    private const float GhostFade = 0.35f;
    private const float FadeDuration = 1.6f;
    private const float TurnPause = 0.7f;
    private const float ResultDuration = 3f;

    // Radius of the Sun around the hole, in units of the hole. A smaller one would look ridiculous: it swells first
    private const float SwellLimit = 1.1f;
    private const float SwollenRadius = 1.7f;
    private const float LargestRadius = 1.45f;

    // The Sun is eaten from this distance to the edge of the hole
    private const float ContactDistance = 0.5f;
    private const float SorryReach = 0.6f;

    private const float TurnAcceleration = 150f;

    // From the edge of the hole. The shield is long: its closest end must stay out of the pull
    private const float ShieldDistance = 7.5f;
    private const float ShieldRoom = 2.8f;

    // The machine of the lesson: farther than the shield, but in the view
    private const float TargetRoom = 1.5f;
    private const float MaxTargetDistance = 16f;
    private const float CrowdedPenalty = 100f;
    private const float BallAcceleration = 40f;
    private const float StunDuration = 0.7f;
    private const float BurnDuration = 0.15f;
    private const float BurnSpeed = 14f;
    private const float ViewMargin = 1.5f;
    private const float RayReach = 1000f;
    private const float GroundReach = 2.4f;

    private static readonly Color GroundLight = new Color(1f, 0.72f, 0.2f);
    private static readonly Collider2D[] _hits = new Collider2D[64];

    private readonly List<FallingBall> _falling = new List<FallingBall>();
    private readonly List<BallEntity> _touched = new List<BallEntity>();
    private readonly Dictionary<MachineEntity, float> _heated = new Dictionary<MachineEntity, float>();

    private BlackHole _hole;
    private BlackHoleVisuals _holeVisuals;
    private SunMachine _sun;
    private ShieldMachine _shield;
    private bool _isEating;
    private bool _hasLocked;
    private bool _isOver;

    // The Sun, in units of the hole
    private float _sunDistance;
    private float _sunAngle;
    private float _sunRadius;
    private float _sunHeat;

    private float _fire;
    private float _fireLength;
    private float _pull; // The Sun is a drop
    private float _eaten;
    private float _dark;
    private float _birth = -1f;
    private float _strength;

    private float _angle; // In degrees
    private float _speed;
    private float _side = 1f;
    private float _turnAt;
    private float _length;
    private float _width;
    private float _warning;
    private float _spawnDebt;
    private float _start; // When the ray fires

    private Color _groundLight;
    private float _groundStrength;
    private float _groundFade;

    /// <summary>
    /// The one of the scene, or null.
    /// </summary>
    public static Quasar Current { get; private set; }

    /// <summary>
    /// True from the moment the Sun is eaten to its result: the world cannot be saved meanwhile.
    /// </summary>
    public static bool IsRunning => Current != null && !Current._isEating && !Current._isOver;

    /// <summary>
    /// True once the player saw the title. It only shows the first time.
    /// </summary>
    public static bool HasShownTitle { get; set; }

    /// <summary>
    /// Direction of the ray, in degrees.
    /// </summary>
    public float Angle { get => _angle; set => _angle = value; }

    /// <summary>
    /// True while the ray burns.
    /// </summary>
    public bool IsFiring => _width > 0f;

    /// <summary>
    /// Points of the balls that the hole ate since its birth.
    /// </summary>
    public double Score { get; private set; }

    private Vector2 Center => _hole.transform.position;
    private float Unit => Mathf.Max(MinUnit, _hole.GRadius / UnitRadius);

    // Half of the width of the ray in the world. A large hole has a larger one, but the shield must always stop it
    private float FullWidth => Mathf.Min(1.1f, 0.45f + 0.11f * _hole.GRadius);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        HasShownTitle = false;
    }

    /// <summary>
    /// Starts with a Sun that is close enough, or directly with the quasar without one.
    /// </summary>
    public void Begin(BlackHole hole, SunMachine sun)
    {
        if (sun == null) SaveManager.Instance?.SaveForEvent(false);
        Current = this;
        _hole = hole;
        _holeVisuals = hole.GetComponent<BlackHoleVisuals>();
        GroundWeight ground = _holeVisuals.Ground;
        _groundLight = ground.Light;
        _groundStrength = ground.LightStrength;
        _groundFade = ground.LightFade;

        _sun = sun;
        _isEating = sun != null;
        if (!_isEating) StartCoroutine(Live());
    }

    /// <summary>
    /// Says if the hole can tear the fire of a Sun.
    /// </summary>
    public bool Reaches(BlackHole hole, SunMachine sun) => GetGap(hole, sun) < Reach;

    // Nothing was sorry for the first one: it holds itself back
    private float Reach => NothingVoice.HasTold("sun") ? _reach * SorryReach : _reach;

    private static float GetGap(BlackHole hole, SunMachine sun)
    {
        return Vector2.Distance(hole.transform.position, sun.transform.position) - hole.GRadius - sun.Radius;
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        if (_hasLocked && CameraController.Instance != null) CameraController.Instance.Unlock();
        _hasLocked = false;

        foreach (FallingBall falling in _falling)
        {
            if (IsInGame(falling.Ball)) falling.Ball.Throw(falling.Velocity);
        }
        _falling.Clear();

        if (_shield != null) Destroy(_shield.gameObject);
        if (_hole == null) return;

        GroundWeight ground = _holeVisuals.Ground;
        ground.Light = _groundLight;
        ground.LightStrength = _groundStrength;
        ground.LightFade = _groundFade;
        _holeVisuals.UpdateVisuals(_hole.GRadius);
    }

    private void Update()
    {
        if (_hole == null)
        {
            Destroy(gameObject);
            return;
        }
        if (_isEating) Eat();
        MoveBalls();
    }

    // After the coroutines, so the picture is the one of this frame
    private void LateUpdate()
    {
        if (_hole == null) return;

        Show();
    }

    #region Meal

    /// <summary>
    /// The hole takes the heat of the Sun and pulls it, faster and faster. The fire gives nothing: no points, no size. The player can still save it: with less heat, it is a smaller Sun.
    /// </summary>
    private void Eat()
    {
        bool canEat = _sun != null && _sun.CanBeEaten && GetGap(_hole, _sun) < Reach + 0.5f;
        _fireLength = Mathf.MoveTowards(_fireLength, canEat ? 1f : 0f, Time.deltaTime / (canEat ? FireDuration : 0.6f));
        if (!canEat)
        {
            if (_fireLength == 0f) Destroy(gameObject);
            return;
        }

        float gap = GetGap(_hole, _sun);
        float closeness = Mathf.InverseLerp(Reach, ContactDistance, gap);
        _fire = Mathf.Max(0.05f, Mathf.SmoothStep(0f, 1f, closeness));
        ReadSun();

        // Nothing is lost before the fire touches the hole
        if (_fireLength < 0.6f) return;

        float deltaTime = Time.deltaTime;
        _sun.Heat -= _heatLoss * closeness * deltaTime;

        float speed = Mathf.Lerp(_pullSpeed.x, _pullSpeed.y, closeness * closeness);
        _sun.transform.position = Vector2.MoveTowards(_sun.transform.position, Center, speed * deltaTime);
        if (gap <= ContactDistance) StartCoroutine(Swallow());
    }

    private void ReadSun()
    {
        Vector2 offset = (Vector2)_sun.transform.position - Center;
        _sunDistance = offset.magnitude / Unit;
        _sunAngle = Mathf.Atan2(offset.y, offset.x);
        _sunRadius = _sun.Radius / Unit;
        _sunHeat = _sun.ShownHeat;
    }

    /// <summary>
    /// The Sun turns around the hole like a drop, then it unrolls, breaks, and falls in piece by piece.
    /// </summary>
    private IEnumerator Swallow()
    {
        // Loaded again, the hole eats the Sun again
        SaveManager.Instance?.SaveForEvent(false);
        _isEating = false;
        ReadSun();
        _sun.BeginEaten();
        LockView();

        bool swells = _sunRadius < SwellLimit;
        if (swells) yield return Swell();

        float hole = _hole.GRadius / Unit;
        float startDistance = _sunDistance;
        float startRadius = _sunRadius;
        float startHeat = _sunHeat;
        float radius = swells ? SwollenRadius : Mathf.Min(startRadius, LargestRadius);
        float distance = hole + radius + 0.55f;
        for (float time = 0f; time < DanceDuration; time += Time.deltaTime)
        {
            float part = Mathf.SmoothStep(0f, 1f, time / DanceDuration);
            _pull = part;
            _fire = Mathf.Max(_fire, part);
            _fireLength = Mathf.MoveTowards(_fireLength, 1f, Time.deltaTime / FireDuration);
            _sunDistance = Mathf.Lerp(startDistance, distance, part);
            _sunRadius = Mathf.Lerp(startRadius, radius, part);
            _sunHeat = Mathf.Lerp(startHeat, 0.36f, part);
            _sunAngle += 1.25f * part * Time.deltaTime;
            ThrowSparks(25f * part, false);
            yield return null;
        }

        for (float time = 0f; time < TearDuration; time += Time.deltaTime)
        {
            _eaten = Mathf.SmoothStep(0f, 1f, time / TearDuration);
            _sunDistance = Mathf.Lerp(distance, hole + 0.25f, Mathf.Pow(_eaten, 1.4f));
            _sunRadius = radius * Mathf.Pow(1f - _eaten, 0.75f);
            _sunHeat = Mathf.Lerp(0.36f, 0.69f, Mathf.InverseLerp(0.15f, 0.85f, _eaten));
            _sunAngle += (1.25f + 3.4f * _eaten) * Time.deltaTime;
            if (_eaten < 0.92f) ThrowSparks(200f * _eaten, true);
            CameraShake.Shake(0.7f * _eaten * _eaten * _eaten, 0.2f);
            yield return null;
        }

        if (_sun != null) Destroy(_sun.gameObject);
        _sun = null;
        yield return Live();
    }

    /// <summary>
    /// The hole is much larger than the Sun. The Sun swells in three beats, each one stronger, up to a giant that is worth the meal.
    /// </summary>
    private IEnumerator Swell()
    {
        float hole = _hole.GRadius / Unit;
        float startDistance = _sunDistance;
        float startRadius = _sunRadius;
        float startHeat = _sunHeat;
        int lastBeat = -1;
        for (float time = 0f; time < SwellBeat * SwellBeatCount; time += Time.deltaTime)
        {
            int beat = Mathf.Min((int)(time / SwellBeat), SwellBeatCount - 1);
            float part = time / SwellBeat - beat;

            // Each beat goes a little too far, then comes back
            float left = Mathf.Min(1f, part / 0.7f) - 1f;
            float grown = (beat + 1f + left * left * (3.2f * left + 2.2f)) / SwellBeatCount;
            _sunRadius = Mathf.LerpUnclamped(startRadius, SwollenRadius, grown);
            _sunDistance = Mathf.Max(startDistance, hole + _sunRadius + 0.3f);
            _sunHeat = Mathf.Lerp(startHeat, 0.42f, grown) + 0.2f * Mathf.Exp(-part * 5f);
            _sunAngle += 0.3f * Time.deltaTime;
            _fire = Mathf.Max(_fire, grown);
            _fireLength = Mathf.MoveTowards(_fireLength, 1f, Time.deltaTime / FireDuration);
            ThrowSparks(20f * (beat + 1), false);

            if (beat != lastBeat)
            {
                lastBeat = beat;
                Vector2 place = Center + new Vector2(Mathf.Cos(_sunAngle), Mathf.Sin(_sunAngle)) * (_sunDistance * Unit);
                Shockwaves.Emit(place, 1.4f + 0.5f * beat, GroundLight);
                CameraShake.Shake(0.5f + 0.35f * beat, 0.35f);
            }
            yield return null;
        }
        _sunRadius = SwollenRadius;
    }

    /// <summary>
    /// Sparks leave the Sun: from its far side they go away, from the other one they fall to the hole.
    /// </summary>
    private void ThrowSparks(float rate, bool isTorn)
    {
        float unit = Unit;
        _sparks.Center = Center;
        _sparks.Pull = 24f * unit * unit * unit;
        _sparks.EndRadius = _hole.GRadius;

        float count = rate * Time.deltaTime;
        for (int left = (int)count + (Random.value < count % 1f ? 1 : 0); left > 0; left--)
        {
            bool goesAway = !isTorn || Random.value < 0.45f;
            float angle = _sunAngle + Random.Range(-0.5f, 0.5f) * (isTorn ? 0.4f + 3f * _eaten : 0.4f);
            float distance = _sunDistance + _sunRadius * Random.Range(0.75f, 1.05f) * (goesAway ? 1f : -1f);
            float around = (goesAway ? 1.5f : 0.75f) * Mathf.Sqrt(24f / Mathf.Max(1.2f, distance)) * Random.Range(0.85f, 1.15f);
            Vector2 away = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 velocity = Vector2.Perpendicular(away) * around + away * (goesAway ? Random.Range(1.5f, 3.5f) : -0.8f);
            _sparks.Emit(Center + away * (distance * unit), velocity * unit, Random.Range(1f, 2.4f), Random.Range(0.03f, 0.08f) * unit);
        }
    }

    #endregion

    #region Quasar

    /// <summary>
    /// The silence, the birth, the ray, then the hole is calm again.
    /// </summary>
    private IEnumerator Live()
    {
        LockView();
        _dark = 1f;
        yield return new WaitForSeconds(DarkDuration);

        _dark = 0f;
        _fire = _fireLength = _eaten = _pull = 0f;
        _birth = 0f;
        _strength = 1f;
        _sparks.Pull = 0f;
        CameraShake.Shake(2f, 1.4f);

        float shieldAngle = FindFreeAngle();
        Vector2 shieldSide = GetDirection(shieldAngle);

        // The first time, the shield comes with its thin side to the ray: the player also has to turn it
        bool hasTitle = !HasShownTitle;
        bool hasLesson = hasTitle;
        MachineEntity target = hasLesson ? FindTarget() : null;
        _angle = target != null ? GetAngle(target.transform.position) : shieldAngle + 180f;
        float shieldTurn = hasLesson ? _angle : shieldAngle + 90f;
        _shield = Instantiate(_shieldPrefab, Center, Quaternion.identity);
        _shield.Emerge(Center + shieldSide * _hole.GRadius, GetShieldPlace(shieldSide), shieldTurn);

        // The player has time to take the shield and to come
        _side = Random.value < 0.5f ? -1f : 1f;
        SetStart(hasTitle ? RayStartWithTitle : RayStart);
        while (_birth < _start + _duration)
        {
            if (hasTitle && _birth > TitleDelay)
            {
                hasTitle = false;
                HasShownTitle = true;
                MegaStructureTitle.Show(Title, force => CameraShake.Shake(0.55f * force, 0.35f));
            }

            if (hasLesson && _birth > _start - LessonLead)
            {
                hasLesson = false;
                yield return Teach(target);
                SetStart(_birth + LessonEnd);
            }

            float progress = Mathf.InverseLerp(_start, _start + _duration, _birth);
            _warning = _birth < _start ? Mathf.Clamp01((_birth - _start + WarningDuration) * 3f) * (Mathf.Sin(_birth * 22f) > -0.3f ? 1f : 0.25f) : 0f;
            if (_birth >= _start)
            {
                if (_width == 0f) CameraShake.Shake(1.1f, 0.5f);
                TurnRay(progress);
                Fire();
            }
            else
            {
                _length = RayReach;
            }
            if (_birth > _start - WarningDuration) SpawnBalls(progress);

            yield return null;
            _birth += Time.deltaTime;
        }

        float width = _width;
        for (float time = 0f; time < FadeDuration; time += Time.deltaTime)
        {
            _strength = 1f - time / FadeDuration;
            _width = width * Mathf.Max(0f, 1f - 3f * time / FadeDuration);
            _birth += Time.deltaTime;
            yield return null;
        }
        _strength = 0f;
        _width = 0f;
        if (_shield != null) _shield.Crumble(_sparks);
        _shield = null;
        _hole.SetRadiusAnimated(_hole.GetRadiusAfter(_meals), 1f);
        _isOver = true;
        SaveManager.Instance?.SaveForEvent(true);
        if (Score > 0d) MegaStructureTitle.Show("+" + ShortNumber.Format(Score), force => CameraShake.Shake(0.4f * force, 0.25f));

        yield return new WaitForSeconds(ResultDuration);
        Destroy(gameObject);
    }

    private void SetStart(float time)
    {
        _start = time;
        _turnAt = time + Random.Range(_turnTime.x, _turnTime.y);
    }

    /// <summary>
    /// The first time only. A weak ray shakes one machine and waits. The ghost of the shield goes into it and turns, again and again,
    /// until the player does the same. Nothing burns and no ball comes meanwhile.
    /// </summary>
    private IEnumerator Teach(MachineEntity target)
    {
        Vector2 direction = GetDirection(_angle);
        float wall = BeaconMachine.CutByWalls(Center, direction, RayReach);
        Vector2 goal = GetShieldPlace(direction);
        float end = _birth + LessonDuration;
        float loop = 0f;
        float held = 0f;
        while (_birth < end && held < LessonHold && _shield != null)
        {
            float distance = target != null ? Vector2.Distance(Center, target.transform.position) : wall;
            bool isStopped = _shield.FindHit(Center, direction, FullWidth, out float hit) && hit < distance;
            held = isStopped ? held + Time.deltaTime : 0f;
            _length = isStopped ? hit : distance;
            _warning = 0.75f + 0.25f * Mathf.Sin(_birth * 12f);

            // The shield calls the player, then the machine shows what is in danger
            if (isStopped || (!_shield.IsBeingDragged && Mathf.Sin(_birth * 6f) > 0f)) _shield.LightUp();
            if (!isStopped && target != null && Random.value < 12f * Time.deltaTime) _sparks.Burst(target.transform.position, direction * 3f, 3f, 1, 0.08f);

            float part = Mathf.SmoothStep(0f, 1f, loop / GhostTravel);
            float strength = Mathf.Clamp01(Mathf.Min(loop, GhostLoop - loop) / GhostFade);
            Vector2 from = _shield.transform.position;
            _shield.ShowGhost(Vector2.Lerp(from, goal, part), Mathf.LerpAngle(_shield.transform.eulerAngles.z, _angle + 90f, part), strength);
            loop = (loop + Time.deltaTime) % GhostLoop;

            yield return null;
            _birth += Time.deltaTime;
        }
        if (_shield != null) _shield.ShowGhost(goal, 0f, 0f);
    }

    /// <summary>
    /// The closest machine that is farther than the shield, or null. One with nothing at the place of the shield is better.
    /// </summary>
    private MachineEntity FindTarget()
    {
        MachineEntity best = null;
        float bestScore = float.PositiveInfinity;
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(1 << _shieldPrefab.gameObject.layer);
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            float distance = Vector2.Distance(machine.transform.position, Center);
            if (machine is SunMachine || distance > _hole.GRadius + MaxTargetDistance || distance < _hole.GRadius + ShieldDistance + TargetRoom) continue;

            Vector2 place = GetShieldPlace((Vector2)machine.transform.position - Center);
            float score = distance + (Physics2D.OverlapCircle(place, TargetRoom, filter, _hits) > 0 ? CrowdedPenalty : 0f);
            if (score >= bestScore) continue;

            best = machine;
            bestScore = score;
        }
        return best;
    }

    /// <summary>
    /// Where the shield waits on this side of the hole, inside the zone.
    /// </summary>
    private Vector2 GetShieldPlace(Vector2 direction)
    {
        Vector2 place = Center + direction.normalized * (_hole.GRadius + ShieldDistance);
        return GameZone.Instance != null ? (Vector2)GameZone.Instance.Clamp(place, ShieldRoom) : place;
    }

    private float GetAngle(Vector2 place) => Mathf.Atan2(place.y - Center.y, place.x - Center.x) * Mathf.Rad2Deg;

    /// <summary>
    /// The side with the most room for the shield.
    /// </summary>
    private float FindFreeAngle()
    {
        float best = 0f;
        float bestRoom = -1f;
        float first = Random.Range(0f, 360f);
        for (int i = 0; i < 12; i++)
        {
            float angle = first + i * 30f;
            Vector2 place = Center + GetDirection(angle) * (_hole.GRadius + ShieldDistance);
            float room = BeaconMachine.CutByWalls(Center, GetDirection(angle), 100f) - _hole.GRadius - ShieldDistance;
            foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
            {
                room = Mathf.Min(room, Vector2.Distance(machine.transform.position, place));
            }
            if (room <= bestRoom) continue;

            bestRoom = room;
            best = angle;
        }
        return best;
    }

    /// <summary>
    /// The ray gets faster. Before it turns the other way, it stops and flickers: the player sees it coming.
    /// </summary>
    private void TurnRay(float progress)
    {
        if (_birth >= _turnAt + TurnPause)
        {
            _side = -_side;
            _turnAt = _birth + Random.Range(_turnTime.x, _turnTime.y);
        }

        bool isPausing = _birth >= _turnAt;
        float speed = isPausing ? 0f : _side * Mathf.Lerp(_turnSpeed.x, _turnSpeed.y, progress);
        _speed = Mathf.MoveTowards(_speed, speed, TurnAcceleration * Time.deltaTime);
        _angle += _speed * Time.deltaTime;

        float width = FullWidth * (isPausing && Mathf.Sin(_birth * 45f) > 0f ? 0.45f : 1f);
        _width = Mathf.MoveTowards(_width, width, FullWidth * 8f * Time.deltaTime);
        CameraShake.Shake(0.12f, 0.15f);
    }

    private void Fire()
    {
        Vector2 center = Center;
        Vector2 direction = GetDirection(_angle);
        _length = BeaconMachine.CutByWalls(center, direction, RayReach);
        if (_shield != null && _shield.FindHit(center, direction, _width, out float distance) && distance < _length)
        {
            _length = distance;
            _shield.LightUp();
            if (Random.value < 40f * Time.deltaTime) _sparks.Burst(center + direction * distance, -direction * 5f, 7f, 2, 0.1f);
        }
        BurnMachines(center, direction);
        BurnBalls(center, direction);
    }

    private void BurnMachines(Vector2 center, Vector2 direction)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(1 << _shieldPrefab.gameObject.layer);
        int count = Physics2D.OverlapBox(center + direction * (_length * 0.5f), new Vector2(_length, _width * 1.6f), _angle, filter, _hits);
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D body = _hits[i].attachedRigidbody;
            if (body == null || !body.TryGetComponent(out MachineEntity machine) || machine is ShieldMachine || machine is SunMachine) continue;

            _heated.TryGetValue(machine, out float time);
            _heated[machine] = time + Time.deltaTime;
            if (Random.value < 25f * Time.deltaTime) _sparks.Burst(machine.transform.position, direction * 6f, 5f, 2, 0.1f);
            if (time < _machineLife) continue;

            _heated.Remove(machine);
            Vector2 place = machine.transform.position;
            _sparks.Burst(place, direction * 8f, 9f, 26, 0.16f);
            Shockwaves.Emit(place, 1.2f, GroundLight);
            CameraShake.Shake(0.6f, 0.35f);
            SunScreen.Crush(machine);
        }
    }

    private void BurnBalls(Vector2 center, Vector2 direction)
    {
        foreach (FallingBall falling in _falling)
        {
            if (falling.BurnTime < 0f && IsInRay(falling.Ball, center, direction)) Burn(falling, direction);
        }

        _touched.Clear();
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (ball.IsProcessing || ball.IsUnmovable || ball.Pinball != null || ball.Behavior is FirstBallBehavior) continue;
            if (IsInRay(ball, center, direction)) _touched.Add(ball);
        }
        foreach (BallEntity ball in _touched)
        {
            if (ball.IsBeingDragged) GameInputManager.Instance?.ForceDrop(ball);
            ball.Lock();
            FallingBall falling = new FallingBall { Ball = ball };
            _falling.Add(falling);
            Burn(falling, direction);
        }
    }

    private bool IsInRay(BallEntity ball, Vector2 center, Vector2 direction)
    {
        Vector2 offset = (Vector2)ball.transform.position - center;
        float along = Vector2.Dot(offset, direction);
        return along > 0f && along < _length && Mathf.Abs(Vector2.Dot(offset, Vector2.Perpendicular(direction))) < _width + ball.ColliderRadius * 0.5f;
    }

    private void Burn(FallingBall falling, Vector2 direction)
    {
        falling.BurnTime = 0f;
        falling.Velocity = direction * BurnSpeed;
        falling.Ball.Renderer.ColorInner = Color.white;
        falling.Ball.Renderer.ColorOuter = Color.white;
        _sparks.Burst(falling.Ball.transform.position, direction * 9f, 5f, 4, 0.1f);
    }

    #endregion

    #region Balls

    /// <summary>
    /// The balls come from everywhere, from just out of the view.
    /// </summary>
    private void SpawnBalls(float progress)
    {
        _spawnDebt += Mathf.Lerp(_rate.x, _rate.y, progress) * Time.deltaTime;
        for (; _spawnDebt >= 1f; _spawnDebt--)
        {
            Vector2 direction = GetDirection(Random.Range(0f, 360f));
            Camera view = Camera.main;
            float distance = view != null ? view.orthographicSize * Mathf.Sqrt(1f + view.aspect * view.aspect) + ViewMargin : 20f;
            distance = Mathf.Min(distance, BeaconMachine.CutByWalls(Center, direction, RayReach) - 1f);
            if (distance < _hole.GRadius + 2f) continue;

            BallEntity ball = BallPoolManager.Instance.SpawnBall(_balls[Random.Range(0, _balls.Length)], Center + direction * distance);
            if (ball == null) continue;

            ball.Lock();
            _falling.Add(new FallingBall { Ball = ball, Velocity = -direction * GetBallSpeed() });
        }
    }

    private float GetBallSpeed() => Mathf.Lerp(_ballSpeed.x, _ballSpeed.y, Mathf.InverseLerp(_start, _start + _duration, _birth));

    private void MoveBalls()
    {
        float deltaTime = Time.deltaTime;
        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            FallingBall falling = _falling[i];
            BallEntity ball = falling.Ball;
            if (!IsInGame(ball) || (falling.BurnTime < 0f ? Fall(falling, deltaTime) : Vanish(falling, deltaTime))) _falling.RemoveAt(i);
        }
    }

    /// <summary>
    /// Goes to the hole, which eats it. The shield can send it back.
    /// </summary>
    /// <returns>True once it is eaten.</returns>
    private bool Fall(FallingBall falling, float deltaTime)
    {
        BallEntity ball = falling.Ball;
        Vector2 position = ball.transform.position;
        Vector2 offset = Center - position;
        if (offset.magnitude <= _hole.GRadius)
        {
            EatBall(ball);
            return true;
        }

        if (Time.time >= falling.StunEnd) falling.Velocity = Vector2.MoveTowards(falling.Velocity, offset.normalized * GetBallSpeed(), BallAcceleration * deltaTime);
        position += falling.Velocity * deltaTime;
        if (_shield != null && _shield.Bounce(ball.ColliderRadius, ref position, ref falling.Velocity)) falling.StunEnd = Time.time + StunDuration;
        ball.transform.position = position;
        return false;
    }

    /// <summary>
    /// A burnt ball flies with the ray and shrinks.
    /// </summary>
    /// <returns>True once it is gone.</returns>
    private static bool Vanish(FallingBall falling, float deltaTime)
    {
        falling.BurnTime += deltaTime;
        if (falling.BurnTime >= BurnDuration)
        {
            BallPoolManager.Instance.ReleaseBall(falling.Ball);
            return true;
        }
        falling.Ball.transform.position += (Vector3)falling.Velocity * deltaTime;
        falling.Ball.transform.localScale = Vector3.one * (1f - falling.BurnTime / BurnDuration);
        return false;
    }

    private void EatBall(BallEntity ball)
    {
        // So many balls would make the hole huge: it only grows at the end
        float radius = _hole.GRadius;
        Score += _hole.ConsumeEntity(ball.gameObject, _bonus);
        _hole.GRadius = radius;
    }

    #endregion

    #region Visuals

    private void LockView()
    {
        if (_hasLocked || CameraController.Instance == null) return;

        // Far enough to see the shield turn around the hole and the balls come
        _hasLocked = true;
        CameraController.Instance.LockOn(Center, 9f + 3f * _hole.GRadius, 1.6f);
    }

    private void Show()
    {
        float unit = Unit;
        float touched = Mathf.InverseLerp(0.55f, 1f, _fireLength);
        float heat = Mathf.Max(_fire * 0.6f * touched, _eaten, _strength);
        if (_isEating && _sun != null) ReadSun();

        _screen.Hole = new Vector4(_hole.GRadius / unit, heat, 0f, 0f);
        _screen.Sun = new Vector4(_sunDistance, _sunAngle, Mathf.Max(_sunRadius, 0.01f), _sunHeat);
        _screen.Meal = new Vector4(_fireLength > 0f ? _fire : 0f, _fireLength, _eaten, _pull);
        _screen.Phase = new Vector4(_dark, _birth, _strength, !_isEating && _sunRadius > 0.05f && _birth < 0f && _sun != null ? 1f : 0f);
        _screen.Jet = new Vector4(_angle * Mathf.Deg2Rad, _length / unit, _width / unit, _warning);
        _screen.Draw(Center, unit);

        // The ground around the hole takes the color of the fire
        GroundWeight ground = _holeVisuals.Ground;
        ground.Light = Color.Lerp(_groundLight, GroundLight, heat);
        ground.LightStrength = Mathf.Lerp(_groundStrength, 1.4f, heat) * (1f - _dark);
        float reach = GroundReach * unit * Mathf.Max(_strength, _eaten);
        ground.LightFade = _groundFade + reach;
        ground.Radius = _hole.GRadius + _holeVisuals.AttractShaderOffset + reach;
    }

    #endregion

    // A ball sent back to its pool still exists, but switched off
    private static bool IsInGame(BallEntity ball) => ball != null && ball.isActiveAndEnabled;

    private static Vector2 GetDirection(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
}
