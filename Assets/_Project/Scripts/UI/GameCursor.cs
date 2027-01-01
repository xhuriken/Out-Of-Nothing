using DG.Tweening;
using Shapes;
using UnityEngine;

public enum CursorMode { Normal, Craft, Trash }

/// <summary>
/// Singleton class that continuously follows the game mouse cursor with customizable smoothing.
/// It is only the drawing of the cursor: GameInputManager.GetCursorWorldPosition tells where the player really points.
/// Handles DOTween animations for clicking and dragging, manipulating Shapes.Disc components.
/// Supports swapping between Normal (Discs), Craft (Hammer) and Trash modes.
/// </summary>
public class GameCursor : MonoBehaviour
{
    public static GameCursor Instance { get; private set; }

    [Header("Visual Roots")]
    [SerializeField] private GameObject _normalRoot;
    [SerializeField] private GameObject _craftRoot;
    [SerializeField] private GameObject _trashRoot;
    [SerializeField]
    [Tooltip("Turns around the left end of the lid.")]
    private Transform _trashLid;

    [Header("Visuals (Shapes)")]
    [SerializeField] private Disc _largeDisc;
    [SerializeField] private Disc _smallDisc;

    [Header("Tracking Settings")]
    [Tooltip("How fast the cursor catches up to the mouse position (lower is faster).")]
    [SerializeField] private float _smoothTime = 0.05f;

    [Tooltip("Maximum speed of the cursor.")]
    [SerializeField] private float _maxSpeed = Mathf.Infinity;

    [Header("Animation Settings")]
    [SerializeField] private float _clickDuration = 0.15f;
    [SerializeField] private float _dragThicknessMultiplier = 1.5f;
    [SerializeField] private float _dragDuration = 0.2f;

    [Header("Mode Switch")]
    [SerializeField] private float _modeSwitchDuration = 0.3f;
    [SerializeField]
    [Tooltip("Shorter: the trash is there as long as its key is held.")]
    private float _trashSwitchDuration = 0.1f;

    private const float RefusalShake = 0.12f;
    private const float RefusalDuration = 0.3f;
    private const float LidAngle = 38f;
    private const float LidDuration = 0.18f;

    private Vector3 _velocity = Vector3.zero;
    private Vector2? _heldPlace;
    private float _heldScale = 1f;

    private float _largeDiscInitialRadius;
    private float _largeDiscInitialThickness;
    private float _smallDiscInitialRadius;
    private float _smallDiscInitialThickness;

    private CursorMode _currentMode = CursorMode.Normal;
    private bool _isTrashOpen;
    private Sequence _clickSequence;
    private Sequence _dragSequence;
    private Sequence _modeSwitchSequence;
    private Tween _rotationTween;
    private Tween _craftShakeTween;

    /// <summary>
    /// True while the cursor is the simple one, without the hammer or the trash.
    /// </summary>
    public bool IsPlain => _currentMode == CursorMode.Normal;

    /// <summary>
    /// Draws the cursor somewhere else than under the mouse, until LetGo. The player still points where his mouse is.
    /// </summary>
    /// <param name="scale">0 to hide it, 1 for its normal size.</param>
    public void Hold(Vector2 place, float scale)
    {
        _heldPlace = place;
        _heldScale = scale;
    }

    /// <summary>
    /// The cursor follows the mouse again.
    /// </summary>
    public void LetGo()
    {
        _heldPlace = null;
        _heldScale = 1f;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Hide the default system cursor
        Cursor.visible = false;

        // Ensure DOTween starts cleanly

        DOTween.Init();
    }

    private void Start()
    {
        if (_largeDisc != null)
        {
            _largeDiscInitialRadius = _largeDisc.Radius;
            _largeDiscInitialThickness = _largeDisc.Thickness;
        }

        if (_smallDisc != null)
        {
            _smallDiscInitialRadius = _smallDisc.Radius;
            _smallDiscInitialThickness = _smallDisc.Thickness;
        }

        // Initialize visibility
        if (_normalRoot != null) _normalRoot.transform.localScale = Vector3.one;
        if (_craftRoot != null) _craftRoot.transform.localScale = Vector3.zero;
        if (_trashRoot != null) _trashRoot.transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        // Automatically toggle cursor visibility based on the menu state
        bool isMenuOpen = (MenuController.Instance != null && MenuController.Instance.IsOpen) || CreativeMode.IsPointerOnPanel;
        Cursor.visible = isMenuOpen;

        // Nothing to touch at the end of the world
        if (NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning || RainbowBirth.IsRunning)
        {
            transform.localScale = Vector3.zero;
            return;
        }

        // Same size on the screen at every zoom, in every scene
        transform.localScale = isMenuOpen ? Vector3.zero : (Vector3.one * (CameraController.ViewScale * GameSettings.Get(SettingId.CursorSize) * _heldScale));

        if (isMenuOpen || GameInputManager.Instance == null) return; // Skip tracking and smoothing when menu is open

        if (_heldPlace.HasValue)
        {
            transform.position = _heldPlace.Value;
            _velocity = Vector3.zero;
            return;
        }

        Vector3 targetWorldPosition = GameInputManager.Instance.GetCursorWorldPosition();

        // Smoothly move the cursor towards the target position
        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetWorldPosition,
            ref _velocity,
            _smoothTime,
            _maxSpeed
        );
    }

    /// <summary>
    /// Plays a click animation on the cursor (callable from anywhere).
    /// Safe against spamming.
    /// </summary>
    public void PlayClickAnimation()
    {
        if (_currentMode == CursorMode.Normal)
        {
            _clickSequence?.Kill(true);
            _clickSequence = DOTween.Sequence();

            if (_smallDisc != null)
            {
                float targetRadius = _largeDisc != null ? _largeDisc.Radius * 1.3f : _smallDiscInitialRadius * 2f;
                _clickSequence.Join(DOTween.To(() => _smallDisc.Radius, x => _smallDisc.Radius = x, targetRadius, _clickDuration * 0.5f).SetEase(Ease.OutCubic));
                _clickSequence.Append(DOTween.To(() => _smallDisc.Radius, x => _smallDisc.Radius = x, _smallDiscInitialRadius, _clickDuration).SetEase(Ease.OutElastic));
            }

            if (_largeDisc != null)
            {
                float targetRadius = _largeDiscInitialRadius * 0.8f;
                _clickSequence.Join(DOTween.To(() => _largeDisc.Radius, x => _largeDisc.Radius = x, targetRadius, _clickDuration * 0.5f).SetEase(Ease.OutCubic));
                _clickSequence.Join(DOTween.To(() => _largeDisc.Radius, x => _largeDisc.Radius = x, _largeDiscInitialRadius, _clickDuration).SetEase(Ease.OutElastic));
            }
        }
        else if (_currentMode == CursorMode.Trash)
        {
            // The lid snaps
            if (_trashRoot == null) return;

            _trashLid.DOComplete();
            _trashLid.DOPunchRotation(new Vector3(0f, 0f, LidAngle), 0.3f, 8);
        }
        else
        {
            // Hammer Click: Elastic rotation punch
            if (_craftRoot != null)
            {
                _craftRoot.transform.DOComplete();
                _craftRoot.transform.DOPunchRotation(new Vector3(0, 0, -30f), 0.4f, 10, 1f).SetEase(Ease.OutElastic);
            }
        }
    }

    /// <summary>
    /// The cursor shakes: what the player asks for cannot be done.
    /// </summary>
    public void PlayRefusal()
    {
        GameObject root = GetRoot(_currentMode);
        if (root == null) return;

        DOTween.Complete(this);
        root.transform.DOPunchPosition(Vector3.right * RefusalShake, RefusalDuration, 14).SetTarget(this).SetLink(root);
    }

    /// <summary>
    /// Animates the cursor into a drag state, or reverts it to normal.
    /// Safe against spamming.
    /// </summary>
    /// <param name="isDragging">True if starting drag, false if releasing</param>
    public void SetDragAnimation(bool isDragging)
    {
        _dragSequence?.Kill();
        _dragSequence = DOTween.Sequence();

        if (!isDragging)
        {
            // The mode may have changed since the drag started, so both looks go back to normal
            ResetNormalDrag();
            ResetHammerDrag();
        }
        else if (_currentMode == CursorMode.Normal)
        {
            // Small Disc: Larger, Dotted, Rotating
            if (_smallDisc != null)
            {
                _smallDisc.Dashed = true;
                _smallDisc.DashSpacing = 0.5f; // Increase spacing for "less dots"


                float targetRadius = _largeDiscInitialRadius * 1.4f;
                _dragSequence.Join(DOTween.To(() => _smallDisc.Radius, x => _smallDisc.Radius = x, targetRadius, _dragDuration).SetEase(Ease.OutBack));


                _rotationTween?.Kill();
                _smallDisc.transform.localRotation = Quaternion.identity; // Reset to avoid gimbal/accumulated bugs
                _rotationTween = _smallDisc.transform.DORotate(new Vector3(0, 0, 360), 2f, RotateMode.LocalAxisAdd)
                    .SetLoops(-1, LoopType.Incremental)
                    .SetEase(Ease.Linear);
            }

            // Large Disc: Smaller, Thicker
            if (_largeDisc != null)
            {
                _dragSequence.Join(DOTween.To(() => _largeDisc.Radius, x => _largeDisc.Radius = x, _largeDiscInitialRadius * 0.8f, _dragDuration).SetEase(Ease.OutBack));
                _dragSequence.Join(DOTween.To(() => _largeDisc.Thickness, x => _largeDisc.Thickness = x, _largeDiscInitialThickness * _dragThicknessMultiplier, _dragDuration).SetEase(Ease.OutBack));
            }
        }
        else if (_currentMode == CursorMode.Craft && _craftRoot != null)
        {
            // Hammer Drag: Weighty tilt + vibrate
            _dragSequence.Join(_craftRoot.transform.DOLocalRotate(new Vector3(0, 0, 20f), 0.2f).SetEase(Ease.OutQuad));
            _craftShakeTween?.Kill();
            _craftShakeTween = _craftRoot.transform.DOShakePosition(1f, 0.03f, 20, 90, false, false).SetLoops(-1);
        }
    }

    private void ResetNormalDrag()
    {
        _rotationTween?.Kill();

        if (_smallDisc != null)
        {
            _dragSequence.Join(DOTween.To(() => _smallDisc.Radius, x => _smallDisc.Radius = x, _smallDiscInitialRadius, _dragDuration).SetEase(Ease.OutQuad));
            _dragSequence.OnComplete(() =>
            {
                _smallDisc.Dashed = false;
                _smallDisc.transform.localRotation = Quaternion.identity;
            });
        }

        if (_largeDisc != null)
        {
            _dragSequence.Join(DOTween.To(() => _largeDisc.Radius, x => _largeDisc.Radius = x, _largeDiscInitialRadius, _dragDuration).SetEase(Ease.OutQuad));
            _dragSequence.Join(DOTween.To(() => _largeDisc.Thickness, x => _largeDisc.Thickness = x, _largeDiscInitialThickness, _dragDuration).SetEase(Ease.OutQuad));
        }
    }

    private void ResetHammerDrag()
    {
        if (_craftRoot == null) return;

        _craftShakeTween?.Kill();
        _craftRoot.transform.localPosition = Vector3.zero;
        _dragSequence.Join(_craftRoot.transform.DOLocalRotate(Vector3.zero, 0.2f).SetEase(Ease.OutBack));
    }

    /// <summary>
    /// Sets the cursor mode with a smooth transition animation.
    /// </summary>
    public void SetMode(CursorMode mode)
    {
        if (_currentMode == mode) return;
        float duration = mode == CursorMode.Trash || _currentMode == CursorMode.Trash ? _trashSwitchDuration : _modeSwitchDuration;
        _currentMode = mode;


        _modeSwitchSequence?.Kill();
        _modeSwitchSequence = DOTween.Sequence();


        GameObject shown = GetRoot(mode);
        foreach (GameObject root in new[] { _normalRoot, _craftRoot, _trashRoot })
        {
            if (root != null && root != shown) _modeSwitchSequence.Join(root.transform.DOScale(0f, duration).SetEase(Ease.InBack));
        }
        if (shown != null) _modeSwitchSequence.Append(shown.transform.DOScale(1f, duration).SetEase(Ease.OutBack));
    }

    private GameObject GetRoot(CursorMode mode)
    {
        switch (mode)
        {
            case CursorMode.Craft: return _craftRoot;
            case CursorMode.Trash: return _trashRoot;
            default: return _normalRoot;
        }
    }

    /// <summary>
    /// Opens the lid of the trash over something it can take.
    /// </summary>
    public void SetTrashOpen(bool isOpen)
    {
        if (_isTrashOpen == isOpen || _trashLid == null) return;

        _isTrashOpen = isOpen;
        _trashLid.DOKill();
        _trashLid.DOLocalRotate(new Vector3(0f, 0f, isOpen ? LidAngle : 0f), LidDuration).SetEase(Ease.OutBack);
    }

    private void OnDestroy()
    {
        _clickSequence?.Kill();
        if (Instance == this)
        {
            // Optionally restore the cursor if this manager gets destroyed
            Cursor.visible = true;
            Instance = null;
        }
    }
}
