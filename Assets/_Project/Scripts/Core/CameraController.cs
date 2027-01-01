using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using DG.Tweening;

/// <summary>
/// Controls the camera's orthographic size dynamically via scroll input.
/// Zoom out stops a bit after the whole GameZone is visible, to show what is around it.
/// Also allows panning the camera using the middle mouse click or the keyboard. The camera never shows more than the largest view, from close as from far.
/// </summary>
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [Header("Zoom Limits & Sensitivity")]
    [Tooltip("Size of the normal view, the one the game starts with. What must feel the same at every zoom is measured from it. Closer than it, the zoom bar is red and the picture reacts to impacts.")]
    [SerializeField] private float _normalViewSize = 9.8f;

    [Tooltip("Maximum zoom (smallest orthographic size allowed).")]
    [SerializeField] private float _maxZoomSize = 3f;

    [Tooltip("How far the camera can zoom out: 1 shows exactly the whole zone, 2 a space twice as large.")]
    [SerializeField] private float _maxDezoomScale = 1.6f;

    [Tooltip("How many times larger than the normal view the view is when the visuals are at their simplest. They lose their details little by little on the way.")]
    [SerializeField, Min(1.1f)] private float _simpleViewScale = 3f;

    [Tooltip("How many times larger than the normal view the view is when the machines stop moving and the walls stop bending: they are too small to be seen.")]
    [SerializeField, Min(1.2f)] private float _stillViewScale = 6f;

    [Tooltip("How much one notch of the wheel changes the size of the view (0.15 = 15%). It feels the same at every zoom level.")]
    [SerializeField] private float _zoomPerNotch = 0.15f;

    [Tooltip("Smooth time for camera orthographic size transitions.")]
    [SerializeField] private float _smoothTime = 0.2f;

    [Tooltip("How many notches one notch counts for when holding Shift.")]
    [FormerlySerializedAs("_ctrlZoomMultiplier")]
    [SerializeField] private float _fastZoomMultiplier = 5f;

    [Tooltip("How far the keyboard slides the view in one second: 1 for half of its height. It feels the same at every zoom level.")]
    [SerializeField] private float _slideSpeed = 2.4f;

    private const float UnlockDuration = 1.2f;

    // Time the view takes to slide at full speed, and to stop
    private const float SlideRampDuration = 0.12f;
    private const float JumpDuration = 0.45f;

    private Camera _camera;
    private float _targetOrthoSize;

    // Panning variables
    private Vector2 _dragStartMousePos;
    private Vector3 _dragStartCameraPos;
    private bool _isPanning;

    // Part of the full speed the keyboard slides the view at now
    private Vector2 _slide;

    // Zoom to dive back to from the view of the whole zone
    private float _closeSize;

    // The view of the player, to come back to when the lock ends
    private bool _isLocked;
    private float _freeSize;
    private Vector2 _freePosition;

    // Part of the world on the screen
    private Rect _view;

    /// <summary>
    /// Raised when the view gets so large that nobody sees the machines move, and when it comes back. See ShowsMotion.
    /// </summary>
    public static event System.Action ShowsMotionChanged;

    /// <summary>
    /// Says if the view is close enough to see the machines move. It is true when the scene has no camera controller.
    /// </summary>
    public static bool ShowsMotion { get; private set; } = true;

    // The shaders read it under this name
    private static readonly int SimplicityId = Shader.PropertyToID("_Simplicity");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _camera = GetComponent<Camera>();
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        if (_camera != null)
        {
            _targetOrthoSize = _camera.orthographicSize;
        }
        _closeSize = _normalViewSize;
        ReadView();
    }

    /// <summary>
    /// Gives their details back to the visuals: the shaders keep what they got last.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        Shader.SetGlobalFloat(SimplicityId, 0f);
        SetShowsMotion(true);
    }

    private void Update()
    {
        if (!_isLocked) HandlePanning();
    }

    private void LateUpdate()
    {
        // The view stays inside the largest one
        transform.position = ClampCameraPosition(transform.position);
        ReadView();
    }

    /// <summary>
    /// Says if a circle of the world touches the screen. What only changes the look of the game can rest when it does not.
    /// Everything is in view when the scene has no camera controller.
    /// </summary>
    public static bool IsInView(Vector2 center, float radius)
    {
        if (Instance == null) return true;

        Rect view = Instance._view;
        return center.x > view.xMin - radius && center.x < view.xMax + radius
            && center.y > view.yMin - radius && center.y < view.yMax + radius;
    }

    /// <summary>
    /// Gets how many times larger than the normal view the current view is. It is 1 when the scene has no camera controller.
    /// </summary>
    public static float ViewScale => Instance == null ? 1f : Instance.CurrentOrthoSize / Instance._normalViewSize;

    private void ReadView()
    {
        if (_camera == null) return;

        Vector2 halfSize = new Vector2(_camera.orthographicSize * _camera.aspect, _camera.orthographicSize);
        _view = new Rect((Vector2)transform.position - halfSize, halfSize * 2f);
        Shader.SetGlobalFloat(SimplicityId, Simplicity);
        SetShowsMotion(ViewScale < _stillViewScale);
    }

    private static void SetShowsMotion(bool isShown)
    {
        if (ShowsMotion == isShown) return;

        ShowsMotion = isShown;
        ShowsMotionChanged?.Invoke();
    }

    /// <summary>
    /// Adjusts the target orthographic size based on scroll input.
    /// Positive values zoom in, negative values zoom out.
    /// </summary>
    /// <param name="notches">Notches of the wheel since the last frame. A fast scroll gives several at once, a trackpad gives fractions.</param>
    /// <param name="focusPoint">World point that stays at the same place on the screen during the zoom.</param>
    /// <param name="canHurry">False if Shift must not make the zoom faster.</param>
    public void AdjustZoom(float notches, Vector2 focusPoint, bool canHurry = true)
    {
        if (_camera == null || _isLocked) return;
        if (Mathf.Approximately(notches, 0f)) return;

        // Calculate the maximum dezoom limit based on the current GameZone size and camera aspect ratio
        float maxDezoomSize = MaxDezoomSize;
        float minZoomSize = _maxZoomSize;

        // Bounding check to avoid division/overflow issues
        if (maxDezoomSize < minZoomSize)
        {
            maxDezoomSize = minZoomSize;
        }

        // Ensure target ortho size starts clamped within bounds if it was out of bounds
        _targetOrthoSize = Mathf.Clamp(_targetOrthoSize, minZoomSize, maxDezoomSize);

        if (canHurry && Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
        {
            notches *= _fastZoomMultiplier;
        }

        notches *= GameSettings.Get(SettingId.ZoomSpeed);

        // Each notch multiplies the size, so it looks the same from close and from far.
        // The sign is inverted because scrolling UP (positive) should zoom IN (reduce size).
        float zoomFactor = Mathf.Pow(1f + _zoomPerNotch, -notches);
        float newTargetOrthoSize = Mathf.Clamp(_targetOrthoSize * zoomFactor, minZoomSize, maxDezoomSize);

        // Calculate target camera position to keep the focus point at the same screen viewport position
        float sizeOld = _camera.orthographicSize;
        if (sizeOld < 0.001f) sizeOld = 0.001f;

        Vector2 offset = (Vector2)transform.position - focusPoint;
        MoveView(newTargetOrthoSize, focusPoint + offset * (newTargetOrthoSize / sizeOld), _smoothTime, Ease.OutQuad);
    }

    /// <summary>
    /// Zooms on a place of the world, always to the same zoom. It stays under the mouse, unless what is around it would leave the screen. Never zooms out.
    /// </summary>
    /// <param name="radius">Radius around the place that stays in the view.</param>
    /// <param name="zoom">Zoom to reach: 1 for the normal view, 1.2 for 20% closer.</param>
    public void ZoomOn(Vector2 place, float radius, float zoom, float duration)
    {
        float viewSize = _normalViewSize / zoom;
        if (_camera == null || _isLocked || _targetOrthoSize <= viewSize) return;

        Vector2 position = place + ((Vector2)transform.position - place) * (viewSize / _camera.orthographicSize);
        Vector2 room = Vector2.Max(new Vector2(viewSize * _camera.aspect, viewSize) - Vector2.one * radius, Vector2.zero);
        position = Vector2.Max(place - room, Vector2.Min(place + room, position));
        MoveView(viewSize, position, duration, Ease.OutCubic);
    }

    /// <summary>
    /// Slides the view. Call it at each frame, with zero too: the view stops smoothly.
    /// </summary>
    /// <param name="direction">Where to go. Not longer than 1.</param>
    public void Slide(Vector2 direction)
    {
        if (_camera == null || _isLocked || _isPanning)
        {
            _slide = Vector2.zero;
            return;
        }

        _slide = Vector2.MoveTowards(_slide, direction, Time.deltaTime / SlideRampDuration);
        if (_slide == Vector2.zero) return;

        DOTween.Kill(transform); // Like with the mouse, the player is stronger than a move of the view
        Vector2 move = _slide * (_slideSpeed * _camera.orthographicSize * Time.deltaTime);
        transform.position = ClampCameraPosition(transform.position + (Vector3)move);
    }

    /// <summary>
    /// Brings the view back to the center of the zone, with the zoom the game starts with.
    /// </summary>
    public void ShowCenter()
    {
        if (_camera == null || _isLocked) return;

        MoveView(Mathf.Min(_normalViewSize, WholeViewSize), GetZoneCenter(), JumpDuration, Ease.OutCubic);
    }

    /// <summary>
    /// Shows the whole zone. From there, dives on a place with the zoom the player had before.
    /// </summary>
    public void ToggleWholeZone(Vector2 place)
    {
        if (_camera == null || _isLocked) return;

        if (_targetOrthoSize < WholeViewSize * 0.99f)
        {
            _closeSize = _targetOrthoSize;
            MoveView(WholeViewSize, GetZoneCenter(), JumpDuration, Ease.OutCubic);
        }
        else
        {
            MoveView(Mathf.Min(_closeSize, WholeViewSize), place, JumpDuration, Ease.OutCubic);
        }
    }

    private float WholeViewSize => Mathf.Max(ZoneViewSize, _maxZoomSize);

    private static Vector2 GetZoneCenter()
    {
        GameZone zone = GameZone.Instance;
        return zone == null ? Vector2.zero : new Vector2(zone.MinX + zone.MaxX, zone.MinY + zone.MaxY) * 0.5f;
    }

    /// <summary>
    /// Brings the view to a place and holds it there: the player cannot move it or zoom until Unlock().
    /// </summary>
    /// <param name="viewSize">Orthographic size of the view.</param>
    /// <param name="isRealTime">True to move even when the time of the game is stopped.</param>
    public void LockOn(Vector2 place, float viewSize, float duration, bool isRealTime = false)
    {
        if (_camera == null) return;

        if (!_isLocked)
        {
            _freeSize = _targetOrthoSize;
            _freePosition = transform.position;
        }
        _isLocked = true;
        _isPanning = false;
        MoveView(Mathf.Clamp(viewSize, _maxZoomSize, Mathf.Max(_maxZoomSize, MaxDezoomSize)), place, duration, Ease.InOutSine, isRealTime);
    }

    /// <summary>
    /// Gives the view back to the player, where it was before the lock.
    /// </summary>
    public void Unlock()
    {
        if (!_isLocked) return;

        _isLocked = false;
        if (_camera != null) MoveView(_freeSize, _freePosition, UnlockDuration, Ease.InOutSine);
    }

    /// <summary>
    /// Gives the view back to the player, where it is now.
    /// </summary>
    public void Release()
    {
        _isLocked = false;
        if (_camera != null) _targetOrthoSize = _camera.orthographicSize;
    }

    /// <summary>
    /// Smoothly brings the view to a size and a place, inside the largest view.
    /// </summary>
    private void MoveView(float orthoSize, Vector2 position, float duration, Ease ease, bool isRealTime = false)
    {
        _targetOrthoSize = orthoSize;

        DOTween.Kill(_camera);
        DOTween.Kill(transform);

        _camera.DOOrthoSize(orthoSize, duration)
            .SetEase(ease)
            .SetUpdate(isRealTime)
            .SetTarget(_camera);

        transform.DOMove(ClampCameraPosition(new Vector3(position.x, position.y, transform.position.z), orthoSize), duration)
            .SetEase(ease)
            .SetUpdate(isRealTime)
            .SetTarget(transform);
    }

    /// <summary>
    /// The mouse holds the ground and moves the view, until no button is pressed.
    /// </summary>
    public void Grab()
    {
        if (_camera == null || _isLocked || Mouse.current == null) return;

        _isPanning = true;
        DOTween.Kill(transform); // The hand of the player is stronger than a zoom that still moves the view
        _dragStartMousePos = Mouse.current.position.ReadValue();
        _dragStartCameraPos = transform.position;
    }

    /// <summary>
    /// Moves the view with the mouse: the middle button always does it, and the right one when it calls Grab.
    /// </summary>
    private void HandlePanning()
    {
        if (Mouse.current == null) return;

        // Start drag
        if (Mouse.current.middleButton.wasPressedThisFrame) Grab();

        // Drag update
        bool isHeld = Mouse.current.middleButton.isPressed || Mouse.current.rightButton.isPressed;
        if (_isPanning && isHeld)
        {
            Vector2 currentMousePos = Mouse.current.position.ReadValue();
            Vector2 mouseDelta = currentMousePos - _dragStartMousePos;

            // Calculate world offset based on viewport and orthographic size
            float worldOffsetX = (mouseDelta.x / Screen.width) * (_camera.orthographicSize * 2f * _camera.aspect);
            float worldOffsetY = (mouseDelta.y / Screen.height) * (_camera.orthographicSize * 2f);

            Vector3 targetPos = _dragStartCameraPos - new Vector3(worldOffsetX, worldOffsetY, 0f);
            transform.position = ClampCameraPosition(targetPos);
        }

        // End drag
        if (!isHeld)
        {
            _isPanning = false;
        }
    }

    /// <summary>
    /// Keeps the view inside the largest one. See the other version.
    /// </summary>
    private Vector3 ClampCameraPosition(Vector3 position)
    {
        return ClampCameraPosition(position, _camera != null ? _camera.orthographicSize : 5f);
    }

    /// <summary>
    /// Keeps a view of a given size inside the largest one. So a zoom on any place of the screen never has to slide the camera.
    /// </summary>
    private Vector3 ClampCameraPosition(Vector3 position, float orthoSize)
    {
        GameZone zone = GameZone.Instance;
        if (zone == null || _camera == null) return position;

        float room = Mathf.Max(0f, MaxDezoomSize - orthoSize);
        float centerX = (zone.MinX + zone.MaxX) / 2f;
        float centerY = (zone.MinY + zone.MaxY) / 2f;
        return new Vector3(
            Mathf.Clamp(position.x, centerX - room * _camera.aspect, centerX + room * _camera.aspect),
            Mathf.Clamp(position.y, centerY - room, centerY + room),
            position.z);
    }

    /// <summary>
    /// Calculates the orthographic size that shows exactly the whole GameZone inside the viewport.
    /// </summary>
    private float GetZoneViewSize()
    {
        if (GameZone.Instance == null) return 10f; // Default fallback

        float zoneWidth = GameZone.Instance.Width;
        float zoneHeight = GameZone.Instance.Height;
        float aspect = _camera.aspect;

        // Height constraint: camera half-height must cover half of the zone height
        float limitHeight = zoneHeight / 2f;

        // Width constraint: camera half-width (orthoSize * aspect) must cover half of the zone width
        float limitWidth = zoneWidth / (2f * aspect);

        // Take the maximum of both constraints so the entire zone is visible
        return Mathf.Max(limitHeight, limitWidth);
    }

    /// <summary>
    /// Gets how close the camera is to the game: 0 in the normal view and farther, 1 at the closest zoom. Halving the view always adds the same amount.
    /// All that only shows from close reads it. It is 1 when the scene has no camera controller.
    /// </summary>
    public static float Proximity => Instance == null ? 1f : Mathf.InverseLerp(
        Mathf.Log(Instance._normalViewSize), Mathf.Log(Instance._maxZoomSize), Mathf.Log(Instance.CurrentOrthoSize));

    /// <summary>
    /// Gets how simple the visuals must be: 0 in the normal view and closer, 1 from far away. It follows the zoom, so nothing appears or disappears at once.
    /// All that is too small to be seen from far reads it, the shaders too. It is 0 when the scene has no camera controller.
    /// </summary>
    public static float Simplicity => Instance == null ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Log(ViewScale) / Mathf.Log(Instance._simpleViewScale));

    /// <summary>
    /// Gets the size of the normal view, the one the game starts with.
    /// </summary>
    public float NormalViewSize => _normalViewSize;

    /// <summary>
    /// Gets the maximum zoom size (smallest orthographic size allowed).
    /// </summary>
    public float MaxZoomSize => _maxZoomSize;

    /// <summary>
    /// Gets the orthographic size that shows exactly the whole GameZone.
    /// </summary>
    public float ZoneViewSize => GetZoneViewSize();

    /// <summary>
    /// Gets the maximum dezoom size (largest orthographic size allowed based on GameZone).
    /// </summary>
    public float MaxDezoomSize => ZoneViewSize * _maxDezoomScale;

    /// <summary>
    /// Gets the current orthographic size of the camera.
    /// </summary>
    public float CurrentOrthoSize => _camera != null ? _camera.orthographicSize : _targetOrthoSize;

    /// <summary>
    /// Smoothly forces the camera orthographic size to a target value.
    /// </summary>
    /// <param name="overshoot">How far an ease like OutBack goes past the target before it comes back.</param>
    /// <param name="delay">Seconds before the view starts to move.</param>
    public void AnimateOrthoSize(float targetSize, float duration, Ease ease = Ease.OutQuad, float overshoot = 1f, float delay = 0f)
    {
        if (_camera == null || _isLocked) return;

        _targetOrthoSize = targetSize;
        DOTween.Kill(_camera);

        _camera.DOOrthoSize(_targetOrthoSize, duration)
            .SetEase(ease, overshoot)
            .SetDelay(delay)
            .SetTarget(_camera);
    }
}
