using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// What Nothing wants now, and what the player gets for it: the balls of the shop and the machines of the journal.
/// The wishes come one after the other, once the shop is there. Each one waits until the player had what it is about for a while, tried what the last one gave, and has his hands free.
/// A wish waits as long as it takes, and never punishes.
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
    [SerializeField]
    [Tooltip("It has every ball and every machine of the game. Set by the same tool.")]
    private JournalManager _journal;

    [Header("Known from the start")]
    [SerializeField] private List<BallDataSO> _firstBalls = new List<BallDataSO>();
    [SerializeField] private List<CraftRecipeSO> _firstRecipes = new List<CraftRecipeSO>();

    /// <summary>
    /// A ball that Nothing never asks for. The day the player has one, its slot and its machine open.
    /// </summary>
    [Serializable]
    private struct Discovery
    {
        public BallDataSO ball;
        public CraftRecipeSO recipe;
        public string line;
    }

    [Header("Found without a wish")]
    [SerializeField] private List<Discovery> _discoveries = new List<Discovery>();

    [Header("Timing")]
    [SerializeField]
    [Tooltip("Seconds without a word of Nothing before a new wish. Each line starts them again.")]
    private float _silence = 45f;

    // Seconds without any progress before a reminder. Each one comes twice later than the one before
    private const float FirstReminder = 420f;
    private const float LastReminder = 1800f;
    private const float DreamRefusalPause = 60f;

    // The next machine of a wish comes some time after the player made the last one, or with the next wish: never out of nowhere
    private const float GiftPause = 60f;

    // The player plays with a ball for this long before a wish about it
    private const float TryTime = 45f;

    // The first wishes, up to the one that gives the machine that makes red balls, follow each other faster
    private const int EarlyWishes = 3;
    private const float EarlyPace = 0.25f;

    // The next wish waits for something the player did not try: a word about it, rarely
    private const float FirstHelp = 300f;
    private const float HelpPause = 900f;
    private const string HelpLine = "wish.try";

    // A wish that a save cuts comes back sooner than a new one
    private const float ReturnDelay = 6f;

    private const float LineDuration = 3f;
    private const float WordDuration = 1.4f;

    // A factory can give the wrong ball all the time: Nothing does not repeat itself
    private const float RefusalPause = 60f;

    // Part of a feast that is worth a word when it was not enough
    private const double GoodTry = 0.3;
    private const float ShopWave = 1.2f;
    private const long NoMeasure = -1;

    // In a save of version 1, there were 11 wishes. The place of each one in the longer journey: the player keeps at least all he had
    private const int OldStart = 2;
    private static readonly int[] _oldPlaces = { 0, 1, 2, 4, 8, 12, 13, 15, 16, 18, 19, 20 };

    // What comes into the game without a craft, by the name of its prefab
    private const string HoleName = "BlackHole";
    private const string ShopName = "Shop";
    private const string SunName = "SunMachine";

    private const string SecretTitle = "???";
    private const string SoldHint = "The Rainbow Hole has it.";
    private const string MachineHint = "You never had one of its balls.";

    // The balls and the machines that the player met, by the name of their prefab. A ball has the same name as its id
    private readonly HashSet<string> _known = new HashSet<string>();
    private bool _knowsEverything;

    // What the player was last told of each item, and the balls that were already sold. Empty until the game is there
    private readonly Dictionary<ItemData, Knowledge> _told = new Dictionary<ItemData, Knowledge>();
    private readonly HashSet<string> _openSlots = new HashSet<string>();
    private readonly HashSet<ItemData> _noticed = new HashSet<ItemData>(); // One notice for each thing
    private bool _canKnowMore = true;

    // What the player did not look at yet, by the same names
    private readonly HashSet<string> _newPages = new HashSet<string>();
    private readonly HashSet<string> _newSlots = new HashSet<string>();
    private bool _isShopSeen;

    // How many wishes are done. All that Nothing gave comes from this number
    private int _index;
    private int _keptGifts; // Machines of the last wish that it did not give yet
    private float _giftTime;
    private float _missingTime; // How long the next wish has been waiting for something the player never had
    private float _nextHelp = FirstHelp;
    private readonly Dictionary<string, float> _metTimes = new Dictionary<string, float>();
    private bool _isFound; // The player already had the ball of this dream
    private bool _hasBegun; // Nothing already said the wish that comes after them
    private int _savedProgress;
    private float _quiet; // Seconds since the last words of Nothing
    private float _sinceSaid;
    private float _reminder;
    private float _nextRefusal;

    // The last words of a wish. They wait for the end of a quasar or a pulsar
    private string _farewell;

    // Pace and feast
    private long _measure = NoMeasure;
    private bool _isMeasureWhole;
    private bool _isMeasureFed;
    private int[] _ready; // The balls that wait, for each ball of the pace
    private double _feast;

    /// <summary>
    /// The player just fulfilled a wish.
    /// </summary>
    public static event Action<WishSO> Fulfilled;

    /// <summary>
    /// What Nothing wants now. Null between two wishes, and after the last one.
    /// </summary>
    public WishSO Current { get; private set; }

    /// <summary>
    /// The wish in words, as Nothing last said it. A reminder says it the other way.
    /// </summary>
    public string Sentence { get; private set; }

    /// <summary>
    /// When Nothing last said its wish.
    /// </summary>
    public float SaidTime { get; private set; } = Mathf.NegativeInfinity;

    /// <summary>
    /// How many wishes are done.
    /// </summary>
    public int DoneCount => _index;

    /// <summary>
    /// True once Nothing has nothing left to ask.
    /// </summary>
    public bool IsSated => Current == null && _wishes.Count > 0 && _index >= _wishes.Count;

    /// <summary>
    /// Whether a line just said the wish: its words would say it twice. Not when the player asks again.
    /// </summary>
    public bool IsExplained { get; private set; }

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
    /// Whether this measure already has its balls.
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

    /// <summary>
    /// True until the player can make the machine that makes red balls: the start of the game goes faster.
    /// </summary>
    public static bool IsEarly => HidesThings && Instance._index < EarlyWishes;

    private static float Pace(float time) => IsEarly ? time * EarlyPace : time;

    private static bool HidesThings => Instance != null && MonologueManager.Instance != null && !Instance._knowsEverything;

    // What the hole eats then still counts, but Nothing has other things to say
    private static bool IsBigEventRunning => Quasar.IsRunning || Pulsar.IsRunning || HeritageSequence.IsRunning || RainbowBirth.IsRunning;

    // To test the journey: it ends the wish, or the silence before the next one
    private static bool IsSkipping => Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.shiftKey.isPressed && Keyboard.current.nKey.wasPressedThisFrame;

    // To test what comes after the journey: all the wishes at once
    private static bool IsSkippingAll => Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.shiftKey.isPressed && Keyboard.current.bKey.wasPressedThisFrame;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        BlackHole.BallEaten += OnBallEaten;
        BallPoolManager.BallSpawned += OnBallSpawned;
        CraftingManager.OnCraftExecuted += OnCraftExecuted;
        Words.Changed += Translate;
    }

    private void OnDisable()
    {
        BlackHole.BallEaten -= OnBallEaten;
        BallPoolManager.BallSpawned -= OnBallSpawned;
        CraftingManager.OnCraftExecuted -= OnCraftExecuted;
        Words.Changed -= Translate;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (MonologueManager.Instance == null) return;

        LookAround();
        if (IsSkippingAll && _index < _wishes.Count) FulfillAll();
        GiveNext();
        TellNews();
        if (Current == null)
        {
            if (IsBigEventRunning) return;

            Tell(_farewell);
            _farewell = null;
            if (_index >= _wishes.Count)
            {
                // What is left to eat: said once, and only in the first world
                if (Heritage.Count == 0 && NothingVoice.Instance != null) NothingVoice.Instance.Suggest("heritage.hint");
                return;
            }

            _quiet = Mathf.Min(_quiet + Time.deltaTime, MonologueManager.Instance.QuietTime);
            bool isReady = _hasBegun || IsReady(_wishes[_index]);
            if (!isReady) HelpToTry();
            float pause = _hasBegun ? ReturnDelay : Pace(_silence);
            bool isHeld = !_hasBegun && (!isReady || NothingGames.HoldsWishes || !IsEarly && NothingGames.IsBuilding);
            bool isTime = _quiet >= pause && !isHeld || IsSkipping;
            if (isTime && FindAnyObjectByType<Shop>() != null) Begin(_wishes[_index]);
            return;
        }

        UpdateMeasure();
        if (Current != null && !IsBigEventRunning) UpdatePatience();
        if (Current != null && IsSkipping) Fulfill();
    }

    #region Wish

    /// <summary>
    /// A wish only comes about things that the player already had, and for long enough to play with them. In a dream, he has never seen the ball.
    /// </summary>
    private bool IsReady(WishSO wish)
    {
        if (!HidesThings) return true;
        if (!wish.needs.TrueForAll(recipe => _known.Contains(recipe.resultPrefab.name))) return false;

        return wish.kind == WishKind.Dream || wish.balls.TrueForAll(ball => IsKnown(ball) && (!_metTimes.TryGetValue(ball.id, out float time) || Time.time - time >= Pace(TryTime)));
    }

    /// <summary>
    /// The player has something new and did not see it, or forgot it.
    /// </summary>
    private void HelpToTry()
    {
        _missingTime += IsEarly ? Time.deltaTime / EarlyPace : Time.deltaTime;
        if (_missingTime < _nextHelp || NothingGames.IsPlaying || NothingGames.IsBuilding || NothingVoice.Instance == null || !NothingVoice.Instance.Teach(HelpLine)) return;

        _nextHelp = _missingTime + HelpPause;
    }

    private void Begin(WishSO wish)
    {
        Current = wish;
        _hasBegun = true;
        _keptGifts = 0;
        _missingTime = 0f;
        _nextHelp = FirstHelp;
        _canKnowMore = true;
        Progress = Mathf.Min(_savedProgress, wish.count - 1);
        _savedProgress = 0;
        _measure = NoMeasure;
        _isMeasureWhole = false;
        _isMeasureFed = false;
        _ready = new int[wish.balls.Count];
        _feast = 0d;
        _reminder = Pace(FirstReminder);
        _isFound = wish.kind == WishKind.Dream && wish.found.Length > 0 && IsKnown(wish.balls[0]);
        Ask(FirstWords);
    }

    /// <summary>
    /// Says the wish, in only one text: a line that explains it, or else its words, see WishWords. The sign under the score stays.
    /// </summary>
    private void Ask(string sentence)
    {
        Sentence = sentence;
        SaidTime = Time.time;
        _sinceSaid = 0f;

        // While it chose not to talk, there are only the words
        IsExplained = HasLine && !NothingVoice.IsSilent;
        if (IsExplained) Tell(Paint(sentence), Current);
    }

    private string FirstWords => Words.In(_isFound ? Current.found : Current.ask);

    private bool HasLine => Current.HasWords && !IsOnlyNames(Current, Sentence);

    /// <summary>
    /// "Red. Red. Red." says nothing more than the words under it.
    /// </summary>
    private static bool IsOnlyNames(WishSO wish, string sentence)
    {
        string names = string.Join("|", wish.balls.Select(GetName));
        return Regex.Replace(sentence, $@"\b({names})s?\b|\W", string.Empty, RegexOptions.IgnoreCase).Length == 0;
    }

    /// <summary>
    /// Shows the words of the wish again, for a player who missed it.
    /// </summary>
    public void Repeat()
    {
        if (Current == null || MonologueManager.Instance == null) return;

        Sentence = FirstWords;
        SaidTime = Time.time;
        _sinceSaid = 0f;
        IsExplained = false;
    }

    /// <summary>
    /// The sign shows the wish again, in the new language.
    /// </summary>
    private void Translate()
    {
        if (Current == null) return;

        Sentence = FirstWords;
        SaidTime = Time.time;
        IsExplained = false;
    }

    private void OnBallEaten(BallDataSO ball, double points)
    {
        if (Current == null) return;

        switch (Current.kind)
        {
            case WishKind.Feast:
                _feast += points;
                if (_feast >= Current.points) Fulfill();
                break;

            case WishKind.Pace:
                int wanted = Current.balls.IndexOf(ball);
                if (wanted < 0) return;

                // A ball can come a bit early: one of each counts for the next measure
                _ready[wanted] = Mathf.Min(_ready[wanted] + 1, _isMeasureFed ? 1 : 2);
                FeedMeasure();
                break;

            default:
                BallDataSO next = Current.GetBall(Progress);
                if (ball == next) Advance();
                else if (Current.kind == WishKind.Order) Refuse($"{Words.In("No.")} {GetName(next)}."); // Its word shakes, see WishWords
                else if (Current.kind == WishKind.Dream && Time.time >= _nextRefusal) Refuse(Words.In(Current.wrong), DreamRefusalPause);
                break;
        }
    }

    private void Advance()
    {
        Progress++;
        StepTime = Time.time;
        _sinceSaid = 0f;
        _reminder = Pace(FirstReminder);
        if (Progress >= Current.count) Fulfill();
    }

    /// <summary>
    /// The sign always shakes, but Nothing only speaks from time to time.
    /// </summary>
    private void Refuse(string line, float pause = RefusalPause)
    {
        if (IsBigEventRunning) return;

        RefusalTime = Time.time;
        if (Time.time < _nextRefusal) return;

        _nextRefusal = Time.time + pause;
        Speak(line);
    }

    /// <summary>
    /// Nothing has what it wanted: it gives what comes with the wish, then the next one comes.
    /// </summary>
    private void Fulfill()
    {
        _farewell = Paint(Words.In(Current.done));

        // What it said about this wish is over
        if (MonologueManager.Instance != null) MonologueManager.Instance.Forget(Current);

        WishSO done = Current;
        foreach (BallDataSO ball in done.newBalls) ShowInShop(ball);

        _keptGifts = Mathf.Max(0, done.newRecipes.Count - done.giftsAtOnce);
        _giftTime = Pace(GiftPause);
        _index++;
        _hasBegun = false;
        _canKnowMore = true;
        Current = null;
        StepTime = Time.time;
        _quiet = 0f;
        Fulfilled?.Invoke(done);
    }

    /// <summary>
    /// Gives the machines of the last wish one by one, so the player has time to try each one.
    /// </summary>
    private void GiveNext()
    {
        if (_keptGifts == 0 || IsBigEventRunning) return;

        List<CraftRecipeSO> gifts = _wishes[_index - 1].newRecipes;
        CraftRecipeSO last = gifts[gifts.Count - _keptGifts - 1];
        if (!_known.Contains(last.resultPrefab.name)) return;

        _giftTime -= Time.deltaTime;
        if (_giftTime > 0f) return;

        _keptGifts--;
        _giftTime = Pace(GiftPause);
        _canKnowMore = true;
    }

    /// <summary>
    /// For the developers: ends all the wishes. The player gets what they give, without a notice for each thing.
    /// </summary>
    private void FulfillAll()
    {
        if (Current != null) MonologueManager.Instance.Forget(Current);
        Current = null;
        _farewell = null;
        _index = _wishes.Count;
        _keptGifts = 0;
        _hasBegun = false;
        _savedProgress = 0;
        StepTime = Time.time;
        _told.Clear();
        _noticed.Clear();
        _openSlots.Clear();
        _canKnowMore = true;
        Debug.Log("[WishManager] All the wishes are done.");
    }

    /// <summary>
    /// The shop shows that one of its slots has opened, even closed.
    /// </summary>
    private static void ShowInShop(BallDataSO ball)
    {
        Shop shop = FindAnyObjectByType<Shop>();
        if (shop != null) Shockwaves.Emit(shop.transform.position, ShopWave, ball.color);
    }

    /// <summary>
    /// Nothing reminds a player who does not move forward, less and less often, each time in the other way. The sign under the score is always there.
    /// </summary>
    private void UpdatePatience()
    {
        _sinceSaid += Time.deltaTime;
        if (_sinceSaid < _reminder) return;

        _reminder = Mathf.Min(_reminder * 2f, LastReminder);
        Ask(Sentence == FirstWords && !_isFound ? Words.In(Current.again) : FirstWords);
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
                Refuse(Words.In(Current.wrong));
            }
            _isMeasureFed = false;
            FeedMeasure();
        }
        else if (Current.kind == WishKind.Feast)
        {
            if (_feast >= Current.points * GoodTry) Refuse(Words.In(Current.wrong));
            _feast = 0d;
        }
    }

    /// <summary>
    /// Counts the measure once Nothing got one of each ball for it.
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
        foreach (Discovery discovery in Instance._discoveries)
        {
            if (discovery.ball == ball) return Instance._known.Contains(ball.id);
        }
        return false;
    }

    /// <summary>
    /// Tells if the player already had a ball.
    /// </summary>
    public static bool IsKnown(BallDataSO ball) => !HidesThings || Instance._firstBalls.Contains(ball) || Instance._known.Contains(ball.id);

    /// <summary>
    /// Tells if the journal can show everything about an item.
    /// </summary>
    public static bool IsKnown(ItemData item) => GetKnowledge(item) == Knowledge.Known;

    /// <summary>
    /// Tells what the player knows of an item: the journal shows it in color, in grey, or not at all.
    /// A ball is a hint once Nothing asked for it or the shop sells it, a machine once its recipe is given: then the player must have the ball, or all its balls.
    /// </summary>
    public static Knowledge GetKnowledge(ItemData item)
    {
        if (!item.isUnlocked) return Knowledge.Hidden;
        if (!HidesThings) return Knowledge.Known;
        if (item.previewPrefab.TryGetComponent(out BallEntity ball))
        {
            if (IsKnown(ball.Data)) return Knowledge.Known;
            return Instance.IsAsked(ball.Data) || IsSold(ball.Data) ? Knowledge.Hinted : Knowledge.Hidden;
        }

        if (Instance._known.Contains(item.previewPrefab.name)) return Knowledge.Known;

        CraftRecipeSO recipe = CraftingManager.FindRecipe(item.previewPrefab);
        if (recipe == null || !Instance.IsReached(recipe)) return Knowledge.Hidden;
        return recipe.requirements.TrueForAll(need => IsKnown(need.ballData)) ? Knowledge.Known : Knowledge.Hinted;
    }

    /// <summary>
    /// The name of an item as the player knows it. Nothing never says the name of a ball it dreams of.
    /// </summary>
    public static string GetTitle(ItemData item)
    {
        bool isSecret = HidesThings && item.previewPrefab.TryGetComponent(out BallEntity ball) && !IsKnown(ball.Data) && Instance.FindDream(ball.Data) != null;
        return isSecret ? SecretTitle : Words.In(item.itemName);
    }

    /// <summary>
    /// What the journal says of an item that is only a hint: the words of Nothing, or where to find it. Empty for the others.
    /// </summary>
    public static string GetHint(ItemData item)
    {
        if (GetKnowledge(item) != Knowledge.Hinted) return string.Empty;
        if (!item.previewPrefab.TryGetComponent(out BallEntity ball)) return Words.In(MachineHint);

        WishSO dream = Instance.FindDream(ball.Data);
        return Words.In(dream != null ? dream.again : SoldHint);
    }

    /// <summary>
    /// Tells what a slot of the shop shows: its ball in color once it is sold, in grey when it is the reward of the wish in progress, or nothing.
    /// </summary>
    public static Knowledge GetSlotKnowledge(BallDataSO ball)
    {
        if (IsSold(ball)) return Knowledge.Known;
        return Instance._hasBegun && Instance._wishes[Instance._index].newBalls.Contains(ball) ? Knowledge.Hinted : Knowledge.Hidden;
    }

    private WishSO FindDream(BallDataSO ball) => _wishes.Find(wish => wish.kind == WishKind.Dream && wish.balls.Contains(ball));

    private bool IsAsked(BallDataSO ball) => _wishes.FindIndex(0, _hasBegun ? _index + 1 : _index, wish => wish.balls.Contains(ball)) >= 0;

    private bool IsGiven(CraftRecipeSO recipe)
    {
        int wish = _wishes.FindIndex(0, _index, other => other.newRecipes.Contains(recipe));
        if (wish < 0) return false;

        List<CraftRecipeSO> gifts = _wishes[wish].newRecipes;
        return wish < _index - 1 || gifts.IndexOf(recipe) < gifts.Count - _keptGifts;
    }

    private bool IsReached(CraftRecipeSO recipe) => _firstRecipes.Contains(recipe) || IsGiven(recipe)
        || _discoveries.Exists(discovery => discovery.recipe == recipe && _known.Contains(discovery.ball.id));

    private void OnBallSpawned(BallDataSO ball)
    {
        if (!Meet(ball.id) || !HidesThings) return;

        foreach (Discovery discovery in _discoveries)
        {
            if (discovery.ball != ball) continue;

            Tell(Words.In(discovery.line));
            ShowInShop(ball);
        }
    }

    private void OnCraftExecuted(CraftRecipeSO recipe) => Meet(recipe.resultPrefab.name);

    /// <returns>True the first time.</returns>
    private bool Meet(string prefab)
    {
        if (!_known.Add(prefab)) return false;

        _metTimes[prefab] = Time.time;

        _canKnowMore = true;
        return true;
    }

    /// <summary>
    /// The black hole, the shop and the Sun come without a word to the journey.
    /// </summary>
    private void LookAround()
    {
        if (!_known.Contains(HoleName) && FindAnyObjectByType<BlackHole>() != null) Meet(HoleName);
        if (!_known.Contains(ShopName) && FindAnyObjectByType<Shop>() != null) Meet(ShopName);
        if (SunMachine.HasShownTitle) Meet(SunName);
    }

    /// <summary>
    /// Writes how far Nothing is and what the player knows in a save.
    /// </summary>
    public void Capture(SaveData data)
    {
        data.version = SaveData.CurrentVersion;
        data.wish = _index;
        data.hasWishBegun = _hasBegun;
        data.keptGifts = _keptGifts;
        data.wishProgress = Current != null ? Progress : _savedProgress;
        data.knownItems = _known.ToList();
        data.knowsEverything = _knowsEverything;
        data.newPages = _newPages.ToList();
        data.newSlots = _newSlots.ToList();
    }

    /// <summary>
    /// Takes them back from a save. A game from before the wishes starts the first one, but its shop and its journal stay open.
    /// </summary>
    public void Restore(SaveData data)
    {
        if (Current != null && MonologueManager.Instance != null) MonologueManager.Instance.Forget(Current);
        Current = null;
        _farewell = null;
        bool isOldJourney = data.version < 2 && data.wish > OldStart;
        _index = Mathf.Clamp(isOldJourney ? _oldPlaces[Mathf.Min(data.wish, _oldPlaces.Length - 1)] : data.wish, 0, _wishes.Count);
        _hasBegun = data.hasWishBegun && !isOldJourney && _index < _wishes.Count;
        _keptGifts = _index > 0 && !isOldJourney ? Mathf.Clamp(data.keptGifts, 0, Mathf.Max(0, _wishes[_index - 1].newRecipes.Count - 1)) : 0;
        _giftTime = Pace(GiftPause);
        _savedProgress = isOldJourney ? 0 : data.wishProgress;
        _metTimes.Clear();
        _missingTime = 0f;
        _nextHelp = FirstHelp;
        _quiet = 0f;
        _known.Clear();
        _known.UnionWith(data.knownItems);
        _knowsEverything = data.knowsEverything || data.wish < 0;

        // Nothing of it is news
        _told.Clear();
        _noticed.Clear();
        _openSlots.Clear();
        _canKnowMore = true;
        _newPages.Clear();
        _newPages.UnionWith(data.newPages);
        _newSlots.Clear();
        _newSlots.UnionWith(data.newSlots);
        _isShopSeen = false;
    }

    #endregion

    #region News

    /// <summary>
    /// The player just got something. A save that loads says nothing.
    /// A ball that the shop starts to sell is only told once, as a slot of the shop: it is there in color.
    /// </summary>
    public static event Action<News> Learned;

    /// <summary>
    /// Whether an item changed since the player last looked at its page.
    /// </summary>
    public static bool IsNew(ItemData item) => HidesThings && Instance._newPages.Contains(item.previewPrefab.name);

    /// <summary>
    /// The player looked at the page of an item.
    /// </summary>
    public static void MarkSeen(ItemData item)
    {
        if (Instance == null) return;

        Instance._newPages.Remove(item.previewPrefab.name);
        Seen?.Invoke(item);
    }

    /// <summary>
    /// The player just looked at the page of an item.
    /// </summary>
    public static event Action<ItemData> Seen;

    /// <summary>
    /// Whether a page of the journal is new.
    /// </summary>
    public static bool HasNews => HidesThings && Instance._newPages.Count > 0;

    /// <summary>
    /// Whether the shop got a ball and the player did not point at it since.
    /// </summary>
    public static bool IsNewInShop(BallDataSO ball) => HidesThings && Instance._newSlots.Contains(ball.id);

    /// <summary>
    /// The player pointed at a ball of the shop.
    /// </summary>
    public static void MarkSeenInShop(BallDataSO ball)
    {
        if (Instance != null) Instance._newSlots.Remove(ball.id);
    }

    /// <summary>
    /// Whether the shop got a ball and the player did not open it since.
    /// </summary>
    public static bool IsShopNew => HidesThings && !Instance._isShopSeen && Instance._newSlots.Count > 0;

    /// <summary>
    /// The player sees the inside of the shop.
    /// </summary>
    public static void MarkShopSeen()
    {
        if (Instance != null) Instance._isShopSeen = true;
    }

    /// <summary>
    /// Finds what the player knows more than the last time, and tells it. What is there from the start, or in a save, is not news.
    /// </summary>
    private void TellNews()
    {
        if (!_canKnowMore) return;

        _canKnowMore = false;
        bool isStart = _told.Count == 0;
        var news = new List<(ItemData item, Knowledge knowledge, bool isInShop)>();
        foreach (ItemData item in _journal.Items)
        {
            Knowledge knowledge = GetKnowledge(item);
            bool isMore = !isStart && knowledge > _told[item];
            _told[item] = knowledge;
            if (isMore) _newPages.Add(item.previewPrefab.name);

            if (item.previewPrefab.TryGetComponent(out BallEntity ball) && IsSold(ball.Data) && _openSlots.Add(ball.Data.id) && !isStart)
            {
                _newSlots.Add(ball.Data.id);
                _isShopSeen = false;
                news.Add((item, Knowledge.Known, true));
            }
            else if (isMore) news.Add((item, knowledge, false));
        }

        // Once all of it is up to date
        foreach (var (item, knowledge, isInShop) in news)
        {
            // A machine in grey still misses a ball. With this ball in the shop, its notice comes when the player can make it
            bool isTooSoon = knowledge == Knowledge.Hinted && (item.previewPrefab.TryGetComponent(out BallEntity _) || news.Exists(one => one.isInShop));
            Learned?.Invoke(new News(item, knowledge, isInShop, isTooSoon || !_noticed.Add(item)));
        }
    }

    #endregion

    #region Voice

    /// <summary>
    /// Gets the name that Nothing gives to a ball: "Red".
    /// </summary>
    public static string GetName(BallDataSO ball) => Words.In(ball.id.Replace("Ball", string.Empty));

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
            line = Regex.Replace(line, $@"\b{GetName(ball)}s?\b", match => $"<color=#{ColorUtility.ToHtmlStringRGB(ball.color)}>{match.Value}</color>", RegexOptions.IgnoreCase);
        }
        return line;
    }

    #endregion
}
