using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// The green ball inside a machine: a pearl on its gauge. Its place says on which beat the machine strikes.
/// At rest only the small pearl shows. When the player looks at the machine, it grows. With Alt, it also shows its three other places, large and bright.
/// Each place lights up on its beat, and opens into a ring when the pearl can go there.
/// A click on a place moves it there. When the player takes it with Alt, it is a ball again.
/// The fire ball uses the same class with another prefab: its place says on which beat the machine strikes one more time.
/// The blue ball too: it is a timer. Its inside has one part for each measure. They fill one by one, and empty when the machine strikes.
/// A click on it changes the number of measures. It is larger than the others, so that its parts can be read.
/// On a bumper, the beat of the strike is the one where it is lit.
/// </summary>
public class BeatPearl : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Ball the pearl turns into when the player takes it.")]
    private BallDataSO _ball;
    [SerializeField]
    [Tooltip("Only for the fire ball: its flames.")]
    private FireLook _fire;
    [SerializeField]
    [Tooltip("Only for the green ball: the prefab of the fire one.")]
    private BeatPearl _fireVersion;
    [SerializeField]
    [Tooltip("Only for the blue ball: the parts inside it, drawn by TimerFace.shader.")]
    private MeshRenderer _face;
    [SerializeField]
    [Tooltip("Only for the green ball: the prefab of the blue one.")]
    private BeatPearl _timerVersion;
    [SerializeField]
    [Tooltip("The pearl itself, drawn like the ball, at the size of the ball.")]
    private Transform _body;
    [SerializeField]
    [Tooltip("Black disc that cuts the gauge around the pearl.")]
    private Disc _halo;
    [SerializeField]
    [Tooltip("The places on the gauge, from beat 1 to beat 4.")]
    private Disc[] _places;

    // Size of the pearl, compared to the ball
    private const float RestSize = 0.3f;
    private const float RevealedSize = 0.56f;
    private const float TimerRestSize = 0.85f;
    private const float TimerRevealedSize = 1f;
    private const float StrikeGrowth = 0.35f;
    private const float StrikeDuration = 0.6f;
    private const float StrikeHeat = 0.3f;

    // Without current there is no strike: the pearl shakes on its beat and turns gray, then comes back before the next one
    private const float ShakeWidth = 0.03f;
    private const float ShakeTurns = 5f;
    private const float ShakeStart = 0.12f;

    // The halo is a bit larger than the ball, whatever its size
    private const float BallRadius = 0.36f;
    private const float HaloWidth = 0.06f;

    // A place is a small dot. It jumps on its beat, then fades until the next one
    private const float PlaceRadius = 0.065f;
    private const float PlaceJump = 0.075f;
    private const float PlaceRestLight = 0.4f;

    // With Alt, the player looks for them: they are larger, brighter, and keep their size from far
    private const float CalledPlaceRadius = 0.13f;
    private const float CalledPlaceLight = 0.85f;
    private const float MaxPlaceScale = 1.8f;

    // Black edge that cuts a place out of the machine behind it
    private const float ShadeWidth = 0.055f;
    private const float PearlJump = 0.15f;

    // The place where the pearl would go is a ring
    private const float TargetRadius = 0.24f;
    private const float TargetThickness = 0.06f;

    // A dot is a ring without a hole
    private const float NoHole = 0.02f;
    private const float MinPlaceRadius = 0.004f;

    private const float EnterDuration = 0.35f;
    private const float ShownBeatsAfterEnter = 3f;

    // How fast things follow, per second
    private const float RevealSpeed = 12f;
    private const float PlaceSpeed = 24f;
    private const float SlideSpeed = 14f;

    // Under this part of its full size, the player can not touch it
    private const float TouchableReveal = 0.4f;
    private const float PlaceClickRadius = 0.35f;
    private const float LookRadius = 4f;

    private static readonly int PartsId = Shader.PropertyToID("_Parts");
    private static readonly int FillId = Shader.PropertyToID("_Fill");

    /// <summary>
    /// What a place looks like now.
    /// </summary>
    private struct PlaceLook
    {
        public bool IsOpen;
        public float Radius;
        public float Hole;
        public float Light;
    }

    private static readonly List<BeatPearl> _pearls = new List<BeatPearl>();

    private readonly Disc[] _shades = new Disc[PowerTickManager.BeatsPerMeasure];
    private readonly PlaceLook[] _looks = new PlaceLook[PowerTickManager.BeatsPerMeasure];
    private TimedMachine _machine;
    private BeatGauge _gauge;

    // Ring of the green ball. The fire ball has none: it only shakes
    private Disc _ring;
    private Color _ringInner;
    private Color _ringOuter;

    private MaterialPropertyBlock _faceProperties;
    private bool _isRevealed;
    private float _reveal;
    private float _shownBeat;
    private Vector3 _enterStart;
    private float _enterTime = Mathf.NegativeInfinity;

    /// <summary>
    /// The prefab of the fire ball on a machine.
    /// </summary>
    public BeatPearl FireVersion => _fireVersion;

    /// <summary>
    /// The prefab of the timer on a machine.
    /// </summary>
    public BeatPearl TimerVersion => _timerVersion;

    /// <summary>
    /// Points of its ball.
    /// </summary>
    public int Points => _ball.pointValue;

    private BeatModule Module => _fire != null ? BeatModule.Fire : _face != null ? BeatModule.Timer : BeatModule.Pearl;

    private bool IsTimer => _face != null;

    // Its place, from 1 to 4. 0 when it is not there
    private int Beat => _machine.GetBeat(Module);

    private bool HasEntered => Time.time - _enterTime > ShownBeatsAfterEnter * PowerTickManager.Instance.BeatDuration;

    private void Awake()
    {
        for (int i = 0; i < _places.Length; i++) _shades[i] = CreateShade(_places[i]);
        _ring = System.Array.Find(_body.GetComponentsInChildren<Disc>(true), disc => disc != _halo);
        if (_ring == null) return;

        _ringInner = _ring.ColorInner;
        _ringOuter = _ring.ColorOuter;
    }

    /// <summary>
    /// The place draws it: it shows and hides with it.
    /// </summary>
    private static Disc CreateShade(Disc place)
    {
        Disc shade = Instantiate(place, place.transform);
        shade.name = "Shade";
        shade.transform.localPosition = Vector3.zero;
        shade.Color = Color.black;
        shade.SortingOrder = place.SortingOrder - 1;
        shade.gameObject.SetActive(true);
        return shade;
    }

    private void OnEnable()
    {
        _pearls.Add(this);
    }

    private void OnDisable()
    {
        _pearls.Remove(this);
        _reveal = 0f;
    }

    public void Setup(TimedMachine machine, BeatGauge gauge)
    {
        _machine = machine;
        _gauge = gauge;
        _shownBeat = Mathf.Max(1, Beat);
        Show();
    }

    /// <summary>
    /// The machine just took its ball: the pearl goes to its place from where the ball was.
    /// </summary>
    public void Enter(Vector3 start)
    {
        _shownBeat = Beat;
        _enterStart = start;
        _enterTime = Time.time;
        Show();
    }

    #region Look

    private void LateUpdate()
    {
        _isRevealed = _machine.ShowsPlaces || !HasEntered;
        _reveal = Mathf.Lerp(_reveal, _isRevealed ? 1f : 0f, GetStep(RevealSpeed));
        if (!_isRevealed && _reveal < 0.01f)
        {
            _reveal = 0f;
            if (Beat == 0) gameObject.SetActive(false);
        }
        if (!CameraController.IsInView(_machine.transform.position, LookRadius)) return;

        if (Beat > 0) _shownBeat = BeatGauge.Slide(_shownBeat, Beat, GetStep(SlideSpeed));
        Show();
    }

    private static float GetStep(float speed) => 1f - Mathf.Exp(-speed * Time.deltaTime);

    private void Show()
    {
        double time = PowerTickManager.Instance.BeatTime;
        int playing = PowerTickManager.GetBeatInMeasure((long)time);
        float part = (float)(time % 1d);
        float jump = (1f - part) * (1f - part);

        bool hasPearl = Beat > 0;
        _body.gameObject.SetActive(hasPearl);
        if (hasPearl) ShowBody(playing == Beat ? jump : 0f, part);

        int target = FindTarget();
        bool areOpen = _isRevealed && (!HasEntered || _machine.ShowsPlacesOf(Module));
        for (int i = 0; i < _places.Length; i++)
        {
            int beat = i + 1;

            // The pearl hides its own one
            _looks[i].IsOpen = areOpen && beat != Beat && beat != _machine.GetTakenBeat(Module);
            ShowPlace(_places[i], _shades[i], ref _looks[i], beat == target, beat == playing ? jump : 0f);
            _places[i].transform.position = _gauge.GetPlace(beat);
        }
    }

    /// <summary>
    /// Finds the place where the pearl would go now: under the mouse, or under the ball that comes. 0 if there is none.
    /// </summary>
    private int FindTarget()
    {
        if (Beat == 0) return _machine.GetTargetBeat(Module);

        GameInputManager input = GameInputManager.Instance;
        return input != null && input.CurrentDraggedObject == null ? FindFreePlace(input.GetCursorWorldPosition()) : 0;
    }

    /// <param name="jump">1 on the beat of the place, then 0 before the next one.</param>
    private void ShowPlace(Disc place, Disc shade, ref PlaceLook look, bool isTarget, float jump)
    {
        float step = GetStep(PlaceSpeed);
        bool isCalled = GameInputManager.HandlesModules;
        float radius = isTarget ? TargetRadius : (isCalled ? CalledPlaceRadius : PlaceRadius) + PlaceJump * jump;
        if (isCalled) radius *= Mathf.Clamp(CameraController.ViewScale, 1f, MaxPlaceScale);
        look.Radius = Mathf.Lerp(look.Radius, look.IsOpen ? radius : 0f, step);
        look.Hole = Mathf.Lerp(look.Hole, isTarget ? 1f : 0f, step);
        look.Light = Mathf.Lerp(look.Light, isTarget ? 1f : Mathf.Lerp(isCalled ? CalledPlaceLight : PlaceRestLight, 1f, jump), step);

        bool isShown = look.Radius > MinPlaceRadius;
        if (place.gameObject.activeSelf != isShown) place.gameObject.SetActive(isShown);
        if (!isShown) return;

        place.Thickness = Mathf.Lerp(look.Radius + NoHole, TargetThickness, look.Hole);
        place.Radius = look.Radius - place.Thickness / 2f;
        Color color = _ball.color * look.Light;
        color.a = 1f;
        place.Color = color;

        float edge = look.Radius + ShadeWidth;
        shade.Thickness = edge + NoHole;
        shade.Radius = edge - shade.Thickness / 2f;
    }

    /// <param name="jump">1 on the beat of the pearl, then 0 before the next one.</param>
    /// <param name="part">Part of the beat already done.</param>
    private void ShowBody(float jump, float part)
    {
        Vector3 place = _gauge.GetPlace(_shownBeat);
        float miss = _machine.IsPowered || !CameraController.ShowsMotion ? 0f : jump * Mathf.Clamp01(part / ShakeStart);
        place.x += ShakeWidth * miss * Mathf.Sin(2f * Mathf.PI * ShakeTurns * part);
        if (_ring != null) TurnGray(miss);

        float entered = Mathf.SmoothStep(0f, 1f, (Time.time - _enterTime) / EnterDuration);
        _body.position = Vector3.Lerp(_enterStart, place, entered);

        // Only for the strikes of its own beat. A machine without a chosen beat burns on each strike
        float left = _machine.ChargeStart == Beat || _machine is BeatMachine { IsFree: true } ? 1f - Mathf.Clamp01(_machine.BeatsSinceStrike * PowerTickManager.Instance.BeatDuration / StrikeDuration) : 0f;
        if (_fire != null) _fire.Hot = StrikeHeat * left * left;
        float growth = Mathf.Max(StrikeGrowth * left * left, PearlJump * jump * _reveal);
        if (IsTimer) ShowFace();
        float size = Mathf.Lerp(IsTimer ? TimerRestSize : RestSize, IsTimer ? TimerRevealedSize : RevealedSize, _reveal) * (1f + growth);
        size = Mathf.Lerp(1f, size, entered);
        _halo.Radius = BallRadius + HaloWidth / size;
        _body.rotation = Quaternion.identity;
        _body.localScale = new Vector3(size, size, 1f);
    }

    private void TurnGray(float amount)
    {
        Color inner = Color.Lerp(_ringInner, Color.gray * _ringInner.maxColorComponent, amount);
        Color outer = Color.Lerp(_ringOuter, Color.gray * _ringOuter.maxColorComponent, amount);
        inner.a = outer.a = 1f;
        if (outer == _ring.ColorOuter) return;

        _ring.ColorInner = inner;
        _ring.ColorOuter = outer;
    }

    /// <summary>
    /// Fills the parts of the timer.
    /// </summary>
    private void ShowFace()
    {
        _faceProperties ??= new MaterialPropertyBlock();
        _faceProperties.SetFloat(PartsId, _machine.TimerMeasures);
        _faceProperties.SetFloat(FillId, _machine.TimerProgress);
        _face.SetPropertyBlock(_faceProperties);
    }

    #endregion

    #region Hand

    /// <summary>
    /// Turns the pearl under the cursor back into a ball, if the player can see it well enough to take it.
    /// </summary>
    /// <returns>Null if there is no such pearl.</returns>
    public static BallEntity TakeAt(Vector2 cursor, float radius)
    {
        BeatPearl nearest = FindAt(cursor, radius);
        if (nearest == null) return null;

        BallEntity ball = BallPoolManager.Instance.SpawnBall(nearest._ball, nearest._body.position);
        nearest._machine.LetModuleGo(ball);
        return ball;
    }

    /// <summary>
    /// Tells if there is a pearl to take under the cursor.
    /// </summary>
    public static bool IsAt(Vector2 cursor, float radius) => FindAt(cursor, radius) != null;

    private static BeatPearl FindAt(Vector2 cursor, float radius)
    {
        BeatPearl nearest = null;
        foreach (BeatPearl pearl in _pearls)
        {
            if (pearl._reveal < TouchableReveal || pearl.Beat == 0) continue;

            float distance = Vector2.Distance(cursor, pearl._body.position);
            if (distance >= radius) continue;

            nearest = pearl;
            radius = distance;
        }
        return nearest;
    }

    /// <summary>
    /// Changes the measures of the timer under the cursor.
    /// </summary>
    /// <returns>False if there is no timer there.</returns>
    public static bool ClickTimer(Vector2 cursor)
    {
        foreach (BeatPearl pearl in _pearls)
        {
            if (!pearl.IsTimer || pearl.Beat == 0 || pearl._reveal < TouchableReveal || Vector2.Distance(cursor, pearl._body.position) > PlaceClickRadius) continue;

            pearl._machine.ChangeTimer();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Moves a pearl to the free place under the cursor.
    /// </summary>
    /// <returns>False if there is no such place.</returns>
    public static bool MoveTo(Vector2 cursor)
    {
        foreach (BeatPearl pearl in _pearls)
        {
            int beat = pearl.FindFreePlace(cursor);
            if (beat == 0) continue;

            pearl._machine.SetBeat(pearl.Module, beat);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Finds the beat of the free place under the cursor. 0 if there is none, or if the player can not see it yet.
    /// </summary>
    private int FindFreePlace(Vector2 cursor)
    {
        if (_reveal < TouchableReveal || Beat == 0 || !_machine.ShowsPlacesOf(Module) || _gauge.GetDistance(cursor) > PlaceClickRadius) return 0;

        int beat = _gauge.GetNearestBeat(cursor);
        return beat == Beat || beat == _machine.GetTakenBeat(Module) ? 0 : beat;
    }

    #endregion
}
