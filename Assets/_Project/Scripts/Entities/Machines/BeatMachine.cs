using DG.Tweening;
using UnityEngine;

/// <summary>
/// A machine that strikes in time with the music: on the next beat, as soon as it has its energy and its balls. Then it rests for a measure.
/// The ball gives the start, so the machines of a line follow each other without any setting. A green ball or a timer chooses the beat instead.
/// A fire ball adds one strike in each measure, at the same price: the machine stores twice as much energy.
/// A factory needs no tuning: a machine whose last ball still waits for a place in the next one does not strike (see BallCaptureHandler).
/// The machine arms before the strike. It pays and acts exactly on the beat, where its movement is at its strongest.
/// </summary>
public abstract class BeatMachine : TimedMachine
{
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

    // Far from the first beat: a loaded machine can have struck before it
    private const long NoBeat = long.MinValue;

    private long _strikeBeat = NoBeat;
    private long _armedTick;
    private long _struckBeat = NoBeat;

    /// <summary>
    /// Beat of the measure the charge started on, from 1 to 4.
    /// </summary>
    public override int ChargeStart => _struckBeat == NoBeat ? PlayedBeat : PowerTickManager.GetBeatInMeasure(_struckBeat);

    public override float BeatsSinceStrike => _struckBeat == NoBeat ? Mathf.Infinity : (float)(PowerTickManager.Instance.BeatTime - _struckBeat);

    public override float BeatsBeforeStrike => IsArmed ? (float)(_strikeBeat - PowerTickManager.Instance.BeatTime) : Mathf.Infinity;

    public override bool IsWaitingForBalls => !IsReady && CanPay(CurrentEnergy);

    /// <summary>
    /// True if no ball chooses the beat: the machine strikes as soon as it can.
    /// </summary>
    public bool IsFree => PearlBeat + TimerBeat == 0;

    /// <summary>
    /// Beat of the next strikes, from 1 to 4, when nothing makes the machine wait.
    /// </summary>
    public int ExpectedBeat => IsFree ? ChargeStart : PlayedBeat;

    /// <summary>
    /// Whole beats since the last strike, up to a measure. The machines of a loaded game keep their place in the music.
    /// </summary>
    public int StrikeAge
    {
        get => _struckBeat == NoBeat ? PowerTickManager.BeatsPerMeasure : (int)System.Math.Min(CurrentBeat - _struckBeat, PowerTickManager.BeatsPerMeasure);
        set => _struckBeat = CurrentBeat - value;
    }

    // Beats between two strikes of a free machine
    private int RestBeats => PowerTickManager.BeatsPerMeasure / (FireBeat > 0 ? (int)FireStrikes : 1);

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

    protected override float StorageFactor => FireBeat > 0 ? FireStrikes : 1f;

    private float TimeBeforeStrike => BeatsBeforeStrike * PowerTickManager.Instance.BeatDuration;

    protected override bool ActsOnTicks => true;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (PowerTickManager.Instance != null) PowerTickManager.Instance.OnTickEnd += HandleTickEnd;
    }

    protected override void OnDisable()
    {
        if (PowerTickManager.Instance != null) PowerTickManager.Instance.OnTickEnd -= HandleTickEnd;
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
        if (IsWorking && !IsArmed && IsReady && WaitingBalls == 0) TryArm();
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
        while (!CanStrikeOn(nextBeat))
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

    private bool CanStrikeOn(long beat) => IsFree ? _struckBeat == NoBeat || beat - _struckBeat >= RestBeats : IsPlayed(beat);

    /// <summary>
    /// Finds the beat of the strike for a ball that is in its place at a moment, both counted from the start of a measure. For the ghosts.
    /// </summary>
    public int FindStrike(float ready)
    {
        // Half a wind-up is the shortest one
        int beat = Mathf.CeilToInt(ready + WindUpBeats * 0.5f);
        while (!IsFree && !PlaysOn(beat % PowerTickManager.BeatsPerMeasure + 1)) beat++;
        return beat;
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
        if (IsFree)
        {
            long next = _struckBeat == NoBeat ? CurrentBeat + 1 : System.Math.Max(CurrentBeat + 1, _struckBeat + RestBeats);
            long left = CurrentBeat + beats - next;
            return left < 0 ? 0f : (left / RestBeats + 1) * EnergyCost;
        }

        int strikes = 0;
        for (long beat = CurrentBeat + 1; beat <= CurrentBeat + beats; beat++)
        {
            if (IsPlayed(beat)) strikes++;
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

    /// <summary>
    /// The wind-up was for a beat that may not be the right one anymore. Without its fire ball, the machine also stores less.
    /// </summary>
    protected override void OnBeatsChanged()
    {
        CurrentEnergy = Mathf.Min(CurrentEnergy, MaxStorage);
        Disarm();
    }

    public override void ReleaseCapturedBall()
    {
        Disarm();
        base.ReleaseCapturedBall();
    }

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

    protected override void Update()
    {
        base.Update();
        if (PowerTickManager.Instance == null) return;

        if (IsArmed && !IsReady) Disarm();
        UpdateMotion();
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
}
