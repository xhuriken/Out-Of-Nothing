using UnityEngine;

/// <summary>
/// The energy of a machine, as a ring in four quarters: one for each beat of the measure, clockwise from the top.
/// The charge starts from the beat of the last strike and comes back to it: that is when the machine strikes again.
/// The charge that was paid does not go back. It is swept away while the new one follows it.
/// The green pearl slides on this ring.
/// For a machine that does not follow the music, the ring is a plain tank: it fills from the top.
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
    [Tooltip("Half of the space between two quarters.")]
    private float _gap = 0.18f;
    [SerializeField] private Color _color = new Color(1f, 0.92f, 0f);

    // The old charge leaves during the first beat, fast at first
    private const float SweepPower = 2.2f;

    // Time to go from gray to the color of the gauge when the current comes
    private const float ColorDuration = 0.35f;

    // Energy that leaves without a strike goes down softly: time for the whole ring
    private const float DropDuration = 1.2f;

    // How fast the beats slide to their new spaces when the machine is turned, per second
    private const float TurnSpeed = 16f;
    private const float LookRadius = 4f;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int LineId = Shader.PropertyToID("_Line");
    private static readonly int CutId = Shader.PropertyToID("_Cut");
    private static readonly int LitId = Shader.PropertyToID("_Lit");

    private MaterialPropertyBlock _block;
    private float _power;
    private float _charge;
    private float _shownTurns;

    /// <summary>
    /// How much the four quarters are pushed towards the center, on each axis.
    /// </summary>
    public float Shift { get; set; }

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

        _power = Mathf.MoveTowards(_power, _machine.IsPowered ? 1f : 0f, Time.deltaTime / ColorDuration);
        float since = _machine.BeatsSinceStrike;
        bool isSweeping = since < 1f;
        _charge = isSweeping ? _machine.Charge : Mathf.Max(_machine.Charge, _charge - Time.deltaTime / DropDuration);
        if (!CameraController.IsInView(transform.position, LookRadius)) return;

        float swept = isSweeping ? 1f - Mathf.Pow(1f - Mathf.Clamp01(since), SweepPower) : 1f;
        Color color = Color.Lerp(Color.gray, _color, Mathf.SmoothStep(0f, 1f, _power));
        Show(color, Mathf.Repeat(_machine.ChargeStart - 1 + _shownTurns, PowerTickManager.BeatsPerMeasure), _charge, swept);
    }

    /// <summary>
    /// The look of the gauge without a game around it.
    /// </summary>
    private void ShowFull()
    {
        if (_renderer != null) Show(_color, 0, 1f, 1f);
    }

    /// <param name="start">Quarter the charge starts from, from 0 to 4, before the machine is turned.</param>
    /// <param name="charge">Part of the ring the new charge fills, from 0 to 1.</param>
    /// <param name="swept">Part of the ring the old charge has already left.</param>
    private void Show(Color color, float start, float charge, float swept)
    {
        Vector2 size = _halfSize + Vector2.one * (_thickness + Mathf.Max(0f, -Shift));
        _block ??= new MaterialPropertyBlock();
        _block.SetColor(ColorId, color);
        _block.SetVector(LineId, new Vector4(_halfSize.x, _halfSize.y, _corner, _thickness / 2f));
        _block.SetVector(CutId, new Vector4(_gap, Shift, size.x, size.y));
        _block.SetVector(LitId, new Vector4(start, charge * PowerTickManager.BeatsPerMeasure, swept * PowerTickManager.BeatsPerMeasure));
        _renderer.SetPropertyBlock(_block);
        _renderer.localBounds = new Bounds(Vector3.zero, size * 2f);
    }

    #region Places

    /// <summary>
    /// Finds a place on the ring, in the world. A beat is always in a space between two quarters. 1 is the highest one, then clockwise.
    /// </summary>
    /// <param name="beat">From 1 to 5, which is 1 again. 1.5 is halfway between the first beat and the second one.</param>
    public Vector3 GetPlace(float beat)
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
        return transform.TransformPoint(place);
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
