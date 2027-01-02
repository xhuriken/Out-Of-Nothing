using System.Collections.Generic;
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
/// A machine that the player sets on the music: it acts on the beat of the measure that a ball on its gauge chooses.
/// A green ball is a pearl: this beat, in every measure. A blue ball in place of it is a timer: this beat, in one measure out of 2, 4 or 8.
/// A fire ball on another place adds one more beat.
/// What the machine does then is its own business: most of them strike (see BeatMachine), a bumper lights up.
/// </summary>
public abstract class TimedMachine : MachineEntity
{
    [Header("Beat")]
    [SerializeField]
    [Tooltip("Ring in four quarters. It holds the pearl, and shows the energy of a machine that needs some.")]
    private BeatGauge _gauge;
    [SerializeField] private BeatPearl _pearlPrefab;
    [SerializeField, Range(0, PowerTickManager.BeatsPerMeasure)]
    [Tooltip("Beat chosen by the pearl. 0: no pearl, the machine strikes as soon as it can.")]
    private int _pearlBeat;
    [SerializeField, Range(0, PowerTickManager.BeatsPerMeasure)]
    [Tooltip("Beat of the strike that the fire ball adds. 0: no fire ball.")]
    private int _fireBeat;
    [SerializeField, Range(0, PowerTickManager.BeatsPerMeasure)]
    [Tooltip("Beat chosen by the timer. 0: no timer. Never with a pearl.")]
    private int _timerBeat;

    /// <summary>
    /// Raised when a ball becomes a module of a machine.
    /// </summary>
    public static event System.Action<BeatModule> ModuleTaken;

    /// <summary>
    /// A machine has a new module, at its place.
    /// </summary>
    public static event System.Action<TimedMachine, BeatModule> ModuleSet;

    /// <summary>
    /// Every machine that takes modules.
    /// </summary>
    public static IReadOnlyList<TimedMachine> All => _machines;

    // Distances of a green or a fire ball in the hand: the machine shows its places, then the ball is over it and takes the nearest place
    private const float CallDistance = 8f;
    private const float DropDistance = 0.5f;

    // The mouse shows the places of a machine from this close
    private const float ExamineRadius = 2f;

    // Measures of a timer. Each click doubles them, up to the longest one
    private const int ShortestTimer = 2;
    private const int LongestTimer = 8;

    private static readonly List<TimedMachine> _machines = new List<TimedMachine>();

    private readonly BeatPearl[] _modules = new BeatPearl[(int)BeatModule.Timer + 1];
    private Rigidbody2D _body;

    // The timer counts from this measure. The last blue ball it gave back keeps its number of measures
    private int _timerMeasures = ShortestTimer;
    private long _timerStart;
    private BallEntity _timerBall;

    // Green, blue or fire ball in the hand of the player, near the machine. And the one selected with the machine in craft mode
    private BallEntity _guest;

    private BallEntity _upgradeBall;

    /// <summary>
    /// True if the green or the blue ball of the gauge is cut. It comes out as it went in: a machine only makes whole balls of new ones.
    /// </summary>
    public bool IsModuleCut { get; set; }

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
            OnBeatsChanged();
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
            OnBeatsChanged();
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
            OnBeatsChanged();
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
    public virtual int TimerStep
    {
        get => (int)GetRest(Measure - _timerStart, _timerMeasures);
        set => _timerStart = Measure - value;
    }

    /// <summary>
    /// Part of the wait of the timer already done, from 0 to 1. It is over when the machine strikes.
    /// </summary>
    public virtual float TimerProgress
    {
        get
        {
            double beats = PowerTickManager.Instance.BeatTime - _timerStart * PowerTickManager.BeatsPerMeasure - (PlayedBeat - 1);
            double part = beats / (_timerMeasures * PowerTickManager.BeatsPerMeasure);
            return (float)(part - System.Math.Floor(part));
        }
    }

    /// <summary>
    /// Beats since the start.
    /// </summary>
    protected static long CurrentBeat => PowerTickManager.Instance == null ? 0 : PowerTickManager.Instance.CurrentTickCount / PowerTickManager.TicksPerBeat;

    private static long Measure => CurrentBeat / PowerTickManager.BeatsPerMeasure;

    /// <summary>
    /// Beat of the measure the machine strikes on without its fire ball, from 1 to 4.
    /// </summary>
    public int PlayedBeat => Mathf.Max(1, _pearlBeat + _timerBeat);

    /// <summary>
    /// Beat of the place the green or fire ball of the player would take if it stopped here: the ball in the hand, or the one selected with the machine. 0 if there is none.
    /// </summary>
    public int TargetBeat { get; private set; }

    /// <summary>
    /// True if the player looks at the pearl, the timer or the fire ball, or brings one.
    /// </summary>
    public bool ShowsPlaces { get; private set; }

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

    protected BeatGauge Gauge => _gauge;

    protected override void Awake()
    {
        base.Awake();
        _body = GetComponent<Rigidbody2D>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _machines.Add(this);
    }

    protected override void OnDisable()
    {
        _machines.Remove(this);
        SetGuest(null);
        base.OnDisable();
    }

    protected virtual void Update()
    {
        if (PowerTickManager.Instance != null) UpdateModules();
    }

    #region Beats

    /// <summary>
    /// Called when the machine no longer acts on the same beats.
    /// </summary>
    protected virtual void OnBeatsChanged() { }

    public override float MaxRate
    {
        get
        {
            int beats = 0;
            for (int beat = 1; beat <= PowerTickManager.BeatsPerMeasure; beat++)
            {
                if (PlaysOn(beat)) beats++;
            }
            return _timerBeat == 0 ? beats : (float)beats / _timerMeasures;
        }
    }

    /// <summary>
    /// Tells if the machine acts on a beat, counted from the start.
    /// </summary>
    protected bool IsPlayed(long beat) => PlaysOn(PowerTickManager.GetBeatInMeasure(beat)) && IsInTime(beat);

    /// <summary>
    /// Tells if the machine can act on a beat of the measure, from 1 to 4.
    /// </summary>
    protected virtual bool PlaysOn(int beatInMeasure) => beatInMeasure == PlayedBeat || beatInMeasure == _fireBeat;

    /// <summary>
    /// Tells if a beat is in the measure that the timer waits for.
    /// </summary>
    private bool IsInTime(long beat) => _timerBeat == 0 || GetRest(beat / PowerTickManager.BeatsPerMeasure - _timerStart, _timerMeasures) == 0;

    // Never negative: a save can put the start before the first measure
    private static long GetRest(long value, int size) => (value % size + size) % size;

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
    /// Without a ball that comes, the fire ball is the last one, and the player must hold the key of the modules.
    /// </summary>
    public bool ShowsPlacesOf(BeatModule module)
    {
        if (!ShowsPlaces || !GameInputManager.HandlesModules && _called == BeatModule.None) return false;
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
    protected virtual void StartTimer()
    {
        _timerStart = Mathf.FloorToInt((CurrentBeat - (PlayedBeat - 1)) / (float)PowerTickManager.BeatsPerMeasure);
        OnBeatsChanged();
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
    /// Finds the ball the player brings here to be a module. Without the key of the modules, it is a ball like the others.
    /// </summary>
    private BallEntity FindGuest(GameInputManager input)
    {
        if (!GameInputManager.HandlesModules || !(input.CurrentDraggedObject is BallEntity ball) || !CanTakeByHand(ball)) return null;

        return ((Vector2)(ball.transform.position - transform.position)).sqrMagnitude < CallDistance * CallDistance ? ball : null;
    }

    /// <summary>
    /// Tells if a ball that comes by the hand of the player would become a part of this machine.
    /// </summary>
    protected bool CanTakeByHand(BallEntity ball)
    {
        return (TakesPearlByHand || GetModule(ball) != BeatModule.Pearl) && !IsBeingDragged && !IsAttracted && ball.isActiveAndEnabled && !ball.IsProcessing && !ball.IsAttracted && CanTake(ball);
    }

    /// <summary>
    /// Tells if the hand of the player could put a module here.
    /// </summary>
    public bool CanTakeByHand(BeatModule module) => (TakesPearlByHand || module != BeatModule.Pearl) && CanTake(module);

    /// <summary>
    /// A ball that the player brings to be a module does not spoil the mix, even if he forgot the key.
    /// </summary>
    protected override bool CanSpoil(BallEntity ball) => !(ball.IsFromHand && CanTakeByHand(ball)) && base.CanSpoil(ball);

    /// <summary>
    /// A ball dropped between two machines goes to the one with the nearest place.
    /// </summary>
    private bool IsNearestFor(BallEntity ball)
    {
        if (!CanTakeByHand(ball)) return false;

        float distance = GetDistance(ball);
        if (distance > DropDistance) return false;

        foreach (TimedMachine other in _machines)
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
        if (module != BeatModule.Fire) IsModuleCut = ball.Cut.IsCut;
        BallPoolManager.Instance.ReleaseBall(ball);

        SetBeat(module, _gauge.GetNearestBeat(start, GetTakenBeat(module)));
        if (module == BeatModule.Timer)
        {
            // Only a timer that comes back keeps its measures
            if (ball != _timerBall) TimerMeasures = ShortestTimer;
            StartTimer();
        }
        ShowModule(module).Enter(start);
        ModuleSet?.Invoke(this, module);
    }

    /// <summary>
    /// A module is a ball again, in the hand of the player. Without a pearl or a timer, the machine strikes as soon as it can.
    /// </summary>
    public void LetModuleGo(BallEntity ball)
    {
        BeatModule module = GetModule(ball);
        SetBeat(module, 0);
        if (module != BeatModule.Fire && IsModuleCut) ball.Cut.Cut(Vector2.down, isTorn: false);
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

    /// <summary>
    /// The pearl and the timer both choose the beat: a machine takes one or the other. The fire ball goes with both.
    /// </summary>
    private bool CanTake(BallEntity ball) => CanTake(GetModule(ball));

    /// <summary>
    /// Tells if the machine has room for a module.
    /// </summary>
    private bool CanTake(BeatModule module)
    {
        switch (module)
        {
            case BeatModule.Fire: return TakesFire && _fireBeat == 0;
            case BeatModule.Pearl: return _pearlBeat + _timerBeat == 0;
            case BeatModule.Timer: return TakesTimer && _pearlBeat + _timerBeat == 0;
            default: return false;
        }
    }

    public override bool IsUpgradable => true;

    public override bool CanUpgradeWith(BallEntity ball) => CanTake(ball);

    public override void ShowUpgrade(BallEntity ball) => _upgradeBall = ball;

    public override void Upgrade(BallEntity ball) => TakeModule(ball);

    #endregion
}
