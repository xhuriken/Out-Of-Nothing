using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Opens the menu over the game, which goes on under it. Escape opens it, Tab opens it on the journal. Both close it, but in the journal Escape goes back step by step:
/// from the page of an item to the items, then to the menu.
/// It shows one tab at a time: the settings beside the main column, or the journal in its place.
/// </summary>
public class MenuController : MonoBehaviour
{
    private enum Tab { None, Settings, Journal }

    public static MenuController Instance { get; private set; }

    [SerializeField] private PowderGraphic _mist;
    [SerializeField] private MenuPanel _column;
    [SerializeField] private MenuPanel _settings;
    [SerializeField] private JournalManager _journal;
    [SerializeField] private MenuButton _settingsButton;
    [SerializeField] private MenuButton _journalButton;
    [Tooltip("What the game shows over the zone. A tab would cover it, so it leaves.")]
    [SerializeField] private CanvasGroup _hud;

    private const float HudDuration = 0.12f;
    private const float ShakeForce = 0.3f;
    private const float ShakeDuration = 0.6f;

    private Tab _tab;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        // Something can become new, or be looked at, while the menu is open
        if (_column.IsOpen) _journalButton.HasNews = WishManager.HasNews;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (_tab == Tab.Journal)
            {
                if (!_journal.Fold()) Show(Tab.None);
            }
            else if (IsOpen) Close();
            else Show(Tab.None);
        }
        else if (keyboard.tabKey.wasPressedThisFrame)
        {
            if (_tab == Tab.Journal) Close();
            else Show(Tab.Journal);
        }
    }

    public void Close()
    {
        IsOpen = false;
        _column.Close(true);
        SetTab(Tab.None, false);
        _mist.Dissolve();
    }

    // Called by the buttons of the column, and by the one that leaves the journal. The button of the open tab closes it
    public void ToggleSettings() => Show(_tab == Tab.Settings ? Tab.None : Tab.Settings);

    public void ToggleJournal() => Show(_tab == Tab.Journal ? Tab.None : Tab.Journal);

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Called by the buttons of the settings
    public void SaveGame()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame(true);
    }

    public void DeleteSave()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.TriggerNightmareDeleteSequence();
    }

    public void ResetSettings() => GameSettings.ResetAll();

    private void Show(Tab tab)
    {
        // The ground shakes under the dust that comes
        if (!IsOpen || tab != Tab.None) CameraShake.Shake(ShakeForce, ShakeDuration);

        // The journal and the column are in the same place
        bool isColumn = tab != Tab.Journal;
        bool swaps = IsOpen && isColumn != _column.IsOpen;
        IsOpen = true;
        _mist.Gather();
        if (isColumn) _column.Open(swaps);
        else _column.Close(true, swaps);
        SetTab(tab, swaps);
    }

    /// <param name="swaps">The journal and the column take the place of each other.</param>
    private void SetTab(Tab tab, bool swaps)
    {
        if (_tab == tab) return;

        _tab = tab;

        // Without the menu, all the mist dissolves at once
        if (tab == Tab.Settings) _settings.Open();
        else _settings.Close(!IsOpen);
        _journal.SetOpen(tab == Tab.Journal, swaps, !IsOpen);
        _settingsButton.IsChosen = tab == Tab.Settings;

        _hud.DOKill();
        _hud.DOFade(tab == Tab.None ? 1f : 0f, HudDuration).SetUpdate(true).SetLink(gameObject);
    }
}
