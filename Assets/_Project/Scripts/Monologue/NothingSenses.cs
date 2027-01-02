using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// What Nothing notices about the player: what it is fed with, what the hand does, the time that passes, the date and the computer.
/// It counts, and suggests a remark for each thing worth one. NothingVoice decides what is said.
/// Nothing leaves the computer, and nothing else than VoiceMemory is kept.
/// </summary>
public class NothingSenses
{
    private const float Hour = 3600f;

    // How long some remarks still make sense, in seconds. A machine can wait: there is more than one to talk about
    private const float ReturnPatience = 150f;
    private const float MomentPatience = 90f;
    private const float AnswerPatience = 10f;
    private const float CraftPatience = 75f;
    private const float LongPatience = 1800f;

    // Input
    private const float AwayDelay = 300f;
    private const float PresentDelay = 120f;
    private const float PauseEnd = 300f; // Without a touch, the player had a rest
    private const float TiringTime = 2f * Hour;
    private const float HandsOffTime = 900f;
    private const float ShortSession = 180f;

    // Food
    private const int LastMeals = 200;
    private const float MostlyPart = 0.9f;
    private const int KeptBalls = 8;
    private const float HungryTime = 300f;
    private const float FeastDuration = 10f;
    private const float FedDuration = 180f;
    private const int FedMeals = 60;
    private const float HandPart = 0.05f;
    private const double JackpotPoints = 100d;

    // Gestures
    private const float Turns = 3f;
    private const float PlayReach = 7f;
    private const float ShakeWindow = 2.5f;
    private const int Shakes = 9;
    private const float ShakeSpeed = 6f;
    private const float PokeWindow = 5f;
    private const int Pokes = 10;
    private const float TrashWindow = 300f;
    private const int Trashes = 15;
    private const float SaveWindow = 600f;
    private const int Saves = 4;
    private const float JournalTime = 90f;

    // View
    private const float FaceDelay = 3f;
    private const float FaceReach = 1.5f;
    private const float FaceZoom = 1.25f;
    private const float FarPart = 0.95f;
    private const float FarDelay = 60f;
    private const float UnseenDelay = 600f;
    private const float NearReach = 7f; // From its edge, for the First Ball and the black ones
    private const float NearDelay = 12f;
    private const float OldMachine = 1800f;
    private const float SlowFrame = 1f / 24f;
    private const float SlowDelay = 10f;
    private const float LowBattery = 0.15f;

    private readonly NothingVoice _voice;
    private readonly Queue<(float time, bool isHand)> _meals = new Queue<(float, bool)>();
    private readonly Queue<BallDataSO> _lastBalls = new Queue<BallDataSO>();
    private readonly List<float> _pokes = new List<float>();
    private readonly List<float> _trashes = new List<float>();
    private readonly List<float> _saves = new List<float>();
    private readonly List<float> _shakes = new List<float>();
    private readonly Dictionary<string, BallDataSO> _known = new Dictionary<string, BallDataSO>();
    private readonly HashSet<SunMachine> _lit = new HashSet<SunMachine>();

    private float _lastInput;
    private float _lastRest;
    private float _lastHand; // Click on a ball, or drag
    private float _lastMeal;
    private float _sessionStart;
    private Vector2 _lastMouse;
    private float _frame;
    private float _slowSince = Mathf.Infinity;
    private float _faceSince = Mathf.Infinity;
    private float _farSince = Mathf.Infinity;
    private float _unseenSince = Mathf.Infinity;
    private float _firstNearSince = Mathf.Infinity;
    private float _journalSince = Mathf.Infinity;
    private float _litSince = Mathf.Infinity;
    private float _blastTime = Mathf.NegativeInfinity;
    private float _wishTime = Mathf.NegativeInfinity;
    private int _wishes = -1;
    private float _zoneWidth;
    private bool _wasNightmare;
    private bool _wasMenuOpen;
    private float _menuTime = Mathf.NegativeInfinity;

    // The thing in the hand
    private IDraggable _held;
    private float _turned;
    private float _lastAngle;
    private Vector2 _lastWay;
    private Vector2 _lastPlace;

    // Big events
    private bool _wasQuasar;
    private int _machinesBefore;
    private Pulsar _pulsar;
    private DateTime _focusLost;

    private BlackHole _hole;

    /// <summary>
    /// Creates the senses of a voice. They feel nothing before Listen.
    /// </summary>
    public NothingSenses(NothingVoice voice)
    {
        _voice = voice;
    }

    private VoiceMemory Memory => _voice.Memory;
    private VoiceCounts Counts => _voice.Memory.counts;

    /// <summary>
    /// The black hole. Null before its birth.
    /// </summary>
    public BlackHole Hole
    {
        get
        {
            if (_hole == null) _hole = UnityEngine.Object.FindAnyObjectByType<BlackHole>();
            return _hole;
        }
    }

    #region For the stories

    /// <summary>
    /// Length of the session, in seconds.
    /// </summary>
    public float SessionTime => Time.time - _sessionStart;

    /// <summary>
    /// How long the player was away before this session, in hours. 0 for a new game.
    /// </summary>
    public double HoursAway { get; private set; }

    public float SinceMeal => Time.time - _lastMeal;
    public bool IsPresent => Time.time - _lastInput < PresentDelay;

    /// <summary>
    /// Whether the view is close to the hole.
    /// </summary>
    public bool IsFaceToFace => Time.time - _faceSince >= FaceDelay;
    public bool SeesWholeZone => Time.time - _farSince >= 1f;
    public bool HasJustOpenedMenu => Time.time - _menuTime < AnswerPatience;
    public bool HasJustGotItsWish => Time.time - _wishTime < 120f;
    public bool HasBlackBall { get; private set; }
    public bool IsBlackBallNear { get; private set; }

    /// <summary>
    /// Whether the First Ball is close to the hole, and stays there.
    /// </summary>
    public bool IsFirstBallNear => Time.time - _firstNearSince >= NearDelay;

    /// <summary>
    /// How long a Sun has been shining, in seconds.
    /// </summary>
    public float SunTime => float.IsInfinity(_litSince) ? 0f : Time.time - _litSince;

    /// <summary>
    /// Whether it ate a lot at once.
    /// </summary>
    public bool HasFeasted => CountMeals(FeastDuration, false) >= 15;

    /// <summary>
    /// Whether it eats often these days, from the hand or from the factory.
    /// </summary>
    public bool IsWellFed => CountMeals(FedDuration, false) >= 25;

    /// <summary>
    /// Whether the factory feeds it, and almost never the player.
    /// </summary>
    public bool IsFedByMachines
    {
        get
        {
            int meals = CountMeals(FedDuration, false);
            return meals >= FedMeals && CountMeals(FedDuration, true) <= meals * HandPart;
        }
    }

    #endregion

    #region Listening

    /// <summary>
    /// Starts to hear what the game does.
    /// </summary>
    public void Listen()
    {
        BlackHole.Eaten += OnEaten;
        BlackHole.MachineEaten += OnMachineEaten;
        BlackHole.Poked += OnPoked;
        CraftingManager.OnCraftExecuted += OnCrafted;
        BallPoolManager.BallSpawned += OnBallSpawned;
        BallEntity.Clicked += OnBallClicked;
        GameInputManager.Taken += OnTaken;
        Trash.Thrown += OnThrownAway;
        FirstBallBehavior.Refused += OnFirstBallRefused;
        TimedMachine.ModuleTaken += OnModuleTaken;
        ClickerMachine.Refused += OnCutBallRefused;
        BlackHolePush.Pushed += OnPushed;
        SunMachine.Exploded += OnSunExploded;
        MenuController.SavedByHand += OnSavedByHand;
        GameSettings.Changed += OnSettingChanged;
        Application.focusChanged += OnFocusChanged;
    }

    /// <summary>
    /// Stops to hear the game.
    /// </summary>
    public void StopListening()
    {
        BlackHole.Eaten -= OnEaten;
        BlackHole.MachineEaten -= OnMachineEaten;
        BlackHole.Poked -= OnPoked;
        CraftingManager.OnCraftExecuted -= OnCrafted;
        BallPoolManager.BallSpawned -= OnBallSpawned;
        BallEntity.Clicked -= OnBallClicked;
        GameInputManager.Taken -= OnTaken;
        Trash.Thrown -= OnThrownAway;
        FirstBallBehavior.Refused -= OnFirstBallRefused;
        TimedMachine.ModuleTaken -= OnModuleTaken;
        ClickerMachine.Refused -= OnCutBallRefused;
        BlackHolePush.Pushed -= OnPushed;
        SunMachine.Exploded -= OnSunExploded;
        MenuController.SavedByHand -= OnSavedByHand;
        GameSettings.Changed -= OnSettingChanged;
        Application.focusChanged -= OnFocusChanged;
    }

    private void OnEaten(BallEntity ball, double points)
    {
        bool isFirst = Counts.eaten == 0;
        BallDataSO type = ball.Data;
        Counts.eaten++;
        if (ball.IsFromHand) Counts.handMeals++;
        if (ball.Behavior is BlackBallBehavior) Counts.blackMeals++;
        if (!Memory.tasted.Contains(type.id)) Memory.tasted.Add(type.id);
        _lastMeal = Time.time;
        _meals.Enqueue((Time.time, ball.IsFromHand));
        _lastBalls.Enqueue(type);
        if (_lastBalls.Count > LastMeals) _lastBalls.Dequeue();

        if (isFirst) _voice.Suggest("ate.first", AnswerPatience);
        if (ball.Behavior is OrangeBallBehavior { IsJackpot: true } && points >= JackpotPoints) _voice.Suggest("jackpot", AnswerPatience);
    }

    private void OnMachineEaten(MachineEntity machine)
    {
        if (machine.LifeTime > OldMachine) _voice.Suggest("ate.machine.old", AnswerPatience);
        _voice.Suggest("ate.machine", AnswerPatience);
    }

    private void OnPoked()
    {
        _voice.Suggest("poke", AnswerPatience);
        if (CountNew(_pokes, PokeWindow) >= Pokes) _voice.Suggest("poke.many", AnswerPatience);
    }

    private void OnCrafted(CraftRecipeSO recipe)
    {
        string name = recipe.resultPrefab.name;
        int place = Memory.crafted.IndexOf(name);
        if (place < 0)
        {
            Memory.crafted.Add(name);
            Memory.craftedCounts.Add(1);
        }
        else if (++Memory.craftedCounts[place] >= 10)
        {
            _voice.Suggest("same.ten", CraftPatience);
        }

        if (!NothingGames.PlaysWith(name)) _voice.Suggest(name.Contains("Battery") ? "craft.Battery" : $"craft.{name}", CraftPatience, where: () => NothingGames.FindInView(name));
    }

    private void OnBallSpawned(BallDataSO ball)
    {
        _known[ball.id] = ball;

        // A loaded game spawns all its balls
        if (ball.id == "BallShit" && Time.timeSinceLevelLoad > 2f) _voice.Suggest("shit.first", AnswerPatience, where: () => NothingGames.FindBall<BallShitBehavior>());
    }

    private void OnBallClicked(BallEntity ball)
    {
        _lastHand = Time.time;
        if (ball.Behavior is BlackBallBehavior) _voice.Suggest("black.hit", AnswerPatience, where: () => ball);
    }

    private void OnTaken(IDraggable thing)
    {
        _lastHand = Time.time;
        _held = null;
        if (thing is BallEntity { IsAttracted: true }) _voice.Suggest("food.stolen", AnswerPatience);
    }

    private void OnThrownAway(IDraggable thing)
    {
        _voice.Suggest("trash.first", AnswerPatience);
        if (CountNew(_trashes, TrashWindow) >= Trashes) _voice.Suggest("trash.many", AnswerPatience);
    }

    private void OnFirstBallRefused() => Counts.refusals++;

    private void OnPushed() => _voice.Suggest("hole.push", AnswerPatience, delay: 1.5f);

    private void OnCutBallRefused() => _voice.Suggest("clicker.cut", AnswerPatience, where: () => NothingGames.FindInView("ClickMachine"));

    private void OnModuleTaken(BeatModule module)
    {
        if (Time.timeSinceLevelLoad < 2f) return;
        if (module == BeatModule.Timer) _voice.Suggest("module.timer", CraftPatience);
        else if (module == BeatModule.Fire) _voice.Suggest("module.fire", CraftPatience);
    }

    private void OnSunExploded()
    {
        _blastTime = Time.time;
        _voice.Suggest("sun.blast", MomentPatience, delay: 3f);
    }

    private void OnSavedByHand()
    {
        if (CountNew(_saves, SaveWindow) >= Saves) _voice.Suggest("save.often", MomentPatience);
    }

    private void OnSettingChanged(SettingId id, float value)
    {
        if ((id == SettingId.Music || id == SettingId.Sfx) && value <= 0f) _voice.Suggest("mute", MomentPatience);
    }

    /// <summary>
    /// The game sleeps while another window is in front: only the clock tells for how long.
    /// </summary>
    private void OnFocusChanged(bool hasFocus)
    {
        if (!hasFocus)
        {
            _focusLost = DateTime.Now;
            return;
        }

        double away = _focusLost == default ? 0d : (DateTime.Now - _focusLost).TotalSeconds;
        if (away >= 600d) _voice.Suggest("window.long", AnswerPatience * 2f, delay: 2f);
        else if (away >= 20d) _voice.Suggest("window", AnswerPatience * 2f, delay: 2f);
        _lastInput = Time.time;
    }

    #endregion

    #region Session

    /// <summary>
    /// Forgets the session before, and greets the player if it knows him.
    /// </summary>
    public void BeginSession()
    {
        DateTime now = DateTime.Now;
        _sessionStart = _lastInput = _lastRest = _lastHand = _lastMeal = Time.time;
        _wishes = -1;
        _zoneWidth = 0f;
        HoursAway = 0d;
        Counts.sessions++;
        if (Memory.firstSeen == 0) Memory.firstSeen = DateTime.UtcNow.Ticks;
        if (Memory.lastSeen > 0) Greet(now);

        long today = now.Date.Ticks;
        if (Memory.lastDay != today)
        {
            Memory.dayStreak = Memory.lastDay == now.Date.AddDays(-1).Ticks ? Memory.dayStreak + 1 : 1;
            Memory.lastDay = today;
        }
        if (Memory.dayStreak >= 7) _voice.Suggest("back.streak", ReturnPatience);

        Memory.hours.Add(now.Hour);
        if (Memory.hours.Count > 4) Memory.hours.RemoveAt(0);
        if (PastGame.Exists && Memory.playTime < 60d) _voice.Suggest("back.dead", 1200f, delay: 300f);
    }

    private void Greet(DateTime now)
    {
        TimeSpan away = DateTime.UtcNow - new DateTime(Memory.lastSeen, DateTimeKind.Utc);
        if (away < TimeSpan.Zero) return; // The clock went back

        HoursAway = away.TotalHours;
        int days = Memory.lastDay == 0 ? (int)away.TotalDays : (int)(now.Date - new DateTime(Memory.lastDay)).TotalDays;

        // After a year, it first looks at who is there
        if (days >= 330) _voice.Suggest("back.year", 600f, delay: 600f);
        else if (days >= 150) _voice.Suggest("back.months", ReturnPatience);
        else if (days >= 25) _voice.Suggest("back.month", ReturnPatience);
        else if (days >= 11) _voice.Suggest("back.weeks", ReturnPatience);
        else if (days >= 6) _voice.Suggest("back.week", ReturnPatience);
        else if (days >= 2) _voice.Suggest("back.days", ReturnPatience, number: days);
        else if (days == 1) _voice.Suggest("back.day", ReturnPatience);
        else if (away.TotalMinutes is > 1d and < 20d) _voice.Suggest("back.minutes", ReturnPatience);
        else if (away.TotalHours >= 2d) _voice.Suggest("back.same", ReturnPatience);

        if (Counts.sessions > 2 && Memory.lastSession is > 0d and < ShortSession) _voice.Suggest("back.short", ReturnPatience);
        if (days >= 1 && Memory.hours.Count >= 3 && Memory.hours.TrueForAll(hour => Mathf.Abs(hour - now.Hour) <= 1)) _voice.Suggest("back.hour", ReturnPatience);
        if (days >= 3) _voice.Suggest("smell", LongPatience, delay: 600f);
    }

    #endregion

    #region Each frame

    /// <summary>
    /// Follows the hand of the player. Call it at each frame.
    /// </summary>
    public void Feel()
    {
        _frame = Mathf.Lerp(_frame, Time.unscaledDeltaTime, 0.05f);
        FeelInput();
        FeelHand();
    }

    private void FeelInput()
    {
        Vector2 mouse = Mouse.current != null ? Mouse.current.position.ReadValue() : _lastMouse;
        bool isTouched = mouse != _lastMouse || Keyboard.current != null && Keyboard.current.anyKey.isPressed || Mouse.current != null && Mouse.current.leftButton.isPressed;
        _lastMouse = mouse;
        if (!isTouched) return;

        float idle = Time.time - _lastInput;
        _lastInput = Time.time;
        if (idle >= PauseEnd) _lastRest = Time.time;
        if (idle >= AwayDelay) _voice.Suggest("idle.back", AnswerPatience * 2f, number: Mathf.RoundToInt(idle / 60f), delay: 1f);
    }

    /// <summary>
    /// A ball that turns around the hole without being given, or that is shaken.
    /// </summary>
    private void FeelHand()
    {
        IDraggable held = GameInputManager.Instance != null ? GameInputManager.Instance.CurrentDraggedObject : null;
        if (held == null || held is not BallEntity ball || Hole == null)
        {
            _held = null;
            return;
        }

        _lastHand = Time.time;
        Vector2 place = ball.transform.position;
        Vector2 offset = place - (Vector2)Hole.transform.position;
        float angle = Mathf.Atan2(offset.y, offset.x);
        if (_held != held)
        {
            _held = held;
            _turned = 0f;
            _lastWay = Vector2.zero;
            _shakes.Clear();
        }
        else
        {
            bool isClose = offset.magnitude < Hole.GRadius + PlayReach;
            _turned = isClose ? _turned + Mathf.DeltaAngle(_lastAngle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) / 360f : 0f;
            if (Mathf.Abs(_turned) >= Turns) _voice.Suggest("food.game", AnswerPatience);

            Vector2 way = place - _lastPlace;
            if (Time.deltaTime > 0f && way.magnitude / Time.deltaTime > ShakeSpeed)
            {
                if (Vector2.Dot(way, _lastWay) < 0f && CountNew(_shakes, ShakeWindow) >= Shakes) _voice.Suggest("food.shaken", AnswerPatience);
                _lastWay = way;
            }
        }
        _lastAngle = angle;
        _lastPlace = place;
    }

    #endregion

    #region Each look

    /// <summary>
    /// Looks at the state of the game. Call it a few times per second.
    /// </summary>
    public void Look()
    {
        if (IncrementManager.Instance != null) Memory.bestPoints = Math.Max(Memory.bestPoints, IncrementManager.Instance.Points);

        LookAtEvents();
        LookAtMenu();
        if (Hole == null) return;

        LookAtFood();
        LookAtSize();
        LookAtBalls();
        LookAtSuns();
        LookAtTime();
        LookAtDate(DateTime.Now);
        LookAtComputer();
    }

    private void LookAtEvents()
    {
        int wishes = WishManager.Instance != null ? WishManager.Instance.DoneCount : 0;
        if (_wishes >= 0 && wishes > _wishes) _wishTime = Time.time;
        _wishes = wishes;

        // The eye closed again: the player gave up
        bool isNightmare = SaveManager.IsNightmare;
        if (_wasNightmare && !isNightmare) _voice.Suggest("delete.no", 30f, delay: 2f);
        _wasNightmare = isNightmare;

        bool isQuasar = Quasar.IsRunning;
        if (isQuasar && !_wasQuasar)
        {
            _machinesBefore = CountMachines();
        }
        else if (!isQuasar && _wasQuasar)
        {
            Counts.quasars++;
            _voice.Suggest(CountMachines() < _machinesBefore ? "quasar.bad" : "quasar.good", MomentPatience, delay: 3f);
        }
        _wasQuasar = isQuasar;

        if (Pulsar.IsRunning) _pulsar = Pulsar.Current;
        else if (!ReferenceEquals(_pulsar, null))
        {
            // Its counts are still there, even if Unity already destroyed it
            if (_pulsar.Hits + _pulsar.Misses > 0) _voice.Suggest(_pulsar.Misses * 4 <= _pulsar.Hits ? "pulsar.good" : "pulsar.bad", MomentPatience, delay: 3f);
            _pulsar = null;
        }
    }

    private void LookAtMenu()
    {
        MenuController menu = MenuController.Instance;
        if (menu == null) return;

        if (menu.IsOpen && !_wasMenuOpen) _menuTime = Time.time;
        _wasMenuOpen = menu.IsOpen;

        if (menu.IsJournalOpen)
        {
            if (float.IsInfinity(_journalSince)) _journalSince = Time.time;
        }
        else
        {
            if (Time.time - _journalSince >= JournalTime) _voice.Suggest("journal", 20f, delay: 1f);
            _journalSince = Mathf.Infinity;
        }
    }

    private void LookAtFood()
    {
        while (_meals.Count > 0 && Time.time - _meals.Peek().time > FedDuration) _meals.Dequeue();

        SuggestBetween("ate.100", Counts.eaten, 100, 180);
        SuggestBetween("ate.1000", Counts.eaten, 1000, 1600);
        SuggestBetween("ate.10000", Counts.eaten, 10000, 15000);
        SuggestBetween("ate.100000", Counts.eaten, 100000, 150000);
        SuggestBetween("ate.million", Counts.eaten, 1000000, 1500000);
        if (Counts.eaten > 20 && SinceMeal > HungryTime && IsPresent) _voice.Suggest("ate.nothing");

        if (_lastBalls.Count < LastMeals) return;

        BallDataSO last = _lastBalls.Peek();
        int same = 0;
        foreach (BallDataSO ball in _lastBalls) if (ball == last) same++;
        if (same >= LastMeals * MostlyPart) _voice.Suggest("ate.same", word: WishManager.GetName(last));
    }

    private void LookAtSize()
    {
        float growth = Hole.GRadius / Hole.StartRadius;
        SuggestBetween("size.two", growth, 2f, 2.6f);
        SuggestBetween("size.three", growth, 3f, 4f);

        GameZone zone = GameZone.Instance;
        if (zone == null) return;
        if (Mathf.PI * Hole.GRadius * Hole.GRadius > 0.25f * zone.Width * zone.Height) _voice.Suggest("size.zone");

        float width = zone.TargetSize.x;
        if (_zoneWidth > 0f && width > _zoneWidth * 1.02f)
        {
            Counts.growths++;
            _voice.Suggest("zone.grown", 30f, delay: 2f);
        }
        if (width > 0f) _zoneWidth = width;
        if (Counts.growths >= 4) _voice.Suggest("wall.far");

        LookAtView();
    }

    private void LookAtView()
    {
        CameraController view = CameraController.Instance;
        if (view == null) return;

        float distance = Vector2.Distance(view.transform.position, Hole.transform.position);
        Since(ref _faceSince, view.CurrentOrthoSize <= Mathf.Max(view.MaxZoomSize, Hole.GRadius) * FaceZoom && distance < FaceReach + Hole.GRadius * 0.5f);
        Since(ref _farSince, view.CurrentOrthoSize >= view.ZoneViewSize * FarPart);
        Since(ref _unseenSince, !CameraController.IsInView(Hole.transform.position, Hole.GRadius));
        if (IsFaceToFace) _voice.Suggest("face");
        if (Counts.growths >= 2 && Time.time - _farSince > FarDelay && IsPresent) _voice.Suggest("view.far");
        if (Time.time - _unseenSince > UnseenDelay && IsPresent) _voice.Suggest("view.away");
    }

    private void LookAtBalls()
    {
        BallPoolManager pool = BallPoolManager.Instance;
        if (pool == null) return;

        foreach (KeyValuePair<string, BallDataSO> ball in _known)
        {
            if (Memory.tasted.Contains(ball.Key) || Memory.playTime < Hour || ball.Key is "BallShit" or "FirstBall") continue;
            if (pool.GetActiveBallCount(ball.Key) >= KeptBalls) _voice.Suggest("ate.kept", word: WishManager.GetName(ball.Value));
        }

        HasBlackBall = false;
        IsBlackBallNear = false;
        bool isFirstNear = false;
        Vector2 center = Hole.transform.position;
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (ball.Behavior is BlackBallBehavior)
            {
                HasBlackBall = true;
                IsBlackBallNear |= Vector2.Distance(ball.transform.position, center) < Hole.GRadius + NearReach;
            }
            else if (ball.Behavior is FirstBallBehavior)
            {
                isFirstNear = !ball.IsBeingDragged && Vector2.Distance(ball.transform.position, center) < Hole.GRadius + NearReach;
            }
        }
        Since(ref _firstNearSince, isFirstNear);
    }

    private void LookAtSuns()
    {
        bool isLit = false;
        foreach (SunMachine sun in SunMachine.All)
        {
            if (!sun.IsLit) continue;

            isLit = true;
            if (!_lit.Add(sun) || Time.timeSinceLevelLoad < 2f) continue;

            Counts.suns++;
            _voice.Suggest("sun.lit", MomentPatience, delay: 6f);
            if (Counts.suns > 1) _voice.Suggest("sun.second", MomentPatience, delay: 6f);
        }

        // One that is still there and does not shine anymore was forgotten
        bool isCold = _lit.RemoveWhere(sun => sun != null && sun.IsCold) > 0;
        _lit.RemoveWhere(sun => sun == null);
        if (isCold && Time.time - _blastTime > 10f && !Quasar.IsRunning && !Pulsar.IsRunning) _voice.Suggest("sun.cold", MomentPatience);
        Since(ref _litSince, isLit);
    }

    private void LookAtTime()
    {
        double played = Memory.playTime;
        SuggestBetween("time.10min", played, 600d, 2400d);
        SuggestBetween("time.1h", played, Hour, 1.6d * Hour);
        SuggestBetween("time.3h", played, 3d * Hour, 4d * Hour);
        SuggestBetween("time.10h", played, 10d * Hour, 12d * Hour);
        SuggestBetween("time.24h", played, 24d * Hour, 27d * Hour);
        SuggestBetween("time.50h", played, 50d * Hour, 55d * Hour);
        SuggestBetween("time.100h", played, 100d * Hour, 110d * Hour);

        if (IsPresent && Time.time - _lastRest > TiringTime) _voice.Suggest("time.pause");
        if (Time.time - _lastInput > AwayDelay && Application.isFocused) _voice.Suggest("idle");
        if (IsPresent && Time.time - _lastHand > HandsOffTime && SinceMeal < 10f) _voice.Suggest("auto");
    }

    private void LookAtDate(DateTime now)
    {
        if (now.Hour < 5) _voice.Suggest("hour.night");
        else if (now.Hour < 7) _voice.Suggest("hour.dawn");
        else if (now.Hour == 12) _voice.Suggest("hour.noon");
        else if (now.DayOfWeek == DayOfWeek.Monday && now.Hour < 12) _voice.Suggest("hour.monday");
        else if (now.DayOfWeek == DayOfWeek.Friday && now.Hour >= 19) _voice.Suggest("hour.friday");
        else if (now.DayOfWeek == DayOfWeek.Sunday && now.Hour >= 18) _voice.Suggest("hour.sunday");

        string day = (now.Month, now.Day) switch
        {
            (1, 1) => "day.new",
            (2, 14) => "day.valentine",
            (2, 29) => "day.leap",
            (4, 1) => "day.fool",
            (10, 31) => "day.halloween",
            (12, 25) => "day.christmas",
            (12, 31) => "day.last",
            _ => null
        };
        if (day != null) _voice.Suggest(day);
        if (now.Day == 13 && now.DayOfWeek == DayOfWeek.Friday) _voice.Suggest("day.13");

        double age = (DateTime.UtcNow - new DateTime(Memory.firstSeen, DateTimeKind.Utc)).TotalDays;
        if (age is >= 365d and < 372d) _voice.Suggest("day.birthday");

        // The night when the clock jumps
        if (TimeZoneInfo.Local.IsDaylightSavingTime(now) && !TimeZoneInfo.Local.IsDaylightSavingTime(now.AddHours(-12d))) _voice.Suggest("day.clock");
    }

    private void LookAtComputer()
    {
        if (Display.displays.Length > 1) _voice.Suggest("screens");
        if (Application.systemLanguage is not (SystemLanguage.English or SystemLanguage.Unknown)) _voice.Suggest("language", word: Words.In(Application.systemLanguage.ToString()));
        if (SystemInfo.batteryStatus == BatteryStatus.Discharging && SystemInfo.batteryLevel is >= 0f and < LowBattery) _voice.Suggest("battery");

        Since(ref _slowSince, _frame > SlowFrame && Time.timeSinceLevelLoad > 20f);
        if (Time.time - _slowSince > SlowDelay && BallSystem.Balls.Count > 150) _voice.Suggest("slow");
    }

    #endregion

    #region Helpers

    private void SuggestBetween(string id, double value, double from, double to)
    {
        if (value >= from && value < to) _voice.Suggest(id);
    }

    /// <summary>
    /// Keeps when something started. Infinity while it is not true.
    /// </summary>
    private static void Since(ref float start, bool isTrue)
    {
        if (!isTrue) start = Mathf.Infinity;
        else if (float.IsInfinity(start)) start = Time.time;
    }

    /// <summary>
    /// Adds one now, and counts the ones of the last seconds.
    /// </summary>
    private static int CountNew(List<float> times, float window)
    {
        times.Add(Time.time);
        times.RemoveAll(time => Time.time - time > window);
        return times.Count;
    }

    private int CountMeals(float window, bool isHandOnly)
    {
        int count = 0;
        foreach (var (time, isHand) in _meals)
        {
            if (Time.time - time <= window && (isHand || !isHandOnly)) count++;
        }
        return count;
    }

    private static int CountMachines() => UnityEngine.Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None).Length;

    #endregion
}
