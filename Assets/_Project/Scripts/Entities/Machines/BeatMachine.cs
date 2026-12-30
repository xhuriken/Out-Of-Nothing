using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// A machine that strikes in time with the music: once per measure, as soon as it has its energy and its balls.
/// It strikes on the first beat, or on the one its green pearl points at: the pearl moves the strike, it never makes it faster.
/// A fire ball on another place adds one strike in each measure, at the same price: the machine stores and takes twice as much energy.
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

    // Part of the price that is enough. A charge takes 16 ticks: one of them that comes late must not cost a whole measure
    private const float EnergyTolerance = 0.93f;

    // The strikes in a measure with a fire ball
    private const float FireStrikes = 2f;

    // Distances of a green or a fire ball in the hand: the machine shows its places, then the ball is over it and takes the nearest place
    private const float CallDistance = 4f;
    private const float DropDistance = 0.5f;

    // The mouse shows the places of a machine from this close
    private const float ExamineRadius = 2f;

    private const long NoBeat = -1;

    private static readonly List<BeatMachine> _machines = new List<BeatMachine>();

    private long _strikeBeat = NoBeat;
    private long _armedTick;
    private long _struckBeat = NoBeat;
    private BeatPearl _pearl;
    private BeatPearl _fire;
    private Rigidbody2D _body;

    // Green or fire ball in the hand of the player, near the machine. And the one selected with the machine in craft mode
    private BallEntity _guest;

    private BallEntity _upgradeBall;

    // One of these two balls is there, and which one
    private bool _isCalled;
    private bool _isCalledByFire;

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
    /// Beat of the measure the machine strikes on without its fire ball, from 1 to 4.
    /// </summary>
    public int PlayedBeat => _pearlBeat == 0 ? 1 : _pearlBeat;

    /// <summary>
    /// Beat of the measure the charge started on, from 1 to 4.
    /// </summary>
    public override int ChargeStart => _struckBeat == NoBeat ? PlayedBeat : PowerTickManager.GetBeatInMeasure(_struckBeat);

    public override float BeatsSinceStrike => _struckBeat == NoBeat ? Mathf.Infinity : (float)(PowerTickManager.Instance.BeatTime - _struckBeat);

    /// <summary>
    /// Beat of the place the green or fire ball of the player would take if it stopped here: the ball in the hand, or the one selected with the machine. 0 if there is none.
    /// </summary>
    public int TargetBeat { get; private set; }

    /// <summary>
    /// True if the player looks at the pearl or at the fire ball, or brings one.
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

    protected override float StorageFactor => _fireBeat > 0 ? FireStrikes : 1f;

    protected BeatGauge Gauge => _gauge;

    private float TimeBeforeStrike => (float)(_strikeBeat - PowerTickManager.Instance.BeatTime) * PowerTickManager.Instance.BeatDuration;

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
    }

    protected override void OnDisable()
    {
        _machines.Remove(this);
        SetGuest(null);
        _strikeBeat = NoBeat;
        base.OnDisable();
    }

    #region Strike

    protected override void OnTickExecuted()
    {
        long tick = PowerTickManager.Instance.CurrentTickCount;
        long beat = tick / PowerTickManager.TicksPerBeat;
        if (beat == _strikeBeat) EndWindUp(beat);
        if (!IsArmed && IsReady) TryArm(tick, beat + 1);
    }

    /// <summary>
    /// Starts the wind-up if the machine can strike on its next beat.
    /// </summary>
    private void TryArm(long tick, long nextBeat)
    {
        while (!PlaysOn(PowerTickManager.GetBeatInMeasure(nextBeat))) nextBeat++;

        long ticksLeft = nextBeat * PowerTickManager.TicksPerBeat - tick;
        int windUpTicks = WindUpBeats * PowerTickManager.TicksPerBeat;
        if (ticksLeft > windUpTicks || ticksLeft < windUpTicks / 2) return;

        // What still comes in counts: the last quarter of the gauge fills during the wind-up
        if (CurrentEnergy + LastTransfer * ticksLeft < EnergyCost * EnergyTolerance) return;

        _strikeBeat = nextBeat;
        _armedTick = tick;
        OnArmed();
    }

    private void EndWindUp(long beat)
    {
        // The current or a ball can leave during the wind-up
        if (!IsReady || CurrentEnergy < EnergyCost * EnergyTolerance)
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
        UpdatePearl();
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

    #region Pearl

    private void UpdatePearl()
    {
        GameInputManager input = GameInputManager.Instance;
        BallEntity guest = FindGuest(input);

        // Only the hand of the player puts a ball in a machine, when it lets it go
        if (_guest != null && !_guest.IsBeingDragged && IsNearestFor(_guest)) TakePearl(_guest);
        SetGuest(guest);

        BallEntity comer = guest != null ? guest : _upgradeBall;
        _isCalled = comer != null;
        _isCalledByFire = _isCalled && IsFire(comer);
        TargetBeat = _isCalled && (guest == null || IsNearestFor(guest)) ? _gauge.GetNearestBeat(comer.transform.position, GetTakenBeat(_isCalledByFire)) : 0;

        ShowsPlaces = ShowsMotion && (_isCalled || (_pearlBeat > 0 || _fireBeat > 0) && input != null && input.IsExamining(transform.position, ExamineRadius));
        if (_pearlBeat > 0 || ShowsPlaces && _isCalled && !_isCalledByFire) ShowPearl(false);
        if (_fireBeat > 0 || ShowsPlaces && _isCalledByFire) ShowPearl(true);
    }

    private static bool IsFire(BallEntity ball) => ball.Behavior is FireBallBehavior;

    /// <summary>
    /// Place of the pearl or of the fire ball, from 1 to 4. 0 when it is not there.
    /// </summary>
    public int GetBeat(bool isFire) => isFire ? _fireBeat : _pearlBeat;

    /// <summary>
    /// Moves the pearl or the fire ball.
    /// </summary>
    public void SetBeat(bool isFire, int beat)
    {
        if (isFire) FireBeat = beat;
        else PearlBeat = beat;
    }

    /// <summary>
    /// The place that the pearl or the fire ball cannot take: the machine already strikes there. 0 if there is none.
    /// </summary>
    public int GetTakenBeat(bool isFire) => isFire ? PlayedBeat : _fireBeat;

    /// <summary>
    /// Place that the ball of the player would take, if it is of this kind.
    /// </summary>
    public int GetTargetBeat(bool isFire) => _isCalled && _isCalledByFire == isFire ? TargetBeat : 0;

    /// <summary>
    /// Tells if the free places are the ones of the pearl, or of the fire ball. Never both: they are the same places.
    /// Without a ball that comes, they are for the pearl first.
    /// </summary>
    public bool ShowsPlacesOf(bool isFire)
    {
        if (!ShowsPlaces) return false;
        if (_isCalled) return _isCalledByFire == isFire;
        return isFire ? _fireBeat > 0 && _pearlBeat == 0 : _pearlBeat > 0;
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
    /// Finds the green or fire ball the player brings here.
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
        return (TakesPearlByHand || IsFire(ball)) && !IsBeingDragged && !IsAttracted && ball.isActiveAndEnabled && !ball.IsProcessing && !ball.IsAttracted && CanUpgradeWith(ball);
    }

    /// <summary>
    /// A green ball that comes to be the pearl does not spoil the mix.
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
    /// Finds how far a green ball is from the nearest place of the pearl, or from the body of the machine.
    /// </summary>
    private float GetDistance(BallEntity ball)
    {
        Vector2 position = ball.transform.position;
        float toBody = Vector2.Distance(position, _body.ClosestPoint(position));
        return Mathf.Min(_gauge.GetDistance(position), toBody);
    }

    /// <summary>
    /// Turns a green ball into the pearl of the machine, or puts a fire ball on it. Its side chooses the beat.
    /// </summary>
    private void TakePearl(BallEntity ball)
    {
        Vector3 start = ball.transform.position;
        bool isFire = IsFire(ball);
        BallPoolManager.Instance.ReleaseBall(ball);

        SetBeat(isFire, _gauge.GetNearestBeat(start, GetTakenBeat(isFire)));
        ShowPearl(isFire).Enter(start);
    }

    /// <summary>
    /// The pearl or the fire ball is a ball again, in the hand of the player. Without a pearl, the machine goes back to the first beat.
    /// </summary>
    public void LetPearlGo(BallEntity ball)
    {
        SetBeat(IsFire(ball), 0);
        SetGuest(ball);
    }

    /// <summary>
    /// The pearl only exists once somebody looked at it. It hides by itself when there is nothing to see.
    /// </summary>
    private BeatPearl ShowPearl(bool isFire)
    {
        BeatPearl pearl = isFire ? _fire : _pearl;
        if (pearl == null)
        {
            pearl = Instantiate(isFire ? _pearlPrefab.FireVersion : _pearlPrefab, transform);
            pearl.Setup(this, _gauge);
            if (isFire) _fire = pearl;
            else _pearl = pearl;
        }
        if (!pearl.gameObject.activeSelf) pearl.gameObject.SetActive(true);
        return pearl;
    }

    public override bool IsUpgradable => true;

    public override bool CanUpgradeWith(BallEntity ball) => IsFire(ball) ? TakesFire && _fireBeat == 0 : _pearlBeat == 0 && ball.Behavior is GreenBallBehavior;

    public override void ShowUpgrade(BallEntity ball) => _upgradeBall = ball;

    public override void Upgrade(BallEntity ball) => TakePearl(ball);

    #endregion
}
