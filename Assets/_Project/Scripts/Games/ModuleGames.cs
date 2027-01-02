using UnityEngine;

/// <summary>
/// A game about a ball that the player puts on the ring of one of his machines. Nothing first says what to do, then, once the ball is there, what it changes.
/// </summary>
public abstract class ModuleGame : NothingGame
{
    private const float HintTime = 20f;

    private float _nextHint;
    private float _lastBeats;

    protected abstract BeatModule Module { get; }

    protected BeatMachine Machine { get; private set; }

    public override float Patience => 180f;

    protected abstract BallEntity FindGuest(Vector2 place);

    /// <summary>
    /// True for the machines that Nothing can choose as its example.
    /// </summary>
    protected virtual bool CanTeachOn(BeatMachine machine) => true;

    public override bool IsReady()
    {
        // A machine that works, and never was the subject of this game
        Target = Machine = Games.FindMachine<BeatMachine>(machine => CanTeachOn(machine) && machine.IsPowered && machine.BeatsSinceStrike < 2f * PowerTickManager.BeatsPerMeasure && machine.CanTakeByHand(Module));
        if (Machine == null) return false;

        Guest = FindGuest(Machine.transform.position);
        return Guest != null;
    }

    protected override void OnStart()
    {
        _nextHint = Time.time + HintTime;
        _lastBeats = Mathf.Infinity;
        TimedMachine.ModuleSet += OnModuleSet;
    }

    public override void OnEnd()
    {
        TimedMachine.ModuleSet -= OnModuleSet;
        Guest = null;
    }

    // The player can choose another machine
    private void OnModuleSet(TimedMachine machine, BeatModule module)
    {
        if (module != Module || !(machine is BeatMachine chosen)) return;

        Target = Machine = chosen;
        _lastBeats = Mathf.Infinity;
        OnPlaced();
    }

    protected virtual void OnPlaced() { }

    /// <summary>
    /// Gives the key of the modules once more, if the ball is still not on the ring.
    /// </summary>
    private void Help()
    {
        if (IsWatching || Time.time < _nextHint || GameInputManager.HandlesModules) return;

        _nextHint = Mathf.Infinity;
        Games.SayShared("alt", Machine);
    }

    /// <summary>
    /// True once for each strike of the machine.
    /// </summary>
    protected bool HasStruck()
    {
        float beats = Machine.BeatsSinceStrike;
        bool hasStruck = beats < _lastBeats && !float.IsInfinity(_lastBeats);
        _lastBeats = beats;
        return hasStruck;
    }

    public override void Look()
    {
        if (!IsThere(Machine)) Finish(null);
        else if (Machine.GetBeat(Module) == 0) Help();
        else LookWith();
    }

    protected abstract void LookWith();
}

/// <summary>
/// The green ball chooses the beat of a machine: the player puts it on the ring, then moves it to another beat.
/// </summary>
public class BeatGame : ModuleGame
{
    private int _firstBeat;
    private bool _isAsked;
    private bool _isMoved;

    public override string Id => "beat";
    protected override BeatModule Module => BeatModule.Pearl;
    protected override BallEntity FindGuest(Vector2 place) => FindBall<GreenBallBehavior>(place);

    // It throws a ball on each strike, and needs nothing else: the new beat is easy to see
    protected override bool CanTeachOn(BeatMachine machine) => machine is RedMaterialisatorMachine;

    protected override void OnStart()
    {
        base.OnStart();
        OnPlaced();
    }

    protected override void OnPlaced()
    {
        _firstBeat = 0;
        _isAsked = false;
        _isMoved = false;
    }

    protected override void LookWith()
    {
        int beat = Machine.PearlBeat;
        if (_firstBeat == 0) _firstBeat = beat;
        if (beat != _firstBeat) _isMoved = true;
        if (!HasStruck()) return;

        // He saw it strike on a beat, then on the other one
        if (_isMoved) Finish("win", Machine);
        else if (!_isAsked)
        {
            _isAsked = true;
            Say("move", Machine);
        }
    }
}

/// <summary>
/// The blue ball makes a machine wait, longer after each click.
/// </summary>
public class WaitGame : ModuleGame
{
    private int _firstMeasures;
    private bool _isAsked;

    public override string Id => "wait";
    public override float Patience => 240f;
    protected override BeatModule Module => BeatModule.Timer;
    protected override BallEntity FindGuest(Vector2 place) => FindBall<BlueBallBehavior>(place);

    protected override void OnStart()
    {
        base.OnStart();
        OnPlaced();
    }

    protected override void OnPlaced()
    {
        _firstMeasures = 0;
        _isAsked = false;
    }

    protected override void LookWith()
    {
        if (_firstMeasures == 0) _firstMeasures = Machine.TimerMeasures;
        if (Machine.TimerMeasures != _firstMeasures) Finish("win", Machine);
        else if (HasStruck() && !_isAsked)
        {
            _isAsked = true;
            Say("short", Machine);
        }
    }
}

/// <summary>
/// The fire ball gives one more strike to a machine, and burns everything else.
/// </summary>
public class FireGame : ModuleGame
{
    private const float BreathlessTime = 3f;
    private const float LongestWait = 25f;

    private float _lastStrike;
    private float _placeTime;
    private float _darkTime;
    private bool _isBurned;

    public override string Id => "fire";
    protected override BeatModule Module => BeatModule.Fire;
    protected override BallEntity FindGuest(Vector2 place) => FindBall<FireBallBehavior>(place);

    protected override void OnStart()
    {
        base.OnStart();
        _isBurned = false;
        OnPlaced();
    }

    protected override void OnPlaced()
    {
        _lastStrike = Mathf.NegativeInfinity;
        _placeTime = Time.time;
        _darkTime = 0f;
    }

    public override void Look()
    {
        if (!_isBurned && Machine != null && Machine.TryGetComponent(out MachineBurns _))
        {
            _isBurned = true;
            Say("burn", Machine);
        }
        base.Look();
    }

    protected override void LookWith()
    {
        // Two strikes in less than a measure
        if (HasStruck())
        {
            float measure = PowerTickManager.Instance.BeatDuration * PowerTickManager.BeatsPerMeasure;
            if (Time.time - _lastStrike < measure * 0.9f)
            {
                Finish(_isBurned ? "win.burned" : "win", Machine);
                return;
            }
            _lastStrike = Time.time;
        }

        _darkTime = Machine.IsPowered ? 0f : _darkTime + Time.deltaTime;
        if (_darkTime > BreathlessTime || Time.time - _placeTime > LongestWait) Finish("breathless", Machine);
    }
}
