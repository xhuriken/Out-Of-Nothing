using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// What Nothing wants now, and what the player gets for it: the balls of the shop and the machines of the journal.
/// The wishes come one after the other, from the birth of the black hole. A wish waits as long as it takes, and never punishes.
/// After the last one, Nothing is sated and the game goes on freely.
/// Without a story in the scene (MonologueManager), nothing is hidden.
/// </summary>
public class WishManager : MonoBehaviour
{
    /// <summary>
    /// Gets the manager of the current scene.
    /// </summary>
    public static WishManager Instance { get; private set; }

    [SerializeField]
    [Tooltip("In the order of the game. Set by Tools > Out Of Nothing > Apply The Wish Journey.")]
    private List<WishSO> _wishes = new List<WishSO>();

    [Header("Known from the start")]
    [SerializeField] private List<BallDataSO> _firstBalls = new List<BallDataSO>();
    [SerializeField] private List<CraftRecipeSO> _firstRecipes = new List<CraftRecipeSO>();

    [Header("Timing")]
    [SerializeField]
    [Tooltip("Seconds between two wishes.")]
    private float _delay = 6f;
    [SerializeField]
    [Tooltip("Without any progress for this time, Nothing says its wish in another way.")]
    private float _patience = 180f;

    private const float LineDuration = 3f;
    private const float WordDuration = 1.4f;

    // A factory can give the wrong ball all the time: Nothing does not repeat itself
    private const float RefusalPause = 12f;

    // Part of a feast that is worth a word when it was not enough
    private const double GoodTry = 0.3;
    private const float ShopWave = 1.2f;
    private const long NoMeasure = -1;

    // The balls and the machines that the player met, by the name of their prefab. A ball has the same name as its id
    private readonly HashSet<string> _known = new HashSet<string>();
    private bool _knowsEverything;

    // How many wishes are done. All that Nothing gave comes from this number
    private int _index;
    private int _savedProgress;
    private float _wait;
    private float _idle;
    private float _nextRefusal;

    // The last words of a wish. They wait for the end of a quasar or a pulsar
    private string _farewell;

    // Pace and feast
    private long _measure = NoMeasure;
    private bool _isMeasureWhole;
    private bool _isMeasureFed;
    private bool _isNextFed;
    private double _feast;

    /// <summary>
    /// What Nothing wants now. Null between two wishes, and after the last one.
    /// </summary>
    public WishSO Current { get; private set; }

    /// <summary>
    /// Balls or measures already done.
    /// </summary>
    public int Progress { get; private set; }

    /// <summary>
    /// Part of the wish already done, from 0 to 1.
    /// </summary>
    public float Fill
    {
        get
        {
            if (Current == null) return 0f;
            return Current.kind == WishKind.Feast ? Mathf.Clamp01((float)(_feast / Current.points)) : (float)Progress / Current.count;
        }
    }

    /// <summary>
    /// Whether the ball of this measure is already there.
    /// </summary>
    public bool IsFed => Current != null && Current.kind == WishKind.Pace && _isMeasureFed;

    /// <summary>
    /// When the wish last moved forward.
    /// </summary>
    public float StepTime { get; private set; } = Mathf.NegativeInfinity;

    /// <summary>
    /// When Nothing last said no.
    /// </summary>
    public float RefusalTime { get; private set; } = Mathf.NegativeInfinity;

    private static bool HidesThings => Instance != null && MonologueManager.Instance != null && !Instance._knowsEverything;

    // What the hole eats then still counts, but Nothing has other things to say
    private static bool IsBigEventRunning => Quasar.IsRunning || Pulsar.IsRunning;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        BlackHole.BallEaten += OnBallEaten;
        BallPoolManager.BallSpawned += OnBallSpawned;
        CraftingManager.OnCraftExecuted += OnCraftExecuted;
    }

    private void OnDisable()
    {
        BlackHole.BallEaten -= OnBallEaten;
        BallPoolManager.BallSpawned -= OnBallSpawned;
        CraftingManager.OnCraftExecuted -= OnCraftExecuted;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (MonologueManager.Instance == null) return;

        if (Current == null)
        {
            if (IsBigEventRunning) return;

            Tell(_farewell);
            _farewell = null;
            if (_index >= _wishes.Count) return;

            _wait -= Time.deltaTime;
            if (_wait <= 0f && FindAnyObjectByType<BlackHole>() != null) Begin(_wishes[_index]);
            return;
        }

        UpdateMeasure();
        if (Current != null && !IsBigEventRunning) UpdatePatience();
        if (Current != null && Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.shiftKey.isPressed && Keyboard.current.nKey.wasPressedThisFrame) Fulfill();
    }

    #region Wish

    private void Begin(WishSO wish)
    {
        Current = wish;
        Progress = Mathf.Min(_savedProgress, wish.count - 1);
        _savedProgress = 0;
        _idle = 0f;
        _measure = NoMeasure;
        _isMeasureWhole = false;
        _isMeasureFed = false;
        _isNextFed = false;
        _feast = 0d;

        // WishWords keeps the names of the balls on the screen, or the whole sentence when there is no name
        if (wish.HasWords && !IsOnlyNames(wish)) Tell(Paint(wish.ask), wish);
    }

    /// <summary>
    /// "Red. Red. Red." says nothing more than the words under it.
    /// </summary>
    private static bool IsOnlyNames(WishSO wish)
    {
        string names = string.Join("|", wish.balls.Select(GetName));
        return Regex.Replace(wish.ask, $@"\b({names})\b|\W", string.Empty, RegexOptions.IgnoreCase).Length == 0;
    }

    /// <summary>
    /// Says the wish again, for a player who missed it.
    /// </summary>
    public void Repeat()
    {
        if (Current != null && MonologueManager.Instance != null) MonologueManager.Instance.Say(Paint(Current.ask), LineDuration, Current);
    }

    private void OnBallEaten(BallDataSO ball, double points)
    {
        if (Current == null) return;

        if (Current.kind == WishKind.Feast)
        {
            _feast += points;
            if (_feast >= Current.points) Fulfill();
            return;
        }

        BallDataSO next = Current.GetBall(Progress);
        if (ball != next)
        {
            if (Current.kind == WishKind.Order) Refuse("No."); // Its word shakes, see WishWords
        }
        else if (Current.kind == WishKind.Pace && _isMeasureFed)
        {
            // A ball can come a bit early: this one counts for the next measure
            _isNextFed = true;
        }
        else
        {
            _isMeasureFed = true;
            Advance();
        }
    }

    private void Advance()
    {
        Progress++;
        StepTime = Time.time;
        _idle = 0f;
        if (Progress >= Current.count) Fulfill();
        else if (Progress == Current.count - 1) Speak(Current.last);
        else if (Progress == Current.count / 2) Speak(Current.half);
    }

    /// <summary>
    /// The sign always shakes, but Nothing only speaks from time to time.
    /// </summary>
    private void Refuse(string line)
    {
        if (IsBigEventRunning) return;

        RefusalTime = Time.time;
        if (Time.time < _nextRefusal) return;

        _nextRefusal = Time.time + RefusalPause;
        Speak(line);
    }

    /// <summary>
    /// Nothing has what it wanted: it gives what comes with the wish, then the next one comes.
    /// </summary>
    private void Fulfill()
    {
        _farewell = Paint(Current.done);

        // What it said about this wish is over
        if (MonologueManager.Instance != null) MonologueManager.Instance.Forget(Current);

        // The shop shows that one of its slots has opened, even closed
        Shop shop = FindAnyObjectByType<Shop>();
        if (shop != null)
        {
            foreach (BallDataSO ball in Current.newBalls) Shockwaves.Emit(shop.transform.position, ShopWave, ball.color);
        }

        _index++;
        Current = null;
        StepTime = Time.time;
        _wait = _delay;
    }

    private void UpdatePatience()
    {
        _idle += Time.deltaTime;
        if (_idle < _patience) return;

        _idle = 0f;
        Tell(Paint(Current.again), Current);
    }

    #endregion

    #region Measure

    /// <summary>
    /// Part of the current measure already played, from 0 to 1.
    /// </summary>
    public static float MeasureProgress => PowerTickManager.Instance == null ? 0f : (float)(PowerTickManager.Instance.BeatTime / PowerTickManager.BeatsPerMeasure % 1d);

    private void UpdateMeasure()
    {
        if (PowerTickManager.Instance == null) return;

        long measure = (long)(PowerTickManager.Instance.BeatTime / PowerTickManager.BeatsPerMeasure);
        if (measure == _measure) return;

        bool isFirst = _measure == NoMeasure;
        _measure = measure;
        if (isFirst) return;

        // A wish or the end of a quasar can come in the middle of a measure: the player had no time to fill that one
        bool isMissed = !_isMeasureFed && _isMeasureWhole && !IsBigEventRunning;
        _isMeasureWhole = !IsBigEventRunning;

        if (Current.kind == WishKind.Pace)
        {
            // A missed measure only takes one back
            if (isMissed && Progress > 0)
            {
                Progress--;
                Refuse(Current.wrong);
            }
            _isMeasureFed = _isNextFed;
            _isNextFed = false;
            if (_isMeasureFed) Advance();
        }
        else if (Current.kind == WishKind.Feast)
        {
            if (_feast >= Current.points * GoodTry)
            {
                _idle = 0f;
                Refuse(Current.wrong);
            }
            _feast = 0d;
        }
    }

    #endregion

    #region Knowledge

    /// <summary>
    /// Tells if the shop sells a ball.
    /// </summary>
    public static bool IsSold(BallDataSO ball)
    {
        if (!HidesThings || Instance._firstBalls.Contains(ball)) return true;

        for (int i = 0; i < Instance._index; i++)
        {
            if (Instance._wishes[i].newBalls.Contains(ball)) return true;
        }
        return false;
    }

    /// <summary>
    /// Tells if the player already had a ball.
    /// </summary>
    public static bool IsKnown(BallDataSO ball) => !HidesThings || Instance._firstBalls.Contains(ball) || Instance._known.Contains(ball.id);

    /// <summary>
    /// Tells if the journal can show an item. A machine shows when Nothing is far enough and the player had all its balls, or once the player crafted it.
    /// </summary>
    public static bool IsKnown(ItemData item)
    {
        if (!item.isUnlocked || !HidesThings) return item.isUnlocked;
        if (item.previewPrefab.TryGetComponent(out BallEntity ball)) return IsKnown(ball.Data);
        if (item.previewPrefab.TryGetComponent(out SunMachine _)) return SunMachine.HasShownTitle;

        CraftRecipeSO recipe = CraftingManager.FindRecipe(item.previewPrefab);
        return recipe == null || Instance._known.Contains(item.previewPrefab.name)
            || (Instance.IsReached(recipe) && recipe.requirements.TrueForAll(need => IsKnown(need.ballData)));
    }

    private bool IsReached(CraftRecipeSO recipe) => _firstRecipes.Contains(recipe) || _wishes.FindIndex(0, _index, wish => wish.newRecipes.Contains(recipe)) >= 0;

    private void OnBallSpawned(BallDataSO ball) => _known.Add(ball.id);

    private void OnCraftExecuted(CraftRecipeSO recipe) => _known.Add(recipe.resultPrefab.name);

    /// <summary>
    /// Writes how far Nothing is and what the player knows in a save.
    /// </summary>
    public void Capture(SaveData data)
    {
        data.wish = _index;
        data.wishProgress = Current != null ? Progress : _savedProgress;
        data.knownItems = _known.ToList();
        data.knowsEverything = _knowsEverything;
    }

    /// <summary>
    /// Takes them back from a save. A game from before the wishes starts the first one, but its shop and its journal stay open.
    /// </summary>
    public void Restore(SaveData data)
    {
        if (Current != null && MonologueManager.Instance != null) MonologueManager.Instance.Forget(Current);
        Current = null;
        _farewell = null;
        _index = Mathf.Clamp(data.wish, 0, _wishes.Count);
        _savedProgress = data.wishProgress;
        _wait = _delay;
        _known.Clear();
        _known.UnionWith(data.knownItems);
        _knowsEverything = data.knowsEverything || data.wish < 0;
    }

    #endregion

    #region Voice

    /// <summary>
    /// Gets the name that Nothing gives to a ball: "Red".
    /// </summary>
    public static string GetName(BallDataSO ball) => ball.id.Replace("Ball", string.Empty);

    /// <summary>
    /// Types a line, after those that wait.
    /// </summary>
    /// <param name="topic">The wish that the line is about. The line leaves with it.</param>
    private void Tell(string line, WishSO topic = null)
    {
        if (!string.IsNullOrEmpty(line) && MonologueManager.Instance != null) MonologueManager.Instance.TriggerMonologueDirect(line, LineDuration, topic);
    }

    /// <summary>
    /// Says a few words at once.
    /// </summary>
    private void Speak(string line)
    {
        if (!string.IsNullOrEmpty(line) && !IsBigEventRunning && MonologueManager.Instance != null) MonologueManager.Instance.Say(Paint(line), WordDuration, Current);
    }

    /// <summary>
    /// Gives the names of the wanted balls their color. A dream keeps its secret.
    /// </summary>
    private string Paint(string line)
    {
        if (Current.kind == WishKind.Dream) return line;

        foreach (BallDataSO ball in Current.balls.Distinct())
        {
            line = Regex.Replace(line, $@"\b{GetName(ball)}\b", match => $"<color=#{ColorUtility.ToHtmlStringRGB(ball.color)}>{match.Value}</color>", RegexOptions.IgnoreCase);
        }
        return line;
    }

    #endregion
}
