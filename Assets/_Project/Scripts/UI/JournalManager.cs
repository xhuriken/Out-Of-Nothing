using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// The journal: every ball and every machine of the game. It closes like a jaw, with the details in the upper part and the grid in the lower one.
/// The numbers and the recipes are read from the game itself, so there is nothing to copy here.
/// </summary>
public class JournalManager : MonoBehaviour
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
    [SerializeField] private CanvasGroup _sheet;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _description;
    [SerializeField] private TMP_Text _facts;
    [SerializeField] private TMP_Text _linksTitle;
    [Tooltip("The machines a ball is used for.")]
    [SerializeField] private RectTransform _links;
    [SerializeField] private JournalSlot _linkPrefab;
    [SerializeField] private JournalViewer _viewer;

    [Header("Content")]
    [SerializeField] private List<ItemData> _items;

    private const float JawDuration = 0.5f;
    private const float JawRumble = 0.8f;
    private const float SheetDuration = 0.16f;
    private const float ViewerLead = 0.08f;
    private const int ShownLines = 3;

    private readonly List<JournalSlot> _slots = new List<JournalSlot>();
    private ItemData _chosen;

    /// <summary>
    /// Every item, in the order of the grids.
    /// </summary>
    public IReadOnlyList<ItemData> Items => _items;

    public bool IsOpen => _grid.IsOpen;

    private void Awake()
    {
        SetJaw(_closedHeight);
        _switch.Changed += ShowCategory;
        _sheet.alpha = 0f;
        _sheet.gameObject.SetActive(false);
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
            if (_chosen != null) ShowUses(_chosen);
        }

        _details.SetOpen(isOpen);
        _grid.SetOpen(isOpen);
        ShowViewer(isOpen ? _chosen : null);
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
            ShowDetails(_chosen);
        }
        ShowViewer(_chosen);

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

    private void ShowDetails(ItemData item)
    {
        // On its page, Nothing has the name it chose and the last lines of its story: a player who missed one finds it there
        bool isNothing = item.previewPrefab.TryGetComponent(out BlackHole _);
        _name.text = isNothing && NothingVoice.HasTold("name") ? "Nothing" : item.itemName;
        _description.text = isNothing && NothingVoice.CurrentLines.Count > 0 ? GetLastLines() : item.description;
        _facts.text = GetFacts(item);
        ShowUses(item);
    }

    private static string GetLastLines()
    {
        IReadOnlyList<string> lines = NothingVoice.CurrentLines;
        string text = string.Empty;
        for (int i = Mathf.Max(0, lines.Count - ShownLines); i < lines.Count; i++) text += $"{lines[i]}\n";
        return $"<i>{text.TrimEnd()}</i>";
    }

    /// <param name="item">Null for nothing.</param>
    private void ShowViewer(ItemData item)
    {
        if (item == null)
        {
            _viewer.Hide();
            return;
        }

        _viewer.Show(item, CraftingManager.FindRecipe(item.previewPrefab));
    }

    /// <summary>
    /// Shows the machines a ball is used for. A click goes to one.
    /// </summary>
    private void ShowUses(ItemData item)
    {
        foreach (Transform link in _links) Destroy(link.gameObject);

        int count = 0;
        if (CraftingManager.Instance != null)
        {
            foreach (CraftRecipeSO recipe in CraftingManager.Instance.Recipes)
            {
                if (!recipe.requirements.Exists(need => need.ballData.prefab.gameObject == item.previewPrefab)) continue;

                ItemData machine = _items.Find(other => other.previewPrefab == recipe.resultPrefab);
                if (machine == null) continue;

                Instantiate(_linkPrefab, _links).Show(machine, Choose);
                count++;
            }
        }

        _linksTitle.text = count == 0 ? string.Empty : "Used in";
    }

    private static string GetFacts(ItemData item)
    {
        if (item.previewPrefab.TryGetComponent(out BallEntity ball))
        {
            string clicks = $"{ball.Data.clicksRequiredForDuplication} clicks";

            // The black hole spits this one out
            if (ball.TryGetComponent(out FirstBallBehavior _) || ball.Data.pointValue == 0) return clicks;
            return $"{clicks}   {ball.Data.pointValue} {(ball.Data.pointValue > 1 ? "points" : "point")}";
        }

        return item.previewPrefab.GetComponentInChildren<IEnergyNode>(true) switch
        {
            BatteryMachine battery => $"Holds {CountSparks(battery.MaxStorage)}",
            GeneratorMachine generator => $"Gives {generator.Bars} sparks per measure",
            IEnergyConsumer { ConsumptionPerAction: >= EnergyNetwork.SparkEnergy } consumer => $"Uses {CountSparks(consumer.ConsumptionPerAction)}",

            // Less than a spark is the price of one tick: the machine works without a stop
            IEnergyConsumer { ConsumptionPerAction: > 0f } consumer => $"Uses {CountSparks(consumer.ConsumptionPerAction * PowerTickManager.TicksPerBeat * PowerTickManager.BeatsPerMeasure)} per measure",
            _ => string.Empty
        };
    }

    private static string CountSparks(float energy)
    {
        float count = energy / EnergyNetwork.SparkEnergy;
        return count == 1f ? "1 spark" : $"{count:0.#} sparks";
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
