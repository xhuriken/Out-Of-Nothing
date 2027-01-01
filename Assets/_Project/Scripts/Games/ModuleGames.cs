using UnityEngine;

/// <summary>
/// A game about a ball that the player puts on the ring of one of his machines.
/// </summary>
public abstract class ModuleGame : NothingGame
{
    private const float HintTime = 7f;
    private const float HintPause = 20f;
    private const int Hints = 3;
    private const int Sides = 8;
    private const float GuestGap = 1.7f;
    private const float GuestRoom = 0.7f;

    private float _nextHint;
    private int _hints;
    private float _lastBeats;

    protected abstract BeatModule Module { get; }

    protected BeatMachine Machine { get; private set; }

    public override float Patience => 180f;

    /// <summary>
    /// Where the guest waits, next to the machine.
    /// </summary>
    public Vector2 GuestPlace { get; private set; }

    /// <summary>
    /// False for a ball that must not cross the factory alone.
    /// </summary>
    public virtual bool BringsGuest => true;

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
        return Guest != null && (!BringsGuest || FindPlace());
    }

    /// <summary>
    /// Finds a free place next to the machine, on the side of the ball first.
    /// </summary>
    private bool FindPlace()
    {
        Vector2 center = Machine.transform.position;
        Vector2 way = ((Vector2)Guest.transform.position - center).normalized;
        for (int i = 0; i < Sides; i++)
        {
            // From the best side, one step on the left, one on the right...
            float angle = (i + 1) / 2 * (i % 2 == 0 ? 1f : -1f) * 360f / Sides;
            Vector2 place = center + (Vector2)(Quaternion.Euler(0f, 0f, angle) * way) * (Machine.PhysicalRadius + GuestGap);
            if (GameZone.Instance != null && (Vector2)GameZone.Instance.Clamp(place, GuestRoom) != place) continue;
            if (Vector2.Distance(place, HolePlace) < Hole.Room.Limit + GuestRoom || Physics2D.OverlapCircle(place, GuestRoom, LayerMask.GetMask("Machine")) != null) continue;

            GuestPlace = place;
            return true;
        }
        return false;
    }

    protected override void OnStart()
    {
        _nextHint = Time.time + HintTime;
        _hints = 0;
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
    /// Gives the key of the modules as long as the ball is not on the ring.
    /// </summary>
    protected void Help()
    {
        if (_hints >= Hints || Time.time < _nextHint || GameInputManager.HandlesModules || !IsThere(Machine)) return;

        _hints++;
        _nextHint = Time.time + HintPause;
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
        else if (Machine.GetBeat(Module) == 0) LookWithout();
        else LookWith();
    }

    protected virtual void LookWithout() => Help();

    protected abstract void LookWith();
}

/// <summary>
/// The green ball chooses the beat of a machine. Nothing hums on one, and wants the machine with it.
/// </summary>
public class BeatGame : ModuleGame
{
    private const float HumWave = 0.7f;
    private static readonly Color HumColor = new Color(0.72f, 0.66f, 1f);

    private long _lastBeat;
    private int _hum;
    private int _strikes;
    private int _wrongBeat;

    public override string Id => "beat";
    protected override BeatModule Module => BeatModule.Pearl;
    protected override BallEntity FindGuest(Vector2 place) => FindBall<GreenBallBehavior>(place);

    // It throws a ball on each strike, and needs nothing else: the new beat is easy to see
    protected override bool CanTeachOn(BeatMachine machine) => machine is RedMaterialisatorMachine;

    protected override void OnStart()
    {
        base.OnStart();
        _hum = Machine.PlayedBeat == 3 || Machine.FireBeat == 3 ? 2 : 3;
        _strikes = 0;
        _wrongBeat = 0;
    }

    protected override void OnPlaced() => _strikes = 0;

    public override void Look()
    {
        long beat = (long)PowerTickManager.Instance.BeatTime;
        if (beat != _lastBeat && PowerTickManager.GetBeatInMeasure(beat) == _hum)
        {
            Hole.Flash();
            Shockwaves.Emit(HolePlace, HumWave, HumColor);
        }
        _lastBeat = beat;
        base.Look();
    }

    protected override void LookWith()
    {
        if (HasStruck()) _strikes++;
        if (_strikes == 0) return;

        int beat = Machine.PearlBeat;
        if (beat == _hum)
        {
            if (_strikes > 1) Finish("win");
        }
        else if (beat != _wrongBeat)
        {
            _wrongBeat = beat;
            _strikes = 0;
            Say(beat < _hum ? "early" : "late");
        }
    }
}

/// <summary>
/// The blue ball makes a machine wait, longer after each click. Nothing holds its breath until the strike.
/// </summary>
public class WaitGame : ModuleGame
{
    private const float BreathDuration = 6f;
    private const int LongMeasures = 4;

    private float _breath;
    private bool _isShort;
    private bool _wasPlaced;

    public override string Id => "wait";
    public override float Patience => 240f;
    protected override BeatModule Module => BeatModule.Timer;
    protected override BallEntity FindGuest(Vector2 place) => FindBall<BlueBallBehavior>(place);

    protected override void OnStart()
    {
        base.OnStart();
        _breath = 0f;
        _isShort = false;
        _wasPlaced = false;
    }

    public override void OnEnd()
    {
        base.OnEnd();
        if (Hole != null) Hole.Room.Breath = 0f;
    }

    protected override void LookWithout()
    {
        if (_wasPlaced) Finish("cheat");
        else Help();
    }

    protected override void LookWith()
    {
        _wasPlaced = true;
        _breath = Mathf.MoveTowards(_breath, 1f, Time.deltaTime / BreathDuration);
        Hole.Room.Breath = Mathf.SmoothStep(0f, 1f, _breath);
        if (!HasStruck()) return;

        _breath = 0f;
        if (Machine.TimerMeasures >= LongMeasures) Finish("win");
        else if (!_isShort)
        {
            _isShort = true;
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
    public override bool BringsGuest => false;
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
