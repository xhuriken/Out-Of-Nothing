using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The journal: every ball and every machine of the game. It closes like a jaw, with the details in the upper part and the grid in the lower one.
/// The numbers and the recipes are read from the game itself, so there is nothing to copy here.
/// The wheel turns the page of the item from anywhere over the journal.
/// </summary>
public class JournalManager : MonoBehaviour, IScrollHandler
{
    [Header("Jaw")]
    [SerializeField] private MenuPanel _details;
    [SerializeField] private MenuPanel _grid;
    [Tooltip("Height of the upper part when no item is chosen.")]
    [SerializeField] private float _closedHeight = 150f;
    [Tooltip("Height of the upper part with the details of an item. It goes over the lower one, so the jaw is shut.")]
    [SerializeField] private float _openHeight = 760f;

    [Header("Grid")]
    [SerializeField] private JournalSlot _slotPrefab;
    [SerializeField] private RectTransform _balls;
    [SerializeField] private RectTransform _machines;
    [SerializeField] private JournalSwitch _switch;

    [Header("Details")]
    [SerializeField] private CanvasGroup _title;
    [Tooltip("As long as no item is chosen, it says the name of the one under the mouse.")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private CanvasGroup _sheet;
    [SerializeField] private TMP_Text _name;
    [Tooltip("Behind the name, in the color of the item.")]
    [SerializeField] private PowderLight _nameLight;
    [SerializeField] private TMP_Text _facts;
    [SerializeField] private JournalPage _page;
    [SerializeField] private JournalViewer _viewer;

    [Header("Content")]
    [SerializeField] private List<ItemData> _items;

    private const float JawDuration = 0.5f;
    private const float JawRumble = 0.8f;
    private const float SheetDuration = 0.16f;
    private const float ViewerLead = 0.12f;
    private const int ShownLines = 3;

    // The item gives a bit of its color to everything around its page
    private const float TintStrength = 0.45f;
    private const float TintDuration = 0.5f;
    private const float NameTint = 0.15f;
    private const float NameLight = 0.5f;
    private const float NameLightMargin = 130f;

    // The title waits a bit before it comes back: the mouse often goes from an item to the next
    private const string TitleName = "Journal";
    private const float TitleDuration = 0.2f;
    private const float TitleDelay = 0.2f;

    private readonly List<JournalSlot> _slots = new List<JournalSlot>();
    private ItemData _chosen;
    private JournalSlot _pointed;

    /// <summary>
    /// Every item, in the order of the grids.
    /// </summary>
    public IReadOnlyList<ItemData> Items => _items;

    public bool IsOpen => _grid.IsOpen;

    private void Awake()
    {
        SetJaw(_closedHeight);
        _switch.Changed += ShowCategory;
        _page.Reading += ShowScene;
        _page.Clicked += Choose;
        _sheet.alpha = 0f;
        _sheet.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        WishManager.Learned += Learn;
        Words.Changed += Translate;
    }

    private void OnDisable()
    {
        WishManager.Learned -= Learn;
        Words.Changed -= Translate;
    }

    private void Translate()
    {
        _switch.SetCounts(_balls.childCount, _machines.childCount);
        if (_chosen != null) Write();
    }

    /// <summary>
    /// Opens or closes the journal. It opens again where the player left it.
    /// </summary>
    public void SetOpen(bool isOpen)
    {
        if (isOpen)
        {
            if (_slots.Count == 0) Fill();

            // The player can know more than the last time
            foreach (JournalSlot slot in _slots) slot.Refresh();
        }

        _details.SetOpen(isOpen);
        _grid.SetOpen(isOpen);
        if (!isOpen || _chosen == null) _viewer.Hide();
        else Write();
    }

    /// <summary>
    /// Finds the item of a ball, a machine or anything else of the game.
    /// </summary>
    /// <returns>Null without a page, or if the player never heard of it.</returns>
    public ItemData FindItem(Component thing)
    {
        ItemData item;
        if (thing is BallEntity ball) item = _items.Find(other => other.previewPrefab == ball.Data.prefab.gameObject);
        else
        {
            string prefab = WorldCapture.GetPrefabName(thing.name);
            item = _items.Find(other => other.previewPrefab.name == prefab);

            // Big generators, and what has another name in the scene
            if (item == null) item = _items.Find(other => other.previewPrefab.TryGetComponent(thing.GetType(), out _));
        }
        return item != null && WishManager.GetKnowledge(item) != Knowledge.Hidden ? item : null;
    }

    /// <summary>
    /// Shows the details of an item, even if they are already there.
    /// </summary>
    public void Look(ItemData item)
    {
        if (_chosen != item) Choose(item);
    }

    /// <summary>
    /// Shows the details of an item and its category. The same item again closes them.
    /// </summary>
    public void Choose(ItemData item)
    {
        bool hadDetails = _chosen != null;
        _chosen = item == _chosen ? null : item;
        foreach (JournalSlot slot in _slots) slot.IsChosen = slot.Item == _chosen;
        if (_chosen != null)
        {
            _switch.Show(_chosen.type == ItemData.ItemType.Machine);
            _sheet.gameObject.SetActive(true);
            _details.Dust.Stir();
            Write();
        }
        else
        {
            _viewer.Hide();
            _details.Dust.Tint(Color.black, 0f, TintDuration);
            _grid.Dust.Tint(Color.black, 0f, TintDuration);
        }

        bool hasDetails = _chosen != null;
        if (hasDetails != hadDetails) _details.Rumble(JawRumble);
        DOTween.Kill(this);

        // The viewer shuts before the jaw goes over it
        Animate(DOTween.To(() => ((RectTransform)_details.transform).sizeDelta.y, SetJaw, hasDetails ? _openHeight : _closedHeight, JawDuration)
            .SetEase(Ease.OutCubic).SetDelay(hasDetails ? 0f : ViewerLead));
        Animate(_title.DOFade(hasDetails ? 0f : 1f, SheetDuration));
        if (hasDetails)
        {
            _sheet.alpha = 0f;
            Animate(_sheet.DOFade(1f, SheetDuration));
        }
        else
        {
            Animate(_sheet.DOFade(0f, SheetDuration * 0.5f).OnComplete(() => _sheet.gameObject.SetActive(false)));
        }
    }

    private void Fill()
    {
        foreach (ItemData item in _items)
        {
            JournalSlot slot = Instantiate(_slotPrefab, item.type == ItemData.ItemType.Ball ? _balls : _machines);
            slot.Show(item, Choose);
            slot.Pointed += Point;
            _slots.Add(slot);
        }

        _switch.SetCounts(_balls.childCount, _machines.childCount);
        ShowCategory(_switch.IsOnMachines);
    }

    private void ShowCategory(bool isMachines)
    {
        _balls.gameObject.SetActive(!isMachines);
        _machines.gameObject.SetActive(isMachines);
    }

    /// <summary>
    /// Writes the page of the chosen item, with what the player knows of it now, and shows it in the window.
    /// </summary>
    private void Write()
    {
        bool isKnown = WishManager.GetKnowledge(_chosen) == Knowledge.Known;
        Color accent = GetAccent(_chosen);

        // On its page, Nothing has the name it chose and the last lines of its story: a player who missed one finds it there
        bool isNothing = _chosen.previewPrefab.TryGetComponent(out BlackHole _);
        string words = isNothing && NothingVoice.CurrentLines.Count > 0 ? GetLastLines() : Words.In(_chosen.description);
        _name.text = isNothing && NothingVoice.HasTold("name") ? "Nothing" : WishManager.GetTitle(_chosen);
        _name.color = Color.Lerp(Color.white, accent, NameTint);
        _facts.text = isKnown ? GetFacts(_chosen) : string.Empty;
        _facts.color = JournalPage.GetReadable(accent);
        _page.Show(_chosen, words, accent, GetNeeds(_chosen), GetUses(_chosen));
        ShowScene(_page.Read);

        RectTransform light = _nameLight.rectTransform;
        light.sizeDelta = new Vector2(Mathf.Min(_name.preferredWidth, _name.rectTransform.rect.width) + NameLightMargin * 2f, light.sizeDelta.y);
        _nameLight.Glow(accent, NameLight, TintDuration);
        _details.Dust.Tint(accent, TintStrength, TintDuration);
        _grid.Dust.Tint(accent, TintStrength, TintDuration);
        WishManager.MarkSeen(_chosen);
    }

    private static string GetLastLines()
    {
        IReadOnlyList<string> lines = NothingVoice.CurrentLines;
        string text = string.Empty;
        for (int i = Mathf.Max(0, lines.Count - ShownLines); i < lines.Count; i++) text += $"{lines[i]}\n";
        return $"<i>{text.TrimEnd()}</i>";
    }

    /// <param name="page">Null for the item itself.</param>
    private void ShowScene(DocPage page)
    {
        // The page can still settle while everything leaves
        if (_chosen == null || !IsOpen) return;

        if (page == null) _viewer.Show(_chosen, CraftingManager.FindRecipe(_chosen.previewPrefab), GetAccent(_chosen));
        else _viewer.Play(_chosen, page);
    }

    private void Learn(News news)
    {
        if (!IsOpen || news.Item != _chosen) return;

        // The page takes its color from the slot
        _slots.Find(slot => slot.Item == _chosen).Refresh();
        Write();
    }

    public void OnScroll(PointerEventData wheel)
    {
        if (_chosen != null) _page.Scroll(wheel.currentInputModule.ConvertPointerEventScrollDeltaToTicks(wheel.scrollDelta).y);
    }

    private Color GetAccent(ItemData item) => _slots.Find(slot => slot.Item == item).Accent;

    /// <summary>
    /// The balls that a machine is made of, and how many of each.
    /// </summary>
    private List<(ItemData item, int count)> GetNeeds(ItemData item)
    {
        List<(ItemData, int)> needs = new List<(ItemData, int)>();
        CraftRecipeSO recipe = CraftingManager.FindRecipe(item.previewPrefab);
        if (recipe == null) return needs;

        foreach (CraftRecipeSO.BallRequirement need in recipe.requirements)
        {
            ItemData ball = _items.Find(other => other.previewPrefab == need.ballData.prefab.gameObject);
            if (ball != null) needs.Add((ball, need.count));
        }
        return needs;
    }

    /// <summary>
    /// The machines that a ball is used for, as far as the player heard of them.
    /// </summary>
    private List<ItemData> GetUses(ItemData item)
    {
        List<ItemData> uses = new List<ItemData>();
        if (CraftingManager.Instance == null) return uses;

        foreach (CraftRecipeSO recipe in CraftingManager.Instance.Recipes)
        {
            if (!recipe.requirements.Exists(need => need.ballData.prefab.gameObject == item.previewPrefab)) continue;

            ItemData machine = _items.Find(other => other.previewPrefab == recipe.resultPrefab);
            if (machine != null && WishManager.GetKnowledge(machine) != Knowledge.Hidden) uses.Add(machine);
        }
        return uses;
    }

    /// <summary>
    /// The title of the closed journal becomes the name of the item under the mouse.
    /// </summary>
    private void Point(JournalSlot slot, bool isPointed)
    {
        // The mouse is already on another one
        if (!isPointed && slot != _pointed) return;

        _pointed = isPointed && WishManager.GetKnowledge(slot.Item) != Knowledge.Hidden ? slot : null;
        if (_pointed != null) WriteTitle(WishManager.GetTitle(slot.Item), JournalPage.GetReadable(slot.Accent), 0f);
        else WriteTitle(TitleName, Color.white, TitleDelay);
    }

    private void WriteTitle(string text, Color color, float delay)
    {
        DOTween.Kill(_titleText);
        Sequence change = DOTween.Sequence().SetUpdate(true).SetTarget(_titleText).SetLink(gameObject);
        change.AppendInterval(delay);
        if (_titleText.text != text) change.Append(Fade(0f, TitleDuration * 0.4f));
        change.AppendCallback(() =>
        {
            color.a = _titleText.alpha;
            _titleText.text = text;
            _titleText.color = color;
        });
        change.Append(Fade(1f, TitleDuration));

        Tween Fade(float alpha, float duration) => DOTween.To(() => _titleText.alpha, value => _titleText.alpha = value, alpha, duration).SetEase(Ease.OutQuad);
    }

    private static string GetFacts(ItemData item)
    {
        if (item.previewPrefab.TryGetComponent(out BallEntity ball))
        {
            string clicks = Fill("{0} clicks", ball.Data.clicksRequiredForDuplication);

            // The black hole spits this one out
            if (ball.TryGetComponent(out FirstBallBehavior _) || ball.Data.pointValue == 0) return clicks;
            return $"{clicks}   {Fill(ball.Data.pointValue > 1 ? "{0} points" : "{0} point", ball.Data.pointValue)}";
        }

        return item.previewPrefab.GetComponentInChildren<IEnergyNode>(true) switch
        {
            BatteryMachine battery => Fill("Holds {0}", CountSparks(battery.MaxStorage)),
            GeneratorMachine generator => Fill("Gives {0} sparks per measure", generator.Bars),
            IEnergyConsumer { ConsumptionPerAction: >= EnergyNetwork.SparkEnergy } consumer => Fill("Uses {0}", CountSparks(consumer.ConsumptionPerAction)),

            // Less than a spark is the price of one tick: the machine works without a stop
            IEnergyConsumer { ConsumptionPerAction: > 0f } consumer => Fill("Uses {0} per measure", CountSparks(consumer.ConsumptionPerAction * PowerTickManager.TicksPerBeat * PowerTickManager.BeatsPerMeasure)),
            _ => string.Empty
        };
    }

    private static string Fill(string words, object value) => string.Format(Words.In(words), value);

    private static string CountSparks(float energy)
    {
        float count = energy / EnergyNetwork.SparkEnergy;
        return Fill(count == 1f ? "{0} spark" : "{0} sparks", count.ToString("0.#"));
    }

    private void SetJaw(float height)
    {
        RectTransform upper = (RectTransform)_details.transform;
        upper.sizeDelta = new Vector2(upper.sizeDelta.x, height);
    }

    private void Animate(Tween tween)
    {
        tween.SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }
}
