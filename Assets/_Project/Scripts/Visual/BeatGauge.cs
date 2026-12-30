using Shapes;
using UnityEngine;

/// <summary>
/// The energy of a machine, as a ring of bars: one for each spark of its price. Each spark that comes lights one.
/// The four beats of the measure are places on this ring, clockwise from the top. The pearls stay there, whatever the number of bars.
/// The bars start from the beat of the last strike and come back to it: that is when the machine strikes again.
/// The charge that was paid does not go back. It is swept away while the new one follows it.
/// For a machine that does not follow the music, the ring is a plain tank: it fills from the top.
/// The ring also says what happens to the machine, one sign at a time. Yellow is the energy, white is the tempo, gray is no current:
/// a white mark goes around while it waits for its beat, the empty bars light up when a spark comes, the ring closes on a yellow heart for a strike,
/// the heart breathes when only the balls are missing, and the whole machine is dark without current.
/// </summary>
[ExecuteAlways]
public class BeatGauge : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Without a machine, the gauge is full.")]
    private MachineEntity _machine;
    [SerializeField]
    [Tooltip("Square that carries the shader of the gauge. Empty for a machine that shows its energy in its own way: the ring only holds the pearl.")]
    private MeshRenderer _renderer;

    [Header("Shape")]
    [SerializeField]
    [Tooltip("Half of the size, up to the middle of the line.")]
    private Vector2 _halfSize = Vector2.one;
    [SerializeField]
    [Tooltip("Radius of the corners. The same as the half size for a circle.")]
    private float _corner = 0.2f;
    [SerializeField] private float _thickness = 0.1f;
    [SerializeField]
    [Tooltip("Half of the space on a beat.")]
    private float _gap = 0.18f;
    [SerializeField] private Color _color = new Color(1f, 0.92f, 0f);

    // Only for a copy without its machine
    [SerializeField, HideInInspector] private int _bars = PowerTickManager.BeatsPerMeasure;

    // The old charge leaves during the first beat, fast at first
    private const float SweepPower = 2.2f;

    // Every sign comes at once or fades, always at the same two speeds
    private const float LightDuration = 0.12f;
    private const float FadeDuration = 0.35f;

    // The ring closes just before the strike
    private const float CloseDuration = 0.2f;
    private const float CloseShift = 0.06f;
    private const float StrikeHeart = 0.16f;
    private const float WaitingHeart = 0.1f;

    // The white mark is hardly larger than the line. A spark hides it for this part of its own sign, so it is back on the next beat.
    // Without current, it is pale
    private const float MarkBreak = 0.5f;
    private const float MarkSize = 1.15f;
    private const float MarkLight = 0.85f;
    private const float PaleMarkLight = 0.2f;

    // What is left of the colors of the machine without current
    private const float DarkLight = 0.45f;

    // Energy that leaves without a strike goes down softly: time for the whole ring
    private const float DropDuration = 1.2f;

    // How fast the beats slide to their new spaces when the machine is turned, per second
    private const float TurnSpeed = 16f;
    private const float LookRadius = 4f;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int LineId = Shader.PropertyToID("_Line");
    private static readonly int CutId = Shader.PropertyToID("_Cut");
    private static readonly int BarsId = Shader.PropertyToID("_Bars");
    private static readonly int LitId = Shader.PropertyToID("_Lit");
    private static readonly int MarkId = Shader.PropertyToID("_Mark");
    private static readonly int HeartId = Shader.PropertyToID("_Heart");

    private MaterialPropertyBlock _block;
    private float _power;
    private float _charge; // In bars
    private float _shownTurns;

    // How much of each sign shows, from 0 to 1
    private float _strike;
    private float _spark;
    private float _mark;
    private float _waiting;

    // Null when the machine does not move the quarters itself
    private float? _carriedShift;

    // The shapes of the machine, with the colors its scripts gave them and the ones they show
    private ShapeRenderer[] _shapes;
    private Color[] _givenColors;
    private Color[] _shownColors;
    private float _bodyLight = 1f;

    /// <summary>
    /// How much the four quarters are pushed towards the center, on each axis. They close by themselves for a strike.
    /// A machine that carries them on its own parts sets it instead: these parts already show the strike.
    /// </summary>
    public float Shift
    {
        get => _carriedShift ?? CloseShift * _strike * _strike;
        set => _carriedShift = value;
    }

    /// <summary>
    /// Bars of the whole ring. It comes from the price of the machine.
    /// </summary>
    public int Bars => _machine != null ? _machine.Bars : _bars;

    /// <summary>
    /// Color of the gauge when it has current.
    /// </summary>
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            ShowFull();
        }
    }

    // Spaces between beat 1 and the top of the machine: beat 1 is always the highest space, whatever the angle.
    // At 45 degrees two spaces are as high as each other. It is the left one, and it does not hesitate
    private int Turns => Mathf.FloorToInt(transform.eulerAngles.z / 90f + 0.45f);

    private bool IsLive => _machine != null && Application.isPlaying;

    private void OnEnable()
    {
        _shownTurns = Turns;
        ShowFull();
        if (IsLive && _shapes == null) FindShapes();
    }

    private void OnValidate()
    {
        ShowFull();
    }

    private void LateUpdate()
    {
        if (!IsLive) return;

        _shownTurns = Slide(_shownTurns, Turns, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
        if (_renderer == null || PowerTickManager.Instance == null) return;

        float since = _machine.BeatsSinceStrike;
        bool isSweeping = since < 1f;
        UpdateCharge(isSweeping);
        UpdateSigns(PowerTickManager.Instance.BeatDuration);
        if (!CameraController.IsInView(transform.position, LookRadius)) return;

        float power = Mathf.SmoothStep(0f, 1f, _power);
        LightBody(Mathf.Lerp(DarkLight, 1f, power));

        // The mark is on beat 1 when the measure starts, and takes one beat to go to the next place
        double time = PowerTickManager.Instance.BeatTime;
        Vector2 place = GetLocalPlace(1f + (float)(time % PowerTickManager.BeatsPerMeasure));
        Vector4 mark = new Vector4(place.x, place.y, _thickness / 2f * MarkSize * _mark, Mathf.Lerp(PaleMarkLight, MarkLight, power));

        // The heart is where the ball goes. It breathes like the rest of the machine
        Vector2 center = transform.InverseTransformPoint(_machine.CapturePosition);
        float strike = _strike * _strike;
        float breath = 0.5f - 0.5f * Mathf.Cos((float)(time % 2d) * Mathf.PI);
        float radius = Mathf.Max(StrikeHeart * strike, WaitingHeart * Mathf.SmoothStep(0f, 1f, _waiting));
        Vector4 heart = new Vector4(center.x, center.y, radius, Mathf.Max(strike, breath));

        float swept = isSweeping ? 1f - Mathf.Pow(1f - Mathf.Clamp01(since), SweepPower) : 1f;
        float start = Mathf.Repeat(_machine.ChargeStart - 1 + _shownTurns, PowerTickManager.BeatsPerMeasure);
        Show(Color.Lerp(Color.gray, _color, power), start, _charge, swept * Bars, mark, heart);
    }

    /// <summary>
    /// The bars of the sparks that just came light up as a whole, all together.
    /// </summary>
    private void UpdateCharge(bool isSweeping)
    {
        int bars = Bars;
        float charge = _machine.Charge * bars;
        if (_charge < charge) _charge = Mathf.Min(charge, _charge + Mathf.Max(1f, charge - _charge) * Time.deltaTime / LightDuration);
        else _charge = isSweeping ? charge : Mathf.Max(charge, _charge - bars * Time.deltaTime / DropDuration);
    }

    /// <summary>
    /// Only one sign shows at a time: the strike goes before a spark that comes, and both before the white mark. From far, there is none.
    /// </summary>
    private void UpdateSigns(float beatDuration)
    {
        float light = Time.deltaTime / LightDuration;
        float fade = Time.deltaTime / FadeDuration;
        bool isShown = CameraController.ShowsMotion;
        _power = Mathf.MoveTowards(_power, _machine.IsPowered ? 1f : 0f, fade);

        // It is at its strongest exactly on the beat, then goes away. So does the one of a strike that is given up
        float closing = isShown ? 1f - _machine.BeatsBeforeStrike * beatDuration / CloseDuration : 0f;
        _strike = Mathf.Clamp01(Mathf.Max(closing, _strike - fade));
        bool isStriking = _strike > 0f;

        float sparkLeft = 1f - _machine.BeatsSinceSpark * beatDuration / FadeDuration;
        bool isReceiving = isShown && !isStriking && sparkLeft > 0f;
        _spark = Mathf.MoveTowards(_spark, isReceiving ? sparkLeft : 0f, light);

        bool isWaiting = isShown && _machine.IsWaitingForBalls;
        _waiting = Mathf.MoveTowards(_waiting, isWaiting ? 1f : 0f, fade);

        bool isMarked = isShown && _machine is BeatMachine && !isStriking && !isWaiting && sparkLeft < 1f - MarkBreak;
        _mark = Mathf.MoveTowards(_mark, isMarked ? 1f : 0f, light);
    }

    /// <summary>
    /// The look of the gauge without a game around it.
    /// </summary>
    private void ShowFull()
    {
        if (_renderer != null) Show(_color, 0f, Bars, Bars, Vector4.zero, Vector4.zero);
    }

    /// <param name="start">Quarter the charge starts from, from 0 to 4, before the machine is turned.</param>
    /// <param name="charge">Bars the new charge lights. The last one can be half lit.</param>
    /// <param name="swept">Bars the old charge has already left.</param>
    /// <param name="mark">Place of the white mark, its radius and its light.</param>
    /// <param name="heart">The same for the heart.</param>
    private void Show(Color color, float start, float charge, float swept, Vector4 mark, Vector4 heart)
    {
        // The larger spaces are on the beats: around each quarter, or each half for two bars. The bars between two of them share the way
        int bars = Bars;
        int stretch = bars % 4 == 0 ? 1 : bars % 2 == 0 ? 2 : 4;

        Vector2 size = _halfSize + Vector2.one * (_thickness + Mathf.Max(0f, -Shift));
        _block ??= new MaterialPropertyBlock();
        _block.SetColor(ColorId, color);
        _block.SetVector(LineId, new Vector4(_halfSize.x, _halfSize.y, _corner, _thickness / 2f));
        _block.SetVector(CutId, new Vector4(_gap, Shift, size.x, size.y));
        _block.SetVector(BarsId, new Vector4(bars * stretch / (float)PowerTickManager.BeatsPerMeasure, stretch, _spark));
        _block.SetVector(LitId, new Vector4(start, charge, swept));
        _block.SetVector(MarkId, mark);
        _block.SetVector(HeartId, heart);
        _renderer.SetPropertyBlock(_block);
        _renderer.localBounds = new Bounds(Vector3.zero, size * 2f);
    }

    /// <summary>
    /// Keeps what the drawing needs from the machine, whose logic is about to be removed.
    /// </summary>
    public void LeaveMachine()
    {
        _bars = Bars;
        _machine = null;
    }

    #region Body

    /// <summary>
    /// Finds what draws the machine. The pearls come later: they keep their colors.
    /// </summary>
    private void FindShapes()
    {
        _shapes = _machine.GetComponentsInChildren<ShapeRenderer>(true);
        _givenColors = System.Array.ConvertAll(_shapes, shape => shape.Color);
        _shownColors = (Color[])_givenColors.Clone();
    }

    /// <summary>
    /// Without current, all the shapes of the machine get darker. Its scripts can still change their colors: a color that is not the one shown here is a new one.
    /// A ShapeGroup would do it too, but with a single one in the scene, each color given to any shape of the game allocates memory.
    /// </summary>
    /// <param name="light">Part of their colors that is left, from 0 to 1.</param>
    private void LightBody(float light)
    {
        if (light == 1f && _bodyLight == 1f) return;

        _bodyLight = light;
        for (int i = 0; i < _shapes.Length; i++)
        {
            Color current = _shapes[i].Color;
            if (current != _shownColors[i]) _givenColors[i] = current;

            Color color = _givenColors[i] * light;
            color.a = _givenColors[i].a;
            _shownColors[i] = color;
            if (current != color) _shapes[i].Color = color;
        }
    }

    #endregion

    #region Places

    /// <summary>
    /// Finds a place on the ring, in the world. A beat is always between two quarters. 1 is the highest one, then clockwise.
    /// </summary>
    /// <param name="beat">From 1 to 5, which is 1 again. 1.5 is halfway between the first beat and the second one.</param>
    public Vector3 GetPlace(float beat) => transform.TransformPoint(GetLocalPlace(beat));

    private Vector2 GetLocalPlace(float beat)
    {
        float turned = Mathf.Repeat(beat - 1f + _shownTurns, PowerTickManager.BeatsPerMeasure);
        int quarter = Mathf.Min((int)turned, PowerTickManager.BeatsPerMeasure - 1);

        // The four quarters are the same one, turned over: the odd ones go the other way
        float part = quarter % 2 == 0 ? turned - quarter : 1f - (turned - quarter);
        Vector2 straight = _halfSize - Vector2.one * _corner;
        float total = straight.x + straight.y + _corner * Mathf.PI / 2f;
        float way = part * total;

        Vector2 place;
        if (way <= straight.x)
        {
            place = new Vector2(way, _halfSize.y);
        }
        else if (way < total - straight.y)
        {
            float angle = (way - straight.x) / _corner;
            place = straight + _corner * new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }
        else
        {
            place = new Vector2(_halfSize.x, total - way);
        }

        // The line moves with the shift, not the middle of the gap: two quarters meet there
        place.x = Mathf.Max(0f, place.x - Shift * Mathf.Clamp01(place.x / _gap));
        place.y = Mathf.Max(0f, place.y - Shift * Mathf.Clamp01(place.y / _gap));
        if (quarter >= 2) place.x = -place.x;
        if (quarter == 1 || quarter == 2) place.y = -place.y;
        return place;
    }

    /// <summary>
    /// Goes from a beat to another one, by the short way around the ring.
    /// </summary>
    /// <param name="part">Part of the way to do, from 0 to 1.</param>
    public static float Slide(float from, float to, float part)
    {
        const float Half = PowerTickManager.BeatsPerMeasure / 2f;
        float way = Mathf.Repeat(to - from + Half, PowerTickManager.BeatsPerMeasure) - Half;
        return Mathf.Abs(way) < 0.002f ? to : from + way * part;
    }

    /// <summary>
    /// Finds the beat whose place is the nearest.
    /// </summary>
    /// <param name="except">A place that is already taken, from 1 to 4. 0 for none.</param>
    public int GetNearestBeat(Vector2 position, int except = 0)
    {
        int nearest = except == 1 ? 2 : 1;
        for (int beat = nearest + 1; beat <= PowerTickManager.BeatsPerMeasure; beat++)
        {
            if (beat != except && Vector2.Distance(position, GetPlace(beat)) < Vector2.Distance(position, GetPlace(nearest))) nearest = beat;
        }
        return nearest;
    }

    /// <summary>
    /// Finds how far the nearest place is.
    /// </summary>
    public float GetDistance(Vector2 position) => Vector2.Distance(position, GetPlace(GetNearestBeat(position)));

    #endregion
}
