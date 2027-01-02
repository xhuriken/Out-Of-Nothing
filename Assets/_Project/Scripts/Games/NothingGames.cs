using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Nothing plays with the player. Each time something new comes, it asks for one small thing with it, answers, then leaves him alone for a while.
/// It first looks without a word: a player who already does it alone, or who played with the thing for long enough, hears nothing about it.
/// Then it waits at least five seconds, until the player sees the thing and leaves it alone. It never talks about something out of the view.
/// A ball that the shop starts to sell is shown there, unless the player buys it at once.
/// A game never blocks anything: without an answer, Nothing stops without a word and asks one more time much later.
/// There is one game at a time, and never in the middle of something bigger. NothingVoice adds this component.
/// </summary>
public class NothingGames : MonoBehaviour
{
    /// <summary>
    /// The games of the current scene. Null in a scene without a story.
    /// </summary>
    public static NothingGames Instance { get; private set; }

    // Free time after a wish, in seconds. It ends sooner once the player has used what is new
    private const float LongestFreeTime = 360f;
    private const float ShortestFreeTime = 150f;
    private const float RestAfterGame = 90f;
    private const int EnoughUses = 5;

    // What is new comes after five seconds: the time to look at it alone, or to buy a ball without any help
    private const float FreshDelay = 5f;
    private const float SlotPatience = 90f;

    // The player first wants to take it and to try it. It waits until his hands are quiet, and until Nothing was silent for a while
    private const float LeftAlone = 4f;
    private const float Silence = 10f;
    private const int KnownTouches = 10; // Of a kind of ball: the player already knows it

    // Time between two scenes. The games about older things are rarer
    private const float SceneGap = 45f;
    private const float ShortGap = 30f;
    private const float CalmGap = 180f;
    private const float GiftGap = 90f;
    private const float WishRead = 30f;
    private const float BreakGap = 40f; // A game in progress can make room for something new after this long
    private const float LatePatience = 15f; // A line about something that the player does not see

    // After the player made or moved a machine: he is in the middle of something
    private const float BuildTime = 20f;
    private const double SecondChance = 2400d; // In seconds of play
    private const int MaxPasses = 2;
    private const double ThrowPause = 2400d;
    private const int ThrowPlays = 3;
    private const int KnownThrows = 3; // Before it even asks: the player likes it
    private const float FirstGameDelay = 12f;

    private const float LookPeriod = 0.5f;

    // The view goes to the thing, waits for the line, then comes back
    private const float ZoomDuration = 0.9f;
    private const float LineDelay = 0.5f;
    private const float ReadTime = 1.1f;
    private const float LongestShow = 5f;
    private const float BackDuration = 1.2f;
    private const float ViewMargin = 2.4f;
    private const float SmallestView = 3.6f;

    // A ball that leaves the hand out of the pull of Nothing was thrown
    private const float ThrowMargin = 0.3f;
    private const float FlightTime = 6f;

    // Its advice
    private const float CarryWindow = 180f;
    private const int Carries = 20;
    private const float DarkTime = 120f;
    private const float MistakeWindow = 60f;
    private const int Mistakes = 3;
    private const float ChangeWindow = 20f;
    private const float ChangeDistance = 1f;
    private const float AdvicePatience = 10f;
    private const int ManyCarries = 40;
    private const int ManyMisses = 4;

    // In a save from before the games, a player who ate this much knows the basics
    private const int KnownMeals = 150;

    private const string LinePrefix = "game.";
    private const string MistakeBall = "BallShit";

    private static readonly NothingGame[] _noGames = Array.Empty<NothingGame>();
    private static readonly List<MachineEntity> _inView = new List<MachineEntity>();

    private NothingGame[] _games = _noGames;
    private NothingVoice _voice;
    private NothingSenses _senses;
    private Coroutine _scene;
    private NothingGame _current;
    private bool _isPlaying; // The question was asked
    private bool _holdsView;
    private float _askTime; // Its last words about the game

    private readonly List<MachineEntity> _machines = new List<MachineEntity>();
    private float _nextLook;
    private float _nextGame;
    private float _firstMeal = Mathf.Infinity;
    private float _endTime = Mathf.NegativeInfinity; // Of the last scene

    // When a game about something new can start, by its id
    private readonly Dictionary<string, float> _due = new Dictionary<string, float>();

    // What the last wish gave, by the names of the prefabs
    private readonly HashSet<string> _fresh = new HashSet<string>();

    // The ball to show in the shop, and when
    private BallDataSO _slotBall;
    private float _slotTime;

    // The games that were cut after their question: they go on without asking it twice
    private readonly HashSet<string> _asked = new HashSet<string>();
    private int _uses;
    private float _freeStart = Mathf.NegativeInfinity;
    private float _freeEnd = Mathf.NegativeInfinity;

    // What the player does
    private float _lastHand = Mathf.NegativeInfinity;
    private float _lastBuild = Mathf.NegativeInfinity;
    private readonly Dictionary<string, int> _touches = new Dictionary<string, int>();

    // A line about something out of the view. It comes if the player looks there soon
    private (string id, Component thing, int number, float time) _late;

    private readonly Dictionary<BallEntity, (Vector2 place, float time)> _released = new Dictionary<BallEntity, (Vector2, float)>();
    private readonly List<float> _carries = new List<float>();
    private readonly List<float> _mistakes = new List<float>();
    private readonly Dictionary<MachineEntity, float> _dark = new Dictionary<MachineEntity, float>();
    private MachineEntity _darkest;
    private MachineEntity _moved;
    private Vector2 _moveStart;
    private Vector2 _lastStart;
    private float _lastMove = Mathf.NegativeInfinity;

    public BlackHole Hole => _senses.Hole;
    public VoiceMemory Memory => _voice.Memory;
    public int Age => _voice.Age;

    /// <summary>
    /// Seconds since its first ball in this session, or since ever in an older game.
    /// </summary>
    public float SinceFirstMeal => Time.time - _firstMeal;

    /// <summary>
    /// The machines of the zone, a moment ago at most.
    /// </summary>
    public IReadOnlyList<MachineEntity> Machines => _machines;

    /// <summary>
    /// True from the moment it shows something until its last word about it. Nothing else speaks then.
    /// </summary>
    public static bool IsPlaying => Instance != null && Instance._scene != null;

    /// <summary>
    /// True as long as the player must have some peace: the next wish waits.
    /// </summary>
    public static bool HoldsWishes => Instance != null && (Instance._scene != null || Time.time < Instance._freeEnd);

    private static bool IsHandBusy => GameInputManager.Instance != null && !GameInputManager.IsHandFree || CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting;

    /// <summary>
    /// Seconds since the player last took, released, clicked or made something.
    /// </summary>
    public static float HandRest => Instance == null ? Mathf.Infinity : IsHandBusy ? 0f : Time.time - Instance._lastHand;

    /// <summary>
    /// True while the player works on a factory: it is not the moment to ask him for something else.
    /// </summary>
    public static bool IsBuilding => IsHandBusy || Instance != null && Time.time - Instance._lastBuild < BuildTime;

    // To test the games: the next one that can start, even an old one
    private static bool IsSkipping => Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.shiftKey.isPressed && Keyboard.current.jKey.wasPressedThisFrame;

    /// <summary>
    /// Tells if a game is about a ball or a machine: the usual remark about it would say the same thing twice.
    /// </summary>
    /// <param name="thing">Id of the ball, or name of the prefab.</param>
    public static bool PlaysWith(string thing) => Instance != null && Array.Exists(Instance._games, game => game.Thing == thing);

    /// <summary>
    /// Starts to look at the player.
    /// </summary>
    public void Begin(NothingVoice voice, NothingSenses senses)
    {
        Instance = this;
        _voice = voice;
        _senses = senses;

        // In the order of the discoveries
        _games = new NothingGame[]
        {
            new ThrowGame(), new BumperGame(), new BlueGame(), new BrownGame(), new GeneratorGame(), new SwitchGame(), new TripGame(), new ClickerGame(), new SelectorGame(), new BatteryGame(),
            new GreenGame(), new BeatGame(), new WaitGame(), new OrangeGame(), new PinballGame(), new PurpleGame(), new BlackGame(), new FireGame()
        };
        foreach (NothingGame game in _games) game.Join(this);
        _nextGame = Time.time + FirstGameDelay;
    }

    /// <summary>
    /// The player loaded a game: what was going on is over.
    /// </summary>
    public void Restore()
    {
        StopScene();
        _fresh.Clear();
        _due.Clear();
        foreach (NothingGame game in _games) game.StopWatching();
        _touches.Clear();
        _late = default;
        _asked.Clear();
        _firstMeal = Memory.counts.eaten > 0 ? Mathf.NegativeInfinity : Mathf.Infinity;
        _slotBall = null;
        _freeEnd = Mathf.NegativeInfinity;
        _released.Clear();
        _carries.Clear();
        _dark.Clear();
        _nextGame = Time.time + FirstGameDelay;

        // What the player already learned alone
        if (!Memory.hasGames && Memory.counts.eaten >= KnownMeals)
        {
            foreach (NothingGame game in _games)
            {
                bool isKnown = game is ThrowGame || game.Thing.Length > 0 && (Memory.tasted.Contains(game.Thing) || Memory.crafted.Contains(game.Thing));
                if (isKnown) Remember(game).plays++;
            }
        }
        Memory.hasGames = true;
        if (Memory.game.Length == 0) return;

        Memory.game = string.Empty;
        _voice.Suggest("remember.back", 150f, delay: 8f);
    }

    private void OnEnable()
    {
        BlackHole.Eaten += OnEaten;
        BallEntity.Clicked += OnClicked;
        BallPoolManager.BallSpawned += OnBallSpawned;
        GameInputManager.Taken += OnTaken;
        GameInputManager.Released += OnReleased;
        CraftingManager.OnCraftExecuted += OnCrafted;
        WishManager.Fulfilled += OnFulfilled;
        BumperMachine.Pushed += OnPushed;
    }

    private void OnDisable()
    {
        BlackHole.Eaten -= OnEaten;
        BallEntity.Clicked -= OnClicked;
        BallPoolManager.BallSpawned -= OnBallSpawned;
        GameInputManager.Taken -= OnTaken;
        GameInputManager.Released -= OnReleased;
        CraftingManager.OnCraftExecuted -= OnCrafted;
        WishManager.Fulfilled -= OnFulfilled;
        BumperMachine.Pushed -= OnPushed;
        StopScene();
        foreach (NothingGame game in _games) game.StopWatching();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // Something bigger takes the place: the game comes again later, as if nothing happened
        if (_scene != null && !_voice.IsFree && !IsMenuOpen) StopScene();

        // She just came: the player looks at her first
        if (RainbowBirth.Current != null)
        {
            _endTime = Time.time;
            _nextGame = Mathf.Max(_nextGame, Time.time + GiftGap);
        }

        LookWithoutAWord();
        bool isSkipping = IsSkipping;
        if (isSkipping)
        {
            StopScene();
            _asked.Clear();
        }
        if (Time.time < _nextLook && !isSkipping) return;

        _nextLook = Time.time + LookPeriod;
        ReadMachines();
        StartToWatch();
        SayLate();
        LookForAdvice();
        if (_scene != null && !CanBreakOff || !IsQuiet) return;
        if (!isSkipping && StartFresh()) return;
        if (_scene != null || !isSkipping && (!IsCalm || !IsLeftAlone)) return;

        NothingGame next = FindNext(isSkipping);
        if (next != null) _scene = StartCoroutine(Play(next));
    }

    private static bool IsMenuOpen => MenuController.Instance != null && MenuController.Instance.IsTabOpen;

    #region Choice

    /// <summary>
    /// True if the player can look at something now.
    /// </summary>
    private bool IsQuiet => _voice.IsFree && MonologueManager.Instance != null && !MonologueManager.Instance.IsSpeaking && GameInputManager.IsHandFree
        && (CraftingManager.Instance == null || !CraftingManager.Instance.IsCrafting) && !CreativeMode.IsPointerOnPanel;

    // A pace or a feast needs all the attention of the player, once he works on it
    private static bool IsPlayerBusy => WishManager.Instance != null && WishManager.Instance.Current != null && WishManager.Instance.Current.kind is WishKind.Pace or WishKind.Feast && WishManager.Instance.Fill > 0f;

    private static float SinceWish => WishManager.Instance == null ? Mathf.Infinity : Time.time - WishManager.Instance.SaidTime;

    /// <summary>
    /// True if Nothing can come back to something that is not new.
    /// </summary>
    private bool IsCalm => !NothingVoice.IsSilent && _senses.IsPresent && !IsPlayerBusy && Time.time >= _nextGame && Time.time - _freeStart >= GiftGap && SinceWish >= WishRead;

    // Not in the middle of its words
    private bool CanBreakOff => _isPlaying && Time.time - _askTime > BreakGap;

    private static bool IsLeftAlone => HandRest >= LeftAlone && MonologueManager.Instance.QuietTime >= Silence;

    /// <summary>
    /// True if the player can see the thing, and does not hold it.
    /// </summary>
    private static bool CanTalkOn(Component thing)
    {
        return thing != null && thing.gameObject.activeInHierarchy && IsInView(thing) && !(thing is BallEntity { IsBeingDragged: true } or MachineEntity { IsBeingDragged: true });
    }

    private bool CanStart(NothingGame game) => game.IsReady() && CanTalkOn(game.Target) && (game.Guest == null || CanTalkOn(game.Guest));

    /// <summary>
    /// Shows or plays with what just came. An older game makes room for it, and comes back after.
    /// </summary>
    /// <returns>False if there is nothing new.</returns>
    private bool StartFresh()
    {
        if (NothingVoice.IsSilent || Time.time - _endTime < SceneGap || SinceWish < WishRead || !IsLeftAlone) return false;

        NothingGame fresh = FindFresh();
        BallDataSO slot = fresh == null ? FindSlotBall() : null;
        if (fresh == null && slot == null) return false;

        if (_scene != null)
        {
            _due[_current.Id] = Time.time + CalmGap;
            StopScene();
        }
        if (fresh != null) _due.Remove(fresh.Id);
        _scene = StartCoroutine(fresh != null ? Play(fresh) : ShowSlot(slot));
        return true;
    }

    /// <summary>
    /// Finds the ball to show in the shop. Null if it is too soon, or if the player already found it there.
    /// </summary>
    private BallDataSO FindSlotBall()
    {
        if (_slotBall == null || Time.time < _slotTime) return null;

        BallDataSO ball = _slotBall;
        _slotBall = null;
        return WishManager.IsNewInShop(ball) && Time.time - _slotTime < SlotPatience ? ball : null;
    }

    /// <summary>
    /// Finds the game about the last new thing, as soon as the player can play it. Null without one.
    /// </summary>
    private NothingGame FindFresh()
    {
        NothingGame last = null;
        foreach (NothingGame game in _games)
        {
            if (!_due.TryGetValue(game.Id, out float time) || Time.time < time || last != null && _due[last.Id] >= time || !IsWanted(game)) continue;

            // One that looks at the player already has its thing: it must not lose what it saw
            if (game.IsWatching ? CanTalkOn(game.Target) : CanStart(game)) last = game;
        }
        if (last == null) return null;

        last.StopWatching();
        return CanStart(last) ? last : null;
    }

    /// <summary>
    /// The new things are first watched, and the gestures as long as Nothing did not teach them.
    /// </summary>
    private void StartToWatch()
    {
        if (Hole == null) return;

        foreach (NothingGame game in _games)
        {
            bool isNew = game.Thing.Length == 0 || _due.ContainsKey(game.Id);
            if (isNew && game.CanBeLearned && !game.IsWatching && game != _current && Memory.FindGame(game.Id) == null && game.IsReady()) game.Watch();
        }
    }

    private void LookWithoutAWord()
    {
        foreach (NothingGame game in _games)
        {
            if (!game.IsWatching) continue;
            if (Hole == null || game.Target == null)
            {
                game.StopWatching();
                continue;
            }

            game.Look();
            if (game.IsLearned) Learn(game);
            else if (game.IsOver) game.StopWatching(); // It starts again at the next look
        }
    }

    /// <summary>
    /// The player knows it: Nothing will not ask.
    /// </summary>
    private void Learn(NothingGame game)
    {
        game.StopWatching();
        _due.Remove(game.Id);
        Remember(game).plays++;
    }

    /// <summary>
    /// The player who played with a ball for long enough knows what it does.
    /// </summary>
    private void Touch(BallEntity ball)
    {
        string id = ball.Data.id;
        _touches.TryGetValue(id, out int count);
        _touches[id] = ++count;
        if (count < KnownTouches) return;

        foreach (NothingGame game in _games)
        {
            if (game.Thing == id && _due.ContainsKey(game.Id)) Learn(game);
        }
    }

    /// <summary>
    /// The player has something for the first time: its game comes soon.
    /// </summary>
    private void Expect(string thing)
    {
        foreach (NothingGame game in _games)
        {
            if (game.Thing == thing && game != _current && !_due.ContainsKey(game.Id) && IsWanted(game)) _due[game.Id] = Time.time + FreshDelay;
        }
    }

    /// <summary>
    /// Finds the next game, in the order of the discoveries.
    /// </summary>
    private NothingGame FindNext(bool isForced)
    {
        if (isForced) return FindForced();

        foreach (NothingGame game in _games)
        {
            if (!IsWanted(game) || game.IsWatching && !CanTalkOn(game.Target)) continue;

            game.StopWatching();
            if (CanStart(game)) return game;
        }
        return null;
    }

    /// <summary>
    /// For the developers: the one that was played the least.
    /// </summary>
    private NothingGame FindForced()
    {
        NothingGame next = null;
        int least = int.MaxValue;
        foreach (NothingGame game in _games)
        {
            GameMemory memory = Memory.FindGame(game.Id);
            int count = memory == null ? 0 : memory.plays + memory.passes;
            if (count >= least || !game.IsReady()) continue;

            least = count;
            next = game;
        }

        // The last search changed what the game found
        if (next != null) next.IsReady();
        Debug.Log(next != null ? $"[NothingGames] Game: {next.Id}" : "[NothingGames] No game can start: each one needs its ball or its machine.");
        return next;
    }

    private bool IsWanted(NothingGame game)
    {
        GameMemory memory = Memory.FindGame(game.Id);
        if (memory == null) return true;

        double since = Memory.playTime - memory.time;
        if (memory.plays > 0) return game is ThrowGame && memory.plays < ThrowPlays && since > ThrowPause && Age > memory.plays;
        return memory.passes < MaxPasses && since > SecondChance;
    }

    /// <summary>
    /// How many times the player played a game.
    /// </summary>
    public int CountPlays(string id) => Memory.FindGame(id)?.plays ?? 0;

    public void CountMiss() => Memory.misses++;

    private GameMemory Remember(NothingGame game)
    {
        GameMemory memory = Memory.FindGame(game.Id);
        if (memory == null)
        {
            memory = new GameMemory { id = game.Id };
            Memory.games.Add(memory);
        }
        memory.time = Memory.playTime;
        return memory;
    }

    #endregion

    #region Scene

    /// <summary>
    /// A new ball is in the shop: the view goes there, and the shop opens.
    /// </summary>
    private IEnumerator ShowSlot(BallDataSO ball)
    {
        yield return null; // Update keeps this routine first
        Shop shop = FindAnyObjectByType<Shop>();
        if (shop == null || shop.IsBeingDragged)
        {
            _scene = null;
            yield break;
        }

        LookAt(shop.transform.position, shop.GRadius * 2f);
        if (!shop.IsOpen) shop.ToggleShopActiveState();
        yield return new WaitForSeconds(ZoomDuration);

        BallShop slot = shop.FindSlot(ball);
        string id = Array.Find(_games, game => game.Thing == ball.id).Id;
        yield return ShowLine($"{LinePrefix}{id}.show", slot);
        LookBack();
        yield return new WaitForSeconds(BackDuration);

        // The game of this ball comes once the player has one, and nothing else before he looked around
        _scene = null;
        _endTime = Time.time;
        _nextGame = Mathf.Max(_nextGame, Time.time + GiftGap);
    }

    private IEnumerator Play(NothingGame game)
    {
        yield return null; // Update keeps this routine first
        _current = game;
        _isPlaying = false;
        Memory.hasGames = true;
        // Taken, eaten or sold in the meantime
        game.StopWatching();
        if (!CanTalkOn(game.Target))
        {
            EndScene();
            yield break;
        }

        if (_asked.Add(game.Id)) Say(game, game.Question, game.Target, 0);
        else _askTime = Time.time;
        Memory.game = game.Id;
        game.Start();
        _isPlaying = true;
        while (!game.IsOver && Time.time - _askTime < game.Patience)
        {
            if (Hole == null) break;

            game.Look();
            yield return null;
        }

        GameMemory memory = Remember(game);
        if (game.IsOver) memory.plays++;
        else
        {
            memory.passes++;
        }
        Memory.game = string.Empty;
        _asked.Remove(game.Id);
        EndScene();
        _nextGame = Time.time + CalmGap;
        if (Time.time < _freeEnd) _freeEnd = Mathf.Max(_freeEnd, Time.time + RestAfterGame);
    }

    private IEnumerator ShowLine(string id, Component thing)
    {
        _voice.SayInGame(id, thing);
        float start = Time.time;
        float read = 0f;
        yield return new WaitForSeconds(LineDelay);
        while (read < ReadTime && Time.time - start < LongestShow)
        {
            // A click cuts it
            if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) break;
            if (!MonologueManager.Instance.IsSpeaking) read += Time.deltaTime;
            yield return null;
        }
    }

    private void EndScene()
    {
        if (_current != null && _isPlaying) _current.OnEnd();
        LookBack();
        _current = null;
        _isPlaying = false;
        _scene = null;
        _endTime = Time.time;
    }

    private void StopScene()
    {
        if (_scene == null) return;

        StopCoroutine(_scene);

        // The player had no time to read it
        if (_isPlaying && Time.time - _askTime < SceneGap * 0.1f) _asked.Remove(_current.Id);
        EndScene();
        _nextGame = Time.time + ShortGap;
    }

    private void LookAt(Vector2 center, float radius)
    {
        if (CameraController.Instance == null) return;

        _holdsView = true;
        CameraController.Instance.LockOn(center, Mathf.Max(SmallestView, radius + ViewMargin), ZoomDuration);
    }

    private void LookBack()
    {
        // A quasar or a pulsar that holds the view now will give it back itself
        if (_holdsView && CameraController.Instance != null && Quasar.Current == null && Pulsar.Current == null && !HeritageSequence.IsRunning && !NightmareTransitionHelper.IsRunning && !RainbowBirth.IsRunning) CameraController.Instance.Unlock();
        _holdsView = false;
    }

    /// <summary>
    /// Says a line of a game.
    /// </summary>
    public void Say(NothingGame game, string key, Component thing, int number)
    {
        _askTime = Time.time; // The player is still in it
        SayOn($"{LinePrefix}{game.Id}.{key}", thing, number);
    }

    /// <summary>
    /// Says a line now, or when the player looks at the thing it is about.
    /// </summary>
    private void SayOn(string id, Component thing, int number)
    {
        _late = default;
        if (thing == null || CanTalkOn(thing)) _voice.SayInGame(id, thing, number);
        else _late = (id, thing, number, Time.time);
    }

    private void SayLate()
    {
        if (_late.id == null) return;

        if (_late.thing == null || Time.time - _late.time > LatePatience) _late = default;
        else if (CanTalkOn(_late.thing) && !MonologueManager.Instance.IsShowing) SayOn(_late.id, _late.thing, _late.number);
    }

    /// <summary>
    /// Says a line that several games have.
    /// </summary>
    public void SayShared(string key, Component thing) => SayOn(LinePrefix + key, thing, 0);

    #endregion

    #region What the player does

    private void OnFulfilled(WishSO wish)
    {
        _fresh.Clear();
        _uses = 0;
        _freeStart = Time.time;
        _freeEnd = Time.time + LongestFreeTime;
        foreach (CraftRecipeSO recipe in wish.newRecipes) _fresh.Add(recipe.resultPrefab.name);
        foreach (BallDataSO ball in wish.newBalls)
        {
            _fresh.Add(ball.id);
            if (!PlaysWith(ball.id)) continue;

            _slotBall = ball;
            _slotTime = Time.time + FreshDelay;
        }
    }

    /// <summary>
    /// The player uses what the last wish gave: he does not need all of his free time.
    /// </summary>
    private void CountUse(string thing, int weight)
    {
        if (!_fresh.Contains(thing) || Time.time > _freeEnd) return;

        _uses += weight;
        if (_uses >= EnoughUses) _freeEnd = Mathf.Min(_freeEnd, Mathf.Max(_freeStart + ShortestFreeTime, Time.time + RestAfterGame));
    }

    private void OnCrafted(CraftRecipeSO recipe)
    {
        _lastHand = _lastBuild = Time.time;
        CountUse(recipe.resultPrefab.name, EnoughUses);
        Expect(recipe.resultPrefab.name);
    }

    private void OnBallSpawned(BallDataSO ball)
    {
        if (Time.timeSinceLevelLoad < 2f) return;

        if (ball == _slotBall) _slotBall = null; // The player found it alone
        CountUse(ball.id, 1);
        Expect(ball.id);
        if (ball.id == MistakeBall && Count(_mistakes, MistakeWindow) >= Mistakes) _voice.Suggest("tip.wrong", AdvicePatience, where: FindMistake);
    }

    private Component FindMistake() => FindBall<BallShitBehavior>();

    /// <summary>
    /// The game in progress, and the ones that look without a word.
    /// </summary>
    private bool Hears(NothingGame game) => game.IsWatching || _isPlaying && game == _current;

    private void OnClicked(BallEntity ball)
    {
        _lastHand = Time.time;
        Touch(ball);
        foreach (NothingGame game in _games)
        {
            if (Hears(game)) game.OnClicked(ball);
        }
    }

    private void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        _lastHand = Time.time;
        foreach (IDraggable thing in things)
        {
            if (thing is BallEntity ball)
            {
                _released[ball] = (ball.transform.position, Time.time);
                Touch(ball);
            }
            else if (thing is MachineEntity) _lastBuild = Time.time;
        }
        if (things.Count == 1 && things[0] is MachineEntity machine) LookAtMove(machine);
        if (Hole == null) return;

        foreach (NothingGame game in _games)
        {
            if (Hears(game)) game.OnReleased(things, speed);
        }
    }

    private void OnPushed(BumperMachine bumper, BallEntity ball) => _released[ball] = (ball.transform.position, Mathf.NegativeInfinity);

    private void OnEaten(BallEntity ball, double points)
    {
        if (float.IsPositiveInfinity(_firstMeal)) _firstMeal = Time.time;
        bool isReleased = _released.TryGetValue(ball, out (Vector2 place, float time) last) && Time.time - last.time < FlightTime;
        bool isSent = float.IsNegativeInfinity(last.time); // A machine took it from there
        _released.Remove(ball);
        float pull = Hole != null ? Hole.GRadius + Hole.GetComponent<BlackHolePhysics>().AttractWidth + ThrowMargin : 0f;
        bool isThrown = isReleased && !isSent && ball.IsFromHand && Hole != null && Vector2.Distance(last.place, Hole.transform.position) > pull;
        if (isThrown && ++Memory.throws == KnownThrows && Memory.FindGame(_games[0].Id) == null) Learn(_games[0]);
        if (!isThrown && ball.IsFromHand && !isSent)
        {
            Memory.carries++;
            if (Count(_carries, CarryWindow) >= Carries) _voice.Suggest("tip.carry", AdvicePatience);
        }
        foreach (NothingGame game in _games)
        {
            if (Hears(game)) game.OnEaten(ball, isThrown);
        }
    }

    /// <summary>
    /// Adds a moment to a list, and counts the ones that are still recent.
    /// </summary>
    private static int Count(List<float> times, float window)
    {
        times.RemoveAll(time => Time.time - time > window);
        times.Add(Time.time);
        return times.Count;
    }

    #endregion

    #region Advice

    private void OnTaken(IDraggable thing)
    {
        _lastHand = Time.time;
        if (thing is MachineEntity machine) _moveStart = machine.transform.position;
    }

    /// <summary>
    /// The player moved a machine, then brought it back where it was.
    /// </summary>
    private void LookAtMove(MachineEntity machine)
    {
        Vector2 end = machine.transform.position;
        if (Vector2.Distance(_moveStart, end) < ChangeDistance) return;

        bool isBack = machine == _moved && Time.time - _lastMove < ChangeWindow && Vector2.Distance(end, _lastStart) < ChangeDistance;
        if (isBack) _voice.Suggest("tip.undo", AdvicePatience, where: () => machine);
        _moved = machine;
        _lastStart = _moveStart;
        _lastMove = Time.time;
    }

    private void LookForAdvice()
    {
        if (IsPlaying) return;

        if (_darkest != null && !IsInView(_darkest)) _darkest = null;
        foreach (MachineEntity machine in _machines)
        {
            bool isWaiting = machine is IEnergyConsumer && !(machine is IEnergyProducer) && machine.IsOn && !machine.IsPowered && !machine.IsBeingDragged;
            if (!isWaiting) _dark.Remove(machine);
            else if (!_dark.TryGetValue(machine, out float since)) _dark[machine] = Time.time;
            else if (Time.time - since > DarkTime && IsInView(machine)) _darkest = machine;
        }
        if (_darkest != null && _senses.IsPresent) _voice.Suggest("tip.waiting", where: () => _darkest);

        if (Memory.throws == 0 && Memory.carries >= ManyCarries) _voice.Suggest("remember.carry");
        if (Memory.misses >= ManyMisses) _voice.Suggest("remember.miss", number: Memory.misses);
        if (Memory.hasHiddenBall && Memory.FindGame("purple") is { } hidden && Memory.playTime - hidden.time > SecondChance) _voice.Suggest("remember.hidden");
    }

    #endregion

    #region Search

    private void ReadMachines()
    {
        _machines.Clear();
        _machines.AddRange(FindObjectsByType<MachineEntity>(FindObjectsSortMode.None));
    }

    /// <summary>
    /// Finds the machine that is the nearest to what the player sees.
    /// </summary>
    public T FindMachine<T>(Predicate<T> isWanted) where T : MachineEntity
    {
        Vector2 center = CameraController.Instance != null ? (Vector2)CameraController.Instance.transform.position : Vector2.zero;
        T nearest = null;
        float best = Mathf.Infinity;
        foreach (MachineEntity machine in _machines)
        {
            if (!(machine is T candidate) || machine == null || !machine.isActiveAndEnabled || machine.IsAttracted || machine.IsBeingDragged) continue;

            float distance = ((Vector2)machine.transform.position - center).sqrMagnitude;
            if (distance >= best || !isWanted(candidate)) continue;

            best = distance;
            nearest = candidate;
        }
        return nearest;
    }

    private static bool IsInView(Component thing) => CameraController.IsInView(thing.transform.position, 0f);

    /// <summary>
    /// Finds a machine on the screen, for a line about it. The last one the player made comes first.
    /// </summary>
    /// <param name="prefab">Name of its prefab.</param>
    public static MachineEntity FindInView(string prefab)
    {
        _inView.Clear();
        _inView.AddRange(FindObjectsByType<MachineEntity>(FindObjectsSortMode.None));
        MachineEntity youngest = null;
        foreach (MachineEntity machine in _inView)
        {
            if (WorldCapture.GetPrefabName(machine.name) == prefab && IsInView(machine) && (youngest == null || machine.LifeTime < youngest.LifeTime)) youngest = machine;
        }
        return youngest;
    }

    /// <summary>
    /// Finds the last ball of a kind that came on the screen, for a line about it.
    /// </summary>
    public static BallEntity FindBall<T>() where T : BallBehavior
    {
        for (int i = BallSystem.Balls.Count - 1; i >= 0; i--)
        {
            BallEntity ball = BallSystem.Balls[i];
            if (ball != null && ball.isActiveAndEnabled && ball.Behavior is T && IsInView(ball)) return ball;
        }
        return null;
    }

    #endregion
}
