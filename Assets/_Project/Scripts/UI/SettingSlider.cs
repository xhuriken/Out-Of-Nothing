using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A setting with a free value: a ball on a row of small ones. It runs after the mouse, stretches with its speed, and they swell under it.
/// The default value is in the middle, which holds the ball a bit. A double click goes back to it.
/// </summary>
public class SettingSlider : MenuControl, IDragHandler, IInitializePotentialDragHandler
{
    [SerializeField] private SettingId _setting;
    [SerializeField] private TMP_Text _label;
    [Tooltip("The ball goes from its left to its right.")]
    [SerializeField] private BeadRail _rail;
    [SerializeField] private RectTransform _ball;
    [SerializeField] private OutlineGraphic _ring;
    [SerializeField] private Color _restColor = new Color(0.68f, 0.71f, 0.86f);
    [SerializeField] private Color _litColor = Color.white;

    private const float FollowSpeed = 32f;
    private const float Stretch = 0.09f;
    private const float KeyStep = 0.05f;
    private const float Middle = 0.5f;
    private const float MagnetReach = 0.04f;
    private const float LitScale = 1.25f;
    private const float DoubleClickTime = 0.3f;

    // Both go from 0 to 1 along the rail
    private float _target;
    private float _shown = -1f;
    private float _ballScale = 1f;
    private float _lastClickTime = float.NegativeInfinity;
    private bool _isFollowing; // Not after a double click: the ball stays on the default value

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!Application.isPlaying) return;

        GameSettings.Changed += OnSettingChanged;
        OnSettingChanged(_setting, GameSettings.Get(_setting));
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.Changed -= OnSettingChanged;
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        float before = _shown;
        _shown = Mathf.Abs(_target - _shown) < 0.0005f ? _target : Mathf.Lerp(_shown, _target, 1f - Mathf.Exp(-FollowSpeed * Time.unscaledDeltaTime));
        float speed = Mathf.Abs(_shown - before) / Mathf.Max(Time.unscaledDeltaTime, 0.001f);
        float stretch = 1f + Mathf.Min(speed * Stretch, 0.6f);

        _rail.Knob = _shown;
        _ball.anchoredPosition = new Vector2(_shown * _rail.rectTransform.rect.width, 0f);
        _ball.localScale = new Vector3(_ballScale * stretch, _ballScale / stretch, 1f);
    }

    public override void OnPointerDown(PointerEventData click)
    {
        base.OnPointerDown(click);
        if (click.button != PointerEventData.InputButton.Left) return;

        _isFollowing = Time.unscaledTime - _lastClickTime > DoubleClickTime;
        _lastClickTime = _isFollowing ? Time.unscaledTime : float.NegativeInfinity;
        if (_isFollowing) FollowMouse(click);
        else SetTarget(Middle);
    }

    public void OnInitializePotentialDrag(PointerEventData click)
    {
        click.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData click)
    {
        if (_isFollowing && click.button == PointerEventData.InputButton.Left) FollowMouse(click);
    }

    public override void OnMove(AxisEventData move)
    {
        if (move.moveDir is MoveDirection.Left or MoveDirection.Right) SetTarget(_target + (move.moveDir == MoveDirection.Right ? KeyStep : -KeyStep));
        else base.OnMove(move);
    }

    protected override void Press(PointerEventData click) { }

    protected override void ShowLit(bool isLit)
    {
        float duration = isLit ? LitDuration : RestDuration;
        DOTween.Kill(this);
        _label.DOColor(isLit ? _litColor : _restColor, duration).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        DOTween.To(() => _ballScale, scale => _ballScale = scale, isLit ? LitScale : 1f, duration).SetEase(Ease.OutBack, 3f).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        DOTween.To(() => _ring.Fill, fill => _ring.Fill = fill, isLit ? 1f : 0f, duration).SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    private void FollowMouse(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rail.rectTransform, click.position, click.pressEventCamera, out Vector2 place);
        float target = Mathf.InverseLerp(_rail.rectTransform.rect.xMin, _rail.rectTransform.rect.xMax, place.x);
        SetTarget(Mathf.Abs(target - Middle) < MagnetReach ? Middle : target);
    }

    private void SetTarget(float target)
    {
        GameSettings.Set(_setting, Mathf.Lerp(GameSettings.GetMin(_setting), GameSettings.GetMax(_setting), target));
    }

    private void OnSettingChanged(SettingId id, float value)
    {
        if (id == _setting) _target = Mathf.InverseLerp(GameSettings.GetMin(id), GameSettings.GetMax(id), value);
    }
}
