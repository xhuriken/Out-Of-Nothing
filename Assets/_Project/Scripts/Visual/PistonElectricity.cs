using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The electricity of a piston: the four electrodes in the corners of the box strike the surface of the ball while a hit charges it,
/// and a core on the ball gets as large as the charge.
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
    [Tooltip("Everything that is drawn on the box. It kicks back when the ball leaves, the colliders do not.")]
    [SerializeField] private Transform _boxVisual;

    [Header("Charge")]
    [SerializeField] private float _coreRadius = 0.24f;
    [Tooltip("Part of the charge that shows up in one second.")]
    [SerializeField] private float _fillSpeed = 3f;
    [Tooltip("Tip of the electrodes, from the center of the box, on each axis.")]
    [SerializeField] private float _electrode = 0.56f;
    [Tooltip("Time the arcs need to go out once the plate is at its lowest.")]
    [SerializeField, Min(0.01f)] private float _arcFade = 0.12f;
    [Tooltip("Sparks of an electrode for a hit that fills the piston at once. An empty piston has one.")]
    [SerializeField] private int _hitSparks = 4;

    [Header("Ejection")]
    [SerializeField] private int _ejectionSparks = 8;
    [SerializeField] private float _flashRadius = 0.7f;
    [SerializeField] private float _flashDuration = 0.2f;
    [Tooltip("How far the box kicks back.")]
    [SerializeField] private float _kick = 0.07f;

    // Everything is drawn within this distance of the machine
    private const float LookRadius = 2f;

    private const int ElectrodeCount = 4;

    // Depth of the plate from which the arcs have all their strength
    private const float FullPress = 0.5f;

    private Color _coreColor;
    private Color _flashColor;
    private float _charge;
    private float _shownCharge;
    private float _press;
    private float _strike;
    private BallEntity _ball;

    private Vector2 Center => transform.position;

    private void Awake()
    {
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
    /// Sets what there is to show.
    /// </summary>
    /// <param name="charge">Part of the piston that is full, from 0 to 1.</param>
    /// <param name="press">How deep the plate is while a hit charges the ball, else 0.</param>
    /// <param name="ball">The ball in the box, if there is one.</param>
    public void Show(float charge, float press, BallEntity ball)
    {
        _ball = ball;
        if (_charge == charge && _press == press) return;

        _charge = charge;
        _press = press;
        enabled = true;
    }

    /// <summary>
    /// Throws the few sparks of a hit out of the electrodes.
    /// </summary>
    /// <param name="force">Part of the piston the hit fills, from 0 to 1.</param>
    public void Spark(float force)
    {
        for (int i = 0; i < ElectrodeCount; i++)
        {
            Vector2 tip = GetElectrode(i);
            Burst(tip, (Center - tip).normalized, 60f, Mathf.Max(1, Mathf.RoundToInt(_hitSparks * force)), 3f);
        }
    }

    /// <summary>
    /// Lets the new ball go: the box kicks back a little.
    /// </summary>
    public void Eject(Vector2 direction)
    {
        Vector2 door = Center + direction;
        Burst(door, direction, 30f, _ejectionSparks, 7f);
        Flash(door);

        DOTween.Kill(_boxVisual, true);
        _boxVisual.DOPunchPosition(transform.InverseTransformDirection(-direction) * _kick, 0.3f, 6, 0.5f);
    }

    private void LateUpdate()
    {
        _shownCharge = Mathf.MoveTowards(_shownCharge, _charge, _fillSpeed * Time.deltaTime);
        _strike = _ball == null ? 0f : Mathf.Max(Mathf.Clamp01(_press / FullPress), _strike - Time.deltaTime / _arcFade);
        enabled = _shownCharge > 0f || _charge > 0f || _strike > 0f;

        // Out of the screen too: this component stops when the piston is empty, and the core must not stay full
        ShowCore();

        // From far away the arcs are smaller than a pixel: only the core tells the charge
        _arcs.Clear();
        float strength = _strike * (1f - CameraController.Simplicity);
        if (strength > 0f && CameraController.IsInView(Center, LookRadius))
        {
            for (int i = 0; i < ElectrodeCount; i++)
            {
                Vector2 tip = GetElectrode(i);
                _arcs.Add(tip, GetSurface(tip), strength, i * 101);
            }
        }
        _arcs.Show();
    }

    /// <summary>
    /// Finds the tip of the electrode in one corner of the box.
    /// </summary>
    private Vector2 GetElectrode(int corner)
    {
        return transform.TransformPoint(new Vector2(corner % 2 == 0 ? -_electrode : _electrode, corner < 2 ? -_electrode : _electrode));
    }

    /// <summary>
    /// Finds the place of the ball that faces a point. The ball can be squeezed: it is about to become another one.
    /// </summary>
    private Vector2 GetSurface(Vector2 from)
    {
        Transform ball = _ball.transform;
        Vector2 side = ball.InverseTransformDirection(from - (Vector2)ball.position);
        return ball.TransformPoint(side.normalized * _ball.ColliderRadius);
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
    /// Throws sparks around a direction.
    /// </summary>
    private void Burst(Vector2 position, Vector2 direction, float spread, int count, float speed)
    {
        if (!CameraController.IsInView(position, LookRadius)) return;

        count = Mathf.CeilToInt(count * (1f - CameraController.Simplicity));
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction * (speed * Random.Range(0.25f, 1f));
            _sparks.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity }, 1);
        }
    }

    private void Flash(Vector2 position)
    {
        DOTween.Kill(this);
        _flash.gameObject.SetActive(true);
        _flash.transform.position = position;
        DOVirtual.Float(0f, 1f, _flashDuration, progress =>
        {
            Color color = _flashColor;
            color.a *= (1f - progress) * (1f - progress);
            _flash.ColorInner = color;
            _flash.Radius = _flashRadius * Mathf.Lerp(0.4f, 1f, progress);
        }).SetEase(Ease.OutQuad).SetTarget(this).OnComplete(() => _flash.gameObject.SetActive(false));
    }
}
