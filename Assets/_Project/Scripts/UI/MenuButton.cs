using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// A button of the menus: a ring and a text. The ring grows when the player points at it, and fills when what it opens is open.
/// </summary>
public class MenuButton : MenuControl
{
    [SerializeField] private OutlineGraphic _ring;
    [SerializeField] private TMP_Text _label;
    [Tooltip("How far the text slides under the mouse.")]
    [SerializeField] private float _slide = 14f;
    [SerializeField] private Color _restColor = new Color(0.68f, 0.71f, 0.86f);
    [SerializeField] private Color _litColor = Color.white;
    [SerializeField] private UnityEvent _pressed;

    private const float RingScale = 1.22f;

    private bool _isChosen;
    private float _labelHome;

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
        }
    }

    /// <summary>
    /// True when something new waits behind the button.
    /// </summary>
    public bool HasNews { get; set; }

    public string Text
    {
        set => _label.text = value;
    }

    protected override void Awake()
    {
        base.Awake();
        if (!Application.isPlaying) return;

        _labelHome = _label.rectTransform.anchoredPosition.x;
    }

    protected override void Press(PointerEventData click)
    {
        _pressed.Invoke();
    }

    protected override void ShowLit(bool isLit)
    {
        bool isBright = isLit || _isChosen;
        float duration = isBright ? LitDuration : RestDuration;
        DOTween.Kill(this);

        Animate(_label.DOColor(isBright ? _litColor : _restColor, duration));
        Animate(_label.rectTransform.DOAnchorPosX(_labelHome + (isBright ? _slide : 0f), duration).SetEase(Ease.OutExpo));
        Animate(_ring.rectTransform.DOScale(isLit ? RingScale : 1f, duration).SetEase(Ease.OutBack, 3f));
        Animate(DOTween.To(() => _ring.Fill, value => _ring.Fill = value, _isChosen ? 1f : 0f, duration));
    }

    private void Animate(Tween tween)
    {
        tween.SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }
}
