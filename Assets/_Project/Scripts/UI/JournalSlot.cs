using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// An item of the journal: the real ball or the real machine, alone on the dust. It is in color when the player knows it, in grey as long as it is only a hint, and a "?" before.
/// The smoke under it takes its color when the player points at it, keeps a part of it when it is chosen, and breathes as long as its page is new.
/// </summary>
public class JournalSlot : MenuControl
{
    [SerializeField] private RectTransform _pop;
    [SerializeField] private RectTransform _iconBody;
    [SerializeField] private ItemIcon _icon;
    [Tooltip("In place of an item the player does not know yet.")]
    [SerializeField] private TMP_Text _mystery;

    private const float FirstBirth = 0.04f;
    private const float BirthStagger = 0.012f;
    private const float MysteryDuration = 0.18f;

    // The light in the smoke
    private const float PointedLight = 1f;
    private const float NewLight = 0.8f;
    private const float ChosenLight = 0.45f;
    private const float MysteryLight = 0.35f;

    // The icon goes this part of the way to the mouse
    private const float Lean = 0.11f;
    private const float LeanSpeed = 13f;

    // Without a color of its own
    private static readonly Color SoftWhite = new Color(0.78f, 0.81f, 0.92f);

    // The ball that Nothing kept has a smoke of its own, always there
    private const float GiftLight = 0.55f;
    private static readonly Color GiftColor = new Color(0.62f, 0.2f, 1f);

    private Action<ItemData> _clicked;
    private bool _isChosen;
    private Knowledge _knowledge;
    private PointerEventData _mouse; // While it is over the slot

    public ItemData Item { get; private set; }

    /// <summary>
    /// The most vivid color of the item. Grey as long as the item is only a hint.
    /// </summary>
    public Color Accent => _knowledge == Knowledge.Known ? _icon.Accent : Color.gray;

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
            ShowSmoke(IsLit);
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
        _icon.gameObject.SetActive(false);
        if (isActiveAndEnabled) Enter();
        else Refresh();
    }

    /// <summary>
    /// Shows what the player knows of the item now. What changes under their eyes is born in its place.
    /// </summary>
    public void Refresh()
    {
        Knowledge knowledge = WishManager.GetKnowledge(Item);
        if (knowledge != _knowledge)
        {
            _knowledge = knowledge;
            bool isShown = knowledge != Knowledge.Hidden;
            _mystery.gameObject.SetActive(!isShown);
            _icon.gameObject.SetActive(isShown);
            if (isShown) _icon.Show(Item, knowledge == Knowledge.Hinted);
        }
        ShowSmoke(IsLit);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!Application.isPlaying) return;

        WishManager.Learned += OnLearned;
        if (Item != null) Enter();
    }

    /// <summary>
    /// The slots of a grid come one after the other.
    /// </summary>
    private void Enter()
    {
        Refresh();
        float delay = FirstBirth + transform.GetSiblingIndex() * BirthStagger;
        _icon.Appear(delay);
        Transform mystery = _mystery.transform;
        mystery.DOKill();
        mystery.localScale = Vector3.zero;
        mystery.DOScale(1f, MysteryDuration).SetEase(Ease.OutCubic).SetDelay(delay).SetUpdate(true).SetLink(gameObject);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        WishManager.Learned -= OnLearned;
        _mouse = null;
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        Vector2 lean = Vector2.zero;
        if (_mouse != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, _mouse.position, _mouse.enterEventCamera, out lean);
            lean *= Lean;
        }
        if (_iconBody.anchoredPosition != lean) _iconBody.anchoredPosition = Vector2.Lerp(_iconBody.anchoredPosition, lean, 1f - Mathf.Exp(-LeanSpeed * Time.unscaledDeltaTime));
    }

    public override void OnPointerEnter(PointerEventData mouse)
    {
        base.OnPointerEnter(mouse);
        _mouse = mouse;
    }

    public override void OnPointerExit(PointerEventData mouse)
    {
        base.OnPointerExit(mouse);
        _mouse = null;
    }

    protected override void Press(PointerEventData click)
    {
        if (_knowledge != Knowledge.Hidden)
        {
            _clicked(Item);
            return;
        }

        // It says no
        _pop.DOKill(true);
        _pop.DOPunchAnchorPos(new Vector2(8f, 0f), 0.25f, 18, 0.5f).SetUpdate(true).SetLink(gameObject);
    }

    protected override void ShowLit(bool isLit) => Pointed?.Invoke(this, isLit);

    protected override void ShowSmoke(bool isLit)
    {
        // To open the page is to see it
        bool isNew = !_isChosen && WishManager.IsNew(Item);
        bool isGift = Item.previewPrefab.TryGetComponent(out BallEntity ball) && NothingVoice.IsGift(ball.Data);
        float strength = isNew ? NewLight : _isChosen ? ChosenLight : isGift ? GiftLight : 0f;
        if (isLit) strength = _knowledge == Knowledge.Hidden ? MysteryLight : PointedLight;
        Color color = _knowledge == Knowledge.Known ? _icon.Accent : SoftWhite;
        FadeSmoke(isGift && !isLit && !isNew ? GiftColor : color, strength, isNew && !isLit);
    }

    private void OnLearned(News news)
    {
        if (news.Item == Item) Refresh();
    }
}
