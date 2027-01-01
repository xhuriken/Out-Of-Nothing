using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A game about a machine that the player has just made for the first time.
/// </summary>
public abstract class MachineGame<T> : NothingGame where T : MachineEntity
{
    protected T Machine { get; private set; }

    public override bool IsReady()
    {
        Target = Machine = Games.FindMachine<T>(CanPlayWith);
        return Machine != null;
    }

    protected virtual bool CanPlayWith(T machine) => true;

    /// <summary>
    /// Counts the machines that the current of a network reaches, without the generators and the batteries.
    /// </summary>
    protected int CountFed(EnergyNetwork network, bool onlyPowered = false)
    {
        if (network == null) return 0;

        int count = 0;
        foreach (MachineEntity machine in Games.Machines)
        {
            if (IsThere(machine) && machine is IEnergyConsumer && !(machine is IEnergyProducer) && machine.CurrentNetwork == network && (!onlyPowered || machine.IsPowered)) count++;
        }
        return count;
    }
}

/// <summary>
/// A bumper throws the balls the way its arrow points: the first ball that comes without the hand.
/// </summary>
public class BumperGame : MachineGame<BumperMachine>
{
    private const float FlightTime = 5f;
    private const float AnswerPause = 9f;
    private const float WrongAim = 0.5f;

    private readonly Dictionary<BallEntity, float> _pushed = new Dictionary<BallEntity, float>();
    private float _nextAnswer;
    private int _wrongs;

    public override string Id => "bumper";
    public override string Thing => "Bumper";
    public override float Patience => 180f;

    protected override void OnStart()
    {
        _pushed.Clear();
        _nextAnswer = 0f;
        _wrongs = 0;
        BumperMachine.Pushed += OnPushed;
    }

    public override void OnEnd() => BumperMachine.Pushed -= OnPushed;

    private void OnPushed(BumperMachine bumper, BallEntity ball)
    {
        _pushed[ball] = Time.time;
        Vector2 way = HolePlace - (Vector2)bumper.transform.position;
        if (Vector2.Dot(bumper.PushDirection.normalized, way.normalized) > WrongAim || Time.time < _nextAnswer) return;

        _nextAnswer = Time.time + AnswerPause;
        if (_wrongs++ == 0) Say("wrong");
        else Say("turn", bumper);
    }

    public override void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        foreach (IDraggable thing in things)
        {
            if (thing is BallEntity ball) _pushed.Remove(ball);
        }
    }

    public override void OnEaten(BallEntity ball, bool isThrown)
    {
        if (_pushed.TryGetValue(ball, out float time) && Time.time - time < FlightTime) Finish("win");
        else if (ball.IsFromHand && Time.time >= _nextAnswer)
        {
            _nextAnswer = Time.time + AnswerPause;
            Say("cheat");
        }
    }
}

/// <summary>
/// The yellow balls are cables: one generator can feed several machines.
/// </summary>
public class GeneratorGame : MachineGame<GeneratorMachine>
{
    private const float HintTime = 60f;

    private bool _isHelped;

    public override string Id => "generator";
    public override string Thing => "GeneratorMachine";
    public override float Patience => 300f;

    protected override bool CanPlayWith(GeneratorMachine machine) => CountFed(machine.CurrentNetwork) < 2;

    protected override void OnStart() => _isHelped = false;

    public override void Look()
    {
        foreach (MachineEntity machine in Games.Machines)
        {
            if (!(machine is GeneratorMachine { IsOn: true } generator) || !IsThere(generator) || CountFed(generator.CurrentNetwork, true) < 2) continue;

            Finish("win", generator);
            return;
        }
        if (_isHelped || Since < HintTime) return;

        // The one that is still without current
        MachineEntity dark = Games.FindMachine<MachineEntity>(machine => machine is IEnergyConsumer && !(machine is IEnergyProducer) && !machine.IsPowered);
        if (dark == null) return;

        _isHelped = true;
        Say("hint", dark);
    }
}

/// <summary>
/// The machine that makes red balls meets the one that makes them blue, in a dream: the ghosts show the way of a ball before the factory runs.
/// </summary>
public class TripGame : MachineGame<BlueOscillator>
{
    private const float ReadTime = 6f;
    private const float HintTime = 75f;

    private RedMaterialisatorMachine _red;
    private float _onTime;
    private bool _isAsked;
    private bool _isHelped;

    public override string Id => "trip";
    public override string Thing => "BlueMachine";
    public override float Patience => 300f;

    protected override bool CanPlayWith(BlueOscillator machine)
    {
        _red = Games.FindMachine<RedMaterialisatorMachine>(red => true);
        return _red != null;
    }

    protected override void OnStart()
    {
        _onTime = Mathf.Infinity;
        _isAsked = false;
        _isHelped = false;
    }

    public override void Look()
    {
        if (!GhostBalls.IsOn) return;
        if (float.IsInfinity(_onTime))
        {
            _onTime = Time.time;
            Say("on", _red);
            return;
        }
        if (Time.time - _onTime < ReadTime) return;

        foreach (GhostTrip trip in GhostBalls.Trips)
        {
            if (!trip.IsEaten || !(trip.Source is RedMaterialisatorMachine)) continue;
            foreach (MachineEntity machine in trip.Machines)
            {
                if (!(machine is BlueOscillator)) continue;

                Finish("win");
                return;
            }
        }
        if (!_isAsked)
        {
            _isAsked = true;
            Say("aim");
        }
        else if (!_isHelped && Time.time - _onTime > HintTime)
        {
            _isHelped = true;
            Say("hint", Machine);
        }
    }
}

/// <summary>
/// A Clicker does one click at a time, never tired.
/// </summary>
public class ClickerGame : MachineGame<ClickerMachine>
{
    private const int HandClicks = 10;
    private const int MachineClicks = 4;

    private int _hand;
    private int _machine;

    public override string Id => "clicker";
    public override string Thing => "ClickMachine";

    protected override bool CanPlayWith(ClickerMachine machine) => machine.IsPowered;

    protected override void OnStart()
    {
        _hand = 0;
        _machine = 0;
        ClickerMachine.Struck += OnStruck;
    }

    public override void OnEnd() => ClickerMachine.Struck -= OnStruck;

    private void OnStruck()
    {
        if (++_machine >= MachineClicks) Finish("lost", IsThere(Machine) ? Machine : null);
    }

    public override void OnClicked(BallEntity ball)
    {
        if (++_hand >= HandClicks) Finish("win");
    }
}

/// <summary>
/// The Multi Selector takes several things at once.
/// </summary>
public class SelectorGame : MachineGame<MultiSelectorMachine>
{
    private const int Balls = 5;
    private const float ThrowSpeed = 5f;
    private const float AnswerPause = 6f;

    private float _nextAnswer;

    public override string Id => "selector";
    public override string Thing => "MultiSelectorMachine";
    public override float Patience => 150f;

    public override bool IsReady() => base.IsReady() && BallSystem.Balls.Count > Balls;

    protected override void OnStart() => _nextAnswer = 0f;

    public override void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        int balls = 0;
        foreach (IDraggable thing in things)
        {
            if (thing is BallEntity) balls++;
        }

        if (balls >= Balls && speed > ThrowSpeed) Finish("win", number: balls);
        else if (balls > 0 && Time.time > _nextAnswer)
        {
            _nextAnswer = Time.time + AnswerPause;
            if (balls >= Balls) Say("slow");
            else Say(balls == 1 ? "one" : "few", number: balls);
        }
    }
}

/// <summary>
/// A battery keeps sparks for later, and a click turns a generator off.
/// </summary>
public class BatteryGame : MachineGame<BatteryMachine>
{
    // A machine forgets its last spark after two measures
    private const float NightDuration = 7f;
    private const float FullEnough = 0.5f;

    private float _offTime;

    public override string Id => "battery";
    public override string Thing => "SmallBatteryMachine";
    public override float Patience => 150f;

    protected override bool CanPlayWith(BatteryMachine machine)
    {
        return machine.Charge >= FullEnough && machine.CurrentNetwork != null && machine.CurrentNetwork.HasGenerators && CountFed(machine.CurrentNetwork) > 0;
    }

    protected override void OnStart() => _offTime = Mathf.Infinity;

    public override void Look()
    {
        if (!IsThere(Machine))
        {
            Finish(null);
            return;
        }

        bool isOff = Machine.CurrentNetwork != null && !Machine.CurrentNetwork.HasGenerators;
        if (!isOff) _offTime = Mathf.Infinity;
        else if (float.IsInfinity(_offTime)) _offTime = Time.time;
        if (!isOff || Time.time - _offTime < NightDuration) return;

        if (CountFed(Machine.CurrentNetwork, true) > 0) Finish("win", Machine);
        else Finish("lost");
    }
}

/// <summary>
/// A pinball is better with several balls at once.
/// </summary>
public class PinballGame : MachineGame<PinballCore>
{
    private int _most;

    public override string Id => "pinball";
    public override string Thing => "PinballCoreMachine";
    public override float Patience => 180f;

    protected override void OnStart() => _most = 0;

    public override void Look()
    {
        if (!IsThere(Machine))
        {
            Finish(null);
            return;
        }

        _most = Mathf.Max(_most, Machine.BallsInPlay);
        if (Machine.BallsInPlay >= 2) Finish("win");
        else if (_most > 0 && Machine.BallsInPlay == 0) Finish("lost");
    }
}
