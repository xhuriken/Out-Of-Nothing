using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Opens the menu over the game, which goes on under it. Escape opens it, Tab opens it on the journal. Both close it.
/// It shows one tab at a time, the settings or the journal, beside the main column.
/// </summary>
public class MenuController : MonoBehaviour
{
    private enum Tab { None, Settings, Journal }

    public static MenuController Instance { get; private set; }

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
    private bool _hasKeyboardSetting;

    public bool IsOpen => _column.IsOpen;

    /// <summary>
    /// True while the settings or the journal cover the words of the game.
    /// </summary>
    public bool IsTabOpen => _tab != Tab.None;
    public bool IsJournalOpen => _tab == Tab.Journal;

    /// <summary>
    /// Opens the journal on a thing of the game.
    /// </summary>
    /// <returns>False if the journal has no page to show for it.</returns>
    public bool Look(Component thing)
    {
        ItemData item = _journal.FindItem(thing);
        if (item == null) return false;

        if (!IsJournalOpen) Show(Tab.Journal);
        _journal.Look(item);
        return true;
    }

    /// <summary>
    /// Raised when the player asks for a save.
    /// </summary>
    public static event System.Action SavedByHand;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        gameObject.AddComponent<MenuWords>();

        // This scene starts behind the dark: the score must not show for one frame
        if (NightmareTransitionHelper.IsRunning) _hud.alpha = 0f;
    }

    private void Update()
    {
        // Something can become new, or be looked at, while the menu is open
        if (IsOpen) _journalButton.HasNews = WishManager.HasNews;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (IsOpen) Close();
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
        SetTab(Tab.None);
        _column.SetOpen(false);
    }

    // Called by the buttons of the column. The button of the open tab closes it
    public void ToggleSettings() => Show(_tab == Tab.Settings ? Tab.None : Tab.Settings);

    public void ToggleJournal() => Show(_tab == Tab.Journal ? Tab.None : Tab.Journal);

    public void QuitGame()
    {
        // Once in a game, Nothing says goodbye first
        float wait = NothingVoice.Instance != null ? NothingVoice.Instance.SayGoodbye() : 0f;
        if (wait <= 0f)
        {
            Quit();
            return;
        }

        Close();
        DOVirtual.DelayedCall(wait, Quit).SetLink(gameObject);
    }

    private static void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Called by the buttons of the settings
    public void SaveGame()
    {
        SavedByHand?.Invoke();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame(true);
    }

    public void DeleteSave()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.TriggerNightmareDeleteSequence();
    }

    /// <summary>
    /// Shows or hides what the game writes over the zone.
    /// </summary>
    /// <param name="duration">In real seconds.</param>
    public void ShowHud(bool isShown, float duration)
    {
        _hud.DOKill();
        if (duration <= 0f) _hud.alpha = isShown ? 1f : 0f;
        else _hud.DOFade(isShown ? 1f : 0f, duration).SetUpdate(true).SetLink(gameObject);
    }

    public void ResetSettings() => GameSettings.ResetAll();

    private void Show(Tab tab)
    {
        // The ground shakes under the dust that comes
        if (!IsOpen || tab != Tab.None) CameraShake.Shake(ShakeForce, ShakeDuration);
        _column.SetOpen(true);
        SetTab(tab);
    }

    /// <summary>
    /// The setting of the keyboard lights only exists once the player saw them. What is under it goes down to make room.
    /// </summary>
    private void ShowKeyboardSetting()
    {
        if (_hasKeyboardSetting || !NothingVoice.KnowsKeyboard) return;

        SettingChoice choice = System.Array.Find(_settings.GetComponentsInChildren<SettingChoice>(true), other => other.Setting == SettingId.KeyboardLights);
        if (choice == null) return;

        _hasKeyboardSetting = true;
        _settings.MakeRoom((RectTransform)choice.transform);
        choice.gameObject.SetActive(true);
    }

    private void SetTab(Tab tab)
    {
        if (_tab == tab) return;

        _tab = tab;
        if (tab == Tab.Settings) ShowKeyboardSetting();
        _settings.SetOpen(tab == Tab.Settings);
        _journal.SetOpen(tab == Tab.Journal);
        _settingsButton.IsChosen = tab == Tab.Settings;
        _journalButton.IsChosen = tab == Tab.Journal;

        _hud.DOKill();
        _hud.DOFade(tab == Tab.None ? 1f : 0f, HudDuration).SetUpdate(true).SetLink(gameObject);
    }
}
