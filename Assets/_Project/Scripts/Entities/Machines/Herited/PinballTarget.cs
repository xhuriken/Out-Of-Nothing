using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// What a target does to the ball that hits it, on top of its points.
/// </summary>
public enum PinballTargetEffect
{
    None,
    Copy, // A second ball
    Time // More time to play
}

/// <summary>
/// A target of a pinball. It sticks to the circle of a core, slides along it in the hand of the player, follows it and takes its color.
/// Dropped inside a circle, it goes to the nearest free place of the edge.
/// Lit, it gives its points times the number of balls in play, then goes off for a moment.
/// Needs no energy. For the other balls it is a plain obstacle.
/// </summary>
public class PinballTarget : MachineEntity
{
    [Header("Target Settings")]
    [SerializeField] private int _points = 1;
    [SerializeField]
    [Tooltip("Time before it lights up again, in seconds.")]
    private float _relightDuration = 3f;
    [SerializeField] private PinballTargetEffect _effect;
    [SerializeField]
    [Tooltip("A special target has its own color, and the yellow balls cannot light it up.")]
    private bool _isSpecial;
    [SerializeField] private Color _specialColor = Color.white;

    [Header("Visuals")]
    [SerializeField] private Transform _visual;
    [SerializeField] private Disc _border;
    [SerializeField]
    [Tooltip("Full when the target is lit. When it is off, it grows until the end of the wait.")]
    private Disc _light;
    [SerializeField]
    [Tooltip("Line to the core while the player moves one of them, and spark of the hits.")]
    private Line _link;
    [SerializeField] private float _punchScale = 0.3f;
    [SerializeField] private float _punchDuration = 0.25f;

    // In the hand of the player, it sticks from this distance of a circle
    private const float MagnetDistance = 1f;
    private const float MagnetPull = 30f;

    // A hit sends a spark of the color of the ball to the core
    private const float SparkDuration = 0.3f;
    private const float SparkLength = 0.4f;
    private const float SparkWidth = 0.13f;
    private const float FlashFading = 3f;

    // Light of a target that is off: it grows until it is lit
    private const float ChargeAlpha = 0.3f;

    private float _relightTime;
    private bool _wasLit;

    private Color _flashColor;
    private float _flash;

    private Vector2 _sparkStart;
    private Vector2 _sparkEnd;
    private Color _sparkColor;
    private float _sparkWidth;
    private float _sparkTime = float.NegativeInfinity;
    private float _linkWidth;

    protected override void Awake()
    {
        base.Awake();
        _linkWidth = _link.Thickness;
    }

    /// <summary>
    /// The core this target is stuck to, null when it is free.
    /// </summary>
    public PinballCore Core { get; private set; }

    /// <summary>
    /// Its place on the circle, in degrees from the exit of the core.
    /// </summary>
    public float Angle { get; private set; }

    public int Points => _points;
    public PinballTargetEffect Effect => _effect;
    public bool IsLit => Time.time >= _relightTime;

    public void TurnOff()
    {
        _relightTime = Time.time + _relightDuration;
        Punch();
    }

    public void Relight()
    {
        if (!_isSpecial) _relightTime = 0f;
    }

    /// <summary>
    /// Shows a hit.
    /// </summary>
    public void Punch()
    {
        _visual.DOKill();
        _visual.localScale = Vector3.one;
        _visual.DOPunchScale(Vector3.one * _punchScale, _punchDuration, 6);
    }

    /// <summary>
    /// Colors the edge for a moment, to show which ball hit it.
    /// </summary>
    public void Flash(Color color)
    {
        _flashColor = color;
        _flash = 1f;
    }

    /// <summary>
    /// Shows a line of light that travels between two places.
    /// </summary>
    /// <param name="power">Makes it wider: a hit with more points is easy to see.</param>
    public void SendSpark(Vector2 from, Vector2 to, Color color, float power)
    {
        _sparkStart = from;
        _sparkEnd = to;
        _sparkColor = color;
        _sparkWidth = SparkWidth * power;
        _sparkTime = Time.time;
    }

    /// <summary>
    /// Leaves the circle.
    /// </summary>
    public void Detach()
    {
        if (Core != null) Core.RemoveTarget(this);
        Core = null;
    }

    private bool TryAttach(PinballCore core, Vector2 position)
    {
        if (core == null || !core.TryFindPlace(this, position, out float angle)) return false;

        if (core != Core) Detach();
        Core = core;
        Angle = angle;
        core.AddTarget(this);
        return true;
    }

    public override bool OnDragStart()
    {
        Detach();
        return base.OnDragStart();
    }

    /// <summary>
    /// Follows the hand, or slides along a circle when the hand is close to it.
    /// </summary>
    public override void OnDragUpdate(Vector2 velocity)
    {
        // With a whole selection in the hand, each object keeps its place in it
        GameInputManager input = GameInputManager.Instance;
        if (input != null && ReferenceEquals(input.CurrentDraggedObject, this))
        {
            Vector2 hand = input.GetCursorWorldPosition();
            PinballCore core = PinballCore.FindNear(hand, MagnetDistance);
            bool isNearEdge = core != null && Vector2.Distance(hand, core.transform.position) > core.FieldRadius - MagnetDistance;
            if (isNearEdge && TryAttach(core, hand)) velocity = (core.GetPlacePosition(Angle) - (Vector2)transform.position) * MagnetPull;
            else Detach();
        }

        base.OnDragUpdate(velocity);
    }

    protected override void OnDisable()
    {
        Detach();
        _visual.DOKill();
        _visual.localScale = Vector3.one;
        base.OnDisable();
    }

    private void Update()
    {
        // Also after a load, or when a core is dropped on it
        if (Core == null && !IsBeingDragged && !IsAttracted)
        {
            PinballCore near = PinballCore.FindNear(transform.position, 0f);
            if (near != null && !near.IsBeingDragged) TryAttach(near, transform.position);
        }

        if (!IsOnScreen) return;

        PinballCore core = Core;
        Color color = core != null ? core.Color : Color.gray;
        _flash = Mathf.MoveTowards(_flash, 0f, FlashFading * Time.deltaTime);
        _border.Color = Color.Lerp(color, _flashColor, _flash);
        ShowLight(_isSpecial ? _specialColor : color);

        bool isLinkShown = core != null && (IsBeingDragged || core.IsBeingDragged);
        float sparkAge = (Time.time - _sparkTime) / SparkDuration;
        bool isSparkShown = !isLinkShown && sparkAge < 1f;
        _link.gameObject.SetActive(isLinkShown || isSparkShown);
        if (isSparkShown) ShowSpark(sparkAge);
        if (!isLinkShown) return;

        _link.Color = color;
        _link.Thickness = _linkWidth;
        _link.Start = Vector3.zero;
        _link.End = _link.transform.InverseTransformPoint(core.transform.position);
    }

    private void ShowLight(Color color)
    {
        _light.gameObject.SetActive(Core != null);
        if (Core == null) return;

        bool isLit = IsLit;
        if (isLit && !_wasLit) Punch();
        _wasLit = isLit;

        if (!isLit) color.a = ChargeAlpha;
        _light.Color = color;
        float charge = isLit ? 1f : 1f - Mathf.Clamp01((_relightTime - Time.time) / _relightDuration);
        _light.transform.localScale = Vector3.one * charge;
    }

    private void ShowSpark(float age)
    {
        // The tail starts later than the head, and both end together
        float head = Mathf.Clamp01(age / (1f - SparkLength));
        float tail = Mathf.Clamp01((age - SparkLength) / (1f - SparkLength));
        _link.Color = _sparkColor;
        _link.Thickness = _sparkWidth;
        _link.Start = _link.transform.InverseTransformPoint(Vector2.Lerp(_sparkStart, _sparkEnd, tail));
        _link.End = _link.transform.InverseTransformPoint(Vector2.Lerp(_sparkStart, _sparkEnd, head));
    }

    private void LateUpdate()
    {
        if (Core == null || IsBeingDragged) return;

        // The black hole takes it from the circle
        if (IsAttracted)
        {
            Detach();
            return;
        }

        Vector3 place = Core.GetPlacePosition(Angle);
        if ((transform.position - place).sqrMagnitude > 0.000001f) transform.position = place;
    }

    protected override void OnDrawGizmos()
    {
        // No energy, so no connection radius to draw
    }
}
