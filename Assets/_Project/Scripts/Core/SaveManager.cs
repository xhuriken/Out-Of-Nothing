using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Decides when the world is loaded, saved and deleted.
/// SaveFile does the work on the disk, WorldCapture and WorldRestorer the work in the scene.
/// </summary>
[DefaultExecutionOrder(-200)]
public class SaveManager : MonoBehaviour
{
    /// <summary>
    /// The save manager of the current scene.
    /// </summary>
    public static SaveManager Instance { get; private set; }

    [Header("Assets Databases")]
    [Tooltip("Every kind of ball a save can hold.")]
    [SerializeField] private List<BallDataSO> _ballDataList = new List<BallDataSO>();
    [Tooltip("Every machine a save can hold. A machine that is not in this list is lost when the game is loaded.")]
    [SerializeField] private List<GameObject> _machinePrefabs = new List<GameObject>();
    [SerializeField] private GameObject _blackHolePrefab;
    [SerializeField] private GameObject _shopPrefab;
    [SerializeField] private GameObject _firstBallPrefab;

    [Header("UI Indicators")]
    [SerializeField] private GameObject _saveIndicatorPrefab;
    [SerializeField] private float _indicatorDuration = 2.5f;

    [Header("Nightmare Delete Settings")]
    [SerializeField] private GameObject _nightmareBallPrefab;

    [Header("Test scene")]
    [Tooltip("A world to load in place of the save. With it, nothing is read, written or deleted on the disk. F5 loads it again.")]
    [SerializeField] private TextAsset _testWorld;

    // The end of a test world gives a new game, like a real one. It comes back with F5, or when the game starts again
    private static bool _isTestWorldDeleted;

    // For the developers: the scene plays like the first game of a player. The real save is not read, written or deleted until the game stops
    private static bool _isFirstGameTest;
    private bool HasTestWorld => _testWorld != null || _isFirstGameTest;

    /// <summary>
    /// True from the moment the Black Hole turns into the Nightmare Ball, until it is back or a new game begins.
    /// </summary>
    public static bool IsNightmare => NightmareTransitionHelper.IsRunning || Instance != null && Instance._nightmare.IsRunning;

    private readonly NightmareSequence _nightmare = new NightmareSequence();
    private SaveFile _file;
    private float _autosaveTimer;

    // True while the scene holds the world of the player: a new game, or a save loaded in full.
    // Anything else must never be written over the save
    private bool _isWorldReady;

    private void Awake()
    {
        Instance = this;
        _file = new SaveFile(Application.persistentDataPath);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        LoadGame();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ForgetTestWorld()
    {
        _isTestWorldDeleted = false;
        _isFirstGameTest = false;
    }

    private void Update()
    {
        if (IsTestingFirstGame) TestFirstGame();
        if (_isFirstGameTest) return;

        if (_testWorld != null)
        {
            if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame && !NightmareTransitionHelper.IsRunning)
            {
                _isTestWorldDeleted = false;
                ReloadScene();
            }
            return;
        }

        float interval = GameSettings.Get(SettingId.Autosave) * 60f;
        if (interval <= 0f)
        {
            return;
        }

        _autosaveTimer += Time.deltaTime;

        // When the world cannot be saved right now, the autosave waits for the first moment it can
        if (_autosaveTimer >= interval && CanSave())
        {
            _autosaveTimer = 0f;
            SaveGame(true);
        }
    }

    /// <summary>
    /// Saves when the game closes, whether from the menu or from the window.
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveGame();
    }

    /// <summary>
    /// Loads the save, if there is one. A save that cannot be used leaves the scene and the files as they are.
    /// </summary>
    public void LoadGame()
    {
        _isWorldReady = false;

        // These outlive the scene: a new game after a deleted save must show the titles again
        SunMachine.HasShownTitle = false;
        Quasar.HasShownTitle = false;
        Pulsar.HasShownTitle = false;
        Heritage.Forget();

        if (_testWorld != null)
        {
            if (!_isTestWorldDeleted) RestoreWorld(JsonUtility.FromJson<SaveData>(_testWorld.text));
            _isWorldReady = true;
            return;
        }

        if (_isFirstGameTest)
        {
            _isWorldReady = true;
            BeginFirstGame();
            return;
        }

        switch (_file.Read(out SaveData data))
        {
            case SaveReadResult.Missing:
                _isWorldReady = true;
                BeginFirstGame();
                break;

            case SaveReadResult.Loaded:
                RestoreWorld(data);
                break;

            case SaveReadResult.Unreadable:
                Debug.LogError("[SaveManager] The save and its backup cannot be read. They are left as they are, and this session will not be saved.");
                break;

            case SaveReadResult.NewerVersion:
                Debug.LogError("[SaveManager] The save comes from a newer version of the game. It is left as it is, and this session will not be saved.");
                break;
        }
    }

    /// <summary>
    /// A new game: the First Ball comes out of the dark. After a nightmare, the end of the other world already shows it.
    /// </summary>
    private void BeginFirstGame()
    {
        if (NightmareTransitionHelper.IsRunning || MonologueManager.Instance == null || _nightmareBallPrefab == null) return;

        NightmareTransitionHelper.BeginBirth(_nightmareBallPrefab.GetComponentInChildren<NightmareBall>(true).ScreenMaterial);
    }

    // Shift and O
    private static bool IsTestingFirstGame => Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.shiftKey.isPressed && Keyboard.current.oKey.wasPressedThisFrame;

    private void TestFirstGame()
    {
        if (IsNightmare || HeritageSequence.IsRunning) return;

        SaveGame();
        _isFirstGameTest = true;
        ReloadScene();
    }

    /// <summary>
    /// Loads the current scene again. In the editor, it also works with a scene that is not in the build.
    /// </summary>
    public static AsyncOperation ReloadScene()
    {
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        if (scene.buildIndex < 0) return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        return SceneManager.LoadSceneAsync(scene.name);
    }

    /// <summary>
    /// Finds a type of ball from its id. Null if there is none.
    /// </summary>
    public BallDataSO FindBallType(string id) => _ballDataList.Find(ball => ball != null && ball.id == id);

    /// <summary>
    /// Finds the prefab of a machine from its name, or null.
    /// </summary>
    public GameObject FindMachinePrefab(string prefabName) => _machinePrefabs.Find(prefab => prefab != null && prefab.name == prefabName);

    /// <summary>
    /// Changes the world while the game runs. The save on the disk stays as it is.
    /// </summary>
    public void ReplaceWorld(SaveData data) => RestoreWorld(data);

    private void RestoreWorld(SaveData data)
    {
        try
        {
            new WorldRestorer(_ballDataList, _machinePrefabs, _blackHolePrefab, _shopPrefab, _firstBallPrefab).Restore(data);
            _isWorldReady = true;
            Debug.Log("[SaveManager] Game loaded.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] The world could not be rebuilt. This session will not be saved.\n{e}");
        }
    }

    /// <summary>
    /// Saves around a big event, a quasar or a pulsar: just before it, and as soon as its result is there.
    /// Between the two nothing is saved, so a player who quits during the event finds the world of before.
    /// </summary>
    /// <param name="showsIndicator">False to leave the start of the event clean.</param>
    public void SaveForEvent(bool showsIndicator)
    {
        if (GameSettings.Get(SettingId.Autosave) == 0f || !CanSave()) return;

        _autosaveTimer = 0f;
        SaveGame(showsIndicator);
    }

    /// <summary>
    /// Saves the world, unless it is in a state that a save cannot hold. The indicator tells the player it is done.
    /// </summary>
    public void SaveGame(bool showsIndicator = false)
    {
        if (HasTestWorld) return;

        if (!CanSave())
        {
            Debug.LogWarning("[SaveManager] Not saved: the world cannot be saved right now.");
            return;
        }

        try
        {
            _file.Write(WorldCapture.Capture());
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] The save failed, the previous one is still there.\n{e}");
            return;
        }

        Debug.Log("[SaveManager] Game saved.");

        if (showsIndicator && MenuController.Instance != null)
        {
            SaveIndicator.Show(_saveIndicatorPrefab, MenuController.Instance.transform, _indicatorDuration);
        }
    }

    private bool CanSave()
    {
        if (!_isWorldReady || IsNightmare)
        {
            return false;
        }

        // Their Suns, their balls and their shield only mean something with them
        if (Quasar.IsRunning || Pulsar.IsRunning || HeritageSequence.IsRunning)
        {
            return false;
        }

        // While the Black Hole implodes, its radius is only an animation
        BlackHole blackHole = FindAnyObjectByType<BlackHole>();
        if (blackHole != null)
        {
            return !blackHole.IsImploding;
        }

        // Before the Black Hole, a world always has a ball. Saved before the first one appears, it would never get it
        return FindAnyObjectByType<BallEntity>() != null;
    }

    /// <summary>
    /// Closes the menus and turns the Black Hole into the Nightmare Ball. Clicked enough, it deletes the save.
    /// </summary>
    public void TriggerNightmareDeleteSequence()
    {
        if (_nightmare.IsRunning || NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning)
        {
            return;
        }

        // Nothing can be saved again until the Black Hole is back
        SaveGame();

        if (MenuController.Instance != null)
        {
            MenuController.Instance.Close();
        }

        _nightmare.Begin(_nightmareBallPrefab);
    }

    /// <summary>
    /// Brings the Black Hole back when the player leaves the Nightmare Ball alone.
    /// </summary>
    public void RestoreBlackHole()
    {
        _nightmare.Cancel();
    }

    /// <summary>
    /// Deletes the save for good, then plays the end of the world and starts a new game.
    /// </summary>
    public void StartNightmareDeleteSequence(NightmareBall eye)
    {
        // This world is over, even if the player quits during the animation
        _isWorldReady = false;
        if (!HasTestWorld && NothingVoice.Instance != null) PastGame.Remember(NothingVoice.Instance.Memory);

        try
        {
            if (_testWorld != null) _isTestWorldDeleted = true;
            else if (!_isFirstGameTest) _file.Delete();
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] The save could not be deleted.\n{e}");
        }

        GameObject helperObject = new GameObject("NightmareTransitionHelper");
        DontDestroyOnLoad(helperObject);

        NightmareTransitionHelper helper = helperObject.AddComponent<NightmareTransitionHelper>();
        helper.StartCoroutine(helper.Run(eye));
    }
}
