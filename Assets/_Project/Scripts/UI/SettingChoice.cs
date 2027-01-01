using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A setting with a list of options. A click on its left half shows the previous one, on its right half the next one.
/// </summary>
public class SettingChoice : MenuControl
{
    [SerializeField] private SettingId _setting;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _value;
    [SerializeField] private RectTransform _previous;
    [SerializeField] private RectTransform _next;
    [SerializeField] private Color _restColor = new Color(0.68f, 0.71f, 0.86f);
    [SerializeField] private Color _litColor = Color.white;

    private const float Jump = 34f;
    private const float JumpDuration = 0.16f;
    private const float ArrowPush = 9f;
    private const float ArrowGap = 4f;

    /// <summary>
    /// Tells if a text is its option, which it writes itself.
    /// </summary>
    public bool Writes(TMP_Text text) => text == _value;

    /// <summary>
    /// The setting it changes.
    /// </summary>
    public SettingId Setting => _setting;

    private int _index;
    private float _valueHome;
    private float _previousHome;
    private float _nextHome;

    protected override void Awake()
    {
        base.Awake();
        if (!Application.isPlaying) return;

        _valueHome = _value.rectTransform.anchoredPosition.x;
        _previousHome = _previous.anchoredPosition.x;
        _nextHome = _next.anchoredPosition.x;
    }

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

    public override void OnMove(AxisEventData move)
    {
        if (move.moveDir is MoveDirection.Left or MoveDirection.Right) Step(move.moveDir == MoveDirection.Right ? 1 : -1);
        else base.OnMove(move);
    }

    protected override void Press(PointerEventData click)
    {
        if (click == null)
        {
            Step(1);
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(_value.rectTransform, click.position, click.pressEventCamera, out Vector2 place);
        Step(place.x < _value.rectTransform.rect.center.x ? -1 : 1);
    }

    protected override void ShowLit(bool isLit)
    {
        float duration = isLit ? LitDuration : RestDuration;
        float gap = isLit ? ArrowGap : 0f;
        DOTween.Kill(this);
        Animate(_label.DOColor(isLit ? _litColor : _restColor, duration));
        Animate(_value.DOColor(isLit ? _litColor : _restColor, duration));
        Animate(_previous.DOAnchorPosX(_previousHome - gap, duration).SetEase(Ease.OutBack, 3f));
        Animate(_next.DOAnchorPosX(_nextHome + gap, duration).SetEase(Ease.OutBack, 3f));
    }

    private void Step(int direction)
    {
        GameSettings.Option[] options = GameSettings.GetOptions(_setting);
        GameSettings.Set(_setting, options[(_index + direction + options.Length) % options.Length].Value);

        // The new option comes from the side of the arrow, and the arrow recoils
        _value.rectTransform.DOKill();
        _value.rectTransform.anchoredPosition = new Vector2(_valueHome + direction * Jump, _value.rectTransform.anchoredPosition.y);
        _value.rectTransform.DOAnchorPosX(_valueHome, JumpDuration).SetEase(Ease.OutBack, 2f).SetUpdate(true).SetLink(gameObject);

        RectTransform arrow = direction > 0 ? _next : _previous;
        arrow.DOKill(true);
        arrow.DOPunchAnchorPos(new Vector2(direction * ArrowPush, 0f), JumpDuration * 1.5f, 1, 0f).SetUpdate(true).SetLink(gameObject);
    }

    private void OnSettingChanged(SettingId id, float value)
    {
        if (id == SettingId.Language && _setting != id)
        {
            id = _setting;
            value = GameSettings.Get(id);
        }
        if (id != _setting) return;

        GameSettings.Option[] options = GameSettings.GetOptions(id);
        _index = Mathf.Max(0, Array.FindIndex(options, option => Mathf.Approximately(option.Value, value)));
        _value.text = Words.In(options[_index].Label);
    }

    private void Animate(Tween tween)
    {
        tween.SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }
}
