using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

/// <summary>
/// What Nothing wants now, and what the player knows because of it: the balls of the shop, the recipes and the journal.
/// The wishes come one after the other, from the birth of the shop. A wish waits as long as it takes, and never punishes.
/// After the last one, Nothing makes up new ones, which give points.
/// Without a story in the scene (MonologueManager), nothing is locked.
/// </summary>
public class WishManager : MonoBehaviour
{
    /// <summary>
    /// A recipe that no wish gives: it comes with the first ball of a type.
    /// </summary>
    [Serializable]
    private struct Discovery
    {
        public BallDataSO ball;
        public CraftRecipeSO recipe;
    }

    /// <summary>
    /// Gets the manager of the current scene.
    /// </summary>
    public static WishManager Instance { get; private set; }

    /// <summary>
    /// Changes each time the player learns something.
    /// </summary>
    public static int Version { get; private set; }

    [SerializeField]
    [Tooltip("In the order of the game.")]
    private List<WishSO> _wishes = new List<WishSO>();

    [Header("Known from the start")]
    [SerializeField] private List<BallDataSO> _firstBalls = new List<BallDataSO>();
    [SerializeField] private List<CraftRecipeSO> _firstRecipes = new List<CraftRecipeSO>();
    [SerializeField] private List<Discovery> _discoveries = new List<Discovery>();

    [Header("After the last wish")]
    [SerializeField]
    [Tooltip("The balls that the made up wishes can ask for.")]
    private List<BallDataSO> _freeBalls = new List<BallDataSO>();
    [SerializeField] private double _freeReward = 500;

    [Header("Timing")]
    [SerializeField]
    [Tooltip("Seconds between the moment the shop is called and the first wish.")]
    private float _firstDelay = 8f;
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

    // A ball can come a bit early: this one counts for the next measure
    private const int MostReady = 2;

    // Part of a feast that is worth a word when it was not enough
    private const double GoodTry = 0.3;
    private const float ShopWave = 1.2f;
    private const long NoMeasure = -1;

    private readonly HashSet<string> _known = new HashSet<string>();
    private readonly HashSet<CraftRecipeSO> _open = new HashSet<CraftRecipeSO>();
    private int _index;
    private int _savedProgress;
    private float _wait;
    private float _idle;
    private float _nextRefusal;

    // Pace and feast
    private long _measure = NoMeasure;
    private bool _isMeasureFed;
    private int[] _ready = Array.Empty<int>();
    private double _feast;

    /// <summary>
    /// What Nothing wants now. Null between two wishes.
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
    /// When the wish last moved forward.
    /// </summary>
    public float StepTime { get; private set; } = Mathf.NegativeInfinity;

    /// <summary>
    /// When Nothing last said no.
    /// </summary>
    public float RefusalTime { get; private set; } = Mathf.NegativeInfinity;

    private static bool HasLocks => Instance != null && MonologueManager.Instance != null;

    /// <summary>
    /// Tells if the player knows a ball: Nothing gave it, or there was one in the game.
    /// </summary>
    public static bool IsKnown(BallDataSO ball) => !HasLocks || ball == null || Instance._known.Contains(ball.id);

    /// <summary>
    /// Tells if the player can craft a recipe.
    /// </summary>
    public static bool IsOpen(CraftRecipeSO recipe) => !HasLocks || Instance._open.Contains(recipe);

    /// <summary>
    /// Tells if the journal can show an item.
    /// </summary>
    public static bool IsKnown(ItemData item)
    {
        if (!item.isUnlocked || !HasLocks) return item.isUnlocked;
        if (item.previewPrefab.TryGetComponent(out BallEntity ball)) return IsKnown(ball.Data);
        if (item.previewPrefab.TryGetComponent(out SunMachine _)) return SunMachine.HasShownTitle;

        CraftRecipeSO recipe = CraftingManager.Instance == null ? null : CraftingManager.Instance.Recipes.FirstOrDefault(other => other != null && other.resultPrefab == item.previewPrefab);
        return recipe == null || IsOpen(recipe);
    }

    private void Awake()
    {
        Instance = this;
        Forget();
    }

    private void OnEnable()
    {
        BlackHole.BallEaten += OnBallEaten;
        BallPoolManager.BallSpawned += Learn;
    }

    private void OnDisable()
    {
        BlackHole.BallEaten -= OnBallEaten;
        BallPoolManager.BallSpawned -= Learn;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (MonologueManager.Instance == null) return;

        // Nothing has other things to say then
        if (Quasar.IsRunning || Pulsar.IsRunning)
        {
            _measure = NoMeasure;
            return;
        }

        if (Current == null)
        {
            if (!MonologueManager.Instance.HasTriggered20PointsEvent) return;

            _wait -= Time.deltaTime;
            if (_wait <= 0f) Begin(_index < _wishes.Count ? _wishes[_index] : MakeUp());
            return;
        }

        UpdateMeasure();
        if (Current != null) UpdatePatience();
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
        _isMeasureFed = false;
        _ready = new int[wish.balls.Count];
        _feast = 0d;
        Tell(wish.ask);
    }

    /// <summary>
    /// Says the wish again, for a player who missed it.
    /// </summary>
    public void Repeat()
    {
        if (Current != null && MonologueManager.Instance != null) MonologueManager.Instance.Say(Paint(Current.ask), LineDuration);
    }

    private void OnBallEaten(BallDataSO ball, double points)
    {
        if (Current == null || Quasar.IsRunning || Pulsar.IsRunning) return;

        switch (Current.kind)
        {
            case WishKind.Feast:
                _feast += points;
                _idle = 0f;
                if (_feast >= Current.points) Fulfill();
                break;

            case WishKind.Pace:
                int wanted = Current.balls.IndexOf(ball);
                if (wanted < 0) return;

                _ready[wanted] = Mathf.Min(_ready[wanted] + 1, MostReady);
                FeedMeasure();
                break;

            case WishKind.Order:
                BallDataSO next = Current.balls[Progress % Current.balls.Count];
                if (ball == next) Advance();
                else if (Current.balls.Contains(ball)) Refuse($"No. {GetName(next)}.");
                break;

            default:
                if (Current.balls.Contains(ball)) Advance();
                else if (Current.kind == WishKind.Dream) Refuse(Current.wrong);
                break;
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
        RefusalTime = Time.time;
        if (Time.time < _nextRefusal) return;

        _nextRefusal = Time.time + RefusalPause;
        Speak(line);
    }

    /// <summary>
    /// Nothing has what it wanted: the player gets the reward, then the next wish comes.
    /// </summary>
    public void Fulfill()
    {
        WishSO wish = Current;
        Current = null;
        StepTime = Time.time;
        _wait = _delay;
        Tell(wish.done, wish);

        if (_index >= _wishes.Count)
        {
            if (IncrementManager.Instance != null) IncrementManager.Instance.AddPoints(_freeReward);
            Destroy(wish);
            return;
        }

        _index++;
        foreach (BallDataSO ball in wish.newBalls) Learn(ball);
        foreach (CraftRecipeSO recipe in wish.newRecipes) _open.Add(recipe);
        Version++;
    }

    private void UpdatePatience()
    {
        _idle += Time.deltaTime;
        if (_idle < _patience) return;

        _idle = 0f;
        Tell(string.IsNullOrEmpty(Current.again) ? Current.ask : Current.again);
    }

    /// <summary>
    /// Makes a new wish with balls the player knows.
    /// </summary>
    private WishSO MakeUp()
    {
        List<BallDataSO> balls = _freeBalls.FindAll(IsKnown);
        BallDataSO first = balls[Random.Range(0, balls.Count)];
        BallDataSO second = balls[Random.Range(0, balls.Count)];

        WishSO wish = ScriptableObject.CreateInstance<WishSO>();
        wish.done = "Yes. I will remember this one.";
        wish.wrong = "Too slow.";
        switch (Random.Range(0, 4))
        {
            case 0:
                wish.kind = WishKind.Quantity;
                wish.balls.Add(first);
                wish.count = 25;
                wish.ask = $"I keep thinking about {GetName(first)}. Bring me more than you should.";
                break;

            case 1:
                wish.kind = WishKind.Pace;
                wish.balls.Add(first);
                wish.count = 16;
                wish.ask = $"One {GetName(first)} in every measure. I want to fall asleep to it.";
                break;

            case 2 when second != first:
                wish.kind = WishKind.Order;
                wish.balls.Add(first);
                wish.balls.Add(second);
                wish.count = 10;
                wish.ask = $"{GetName(first)}, then {GetName(second)}. Do not mix them up.";
                break;

            default:
                wish.kind = WishKind.Feast;
                wish.points = 400;
                wish.ask = "Another feast. Everything at once, until I cannot think.";
                wish.wrong = "More.";
                break;
        }
        return wish;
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

        if (Current.kind == WishKind.Pace)
        {
            // A missed measure only takes one back
            if (!_isMeasureFed && Progress > 0)
            {
                Progress--;
                Refuse(Current.wrong);
            }
            _isMeasureFed = false;
            FeedMeasure();
        }
        else if (Current.kind == WishKind.Feast)
        {
            if (_feast >= Current.points * GoodTry) Refuse(Current.wrong);
            _feast = 0d;
        }
    }

    /// <summary>
    /// Counts the measure if Nothing got one of each ball for it.
    /// </summary>
    private void FeedMeasure()
    {
        if (_isMeasureFed || Array.IndexOf(_ready, 0) >= 0) return;

        for (int i = 0; i < _ready.Length; i++) _ready[i]--;
        _isMeasureFed = true;
        Advance();
    }

    #endregion

    #region Knowledge

    private void Learn(BallDataSO ball)
    {
        if (!_known.Add(ball.id)) return;

        Version++;
        OpenDiscoveries();

        // The shop shows that one of its slots has opened, even closed
        Shop shop = FindAnyObjectByType<Shop>();
        if (HasLocks && shop != null && shop.Sells(ball)) Shockwaves.Emit(shop.transform.position, ShopWave, ball.color);
    }

    private void OpenDiscoveries()
    {
        foreach (Discovery discovery in _discoveries)
        {
            if (_known.Contains(discovery.ball.id)) _open.Add(discovery.recipe);
        }
    }

    private void Forget()
    {
        _known.Clear();
        _open.Clear();
        foreach (BallDataSO ball in _firstBalls) _known.Add(ball.id);
        _open.UnionWith(_firstRecipes);
        _index = 0;
        _savedProgress = 0;
        _wait = _firstDelay;
        Current = null;
        Progress = 0;
        Version++;
    }

    /// <summary>
    /// Writes what the player knows in a save.
    /// </summary>
    public void Capture(SaveData data)
    {
        data.wish = _index;
        data.wishProgress = Current != null ? Progress : _savedProgress;
        data.knownBalls = _known.ToList();
    }

    /// <summary>
    /// Takes what the player knows from a save. One from before the wishes keeps everything open.
    /// </summary>
    public void Restore(SaveData data)
    {
        Forget();
        bool isOld = data.wish < 0;
        _index = isOld ? _wishes.Count : Mathf.Min(data.wish, _wishes.Count);
        _savedProgress = data.wishProgress;
        _wait = _delay;
        if (data.knownBalls != null) _known.UnionWith(data.knownBalls);
        for (int i = 0; i < _index; i++)
        {
            foreach (BallDataSO ball in _wishes[i].newBalls) _known.Add(ball.id);
            _open.UnionWith(_wishes[i].newRecipes);
        }
        if (isOld)
        {
            foreach (Discovery discovery in _discoveries) _known.Add(discovery.ball.id);
        }
        OpenDiscoveries();
    }

    #endregion

    #region Voice

    private static string GetName(BallDataSO ball) => ball.id.Replace("Ball", string.Empty);

    /// <summary>
    /// Types a line, after those that wait.
    /// </summary>
    private void Tell(string line, WishSO wish = null)
    {
        if (!string.IsNullOrEmpty(line) && MonologueManager.Instance != null) MonologueManager.Instance.TriggerMonologueDirect(Paint(line, wish), LineDuration);
    }

    /// <summary>
    /// Says a few words at once.
    /// </summary>
    private void Speak(string line)
    {
        if (!string.IsNullOrEmpty(line) && MonologueManager.Instance != null) MonologueManager.Instance.Say(Paint(line), WordDuration);
    }

    /// <summary>
    /// Gives the names of the wanted balls their color.
    /// </summary>
    private string Paint(string line, WishSO wish = null)
    {
        if (wish == null) wish = Current;
        if (wish == null || wish.kind == WishKind.Dream) return line;

        foreach (BallDataSO ball in wish.balls.Distinct())
        {
            line = Regex.Replace(line, $@"\b{GetName(ball)}\b", match => $"<color=#{ColorUtility.ToHtmlStringRGB(ball.color)}>{match.Value}</color>", RegexOptions.IgnoreCase);
        }
        return line;
    }

    #endregion
}
