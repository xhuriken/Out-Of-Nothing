using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The lights of the keyboard of the player, in the hands of Nothing. It is made the first time someone needs it, and stays from a scene to the next.
/// The lights go back to the player at the end of each act, when the game is not in front, when the setting is off, and when the game closes. No key is ever read or pressed here.
/// </summary>
public class KeyboardLights : MonoBehaviour
{
    // Whatever happens, no act lasts longer
    private const float LongestAct = 240f;

    private const int BallsOfAFeast = 9;
    private const float FeastWindow = 1f;
    private const double PointsOfAFeast = 40d;
    private const float DarkAfterTheWorld = 6f;

    private static KeyboardLights _instance;

    private KeyboardDriver _driver;
    private KeyboardCanvas _canvas;
    private Color32[] _colors;
    private KeyboardAct _act;
    private float _endTime;
    private float _limitTime;
    private float _feastStart;
    private int _feastCount;
    private float _nightTime;
    private bool _isWaking;
    private bool _isPreview;

    /// <summary>
    /// The lights, ready or not. Never null while the game runs.
    /// </summary>
    public static KeyboardLights Get()
    {
        if (_instance == null)
        {
            _instance = new GameObject("KeyboardLights").AddComponent<KeyboardLights>();
            DontDestroyOnLoad(_instance.gameObject);
        }
        return _instance;
    }

    /// <summary>
    /// Whether the player lets the game use them.
    /// </summary>
    public static bool IsAllowed => GameSettings.Get(SettingId.KeyboardLights) > 0f;

    /// <summary>
    /// Whether there is a keyboard that works. False without one: then nothing in the game may talk about it.
    /// </summary>
    public bool IsFound => IsAllowed && _driver.Layout != null;
    public bool IsSearching => _driver.IsSearching;
    public string LinkName => _driver.LinkName;

    /// <summary>
    /// Whether Nothing has the lights now.
    /// </summary>
    public bool IsTaken => _canvas != null;

    /// <summary>
    /// The colors on the keyboard, and where they are. For the preview.
    /// </summary>
    public Color32[] Colors => _colors;
    public KeyboardLayout Layout { get; private set; }

    /// <summary>
    /// When it last had the lights, in real seconds.
    /// </summary>
    public float LastTime { get; private set; } = Mathf.NegativeInfinity;

    private void Awake()
    {
        KeyboardLink[] links =
        {
            new RazerLink(), new SteelSeriesLink(), new LogitechLink(),
            new CorsairLink(Path.Combine(Application.dataPath, "Plugins", "x86_64"), Path.Combine(Application.dataPath, "_Project", "Plugins", "x86_64")),
            new WindowsLink()
        };
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        _driver = new KeyboardDriver(links, InputDevices.Find, text => Debug.Log($"[KeyboardLights] {text}"));
#else
        _driver = new KeyboardDriver(System.Array.Empty<KeyboardLink>(), InputDevices.Find, null);
#endif
        GameSettings.Changed += OnSettingChanged;
        BlackHole.Eaten += OnEaten;
    }

    private void OnDestroy()
    {
        GameSettings.Changed -= OnSettingChanged;
        BlackHole.Eaten -= OnEaten;
        _driver.Dispose();
        _instance = null;
    }

    private void OnApplicationQuit() => _driver.Dispose();

    private void OnApplicationFocus(bool hasFocus)
    {
        // The next picture takes them again, when the player is back
        if (!hasFocus) _driver.Release();
    }

    /// <summary>
    /// Looks for a keyboard, without changing its lights.
    /// </summary>
    public void Search()
    {
        if (IsAllowed && !IsTaken) _driver.Search();
    }

    /// <summary>
    /// Takes the lights for an act, or goes to another act.
    /// </summary>
    /// <param name="duration">Seconds before it gives them back.</param>
    /// <param name="sleeps">True to put the lights out one by one first.</param>
    /// <param name="isPreview">True to go on without a keyboard, for the developers.</param>
    public void Play(KeyboardAct act, float duration = LongestAct, bool sleeps = false, bool isPreview = false)
    {
        if (!IsFound && !isPreview) return;

        if (_canvas == null)
        {
            Layout = IsFound ? _driver.Layout : KeyboardLayout.CreateGrid(KeyboardLayout.Columns, 0);
            _canvas = new KeyboardCanvas(Layout, Random.Range(0, int.MaxValue));
            _colors = new Color32[Layout.Lamps.Length];
            _limitTime = Time.unscaledTime + LongestAct;
            if (sleeps) _canvas.Sleep();
        }
        _act = act;
        _isPreview = isPreview;
        _isWaking = false;
        _nightTime = 0f;
        _endTime = Time.unscaledTime + duration;
        _canvas.Begin(act);
    }

    /// <summary>
    /// The lights wake up, then go back to the player.
    /// </summary>
    public void GiveBack()
    {
        if (_canvas == null || _isWaking) return;

        _isWaking = true;
        _canvas.Wake();
    }

    /// <summary>
    /// A ball falls in the hole.
    /// </summary>
    public void Eat(Color color, double points)
    {
        if (_canvas == null) return;

        _canvas.Eat(color);
        if (Time.unscaledTime - _feastStart > FeastWindow)
        {
            _feastStart = Time.unscaledTime;
            _feastCount = 0;
        }
        if (++_feastCount >= BallsOfAFeast || points >= PointsOfAFeast)
        {
            _feastCount = 0;
            _canvas.Feast(color);
        }
    }

    private void OnEaten(BallEntity ball, double points) => Eat(ball.Data.color, points);

    private void OnSettingChanged(SettingId id, float value)
    {
        if (id == SettingId.KeyboardLights && value <= 0f) Drop();
    }

    /// <summary>
    /// Leaves the lights at once.
    /// </summary>
    private void Drop()
    {
        _canvas = null;
        _driver.Release();
        LastTime = Time.unscaledTime;
    }

    private void Update()
    {
        if (_canvas == null) return;

        // Unplugged from its software, or broken: there is nothing to play with anymore
        if (!IsFound && !_isPreview)
        {
            Drop();
            return;
        }

        float time = Time.unscaledTime;
        if (_act == KeyboardAct.Eye) FollowNightmare();
        if (time >= _endTime || time >= _limitTime) GiveBack();
        if (_isWaking && _canvas.IsAwake)
        {
            Drop();
            return;
        }

        if (Mouse.current != null) _canvas.Gaze = Mathf.Clamp(Mouse.current.position.ReadValue().x / Screen.width * 2f - 1f, -1f, 1f);
        _canvas.Step(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        _canvas.Draw(_colors);

        // Another program can be in front: its lights are not ours
        if (Application.isFocused && Layout == _driver.Layout) _driver.Show(_colors);
    }

    /// <summary>
    /// The eye stays as long as the nightmare. Once the world is gone, the keyboard is as dark as the screen until the new game.
    /// </summary>
    private void FollowNightmare()
    {
        if (_isWaking || _endTime - Time.unscaledTime < LongestAct * 0.5f) return; // Only for a moment, without a nightmare

        if (NightmareTransitionHelper.IsRunning)
        {
            _nightTime += Time.unscaledDeltaTime;
            _canvas.Begin(_nightTime > DarkAfterTheWorld ? KeyboardAct.Dark : KeyboardAct.Eye);
        }
        else if (!SaveManager.IsNightmare)
        {
            GiveBack();
        }
    }
}
