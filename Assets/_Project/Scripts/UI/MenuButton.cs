using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// A button of the menus: a text with a ring in the settings, or with a real ball in the column. The ball leans to the text when the player points at it,
/// it is selected when what the button opens is open, and the smoke lights up behind it.
/// </summary>
public class MenuButton : MenuControl
{
    [Tooltip("Empty when the button has a ball.")]
    [SerializeField] private OutlineGraphic _ring;
    [Tooltip("Empty when the button has a ring.")]
    [SerializeField] private RealBall _ball;
    [SerializeField] private TMP_Text _label;
    [Tooltip("How far the text slides under the mouse.")]
    [SerializeField] private float _slide = 14f;
    [SerializeField] private Color _restColor = new Color(0.68f, 0.71f, 0.86f);
    [SerializeField] private Color _litColor = Color.white;
    [SerializeField] private UnityEvent _pressed;

    private const float RingScale = 1.22f;
    private const float BallLean = 5f;

    // Light behind the ball
    private const float ChosenLight = 0.45f;
    private const float NewsLight = 0.8f;

    private bool _isChosen;
    private bool _hasNews;
    private float _labelHome;
    private float _ballHome;

    /// <summary>
    /// True when what the button opens is open. It stays lit.
    /// </summary>
    public bool IsChosen
    {
        get => _isChosen;
        set
        {
            if (_isChosen == value) return;

            _isChosen = value;
            ShowLit(IsLit);
            ShowSmoke(IsLit);
        }
    }

    /// <summary>
    /// True when something new waits behind the button: its light breathes.
    /// </summary>
    public bool HasNews
    {
        get => _hasNews;
        set
        {
            if (_hasNews == value) return;

            _hasNews = value;
            ShowSmoke(IsLit);
        }
    }

    public string Text
    {
        set => _label.text = value;
    }

    protected override void Awake()
    {
        base.Awake();
        if (!Application.isPlaying) return;

        _labelHome = _label.rectTransform.anchoredPosition.x;
        if (_ball != null) _ballHome = ((RectTransform)_ball.transform).anchoredPosition.x;
    }

    protected override void Press(PointerEventData click)
    {
        if (_ball != null) _ball.Click();
        _pressed.Invoke();
    }

    protected override void ShowLit(bool isLit)
    {
        bool isBright = isLit || _isChosen;
        float duration = isBright ? LitDuration : RestDuration;
        DOTween.Kill(this);

        Animate(_label.DOColor(isBright ? _litColor : _restColor, duration));
        Animate(_label.rectTransform.DOAnchorPosX(_labelHome + (isBright ? _slide : 0f), duration).SetEase(Ease.OutExpo));
        if (_ring != null) Animate(_ring.rectTransform.DOScale(isLit ? RingScale : 1f, duration).SetEase(Ease.OutBack, 3f));
        if (_ball == null) return;

        Animate(((RectTransform)_ball.transform).DOAnchorPosX(_ballHome + (isBright ? BallLean : 0f), duration).SetEase(Ease.OutBack, 3f));
        _ball.Select(_isChosen, duration);
    }

    protected override void ShowSmoke(bool isLit)
    {
        if (_ball == null)
        {
            base.ShowSmoke(isLit);
            return;
        }

        float strength = isLit ? 1f : _hasNews ? NewsLight : _isChosen ? ChosenLight : 0f;
        FadeSmoke(_ball.Accent, strength, _hasNews && !isLit);
    }

    private void Animate(Tween tween)
    {
        tween.SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }
}
