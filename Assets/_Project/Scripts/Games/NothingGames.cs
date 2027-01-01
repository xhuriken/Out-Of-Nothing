using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

/// <summary>
/// Nothing plays with the player. Each time something new comes, it shows it, asks for one small thing with it, answers, then leaves him alone for a while.
/// A game never blocks anything: without an answer, Nothing gives up with a joke and asks one more time much later.
/// There is one game at a time, and never in the middle of something bigger. NothingVoice adds this component.
/// </summary>
public class NothingGames : MonoBehaviour
{
    /// <summary>
    /// The games of the current scene. Null in a scene without a story.
    /// </summary>
    public static NothingGames Instance { get; private set; }

    // Free time after a wish, in seconds. It ends sooner once the player has used what is new
    private const float LongestFreeTime = 240f;
    private const float ShortestFreeTime = 90f;
    private const float RestAfterGame = 75f;
    private const int EnoughUses = 3;

    // Between two games: short after a wish, when the player just got something, and long while he works for the next one
    private const float ShortGap = 12f;
    private const float LongGap = 300f;
    private const float WishRead = 45f;
    private const double SecondChance = 2400d; // In seconds of play
    private const int MaxPasses = 2;
    private const double ThrowPause = 2400d;
    private const int ThrowPlays = 3;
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

    private const float RollSpeed = 6f;
    private const float RollDuration = 3f;
    private const float RollStop = 0.2f;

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
    private const int PassLines = 3;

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

    // What the last wish gave, by the names of the prefabs
    private readonly HashSet<string> _fresh = new HashSet<string>();
    private BallDataSO _slotBall;
    private int _uses;
    private float _freeStart = Mathf.NegativeInfinity;
    private float _freeEnd = Mathf.NegativeInfinity;

    private BallEntity _rolling;
    private Vector2 _rollEnd;
    private float _rollTime;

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
            new ThrowGame(), new BumperGame(), new BlueGame(), new BrownGame(), new GeneratorGame(), new TripGame(), new ClickerGame(), new SelectorGame(), new BatteryGame(),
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
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // Something bigger takes the place: the game comes again later, as if nothing happened
        if (_scene != null && !_voice.IsFree && !IsMenuOpen) StopScene();

        bool isSkipping = IsSkipping;
        if (isSkipping) StopScene();
        if (Time.time < _nextLook && !isSkipping) return;

        _nextLook = Time.time + LookPeriod;
        ReadMachines();
        LookForAdvice();
        if (_scene != null || !CanStart(isSkipping)) return;

        if (_slotBall != null)
        {
            BallDataSO ball = _slotBall;
            _slotBall = null;
            _scene = StartCoroutine(ShowSlot(ball));
            return;
        }

        NothingGame next = FindNext(isSkipping);
        if (next != null) _scene = StartCoroutine(Play(next));
    }

    private void FixedUpdate() => Roll();

    private static bool IsMenuOpen => MenuController.Instance != null && MenuController.Instance.IsTabOpen;

    #region Choice

    private bool CanStart(bool isForced)
    {
        bool isQuiet = _voice.IsFree && MonologueManager.Instance != null && !MonologueManager.Instance.IsSpeaking && GameInputManager.IsHandFree
            && (CraftingManager.Instance == null || !CraftingManager.Instance.IsCrafting) && !CreativeMode.IsPointerOnPanel;
        if (!isQuiet || isForced) return isQuiet;
        if (NothingVoice.IsSilent || !_senses.IsPresent) return false;

        WishManager wishes = WishManager.Instance;
        bool isBusy = wishes != null && wishes.Current != null;
        if (!isBusy) return Time.time >= Mathf.Min(_nextGame, _freeStart > _nextGame - LongGap ? _freeStart + ShortGap : Mathf.Infinity);

        // These two need all the attention of the player
        return Time.time >= _nextGame && Time.time - wishes.SaidTime >= WishRead && !(wishes.Current.kind is WishKind.Pace or WishKind.Feast);
    }

    /// <summary>
    /// Finds the game to play now: about the last gift first, then in the order of the discoveries.
    /// </summary>
    private NothingGame FindNext(bool isForced)
    {
        if (isForced) return FindForced();

        foreach (NothingGame game in _games)
        {
            if (_fresh.Contains(game.Thing) && IsWanted(game) && game.IsReady()) return game;
        }
        foreach (NothingGame game in _games)
        {
            if (IsWanted(game) && game.IsReady()) return game;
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

        // The game comes once the player has the ball
        _scene = null;
        _nextGame = Time.time;
    }

    private IEnumerator Play(NothingGame game)
    {
        yield return null; // Update keeps this routine first
        _current = game;
        _isPlaying = false;
        Memory.hasGames = true;
        if (game.ShowsThing)
        {
            Vector2 center = game.Target.transform.position;
            Vector2 other = game is ModuleGame { BringsGuest: true } module ? module.GuestPlace : center;
            if (game is ModuleGame { BringsGuest: true }) StartRolling(game.Guest, other);
            LookAt((center + other) * 0.5f, Vector2.Distance(center, other) * 0.5f + GetRadius(game.Target));
            yield return new WaitForSeconds(ZoomDuration * 0.6f);
            yield return ShowLine($"{LinePrefix}{game.Id}.show", game.Target);
            LookBack();
            yield return new WaitForSeconds(BackDuration * 0.5f);
        }

        // Taken, eaten or sold in the meantime
        if (game.Target == null || !game.Target.gameObject.activeInHierarchy)
        {
            EndScene();
            yield break;
        }

        Say(game, game.Question, game.Target, 0);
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
            if (Hole != null) _voice.SayInGame($"{LinePrefix}pass.{Random.Range(1, PassLines + 1)}", null);
        }
        Memory.game = string.Empty;
        EndScene();
        _nextGame = Time.time + LongGap;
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
        _rolling = null;
        _scene = null;
    }

    private void StopScene()
    {
        if (_scene == null) return;

        StopCoroutine(_scene);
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
        if (_holdsView && CameraController.Instance != null && Quasar.Current == null && Pulsar.Current == null && !HeritageSequence.IsRunning && !NightmareTransitionHelper.IsRunning) CameraController.Instance.Unlock();
        _holdsView = false;
    }

    private static float GetRadius(Component thing) => thing is MachineEntity machine ? machine.PhysicalRadius : 0.5f;

    /// <summary>
    /// Says a line of a game.
    /// </summary>
    public void Say(NothingGame game, string key, Component thing, int number)
    {
        _askTime = Time.time; // The player is still in it
        _voice.SayInGame($"{LinePrefix}{game.Id}.{key}", thing, number);
    }

    /// <summary>
    /// Says a line that several games have.
    /// </summary>
    public void SayShared(string key, Component thing) => _voice.SayInGame(LinePrefix + key, thing);

    #endregion

    #region Guest

    private void StartRolling(BallEntity ball, Vector2 end)
    {
        _rolling = ball;
        _rollEnd = end;
        _rollTime = Time.time;
    }

    /// <summary>
    /// The ball of a module rolls alone to the machine, under the eyes of the player.
    /// </summary>
    private void Roll()
    {
        if (_rolling == null) return;

        Vector2 way = _rollEnd - _rolling.Rb.position;
        bool isOver = !_rolling.isActiveAndEnabled || _rolling.IsBeingDragged || _rolling.IsProcessing || _rolling.IsAttracted || way.magnitude < RollStop || Time.time - _rollTime > RollDuration;
        Vector2 speed = isOver ? Vector2.zero : Vector2.ClampMagnitude(way * 3f, RollSpeed);
        if (_rolling.isActiveAndEnabled && !_rolling.IsBeingDragged && !_rolling.IsProcessing) _rolling.Passport.RequestVelocity(speed, PhysicsPriority.Machine, VelocityMode.Override);
        if (isOver) _rolling = null;
    }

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
            if (PlaysWith(ball.id)) _slotBall = ball;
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

    private void OnCrafted(CraftRecipeSO recipe) => CountUse(recipe.resultPrefab.name, EnoughUses);

    private void OnBallSpawned(BallDataSO ball)
    {
        if (Time.timeSinceLevelLoad < 2f) return;

        CountUse(ball.id, 1);
        if (ball.id == MistakeBall && Count(_mistakes, MistakeWindow) >= Mistakes) _voice.Suggest("tip.wrong", AdvicePatience, where: FindMistake);
    }

    private Component FindMistake() => FindBall<BallShitBehavior>();

    private void OnClicked(BallEntity ball)
    {
        if (_isPlaying) _current.OnClicked(ball);
    }

    private void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        foreach (IDraggable thing in things)
        {
            if (thing is BallEntity ball) _released[ball] = (ball.transform.position, Time.time);
        }
        if (things.Count == 1 && things[0] is MachineEntity machine) LookAtMove(machine);
        if (_isPlaying) _current.OnReleased(things, speed);
    }

    private void OnPushed(BumperMachine bumper, BallEntity ball) => _released[ball] = (ball.transform.position, Mathf.NegativeInfinity);

    private void OnEaten(BallEntity ball, double points)
    {
        bool isReleased = _released.TryGetValue(ball, out (Vector2 place, float time) last) && Time.time - last.time < FlightTime;
        bool isSent = float.IsNegativeInfinity(last.time); // A machine took it from there
        _released.Remove(ball);
        float pull = Hole != null ? Hole.GRadius + Hole.GetComponent<BlackHolePhysics>().AttractWidth + ThrowMargin : 0f;
        bool isThrown = isReleased && !isSent && ball.IsFromHand && Hole != null && Vector2.Distance(last.place, Hole.transform.position) > pull;
        if (isThrown) Memory.throws++;
        else if (ball.IsFromHand && !isSent)
        {
            Memory.carries++;
            if (Count(_carries, CarryWindow) >= Carries) _voice.Suggest("tip.carry", AdvicePatience);
        }
        if (_isPlaying) _current.OnEaten(ball, isThrown);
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
