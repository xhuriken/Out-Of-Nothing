using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The black dust behind a part of the menu. It covers its rectangle, breaks into grains on the side it drifts to, and can keep a hole. It is drawn by UIPowder.shader.
/// The other sides must be out of the screen or under another dust. The texts of the menus only show where there is dust, so they come and leave with its grains.
/// The color of the graphic is the light of the smoke inside: two panels that touch have two lights, and this is what tells them apart.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PowderGraphic : Graphic
{
    [Tooltip("Where the grains leave, along one axis. The dust also comes in this direction.")]
    [SerializeField] private Vector2 _drift = Vector2.right;
    [Tooltip("Length of the fraying. The largest grains are half of it.")]
    [SerializeField, Min(1f)] private float _reach = 110f;

    // The smallest grains go this many times farther than the reach, when it rumbles
    private const float Margin = 3.4f;

    // Without tongues nor grains, the dust is solid from this part of the reach before its front
    private const float Solid = 0.6f;

    // The most a tint changes the light of the smoke: the dust stays a dust
    private const float TintPart = 0.55f;

    // The wave rises in the first part of its way, and is lost at the end
    private const float WaveDuration = 2.2f;
    private const float WaveRise = 0.25f;
    private const float WaveDrop = 0.2f;

    // The opening of the smoke runs after the pointer, and closes behind it
    private const float ScreenHeight = 1080f;
    private const float PointerSpeed = 14f;
    private const float WakeSpeed = 2.4f;

    private static readonly Vector4 NoHole = new Vector4(0f, 0f, -10000f, -10000f);
    private static readonly int PointerId = Shader.PropertyToID("_PowderPointer");

    // The same for all the panels, once in a frame
    private static Vector2 _pointer;
    private static Vector2 _wake;
    private static int _pointerFrame;

    private float _openness = 1f;
    private float _rumble;
    private Vector4 _hole = NoHole;
    private Color _tint;
    private float _tintStrength;
    private float _wavePlace;
    private float _waveStrength;
    private Tween _tinting;
    private Sequence _stirring;

    /// <summary>
    /// How far the front has come: 0 when it is hidden, 1 when it is in place. It can go a bit past it.
    /// </summary>
    public float Openness
    {
        get => _openness;
        set
        {
            _openness = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// How wide and ragged the front is, 0 at rest.
    /// </summary>
    public float Rumble
    {
        get => _rumble;
        set
        {
            _rumble = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Tells how much of the dust has come at a place: 0 when it is still clear, 1 when it is all dark. The hole does not count.
    /// </summary>
    /// <param name="place">World position.</param>
    public float GetCover(Vector3 place)
    {
        Rect rect = GetPixelAdjustedRect();
        float fromStart = Vector2.Dot((Vector2)rectTransform.InverseTransformPoint(place) - rect.center, _drift) + GetDepth(rect) * 0.5f;
        return Mathf.Clamp01((GetFront(rect) - fromStart) / (_reach * Solid));
    }

    // Where the front is, from the edge of the screen
    private float GetFront(Rect rect) => GetDepth(rect) - (1f - _openness) * GetWay(rect);

    // From the edge of the screen to the front
    private float GetDepth(Rect rect) => Mathf.Abs(_drift.x) * rect.width + Mathf.Abs(_drift.y) * rect.height;

    // What the front goes through to hide or to come, with its grains
    private float GetWay(Rect rect) => GetDepth(rect) + _reach * Margin;

    /// <summary>
    /// Keeps a place clear, a rectangle with round corners. Its edge frays like the front.
    /// </summary>
    /// <param name="center">World position.</param>
    /// <param name="half">Half of its size, in the units of the dust.</param>
    /// <param name="openness">0 for no hole on this axis, 1 when it has all its size.</param>
    public void SetHole(Vector3 center, Vector2 half, Vector2 openness)
    {
        Vector4 hole = NoHole;
        if (openness.x > 0f && openness.y > 0f)
        {
            hole = (Vector2)rectTransform.InverseTransformPoint(center) - GetPixelAdjustedRect().center;
            hole.z = Mathf.Lerp(-_reach, half.x, openness.x);
            hole.w = Mathf.Lerp(-_reach, half.y, openness.y);
        }
        if (hole == _hole) return;

        _hole = hole;
        SetVerticesDirty();
    }

    /// <summary>
    /// Gives a bit of color to the smoke and to the front, for what the panel shows now.
    /// </summary>
    /// <param name="strength">0 for the black dust, 1 for all the color that the dust can take. It stays dark in every case.</param>
    public void Tint(Color light, float strength, float duration)
    {
        _tinting?.Kill();

        // Without a tint there is no color to leave, nor to reach
        Color from = _tintStrength > 0f ? _tint : light;
        if (strength <= 0f) light = from;
        float start = _tintStrength;
        _tinting = DOVirtual.Float(0f, 1f, duration, progress =>
        {
            _tint = Color.Lerp(from, light, progress);
            _tintStrength = Mathf.Lerp(start, strength, progress);
            SetVerticesDirty();
        }).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>
    /// Sends a slow wave through the smoke, when what the panel shows changes. It leaves the hole, or the middle without one.
    /// </summary>
    public void Stir()
    {
        if (!IsActive()) return;

        // The last wave falls before the next one leaves
        _stirring?.Kill();
        float drop = WaveDrop * _waveStrength;
        _stirring = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .Append(DOTween.To(() => _waveStrength, SetWaveStrength, 0f, drop))
            .AppendCallback(() => _wavePlace = 0f)
            .Append(DOTween.To(() => _wavePlace, place => _wavePlace = place, 1f, WaveDuration).SetEase(Ease.OutSine))
            .Insert(drop, DOTween.To(() => _waveStrength, SetWaveStrength, 1f, WaveDuration * WaveRise).SetEase(Ease.OutSine))
            .Insert(drop + WaveDuration * WaveRise, DOTween.To(() => _waveStrength, SetWaveStrength, 0f, WaveDuration * (1f - WaveRise)).SetEase(Ease.InOutSine));
    }

    private void SetWaveStrength(float strength)
    {
        _waveStrength = strength;
        SetVerticesDirty();
    }

    private void Update()
    {
        if (Application.isPlaying && _pointerFrame != Time.frameCount && Mouse.current != null) FollowPointer();
    }

    /// <summary>
    /// The smoke of every panel opens under the pointer.
    /// </summary>
    private static void FollowPointer()
    {
        Vector2 pointer = Mouse.current.position.ReadValue() * (ScreenHeight / Screen.height);

        // No panel showed in the last frame: the menu opens
        if (Time.frameCount - _pointerFrame > 1) _pointer = _wake = pointer;
        _pointerFrame = Time.frameCount;
        _pointer = Vector2.Lerp(_pointer, pointer, 1f - Mathf.Exp(-PointerSpeed * Time.unscaledDeltaTime));
        _wake = Vector2.Lerp(_wake, _pointer, 1f - Mathf.Exp(-WakeSpeed * Time.unscaledDeltaTime));
        Shader.SetGlobalVector(PointerId, new Vector4(_pointer.x, _pointer.y, _wake.x, _wake.y));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        Vector2 half = rect.size * 0.5f;
        Vector2 from = -half;
        Vector2 to = half;
        from += Vector2.Min(_drift, Vector2.zero) * (_reach * Margin);
        to += Vector2.Max(_drift, Vector2.zero) * (_reach * Margin);

        UIVertex vertex = UIVertex.simpleVert;

        // The tint changes the color of the light, not how much there is: the panels stay apart
        Color light = Color.Lerp(color, _tint * color.maxColorComponent, _tintStrength * TintPart);
        light.a = color.a;
        vertex.color = light;
        vertex.uv1 = new Vector4(GetFront(rect), _reach, _rumble, Mathf.Repeat(transform.GetSiblingIndex() * 7.3f + rect.width * 0.013f, 50f));
        vertex.uv2 = new Vector4(_drift.x, _drift.y, _wavePlace, _waveStrength);
        vertex.uv3 = _hole;

        mesh.Clear();
        OutlineGraphic.AddQuad(mesh, vertex, rect.center, from, to, half);
    }
}
