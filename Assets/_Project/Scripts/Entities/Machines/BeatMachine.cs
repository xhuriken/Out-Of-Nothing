using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// What a ball becomes when the player puts it on the gauge of a machine.
/// </summary>
public enum BeatModule
{
    None,

    /// <summary>The green ball: it chooses the beat.</summary>
    Pearl,

    /// <summary>The fire ball: it adds one strike in the measure.</summary>
    Fire,

    /// <summary>The blue ball: it chooses the beat too, and the machine only strikes once in several measures.</summary>
    Timer
}

/// <summary>
/// A machine that strikes in time with the music: once per measure, as soon as it has its energy and its balls.
/// It strikes on the first beat, or on the one its green pearl points at: the pearl moves the strike, it never makes it faster.
/// A fire ball on another place adds one strike in each measure, at the same price: the machine stores twice as much energy.
/// A blue ball in place of the green one is a timer: the machine works for one measure, then waits for 1, 3 or 7 others.
/// The machine arms before the strike. It pays and acts exactly on the beat, where its movement is at its strongest.
/// </summary>
public abstract class BeatMachine : MachineEntity
{
    [Header("Beat")]
    [SerializeField]
    [Tooltip("Ring in four quarters. It shows the energy, and holds the pearl.")]
    private BeatGauge _gauge;
    [SerializeField] private BeatPearl _pearlPrefab;
    [SerializeField, Range(0, PowerTickManager.BeatsPerMeasure)]
    [Tooltip("Beat chosen by the pearl. 0: no pearl, the machine strikes on the first beat.")]
    private int _pearlBeat;
    [SerializeField, Range(0, PowerTickManager.BeatsPerMeasure)]
    [Tooltip("Beat of the strike that the fire ball adds. 0: no fire ball.")]
    private int _fireBeat;
    [SerializeField, Range(0, PowerTickManager.BeatsPerMeasure)]
    [Tooltip("Beat chosen by the timer. 0: no timer. Never with a pearl.")]
    private int _timerBeat;

    // The tool hits at the end of its wind-up, stays there for a moment, then comes back
    private const float SlamDuration = 0.07f;
    private const float HitDuration = 0.12f;
    private const float ReturnDuration = 0.3f;

    // A wind-up that is given up goes back to rest in this time
    private const float RelaxDuration = 0.2f;

    private const float PopDuration = 0.3f;
    private const float PopSize = 0.16f;
    private const float WindUpSqueeze = 0.14f;
    private const float BreathSize = 0.03f;

    // The strikes in a measure with a fire ball
    private const float FireStrikes = 2f;

    // Distances of a green or a fire ball in the hand: the machine shows its places, then the ball is over it and takes the nearest place
    private const float CallDistance = 4f;
    private const float DropDistance = 0.5f;

    // The mouse shows the places of a machine from this close
    private const float ExamineRadius = 2f;

    private const long NoBeat = -1;

    // Measures of a timer. Each click doubles them, up to the longest one
    private const int ShortestTimer = 2;
    private const int LongestTimer = 8;

    private static readonly List<BeatMachine> _machines = new List<BeatMachine>();

    /// <summary>
    /// Raised when a ball becomes a module of a machine.
    /// </summary>
    public static event System.Action<BeatModule> ModuleTaken;

    private long _strikeBeat = NoBeat;
    private long _armedTick;
    private long _struckBeat = NoBeat;
    private readonly BeatPearl[] _modules = new BeatPearl[(int)BeatModule.Timer + 1];
    private Rigidbody2D _body;

    // The timer counts from this measure. The last blue ball it gave back keeps its number of measures
    private int _timerMeasures = ShortestTimer;
    private long _timerStart;
    private BallEntity _timerBall;

    // Green, blue or fire ball in the hand of the player, near the machine. And the one selected with the machine in craft mode
    private BallEntity _guest;

    private BallEntity _upgradeBall;

    // What this ball would become. None without such a ball
    private BeatModule _called;

    /// <summary>
    /// Beat of the measure chosen by the pearl, from 1 to 4. 0 when the machine has no pearl.
    /// </summary>
    public int PearlBeat
    {
        get => _pearlBeat;
        set
        {
            if (_pearlBeat == value) return;

            _pearlBeat = value;
            if (value > 0) _timerBeat = 0;
            KeepFireApart();
            Disarm();
        }
    }

    /// <summary>
    /// Beat of the strike that the fire ball adds, from 1 to 4. 0 when the machine has no fire ball.
    /// </summary>
    public int FireBeat
    {
        get => _fireBeat;
        set
        {
            if (_fireBeat == value) return;

            _fireBeat = value;
            KeepFireApart();
            CurrentEnergy = Mathf.Min(CurrentEnergy, MaxStorage);
            Disarm();
        }
    }

    /// <summary>
    /// Beat of the measure chosen by the timer, from 1 to 4. 0 when the machine has no timer.
    /// </summary>
    public int TimerBeat
    {
        get => _timerBeat;
        set
        {
            if (_timerBeat == value) return;

            _timerBeat = value;
            if (value > 0) _pearlBeat = 0;
            KeepFireApart();
            Disarm();
        }
    }

    /// <summary>
    /// The machine strikes in one measure out of this number.
    /// </summary>
    public int TimerMeasures
    {
        get => _timerMeasures;
        set => _timerMeasures = Mathf.Clamp(value, ShortestTimer, LongestTimer);
    }

    /// <summary>
    /// Measures already counted by the timer.
    /// </summary>
    public int TimerStep
    {
        get => (int)GetRest(Measure - _timerStart, _timerMeasures);
        set => _timerStart = Measure - value;
    }

    /// <summary>
    /// Part of the wait of the timer already done, from 0 to 1. It is over when the machine strikes.
    /// </summary>
    public float TimerProgress
    {
        get
        {
            double beats = PowerTickManager.Instance.BeatTime - _timerStart * PowerTickManager.BeatsPerMeasure - (PlayedBeat - 1);
            double part = beats / (_timerMeasures * PowerTickManager.BeatsPerMeasure);
            return (float)(part - System.Math.Floor(part));
        }
    }

    private static long CurrentBeat => PowerTickManager.Instance == null ? 0 : PowerTickManager.Instance.CurrentTickCount / PowerTickManager.TicksPerBeat;

    private static long Measure => CurrentBeat / PowerTickManager.BeatsPerMeasure;

    /// <summary>
    /// Beat of the measure the machine strikes on without its fire ball, from 1 to 4.
    /// </summary>
    public int PlayedBeat => Mathf.Max(1, _pearlBeat + _timerBeat);

    /// <summary>
    /// Beat of the measure the charge started on, from 1 to 4.
    /// </summary>
    public override int ChargeStart => _struckBeat == NoBeat ? PlayedBeat : PowerTickManager.GetBeatInMeasure(_struckBeat);

    public override float BeatsSinceStrike => _struckBeat == NoBeat ? Mathf.Infinity : (float)(PowerTickManager.Instance.BeatTime - _struckBeat);

    public override float BeatsBeforeStrike => IsArmed ? (float)(_strikeBeat - PowerTickManager.Instance.BeatTime) : Mathf.Infinity;

    public override bool IsWaitingForBalls => !IsReady && CanPay(CurrentEnergy);

    /// <summary>
    /// Beat of the place the green or fire ball of the player would take if it stopped here: the ball in the hand, or the one selected with the machine. 0 if there is none.
    /// </summary>
    public int TargetBeat { get; private set; }

    /// <summary>
    /// True if the player looks at the pearl, the timer or the fire ball, or brings one.
    /// </summary>
    public bool ShowsPlaces { get; private set; }

    /// <summary>
    /// True during the wind-up of a strike.
    /// </summary>
    protected bool IsArmed => _strikeBeat != NoBeat;

    /// <summary>
    /// Part of the wind-up already done, from 0 to 1. It grows at the same speed all along.
    /// </summary>
    protected float ArmProgress => IsArmed ? Mathf.Clamp01(1f - TimeBeforeStrike / ArmDuration) : 0f;

    /// <summary>
    /// Time of the whole wind-up, in seconds. Shorter than usual when the ball or the energy came late.
    /// </summary>
    protected float ArmDuration => (_strikeBeat * PowerTickManager.TicksPerBeat - _armedTick) * PowerTickManager.Instance.TickRate;

    /// <summary>
    /// How far the tool is pulled back: 0 at rest, 1 just before it goes.
    /// </summary>
    protected float WindUp { get; private set; }

    /// <summary>
    /// How far the tool goes: 1 on the strike, then 0 with a small bounce.
    /// </summary>
    protected float Hit { get; private set; }

    /// <summary>
    /// Size of the heart of the machine: it gets smaller during the wind-up, and jumps on the strike.
    /// </summary>
    protected float Pop { get; private set; } = 1f;

    /// <summary>
    /// Time since the last strike, in seconds.
    /// </summary>
    protected float TimeSinceStrike => _struckBeat == NoBeat ? Mathf.Infinity : BeatsSinceStrike * PowerTickManager.Instance.BeatDuration;

    /// <summary>
    /// Beats between the start of the wind-up and the strike. A machine that gets its ball late can still catch the beat, with half of it.
    /// </summary>
    protected virtual int WindUpBeats => 1;

    /// <summary>
    /// Energy paid on each strike.
    /// </summary>
    protected abstract float EnergyCost { get; }

    /// <summary>
    /// True if the machine has all it needs to strike, except the energy.
    /// </summary>
    protected abstract bool IsReady { get; }

    /// <summary>
    /// False if a green ball in the hand of the player has another use for this machine.
    /// </summary>
    protected virtual bool TakesPearlByHand => true;

    /// <summary>
    /// False if one more strike has no sense for this machine.
    /// </summary>
    protected virtual bool TakesFire => true;

    /// <summary>
    /// False if this machine cannot wait.
    /// </summary>
    protected virtual bool TakesTimer => true;

    protected override float StorageFactor => _fireBeat > 0 ? FireStrikes : 1f;

    protected BeatGauge Gauge => _gauge;

    private float TimeBeforeStrike => BeatsBeforeStrike * PowerTickManager.Instance.BeatDuration;

    protected override bool ActsOnTicks => true;

    protected override void Awake()
    {
        base.Awake();
        _body = GetComponent<Rigidbody2D>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _machines.Add(this);
        if (PowerTickManager.Instance != null) PowerTickManager.Instance.OnTickEnd += HandleTickEnd;
    }

    protected override void OnDisable()
    {
        if (PowerTickManager.Instance != null) PowerTickManager.Instance.OnTickEnd -= HandleTickEnd;
        _machines.Remove(this);
        SetGuest(null);
        _strikeBeat = NoBeat;
        base.OnDisable();
    }

    #region Strike

    protected override void OnTickExecuted()
    {
        long beat = PowerTickManager.Instance.CurrentTickCount / PowerTickManager.TicksPerBeat;
        if (beat == _strikeBeat) EndWindUp(beat);
    }

    /// <summary>
    /// The wind-up starts at the end of a tick, when the new sparks are on their way: decided before, a machine would see its last ones too late and miss its beat.
    /// </summary>
    private void HandleTickEnd()
    {
        if (IsWorking && !IsArmed && IsReady) TryArm();
    }

    /// <summary>
    /// Starts the wind-up if the machine can strike on its next beat.
    /// </summary>
    private void TryArm()
    {
        long tick = PowerTickManager.Instance.CurrentTickCount;
        long nextBeat = tick / PowerTickManager.TicksPerBeat + 1;

        // With a timer, the next strike can be far away: there is nothing to do before the wind-up
        int windUpTicks = WindUpBeats * PowerTickManager.TicksPerBeat;
        long lastBeat = (tick + windUpTicks) / PowerTickManager.TicksPerBeat;
        while (!PlaysOn(PowerTickManager.GetBeatInMeasure(nextBeat)) || !IsInTime(nextBeat))
        {
            if (++nextBeat > lastBeat) return;
        }

        long ticksLeft = nextBeat * PowerTickManager.TicksPerBeat - tick;
        if (ticksLeft > windUpTicks || ticksLeft < windUpTicks / 2) return;

        // The sparks on their way count: half a wind-up is long enough for them to arrive
        if (!CanPay(CurrentEnergy + Port.Pending)) return;

        _strikeBeat = nextBeat;
        _armedTick = tick;
        OnArmed();
    }

    private void EndWindUp(long beat)
    {
        // The current or a ball can leave during the wind-up
        if (!IsReady || !CanPay(CurrentEnergy))
        {
            Disarm();
            return;
        }

        if (EnergyManager.LogsEnabled) Debug.Log($"[Beat] {name} strikes on beat {PowerTickManager.GetBeatInMeasure(beat)} with {CurrentEnergy:F2} energy");

        _strikeBeat = NoBeat;
        _struckBeat = beat;
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - EnergyCost);
        Strike();
    }

    private bool CanPay(float energy) => energy >= EnergyCost - EnergyNetwork.Tolerance;

    /// <summary>
    /// Price of the strikes of the next beats.
    /// </summary>
    public override float GetNeed(int beats)
    {
        int strikes = 0;
        for (long beat = CurrentBeat + 1; beat <= CurrentBeat + beats; beat++)
        {
            if (PlaysOn(PowerTickManager.GetBeatInMeasure(beat)) && IsInTime(beat)) strikes++;
        }
        return strikes * EnergyCost;
    }

    /// <summary>
    /// Gives the wind-up up. Nothing was paid yet.
    /// </summary>
    private void Disarm()
    {
        if (!IsArmed) return;

        _strikeBeat = NoBeat;
        OnDisarmed();
    }

    public override void ReleaseCapturedBall()
    {
        Disarm();
        base.ReleaseCapturedBall();
    }

    /// <summary>
    /// Tells if the machine can strike on a beat of the measure, from 1 to 4.
    /// </summary>
    protected virtual bool PlaysOn(int beatInMeasure) => beatInMeasure == PlayedBeat || beatInMeasure == _fireBeat;

    /// <summary>
    /// Tells if a beat is in the measure that the timer waits for.
    /// </summary>
    private bool IsInTime(long beat) => _timerBeat == 0 || GetRest(beat / PowerTickManager.BeatsPerMeasure - _timerStart, _timerMeasures) == 0;

    // Never negative: a save can put the start before the first measure
    private static long GetRest(long value, int size) => (value % size + size) % size;

    /// <summary>
    /// Called when the wind-up starts.
    /// </summary>
    protected virtual void OnArmed() { }

    /// <summary>
    /// Called when the wind-up stops without a strike: the balls inside must look like before.
    /// </summary>
    protected virtual void OnDisarmed() { }

    /// <summary>
    /// Does the work of the machine, exactly on the beat. The energy is already paid.
    /// </summary>
    protected abstract void Strike();

    #endregion

    #region Motion

    protected virtual void Update()
    {
        if (PowerTickManager.Instance == null) return;

        if (IsArmed && !IsReady) Disarm();
        UpdateMotion();
        UpdateModules();
        if (ShowsMotion) ShowMotion();
    }

    /// <summary>
    /// Every movement comes from the clock, so its strongest point always falls on the beat.
    /// </summary>
    private void UpdateMotion()
    {
        float slam = 0f;
        float comeBack = 0f;
        float since = TimeSinceStrike;
        if (IsArmed)
        {
            slam = Mathf.Clamp01(1f - TimeBeforeStrike / SlamDuration);
            slam *= slam;
            WindUp = Mathf.SmoothStep(0f, 1f, ArmProgress) * (1f - slam);
        }
        else
        {
            WindUp = Mathf.MoveTowards(WindUp, 0f, Time.deltaTime / RelaxDuration);
            if (since < HitDuration + ReturnDuration) comeBack = 1f - DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01((since - HitDuration) / ReturnDuration), Ease.OutBack);
        }

        // A strike during the way back of the last one: the tool is already going down
        Hit = slam > 0f ? Mathf.Max(slam, comeBack) : comeBack;

        float breath = IsPowered ? 0.5f - 0.5f * Mathf.Cos((float)(PowerTickManager.Instance.BeatTime % 2d) * Mathf.PI) : 0f;
        Pop = 1f + PopSize * Fall(since, PopDuration) - WindUpSqueeze * WindUp + BreathSize * breath;
    }

    /// <summary>
    /// Moves the parts of the machine. Only called when the player can see it.
    /// </summary>
    protected virtual void ShowMotion() { }

    /// <summary>
    /// Makes the ball inside smaller and smaller until the strike, where another one takes its place.
    /// </summary>
    protected void Consume(BallEntity ball)
    {
        ball.transform.localScale = Vector3.one * (1f - ArmProgress * ArmProgress);
    }

    /// <summary>
    /// Gives a ball that was not consumed to the end its size back.
    /// </summary>
    protected static void GiveBack(BallEntity ball)
    {
        if (ball != null) ball.ResetShape();
    }

    /// <summary>
    /// 1 at once, then 0 at the end of the duration, fast at first.
    /// </summary>
    protected static float Fall(float time, float duration)
    {
        float left = 1f - Mathf.Clamp01(time / duration);
        return left * left;
    }

    #endregion

    #region Modules

    private void UpdateModules()
    {
        GameInputManager input = GameInputManager.Instance;
        BallEntity guest = FindGuest(input);

        // Only the hand of the player puts a ball in a machine, when it lets it go
        if (_guest != null && !_guest.IsBeingDragged && IsNearestFor(_guest)) TakeModule(_guest);
        SetGuest(guest);

        BallEntity comer = guest != null ? guest : _upgradeBall;
        _called = comer != null ? GetModule(comer) : BeatModule.None;
        TargetBeat = _called != BeatModule.None && (guest == null || IsNearestFor(guest)) ? _gauge.GetNearestBeat(comer.transform.position, GetTakenBeat(_called)) : 0;

        ShowsPlaces = ShowsMotion && (_called != BeatModule.None || (_pearlBeat > 0 || _fireBeat > 0 || _timerBeat > 0) && input != null && input.IsExamining(transform.position, ExamineRadius));
        for (BeatModule module = BeatModule.Pearl; module <= BeatModule.Timer; module++)
        {
            if (GetBeat(module) > 0 || ShowsPlaces && _called == module) ShowModule(module);
        }
    }

    /// <summary>
    /// Finds what a ball becomes on a gauge.
    /// </summary>
    private static BeatModule GetModule(BallEntity ball)
    {
        switch (ball.Behavior)
        {
            case GreenBallBehavior _: return BeatModule.Pearl;
            case FireBallBehavior _: return BeatModule.Fire;
            case BlueBallBehavior _: return BeatModule.Timer;
            default: return BeatModule.None;
        }
    }

    public override int ModulePoints => GetPoints(BeatModule.Pearl) + GetPoints(BeatModule.Timer) + GetPoints(BeatModule.Fire);

    /// <summary>
    /// Points of the ball of a module. 0 when it is not there.
    /// </summary>
    public int GetPoints(BeatModule module) => GetBeat(module) == 0 ? 0 : GetPrefab(module).Points;

    private BeatPearl GetPrefab(BeatModule module)
    {
        if (module == BeatModule.Fire) return _pearlPrefab.FireVersion;
        return module == BeatModule.Timer ? _pearlPrefab.TimerVersion : _pearlPrefab;
    }

    /// <summary>
    /// Place of a module, from 1 to 4. 0 when it is not there.
    /// </summary>
    public int GetBeat(BeatModule module)
    {
        switch (module)
        {
            case BeatModule.Pearl: return _pearlBeat;
            case BeatModule.Fire: return _fireBeat;
            case BeatModule.Timer: return _timerBeat;
            default: return 0;
        }
    }

    /// <summary>
    /// Moves a module.
    /// </summary>
    public void SetBeat(BeatModule module, int beat)
    {
        if (module == BeatModule.Fire) FireBeat = beat;
        else if (module == BeatModule.Timer) TimerBeat = beat;
        else PearlBeat = beat;
    }

    /// <summary>
    /// The place that a module cannot take: the machine already strikes there. 0 if there is none.
    /// </summary>
    public int GetTakenBeat(BeatModule module) => module == BeatModule.Fire ? PlayedBeat : _fireBeat;

    /// <summary>
    /// Place that the ball of the player would take, if it is of this kind.
    /// </summary>
    public int GetTargetBeat(BeatModule module) => _called == module ? TargetBeat : 0;

    /// <summary>
    /// Tells if the free places are the ones of a module. They are the same places for all of them, so only one can show them.
    /// Without a ball that comes, the fire ball is the last one.
    /// </summary>
    public bool ShowsPlacesOf(BeatModule module)
    {
        if (!ShowsPlaces) return false;
        if (_called != BeatModule.None) return _called == module;
        return GetBeat(module) > 0 && (module != BeatModule.Fire || _pearlBeat + _timerBeat == 0);
    }

    /// <summary>
    /// Gives the timer twice as many measures, or the least after the most. It starts to count again.
    /// </summary>
    public void ChangeTimer()
    {
        TimerMeasures = _timerMeasures < LongestTimer ? _timerMeasures * 2 : ShortestTimer;
        StartTimer();
    }

    /// <summary>
    /// Counts from the last time the beat of the timer was played.
    /// </summary>
    private void StartTimer()
    {
        _timerStart = Mathf.FloorToInt((CurrentBeat - (PlayedBeat - 1)) / (float)PowerTickManager.BeatsPerMeasure);
        Disarm();
    }

    /// <summary>
    /// Two strikes on the same beat would be only one: the fire ball goes to the other side of the measure.
    /// </summary>
    private void KeepFireApart()
    {
        if (_fireBeat == PlayedBeat) _fireBeat = (_fireBeat + 1) % PowerTickManager.BeatsPerMeasure + 1;
    }

    /// <summary>
    /// The ball in the hand goes over the machines that show it their places: only the walls of the zone stop it.
    /// </summary>
    private void SetGuest(BallEntity guest)
    {
        if (guest == _guest) return;

        BallEntity last = _guest;
        _guest = guest;
        if (guest != null) guest.Rb.excludeLayers = ~LayerMask.GetMask("Zone");
        if (last != null && !_machines.Exists(machine => machine._guest == last)) last.Rb.excludeLayers = 0;
    }

    /// <summary>
    /// Finds the ball the player brings here to be a module.
    /// </summary>
    private BallEntity FindGuest(GameInputManager input)
    {
        if (input == null || !(input.CurrentDraggedObject is BallEntity ball) || !CanTakeByHand(ball)) return null;

        return ((Vector2)(ball.transform.position - transform.position)).sqrMagnitude < CallDistance * CallDistance ? ball : null;
    }

    /// <summary>
    /// Tells if a ball that comes by the hand of the player would become a part of this machine.
    /// </summary>
    protected bool CanTakeByHand(BallEntity ball)
    {
        return (TakesPearlByHand || GetModule(ball) != BeatModule.Pearl) && !IsBeingDragged && !IsAttracted && ball.isActiveAndEnabled && !ball.IsProcessing && !ball.IsAttracted && CanUpgradeWith(ball);
    }

    /// <summary>
    /// A ball that comes to be a module does not spoil the mix.
    /// </summary>
    protected override bool CanSpoil(BallEntity ball) => !(ball.IsBeingDragged && CanTakeByHand(ball)) && base.CanSpoil(ball);

    /// <summary>
    /// A ball dropped between two machines goes to the one with the nearest place.
    /// </summary>
    private bool IsNearestFor(BallEntity ball)
    {
        if (!CanTakeByHand(ball)) return false;

        float distance = GetDistance(ball);
        if (distance > DropDistance) return false;

        foreach (BeatMachine other in _machines)
        {
            if (other != this && other._guest == ball && other.CanTakeByHand(ball) && other.GetDistance(ball) < distance) return false;
        }
        return true;
    }

    /// <summary>
    /// Finds how far a ball is from the nearest place of the gauge, or from the body of the machine.
    /// Some machines eat the blue balls: only the places count for them.
    /// </summary>
    private float GetDistance(BallEntity ball)
    {
        Vector2 position = ball.transform.position;
        if (GetModule(ball) == BeatModule.Timer) return _gauge.GetDistance(position);

        float toBody = Vector2.Distance(position, _body.ClosestPoint(position));
        return Mathf.Min(_gauge.GetDistance(position), toBody);
    }

    /// <summary>
    /// Turns a ball into a module of the machine. Its side chooses the beat.
    /// </summary>
    private void TakeModule(BallEntity ball)
    {
        Vector3 start = ball.transform.position;
        BeatModule module = GetModule(ball);
        ModuleTaken?.Invoke(module);
        BallPoolManager.Instance.ReleaseBall(ball);

        SetBeat(module, _gauge.GetNearestBeat(start, GetTakenBeat(module)));
        if (module == BeatModule.Timer)
        {
            // Only a timer that comes back keeps its measures
            if (ball != _timerBall) TimerMeasures = ShortestTimer;
            StartTimer();
        }
        ShowModule(module).Enter(start);
    }

    /// <summary>
    /// A module is a ball again, in the hand of the player. Without a pearl or a timer, the machine goes back to the first beat.
    /// </summary>
    public void LetModuleGo(BallEntity ball)
    {
        BeatModule module = GetModule(ball);
        SetBeat(module, 0);
        if (module == BeatModule.Timer) _timerBall = ball;
        SetGuest(ball);
    }

    /// <summary>
    /// The picture of a module only exists once somebody looked at it. It hides by itself when there is nothing to see.
    /// </summary>
    private BeatPearl ShowModule(BeatModule module)
    {
        BeatPearl pearl = _modules[(int)module];
        if (pearl == null)
        {
            pearl = Instantiate(GetPrefab(module), transform);
            pearl.Setup(this, _gauge);
            _modules[(int)module] = pearl;
        }
        if (!pearl.gameObject.activeSelf) pearl.gameObject.SetActive(true);
        return pearl;
    }

    public override bool IsUpgradable => true;

    /// <summary>
    /// The pearl and the timer both choose the beat: a machine takes one or the other. The fire ball goes with both.
    /// </summary>
    public override bool CanUpgradeWith(BallEntity ball)
    {
        switch (GetModule(ball))
        {
            case BeatModule.Fire: return TakesFire && _fireBeat == 0;
            case BeatModule.Pearl: return _pearlBeat + _timerBeat == 0;
            case BeatModule.Timer: return TakesTimer && _pearlBeat + _timerBeat == 0;
            default: return false;
        }
    }

    public override void ShowUpgrade(BallEntity ball) => _upgradeBall = ball;

    public override void Upgrade(BallEntity ball) => TakeModule(ball);

    #endregion
}
