using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The journal: every ball and every machine of the game. The items are in a strip on the left, in the place of the column of the menu, and the game stays visible beside it.
/// For the page of an item the same mist goes on over the rest of the screen, with the name and a large window, and the text on the right.
/// The numbers and the recipes are read from the game itself, so there is nothing to copy here.
/// A notch of the wheel turns the page of the item from anywhere over the journal.
/// </summary>
public class JournalManager : MonoBehaviour, IScrollHandler
{
    [Header("Mist")]
    [SerializeField] private MenuPanel _panel;

    [Header("Items")]
    [SerializeField] private JournalSlot _slotPrefab;
    [SerializeField] private RectTransform _balls;
    [SerializeField] private RectTransform _machines;
    [SerializeField] private JournalSwitch _switch;
    [Tooltip("Says the name of the item under the mouse.")]
    [SerializeField] private TMP_Text _pointedName;

    [Header("Page")]
    [SerializeField] private RectTransform _sheet;
    [SerializeField] private TMP_Text _name;
    [Tooltip("Behind the name, in the color of the item.")]
    [SerializeField] private PowderLight _nameLight;
    [SerializeField] private TMP_Text _facts;
    [SerializeField] private JournalPage _page;
    [SerializeField] private JournalViewer _viewer;

    [Header("Content")]
    [SerializeField] private List<ItemData> _items;

    // The item gives a bit of its color to everything around its page
    private const float TintStrength = 0.45f;
    private const float NameTint = 0.15f;
    private const float NameLight = 0.5f;
    private const float NameLightMargin = 130f;

    private const float PointDuration = 0.12f;
    private const int ShownLines = 3;

    private readonly List<JournalSlot> _slots = new List<JournalSlot>();
    private ItemData _chosen;
    private ItemData _written; // The page of the last item stays until the mist hides it
    private JournalSlot _pointed;
    private PowderCover _cover; // Over the page
    private Sequence _turning;

    /// <summary>
    /// Every item, in the order of the grids.
    /// </summary>
    public IReadOnlyList<ItemData> Items => _items;

    public bool IsOpen => _panel.IsOpen;

    private PowderGraphic Mist => _panel.Mist;

    private void Awake()
    {
        _switch.Changed += ShowCategory;
        _page.Reading += ShowScene;
        _page.Clicked += Choose;
        _pointedName.alpha = 0f;
        _cover = Mist.AddCover(_sheet, Vector2.zero);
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
        if (_chosen != null) Write();
    }

    /// <summary>
    /// Opens or closes the journal. It opens again where the player left it.
    /// </summary>
    /// <param name="swaps">The menu was or comes in its place.</param>
    /// <param name="dissolves">All the mist leaves with it.</param>
    public void SetOpen(bool isOpen, bool swaps = false, bool dissolves = false)
    {
        if (IsOpen == isOpen) return;

        if (isOpen)
        {
            if (_slots.Count == 0) Fill();

            // The player can know more than the last time
            foreach (JournalSlot slot in _slots) slot.Refresh();
            _panel.Open(swaps, () => EnterPage(!swaps || _written != _chosen));
            if (_chosen == null) return;

            // The mist and the window do not wait for the texts
            WidenMist();
            if (swaps) ShowScene(_page.Read, 0);
            return;
        }

        // The column takes the mist of the strip
        _panel.Close(true, swaps);
        if (_chosen != null) ClosePage(!dissolves);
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
        bool wasWide = _chosen != null;
        _chosen = item == _chosen ? null : item;
        foreach (JournalSlot slot in _slots) slot.IsChosen = slot.Item == _chosen;
        if (_chosen == null)
        {
            ClosePage(true);
            return;
        }

        _switch.Show(_chosen.type == ItemData.ItemType.Machine);
        if (!wasWide)
        {
            OpenPage();
            return;
        }

        // The window already shuts while the last page goes back in the mist
        TintMist();
        _viewer.Show(_chosen, CraftingManager.FindRecipe(_chosen.previewPrefab), 0);
        Turn().Append(MenuPanel.MoveCover(_cover, 1f, Mist.Look.pageHides)).AppendCallback(Write).Append(MenuPanel.MoveCover(_cover, 0f, Mist.Look.pageShows));
    }

    /// <summary>
    /// Closes the page of an item, if there is one.
    /// </summary>
    /// <returns>False without a page.</returns>
    public bool Fold()
    {
        if (_chosen == null) return false;

        Choose(_chosen);
        return true;
    }

    /// <summary>
    /// Sends the mist over the whole screen, then shows the page of the chosen item in it.
    /// </summary>
    private void OpenPage()
    {
        WidenMist();
        EnterPage(true);
    }

    private void WidenMist()
    {
        TintMist();
        Mist.Widen(_viewer.transform.position);
    }

    // The mist gives its color to the smoke as soon as the player chooses
    private void TintMist() => Mist.Tint(GetAccent(_chosen), TintStrength, Mist.Look.tintDuration);

    /// <summary>
    /// The title and the text come with the mist: they only show where it is.
    /// </summary>
    /// <param name="showsScene">False when the window already shows it.</param>
    private void EnterPage(bool showsScene)
    {
        if (_chosen == null) return;

        _sheet.gameObject.SetActive(true);
        _cover.Amount = 1f;
        Write();
        if (showsScene) ShowScene(_page.Read, 0);
        Turn().Append(MenuPanel.MoveCover(_cover, 0f, Mist.Look.pageShows));
    }

    /// <summary>
    /// Hides the page in the mist and shuts the window.
    /// </summary>
    /// <param name="folds">The mist goes back to the strip.</param>
    private void ClosePage(bool folds)
    {
        Mist.Tint(Color.black, 0f, Mist.Look.tintDuration);
        _viewer.Hide();
        if (folds) Mist.Fold(_viewer.transform.position, Mist.Look.windowCloses);
        Turn().Append(MenuPanel.MoveCover(_cover, 1f, Mist.Look.pageHides)).AppendCallback(() =>
        {
            _sheet.gameObject.SetActive(false);
            _cover.Amount = 0f;
        });
    }

    private Sequence Turn()
    {
        _turning?.Kill();
        _turning = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        return _turning;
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

        ShowCategory(_switch.IsOnMachines);
    }

    private void ShowCategory(bool isMachines)
    {
        _balls.gameObject.SetActive(!isMachines);
        _machines.gameObject.SetActive(isMachines);
    }

    /// <summary>
    /// Writes the page of the chosen item, with what the player knows of it now.
    /// </summary>
    private void Write()
    {
        _written = _chosen;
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

        RectTransform light = _nameLight.rectTransform;
        light.sizeDelta = new Vector2(Mathf.Min(_name.preferredWidth, _name.rectTransform.rect.width) + NameLightMargin * 2f, light.sizeDelta.y);
        _nameLight.Glow(accent, NameLight, Mist.Look.tintDuration);
        WishManager.MarkSeen(_chosen);
    }

    private static string GetLastLines()
    {
        IReadOnlyList<string> lines = NothingVoice.CurrentLines;
        string text = string.Empty;
        for (int i = Mathf.Max(0, lines.Count - ShownLines); i < lines.Count; i++) text += $"{VoiceEffects.Strip(lines[i])}\n";
        return $"<i>{text.TrimEnd()}</i>";
    }

    /// <param name="page">Null for the item itself.</param>
    /// <param name="step">The way the page went, 0 for another item.</param>
    private void ShowScene(DocPage page, int step)
    {
        if (_chosen == null || _written != _chosen || !IsOpen) return;

        if (page == null) _viewer.Show(_chosen, CraftingManager.FindRecipe(_chosen.previewPrefab), step);
        else _viewer.Play(_chosen, page, step);
    }

    private void Learn(News news)
    {
        if (!IsOpen || news.Item != _chosen) return;

        // The page takes its color from the slot
        _slots.Find(slot => slot.Item == _chosen).Refresh();
        TintMist();
        Write();
        ShowScene(_page.Read, 0);
    }

    public void OnScroll(PointerEventData wheel)
    {
        if (_chosen != null && _written == _chosen) _page.Scroll(wheel.currentInputModule.ConvertPointerEventScrollDeltaToTicks(wheel.scrollDelta).y);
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
    /// Says the name of the item under the mouse.
    /// </summary>
    private void Point(JournalSlot slot, bool isPointed)
    {
        // The mouse is already on another one
        if (!isPointed && slot != _pointed) return;

        _pointed = isPointed && WishManager.GetKnowledge(slot.Item) != Knowledge.Hidden ? slot : null;
        if (_pointed != null)
        {
            Color color = JournalPage.GetReadable(slot.Accent);
            color.a = _pointedName.alpha;
            _pointedName.color = color;
            _pointedName.text = WishManager.GetTitle(slot.Item);
        }
        DOTween.Kill(_pointedName);
        DOTween.To(() => _pointedName.alpha, value => _pointedName.alpha = value, _pointed != null ? 1f : 0f, PointDuration)
            .SetUpdate(true).SetTarget(_pointedName).SetLink(gameObject);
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
}
