using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// An item of the journal: the real ball or the real machine, alone on the dust. A small ball of its color comes under it when the player points at it, and stays when it is chosen.
/// </summary>
public class JournalSlot : MenuControl
{
    [SerializeField] private RectTransform _pop;
    [SerializeField] private RectTransform _iconBody;
    [SerializeField] private ItemIcon _icon;
    [Tooltip("In place of an item the player does not know yet.")]
    [SerializeField] private TMP_Text _mystery;
    [SerializeField] private OutlineGraphic _dot;

    private const float FirstBirth = 0.04f;
    private const float BirthStagger = 0.012f;
    private const float MysteryDuration = 0.18f;
    private const float LitIconScale = 1.25f;
    private const float ChosenIconScale = 1.12f;

    private Action<ItemData> _clicked;
    private bool _isChosen;
    private bool _isKnown;

    public ItemData Item { get; private set; }

    /// <summary>
    /// The most vivid color of the item. Grey as long as the item is only a hint.
    /// </summary>
    public Color Accent => _isKnown ? _icon.Accent : Color.gray;

    /// <summary>
    /// The player comes on the item, or leaves it.
    /// </summary>
    public event Action<JournalSlot, bool> Pointed;

    /// <summary>
    /// True when the details show this item.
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
    /// Shows an item.
    /// </summary>
    /// <param name="clicked">Called with the item when the player clicks on it.</param>
    public void Show(ItemData item, Action<ItemData> clicked)
    {
        Item = item;
        _clicked = clicked;
        _mystery.gameObject.SetActive(true);
        Refresh();
    }

    /// <summary>
    /// Shows the item in place of the mystery, as soon as the player knows it.
    /// </summary>
    public void Refresh()
    {
        if (_isKnown || !WishManager.IsKnown(Item)) return;

        _isKnown = true;
        _mystery.gameObject.SetActive(false);
        _icon.Show(Item);
        _dot.color = _icon.Accent;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!Application.isPlaying) return;

        // The slots of a grid come one after the other
        float delay = FirstBirth + transform.GetSiblingIndex() * BirthStagger;
        _icon.Appear(delay);
        Transform mystery = _mystery.transform;
        mystery.DOKill();
        mystery.localScale = Vector3.zero;
        mystery.DOScale(1f, MysteryDuration).SetEase(Ease.OutCubic).SetDelay(delay).SetUpdate(true).SetLink(gameObject);
    }

    protected override void Press(PointerEventData click)
    {
        if (_isKnown)
        {
            _clicked(Item);
            return;
        }

        // It says no
        _pop.DOKill(true);
        _pop.DOPunchAnchorPos(new Vector2(8f, 0f), 0.25f, 18, 0.5f).SetUpdate(true).SetLink(gameObject);
    }

    protected override void ShowLit(bool isLit)
    {
        Pointed?.Invoke(this, isLit);
        bool isBright = (isLit || _isChosen) && _isKnown;
        float duration = isBright ? LitDuration : RestDuration;
        DOTween.Kill(this);

        Animate(_dot.rectTransform.DOScale(isBright ? 1f : 0f, duration).SetEase(isBright ? Ease.OutBack : Ease.OutQuad, 3f));
        Animate(_iconBody.DOScale(isLit ? LitIconScale : _isChosen ? ChosenIconScale : 1f, duration).SetEase(Ease.OutBack, 3f));
    }

    private void Animate(Tween tween)
    {
        tween.SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }
}
