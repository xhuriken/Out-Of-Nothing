using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The electricity of a piston: lightning that comes down the coil on each hit, arcs that fill the box with the charge,
/// and the bang that throws the yellow ball out.
/// Only enabled while there is something to show, so an empty piston costs nothing.
/// </summary>
public class PistonElectricity : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ElectricArcs _arcs;
    [SerializeField] private ParticleSystem _sparks;
    [Tooltip("Plasma in the middle of the box, as large as the charge.")]
    [SerializeField] private Disc _core;
    [SerializeField] private Disc _flash;
    [Tooltip("The plate: the lightning of a hit starts there.")]
    [SerializeField] private Transform _plate;
    [Tooltip("Everything that is drawn on the box. It kicks back when the ball leaves, the colliders do not.")]
    [SerializeField] private Transform _boxVisual;

    [Header("Charge")]
    [SerializeField] private float _coreRadius = 0.24f;
    [Tooltip("Part of the charge that shows up in one second.")]
    [SerializeField] private float _fillSpeed = 3f;
    [Tooltip("Arcs between the core and the box when the piston is full.")]
    [SerializeField] private int _fullArcs = 9;
    [Tooltip("Distance from the center to the inside of the box.")]
    [SerializeField] private float _boxExtent = 0.88f;

    [Header("Hit")]
    [SerializeField] private float _strikeDuration = 0.3f;
    [Tooltip("Bolts of a hit that fills the piston at once.")]
    [SerializeField] private int _strikeBolts = 4;
    [SerializeField] private int _strikeSparks = 16;

    [Header("Ejection")]
    [Tooltip("Time the lightning holds on to the ball that leaves.")]
    [SerializeField] private float _tetherDuration = 0.45f;
    [SerializeField] private int _tetherBolts = 4;
    [SerializeField] private int _ejectionSparks = 90;
    [SerializeField] private float _flashRadius = 1.7f;
    [SerializeField] private float _flashDuration = 0.3f;
    [Tooltip("How far the box kicks back.")]
    [SerializeField] private float _kick = 0.22f;

    // Everything is drawn within this distance of the machine
    private const float LookRadius = 6f;

    // Time between two throws of sparks, for the effects that last
    private const float SparkPeriod = 0.04f;

    private const float PlateHalfWidth = 0.6f;

    /// <summary>
    /// An arc between the core and the box. It slides along the wall, then dies and starts again somewhere else.
    /// </summary>
    private struct WallArc
    {
        public float Place; // Along the four sides, from 0 to 4
        public float Speed;
        public float StartTime;
        public float Duration;
        public int Seed;
    }

    private WallArc[] _wallArcs;
    private Color _coreColor;
    private Color _flashColor;
    private float _charge;
    private float _shownCharge;
    private float _nextSparks;

    private float _strikeEnd;
    private float _strikeForce;

    private float _forgeStart;
    private float _forgeDuration;
    private bool _isForging;
    private bool _hasSwapped;

    private BallEntity _leavingBall;
    private Vector2 _exitDirection;
    private float _tetherEnd;

    /// <summary>
    /// Part of the piston that is full, from 0 to 1.
    /// </summary>
    public float Charge
    {
        set
        {
            if (_charge == value) return;

            _charge = value;
            enabled = true;
        }
    }

    private Vector2 Center => transform.position;

    private void Awake()
    {
        _wallArcs = new WallArc[_fullArcs];
        _coreColor = _core.Color;
        _flashColor = _flash.ColorInner;
        _flash.gameObject.SetActive(false);
        enabled = false;
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
    }

    /// <summary>
    /// Sends the lightning of a hit from the plate to the box.
    /// </summary>
    /// <param name="force">Part of the piston the hit fills, from 0 to 1.</param>
    public void Strike(float force)
    {
        _strikeForce = force;
        _strikeEnd = Time.time + _strikeDuration;
        enabled = true;

        Vector2 side = transform.right;
        int count = Mathf.CeilToInt(_strikeSparks * force * 0.5f);
        Burst((Vector2)_plate.position + side * PlateHalfWidth, side, 60f, count, 6f);
        Burst((Vector2)_plate.position - side * PlateHalfWidth, -side, 60f, count, 6f);
    }

    /// <summary>
    /// All the electricity goes into the ball of the box, while it turns into another one.
    /// </summary>
    public void Forge(float duration)
    {
        _forgeStart = Time.time;
        _forgeDuration = duration;
        _isForging = true;
        _hasSwapped = false;
        enabled = true;
    }

    /// <summary>
    /// Throws the new ball out: the box kicks back, and the lightning holds on to the ball as long as it can.
    /// </summary>
    public void Eject(BallEntity ball, Vector2 direction)
    {
        _isForging = false;
        _leavingBall = ball;
        _exitDirection = direction;
        _tetherEnd = Time.time + _tetherDuration;
        enabled = true;

        Vector2 door = Center + direction * _boxExtent;
        Burst(door, direction, 40f, _ejectionSparks, 17f);
        Burst(door, -direction, 180f, _ejectionSparks / 3, 7f);
        Flash(door, 1f);

        DOTween.Kill(_boxVisual, true);
        _boxVisual.DOPunchPosition(transform.InverseTransformDirection(-direction) * _kick, 0.4f, 9, 0.6f);
        _boxVisual.DOPunchScale(new Vector3(0.12f, 0.12f), 0.4f, 7, 0.6f);
    }

    private void LateUpdate()
    {
        _shownCharge = Mathf.MoveTowards(_shownCharge, _charge, _fillSpeed * Time.deltaTime);

        bool isStriking = Time.time < _strikeEnd;
        bool isHolding = Time.time < _tetherEnd && _leavingBall != null && _leavingBall.isActiveAndEnabled;
        enabled = _shownCharge > 0f || _charge > 0f || isStriking || _isForging || isHolding;

        // Out of the screen too: this component stops when the piston is empty, and the core must not stay full
        ShowCore();

        _arcs.Clear();
        if (CameraController.IsInView(Center, LookRadius))
        {
            bool throwsSparks = Time.time >= _nextSparks;
            if (throwsSparks) _nextSparks = Time.time + SparkPeriod;

            DrawWallArcs();
            if (isStriking) DrawStrike();
            if (_isForging) DrawForge(throwsSparks);
            if (isHolding) DrawTether(throwsSparks);
        }
        _arcs.Show();
    }

    /// <summary>
    /// Finds a place on the inside of the box, in the space of the machine.
    /// </summary>
    /// <param name="place">Way along the four sides, 1 for each side. It can go around as many times as it wants.</param>
    private Vector2 GetWallPoint(float place)
    {
        place = Mathf.Repeat(place, 4f);
        float along = (Mathf.Repeat(place, 1f) * 2f - 1f) * _boxExtent;
        if (place < 1f) return new Vector2(along, -_boxExtent);
        if (place < 2f) return new Vector2(_boxExtent, along);
        if (place < 3f) return new Vector2(-along, _boxExtent);
        return new Vector2(-_boxExtent, -along);
    }

    /// <summary>
    /// The core gets larger, whiter and less stable with the charge.
    /// </summary>
    private void ShowCore()
    {
        float tremble = Mathf.PerlinNoise1D(Time.time * 18f) - 0.5f;
        _core.Radius = _coreRadius * Mathf.Sqrt(_shownCharge) * (1f + tremble * 0.6f);
        _core.Color = Color.Lerp(_coreColor, Color.white, _shownCharge * (0.5f + tremble));
    }

    /// <summary>
    /// The arcs of the charge. All of them are there while the ball turns into another one.
    /// </summary>
    private void DrawWallArcs()
    {
        int count = _isForging ? _fullArcs : Mathf.CeilToInt(_shownCharge * _fullArcs);
        float strength = _isForging ? 1f : Mathf.Lerp(0.45f, 1f, _shownCharge);
        for (int i = 0; i < count; i++)
        {
            ref WallArc arc = ref _wallArcs[i];
            float age = Time.time - arc.StartTime;
            if (age >= arc.Duration)
            {
                arc = new WallArc
                {
                    Place = Random.Range(0f, 4f),
                    Speed = Random.Range(-1.6f, 1.6f),
                    StartTime = Time.time,
                    Duration = Random.Range(0.25f, 0.6f),
                    Seed = Random.Range(0, 1024)
                };
                age = 0f;
            }

            // It strikes at once, then fades out
            float life = Mathf.Clamp01((arc.Duration - age) / arc.Duration * 2.5f);
            _arcs.Add(Center, transform.TransformPoint(GetWallPoint(arc.Place + arc.Speed * age)), strength * life, arc.Seed);
        }
    }

    private void DrawStrike()
    {
        float left = (_strikeEnd - Time.time) / _strikeDuration;
        int count = Mathf.CeilToInt(_strikeBolts * _strikeForce);
        for (int i = 0; i < count; i++)
        {
            float place = count == 1 ? 0f : Mathf.Lerp(-PlateHalfWidth, PlateHalfWidth, i / (count - 1f));
            _arcs.Add(_plate.TransformPoint(new Vector3(place, 0f)), Center, left, i * 101);
        }
    }

    private void DrawForge(bool throwsSparks)
    {
        float progress = (Time.time - _forgeStart) / _forgeDuration;
        if (throwsSparks) Burst(Center, Random.insideUnitCircle.normalized, 180f, 3, 5f);

        // The new ball takes the place of the old one halfway
        if (_hasSwapped || progress < 0.5f) return;

        _hasSwapped = true;
        Burst(Center, Vector2.up, 180f, _ejectionSparks / 3, 9f);
        Flash(Center, 0.6f);
    }

    private void DrawTether(bool throwsSparks)
    {
        float left = (_tetherEnd - Time.time) / _tetherDuration;
        Vector2 ball = _leavingBall.transform.position;
        Vector2 door = Center + _exitDirection * _boxExtent;
        Vector2 side = Vector2.Perpendicular(_exitDirection) * _boxExtent;
        for (int i = 0; i < _tetherBolts; i++)
        {
            float place = _tetherBolts == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (_tetherBolts - 1f));
            _arcs.Add(door + side * place, ball, left, i * 101);
        }
        if (throwsSparks) Burst(ball, -_exitDirection, 50f, 4, 6f);
    }

    /// <summary>
    /// Throws sparks around a direction.
    /// </summary>
    private void Burst(Vector2 position, Vector2 direction, float spread, int count, float speed)
    {
        if (!CameraController.IsInView(position, LookRadius)) return;

        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction * (speed * Random.Range(0.25f, 1f));
            _sparks.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity }, 1);
        }
    }

    private void Flash(Vector2 position, float force)
    {
        DOTween.Kill(this);
        _flash.gameObject.SetActive(true);
        _flash.transform.position = position;
        DOVirtual.Float(0f, 1f, _flashDuration, progress =>
        {
            Color color = _flashColor;
            color.a *= (1f - progress) * (1f - progress) * force;
            _flash.ColorInner = color;
            _flash.Radius = _flashRadius * force * Mathf.Lerp(0.4f, 1f, progress);
        }).SetEase(Ease.OutQuad).SetTarget(this).OnComplete(() => _flash.gameObject.SetActive(false));
    }
}
