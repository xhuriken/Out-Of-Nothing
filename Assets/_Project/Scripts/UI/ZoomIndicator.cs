using DG.Tweening;
using Shapes;
using TMPro;
using UnityEngine;

/// <summary>
/// Small scale that shows the zoom while it changes, then goes away. The closest view is at the top, the farthest at the bottom,
/// and each notch of the wheel moves the thumb by the same amount.
/// The part closer than the normal view has its own color: the picture reacts to impacts there.
/// </summary>
[RequireComponent(typeof(ShapeGroup), typeof(CanvasGroup))]
public class ZoomIndicator : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("The whole scale. Its length places all the rest.")]
    [SerializeField] private Line _track;

    [Tooltip("Part of the scale that is closer than the normal view.")]
    [SerializeField] private Line _closeTrack;

    [Tooltip("Small zone, next to the view that shows the whole zone.")]
    [SerializeField] private Transform _zoneMark;

    [Tooltip("The current view. It has the color of the part of the scale it is on.")]
    [SerializeField] private Disc _thumb;

    [Tooltip("Size of things on the screen, compared to the normal view.")]
    [SerializeField] private TMP_Text _label;

    [Header("Visibility")]
    [Tooltip("Ease function for the fade in and out transitions.")]
    [SerializeField] private Ease _fadeEase = Ease.OutQuad;

    [Tooltip("Duration in seconds of the fade in and out transitions.")]
    [SerializeField] private float _fadeDuration = 0.2f;

    [Tooltip("Time in seconds to wait after the last zoom change before fading out.")]
    [SerializeField] private float _hideDelay = 0.6f;

    private ShapeGroup _shapeGroup;
    private CanvasGroup _canvasGroup;
    private float _lastOrthoSize;
    private float _lastZoomTime;

    // Zoom the scale shows now: x = current size, y = smallest size, z = largest size.
    private Vector3 _drawnZoom;
    private bool _isVisible;
    private Tween _fadeTween;

    private void Awake()
    {
        _shapeGroup = GetComponent<ShapeGroup>();
        _canvasGroup = GetComponent<CanvasGroup>();
        SetOpacity(0f);
    }

    private void Start()
    {
        if (CameraController.Instance != null) _lastOrthoSize = CameraController.Instance.CurrentOrthoSize;
    }

    /// <summary>
    /// Follows the camera zoom: redraws the scale when it changes, shows it, and hides it once the zoom rests.
    /// </summary>
    private void Update()
    {
        CameraController view = CameraController.Instance;
        if (view == null) return;

        float orthoSize = view.CurrentOrthoSize;
        if (!Mathf.Approximately(orthoSize, _lastOrthoSize))
        {
            _lastOrthoSize = orthoSize;
            _lastZoomTime = Time.unscaledTime;
            if (!_isVisible) Fade(true);
        }
        else if (_isVisible && Time.unscaledTime - _lastZoomTime > _hideDelay)
        {
            Fade(false);
        }

        Vector3 zoom = new Vector3(orthoSize, view.MaxZoomSize, view.MaxDezoomSize);
        if (!zoom.Equals(_drawnZoom))
        {
            _drawnZoom = zoom;
            Draw(view);
        }
    }

    /// <summary>
    /// Places every part of the scale for the current zoom and its limits.
    /// </summary>
    private void Draw(CameraController view)
    {
        float normalHeight = GetHeight(view, view.NormalViewSize);
        _closeTrack.Start = new Vector3(0f, normalHeight);
        _closeTrack.End = _track.End;
        _zoneMark.localPosition = new Vector3(_zoneMark.localPosition.x, GetHeight(view, view.ZoneViewSize));

        float height = GetHeight(view, view.CurrentOrthoSize);
        Color color = CameraController.Proximity > 0.01f ? _closeTrack.Color : _track.Color;
        color.a = 1f;
        _thumb.transform.localPosition = new Vector3(0f, height);
        _thumb.Color = color;
        _label.transform.localPosition = new Vector3(_label.transform.localPosition.x, height);
        _label.color = color;
        _label.SetText("{0:0}%", 100f / CameraController.ViewScale);
    }

    /// <summary>
    /// Gives the height of a view on the scale. Halving the view always climbs by the same amount.
    /// </summary>
    private float GetHeight(CameraController view, float orthoSize)
    {
        return _track.End.y * Mathf.InverseLerp(Mathf.Log(view.MaxDezoomSize), Mathf.Log(view.MaxZoomSize), Mathf.Log(orthoSize));
    }

    private void Fade(bool visible)
    {
        _isVisible = visible;
        _fadeTween?.Kill();
        _fadeTween = DOTween.To(() => _canvasGroup.alpha, SetOpacity, visible ? 1f : 0f, _fadeDuration)
            .SetEase(_fadeEase)
            .SetUpdate(true); // Ensure it functions even if timeScale is paused/altered
    }

    /// <summary>
    /// Sets the opacity of the whole scale. The shapes do not listen to the CanvasGroup, only the text does.
    /// </summary>
    private void SetOpacity(float opacity)
    {
        _canvasGroup.alpha = opacity;
        _shapeGroup.Color = new Color(1f, 1f, 1f, opacity);
    }

    private void OnDestroy()
    {
        _fadeTween?.Kill();
    }
}
