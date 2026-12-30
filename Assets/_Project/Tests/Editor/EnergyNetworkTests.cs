using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Checks where one network sends its sparks, tick after tick, and how often its machines strike.
/// </summary>
public class EnergyNetworkTests
{
    private const int TicksPerMeasure = PowerTickManager.TicksPerBeat * PowerTickManager.BeatsPerMeasure;

    /// <summary>A node without any scene object.</summary>
    private abstract class FakeNode : IEnergyNode
    {
        public int Distance;

        public Vector2 Position => Vector2.zero;
        public float ConnectionRadius => 3f;
        public float PhysicalRadius => 1f;
        public EnergyNetwork CurrentNetwork { get; set; }
        public SparkPort Port { get; } = new SparkPort();
        public float MaxStorage { get; set; }
        public float CurrentEnergy { get; set; }
        public bool IsBeingDragged => false;
        public bool AcceptsSparks => true;
        public float ConsumptionPerAction => MaxStorage;
    }

    private class FakeGenerator : FakeNode, IEnergyProducer
    {
        public bool IsOn = true;
        public int Given;

        public int SparksPerBeat { get; set; } = 1;
        public bool HasSpark => IsOn;
        public void GiveSpark() => Given++;
    }

    private class FakeCable : FakeNode, IEnergyStorage
    {
        public bool GivesAlone { get; set; }
    }

    /// <summary>
    /// A machine that follows the beat, with the rules of BeatMachine.
    /// </summary>
    private class FakeMachine : FakeNode, IEnergyConsumer
    {
        public readonly List<long> Strikes = new List<long>();
        public float Price;
        public int Green;
        public int Fire;
        public int WindUpBeats = 1;
        public bool HasBall = true;
        private long _strikeBeat = -1;
        private long _tick;

        public void Strike(long tick)
        {
            _tick = tick;
            if (tick != _strikeBeat * PowerTickManager.TicksPerBeat) return;

            Strikes.Add(_strikeBeat);
            _strikeBeat = -1;
            CurrentEnergy -= Price;
            Assert.That(CurrentEnergy, Is.GreaterThanOrEqualTo(0f), "it strikes without its energy");
        }

        public void Arm(long tick)
        {
            if (_strikeBeat >= 0 || !HasBall) return;

            long next = tick / PowerTickManager.TicksPerBeat + 1;
            while (!PlaysOn(PowerTickManager.GetBeatInMeasure(next))) next++;

            long left = next * PowerTickManager.TicksPerBeat - tick;
            int windUp = WindUpBeats * PowerTickManager.TicksPerBeat;
            if (left <= windUp && left >= windUp / 2 && CurrentEnergy + Port.Pending >= Price) _strikeBeat = next;
        }

        public float GetNeed(int beats)
        {
            long beat = _tick / PowerTickManager.TicksPerBeat;
            return Price * Enumerable.Range(1, beats).Count(i => PlaysOn(PowerTickManager.GetBeatInMeasure(beat + i)));
        }

        private bool PlaysOn(int beat) => beat == Mathf.Max(1, Green) || beat == Fire;
    }

    /// <summary>
    /// One network, with the four phases of a tick.
    /// </summary>
    private class Grid
    {
        public readonly SparkFlights Flights = new SparkFlights();
        private readonly EnergyNetwork _network = new EnergyNetwork();
        private readonly FakeMachine[] _machines;
        private long _tick = -1;

        public Grid(params FakeNode[] nodes)
        {
            foreach (FakeNode node in nodes.OrderBy(node => node.Distance)) _network.AddNode(node, node.Distance);
            _machines = nodes.OfType<FakeMachine>().ToArray();
        }

        public void Step(int ticks = 1)
        {
            for (int i = 0; i < ticks; i++)
            {
                _tick++;
                Flights.Land(_tick);
                foreach (FakeMachine machine in _machines) machine.Strike(_tick);
                _network.Launch(_tick, Flights);
                foreach (FakeMachine machine in _machines) machine.Arm(_tick);
            }
        }
    }

    #region Strikes in a measure

    private static FakeMachine Red(int distance, int green = 0, int fire = 0, bool hasBall = true) => Machine(2, distance, green, fire, hasBall);

    private static FakeMachine Blue(int distance, int green = 0, int fire = 0, bool hasBall = true) => Machine(4, distance, green, fire, hasBall);

    private static FakeMachine Centrifuge(int distance)
    {
        FakeMachine machine = Machine(8, distance);
        machine.WindUpBeats = 2;
        return machine;
    }

    private static FakeMachine Machine(int sparks, int distance, int green = 0, int fire = 0, bool hasBall = true)
    {
        float price = sparks * EnergyNetwork.SparkEnergy;
        return new FakeMachine { Price = price, MaxStorage = fire > 0 ? 2f * price : price, Distance = distance, Green = green, Fire = fire, HasBall = hasBall };
    }

    private static IEnumerable<TestCaseData> Factories()
    {
        yield return Factory("2 reds in a line", 1, () => new[] { Red(1), Red(2) }, 1f, 1f);
        yield return Factory("3 reds in a line", 1, () => new[] { Red(1), Red(2), Red(3) }, 1f, 1f, 0f);
        yield return Factory("3 reds in a line, 2 generators", 2, () => new[] { Red(1), Red(2), Red(3) }, 1f, 1f, 1f);
        yield return Factory("1 blue", 1, () => new[] { Blue(1) }, 1f);
        yield return Factory("1 centrifuge", 1, () => new[] { Centrifuge(1) }, 0.5f);
        yield return Factory("blue then red", 1, () => new[] { Blue(1), Red(2) }, 1f, 0f);
        yield return Factory("red then blue", 1, () => new[] { Red(1), Blue(2) }, 1f, 0.5f);
        yield return Factory("2 blues side by side", 1, () => new[] { Blue(1), Blue(1) }, 0.5f, 0.5f);
        yield return Factory("red and blue side by side", 1, () => new[] { Red(1), Blue(1) }, 1f, 0.5f);
        yield return Factory("red and centrifuge side by side", 1, () => new[] { Red(1), Centrifuge(1) }, 1f, 0.25f);
        yield return Factory("2 reds side by side, then blue", 1, () => new[] { Red(1), Red(1), Blue(2) }, 1f, 1f, 0f);
        yield return Factory("2 reds, greens on 1 and 3", 1, () => new[] { Red(1, green: 1), Red(2, green: 3) }, 1f, 1f);
        yield return Factory("red with green 1 and fire 3", 1, () => new[] { Red(1, green: 1, fire: 3) }, 2f);
        yield return Factory("red with green 1 and fire 2", 1, () => new[] { Red(1, green: 1, fire: 2) }, 2f);
        yield return Factory("blue with green 1 and fire 3", 1, () => new[] { Blue(1, green: 1, fire: 3) }, 1f);
        yield return Factory("blue with green 1 and fire 3, 2 generators", 2, () => new[] { Blue(1, green: 1, fire: 3) }, 2f);
        yield return Factory("blue without a ball, then red", 1, () => new[] { Blue(1, hasBall: false), Red(2) }, 0f, 1f);
        yield return Factory("factory, 3 generators", 3, () => new[] { Red(1), Red(2), Blue(3), Centrifuge(4) }, 1f, 1f, 1f, 0.5f);
        yield return Factory("factory, 4 generators", 4, () => new[] { Red(1), Red(2), Blue(3), Centrifuge(4) }, 1f, 1f, 1f, 1f);
    }

    // The cases live as long as the editor: the machines are new for each run
    private static TestCaseData Factory(string name, int generators, Func<FakeMachine[]> machines, params float[] strikes)
    {
        return new TestCaseData(generators, machines, strikes).SetName("Factory: " + name);
    }

    [TestCaseSource(nameof(Factories))]
    public void MachinesStrikeAsOftenAsPlanned(int generators, Delegate machines, float[] strikes)
    {
        const int Measures = 32;
        FakeMachine[] factory = ((Func<FakeMachine[]>)machines)();
        Grid grid = new Grid(Enumerable.Range(0, generators).Select(_ => new FakeGenerator()).Concat<FakeNode>(factory).ToArray());
        grid.Step(8 * TicksPerMeasure);
        foreach (FakeMachine machine in factory) machine.Strikes.Clear();

        grid.Step(Measures * TicksPerMeasure);
        Assert.That(factory.Select(machine => machine.Strikes.Count / (float)Measures), Is.EqualTo(strikes).Within(0.001f));
    }

    [Test]
    public void SideBySide_BluesStrikeTogether_AndGreensKeepTheirBeats()
    {
        FakeMachine[] blues = { Blue(1), Blue(1) };
        new Grid(new FakeGenerator(), blues[0], blues[1]).Step(20 * TicksPerMeasure);
        Assert.That(blues[0].Strikes, Is.EqualTo(blues[1].Strikes));

        FakeMachine[] reds = { Red(1, green: 1), Red(2, green: 3) };
        new Grid(new FakeGenerator(), reds[0], reds[1]).Step(20 * TicksPerMeasure);
        Assert.That(reds[0].Strikes.Select(PowerTickManager.GetBeatInMeasure), Is.All.EqualTo(1));
        Assert.That(reds[1].Strikes.Select(PowerTickManager.GetBeatInMeasure), Is.All.EqualTo(3));
    }

    #endregion

    #region Sparks

    [Test]
    public void EnergyIsNeitherCreatedNorLost()
    {
        var random = new System.Random(5);
        FakeGenerator[] generators = Enumerable.Range(0, 4).Select(i => new FakeGenerator { SparksPerBeat = 1 << i % 3 }).ToArray();
        FakeCable[] cables = Enumerable.Range(0, 30).Select(i => Cable(i % 9, i % 2)).Append(Battery(3, 8)).ToArray();
        FakeMachine[] machines = Enumerable.Range(0, 15).Select(i => Machine(2 << i % 3, 1 + i % 9)).ToArray();
        FakeNode[] keepers = cables.Concat<FakeNode>(machines).ToArray();
        Grid grid = new Grid(generators.Concat(keepers).ToArray());

        float start = keepers.Sum(node => node.CurrentEnergy);
        for (int tick = 0; tick < 2000; tick++)
        {
            // The generators come and go, so the network goes from too much energy to not enough
            if (tick % 100 == 0) foreach (FakeGenerator generator in generators) generator.IsOn = random.Next(2) == 0;
            grid.Step();

            float made = generators.Sum(generator => generator.Given) * EnergyNetwork.SparkEnergy;
            float spent = machines.Sum(machine => machine.Strikes.Count * machine.Price);
            float held = keepers.Sum(node => node.CurrentEnergy) + grid.Flights.Count * EnergyNetwork.SparkEnergy;
            Assert.That(held, Is.EqualTo(start + made - spent), $"tick {tick}");
            Assert.That(keepers.Sum(node => node.Port.Pending), Is.EqualTo(grid.Flights.Count * EnergyNetwork.SparkEnergy), $"tick {tick}");
            Assert.That(keepers.All(node => node.CurrentEnergy >= 0f && node.CurrentEnergy + node.Port.Pending <= node.MaxStorage), Is.True, $"tick {tick}");
        }
    }

    [Test]
    public void ASparkTakesTwoTicksToArrive()
    {
        FakeMachine machine = Blue(5);
        Grid grid = new Grid(new FakeGenerator(), machine);
        grid.Step(2);
        Assert.That(machine.CurrentEnergy, Is.EqualTo(0f));
        Assert.That(machine.Port.Pending, Is.EqualTo(EnergyNetwork.SparkEnergy));

        grid.Step();
        Assert.That(machine.CurrentEnergy, Is.EqualTo(EnergyNetwork.SparkEnergy));
        Assert.That(machine.Port.Pending, Is.EqualTo(0f));
        Assert.That(machine.Port.ArrivalBeat, Is.EqualTo(0.5d));
    }

    [Test]
    public void AGeneratorKeepsTheSparkNobodyWants()
    {
        FakeGenerator generator = new FakeGenerator();
        Grid grid = new Grid(generator, Cable(1, 0), Red(2, hasBall: false));
        grid.Step(10 * TicksPerMeasure);
        Assert.That(generator.Given, Is.EqualTo(3), "two for the machine, one for the yellow ball");
    }

    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(4, 1)]
    [TestCase(4, 4)]
    public void AStrongGeneratorIsWorthSeveralSmallOnes(int sparksPerBeat, int lines)
    {
        FakeGenerator strong = new FakeGenerator { SparksPerBeat = sparksPerBeat };
        FakeGenerator[] small = Enumerable.Range(0, sparksPerBeat).Select(_ => new FakeGenerator()).ToArray();

        // Up to four centrifuges, one farther than the other: they need all the sparks, in time for their long wind-up
        FakeMachine[] fedByStrong = Enumerable.Range(1, lines).Select(Centrifuge).ToArray();
        FakeMachine[] fedBySmall = Enumerable.Range(1, lines).Select(Centrifuge).ToArray();
        new Grid(fedByStrong.Prepend<FakeNode>(strong).ToArray()).Step(32 * TicksPerMeasure);
        new Grid(small.Concat<FakeNode>(fedBySmall).ToArray()).Step(32 * TicksPerMeasure);

        Assert.That(strong.Given, Is.EqualTo(small.Sum(generator => generator.Given)));
        for (int i = 0; i < lines; i++) Assert.That(fedByStrong[i].Strikes, Is.EqualTo(fedBySmall[i].Strikes));
    }

    [Test]
    public void AStrongGeneratorAtFullPowerMissesNoStrike()
    {
        FakeMachine[] machines = { Centrifuge(1), Centrifuge(2) };
        new Grid(new FakeGenerator { SparksPerBeat = 4 }, machines[0], machines[1]).Step(32 * TicksPerMeasure);
        Assert.That(machines.Select(machine => machine.Strikes.Count), Is.All.InRange(31, 32));

        FakeMachine alone = Centrifuge(1);
        new Grid(new FakeGenerator { SparksPerBeat = 2 }, alone).Step(32 * TicksPerMeasure);
        Assert.That(alone.Strikes.Count, Is.InRange(31, 32));
    }

    [Test]
    public void YellowBallsFillFromTheNearest_ThenGiveOneSparkPerBeatFromTheFarthest()
    {
        FakeGenerator generator = new FakeGenerator();
        FakeMachine machine = Blue(4, hasBall: false);
        machine.CurrentEnergy = machine.MaxStorage;
        FakeCable[] cables = { Cable(1, 0), Cable(2, 0), Cable(3, 0) };
        Grid grid = new Grid(generator, cables[0], cables[1], cables[2], machine);

        grid.Step(3);
        Assert.That(cables.Select(cable => cable.CurrentEnergy), Is.EqualTo(new[] { 4f, 0f, 0f }));
        grid.Step(8);
        Assert.That(cables.Select(cable => cable.CurrentEnergy), Is.EqualTo(new[] { 4f, 4f, 4f }));

        // The generator is gone and the machine empty
        generator.IsOn = false;
        machine.CurrentEnergy = 0f;
        grid.Step(4);
        Assert.That(cables.Select(cable => cable.CurrentEnergy), Is.EqualTo(new[] { 4f, 4f, 0f }));
        grid.Step(4);
        Assert.That(cables.Select(cable => cable.CurrentEnergy), Is.EqualTo(new[] { 4f, 0f, 0f }));
    }

    // The cases live as long as the editor: the machines are new for each run
    private static readonly Func<FakeMachine[]>[] _fedFactories =
    {
        () => new[] { Red(2) },
        () => new[] { Blue(2) },
        () => new[] { Red(2), Red(4) },
        () => new[] { Red(3), Red(3) },
        () => new[] { Red(2, green: 1), Red(4, green: 3) }
    };

    [Test]
    public void StoragesKeepTheirSparks_WhenTheGeneratorIsEnough([NUnit.Framework.Range(0, 4)] int factory)
    {
        FakeMachine[] machines = _fedFactories[factory]();
        FakeCable[] cables = { Cable(1, 1), Cable(2, 1), Cable(3, 1), Battery(1, 8) };
        Grid grid = new Grid(machines.Concat<FakeNode>(cables).Append(new FakeGenerator()).ToArray());

        // They can help the machines start
        grid.Step(4 * TicksPerMeasure);
        foreach (FakeMachine machine in machines) machine.Strikes.Clear();
        float[] kept = cables.Select(cable => cable.CurrentEnergy).ToArray();
        for (int tick = 0; tick < 16 * TicksPerMeasure; tick++)
        {
            grid.Step();
            Assert.That(cables.Select(cable => cable.CurrentEnergy), Is.EqualTo(kept), $"tick {tick}");
        }
        Assert.That(machines.Select(machine => machine.Strikes.Count), Is.All.EqualTo(16));
    }

    [Test]
    public void ABatteryBringsWhatTheGeneratorCannot()
    {
        // The generator makes 4 sparks in a measure, the machines want 6
        FakeMachine[] reds = { Red(2), Red(3), Red(4) };
        FakeCable battery = Battery(1, 32);
        Grid grid = new Grid(new FakeGenerator(), battery, reds[0], reds[1], reds[2]);
        grid.Step(4 * TicksPerMeasure);
        foreach (FakeMachine machine in reds) machine.Strikes.Clear();
        float start = battery.CurrentEnergy;

        grid.Step(8 * TicksPerMeasure);
        Assert.That(reds.Select(machine => machine.Strikes.Count), Is.All.EqualTo(8));
        Assert.That(start - battery.CurrentEnergy, Is.EqualTo(8 * 2 * EnergyNetwork.SparkEnergy));
    }

    [Test]
    public void ABatteryAlone_FeedsTheMachinesSideBySide_InTurn()
    {
        // Half of what they need: they slow down together, and none of them stops
        FakeMachine[] blues = { Blue(EnergyTopology.NoSource), Blue(EnergyTopology.NoSource) };
        new Grid(Battery(EnergyTopology.NoSource, 1000), blues[0], blues[1]).Step(33 * TicksPerMeasure);
        Assert.That(blues.Select(machine => machine.Strikes.Count), Is.All.EqualTo(16));
    }

    [Test]
    public void EachBatteryGivesItsOwnSpark()
    {
        FakeMachine machine = Machine(8, 3, hasBall: false);
        FakeCable[] batteries = { Battery(1, 8), Battery(2, 8) };
        Grid grid = new Grid(batteries[0], batteries[1], Cable(1, 1), Cable(1, 1), machine);

        // On a beat: one for each battery, and one for all the yellow balls
        grid.Step(3);
        Assert.That(machine.CurrentEnergy, Is.EqualTo(3f * EnergyNetwork.SparkEnergy));
        Assert.That(batteries.Select(battery => battery.CurrentEnergy), Is.All.EqualTo(7f * EnergyNetwork.SparkEnergy));
    }

    [Test]
    public void ANodeThatLeavesLosesItsSparks()
    {
        FakeMachine machine = Blue(1);
        Grid grid = new Grid(new FakeGenerator(), machine);
        grid.Step();
        grid.Flights.Forget(machine);
        Assert.That(grid.Flights.Count, Is.EqualTo(0));
        Assert.That(machine.Port.Pending, Is.EqualTo(0f));
    }

    [Test]
    public void OnlyAGeneratorOrAFullCablePowersANetwork()
    {
        EnergyNetwork network = new EnergyNetwork();
        FakeCable cable = Cable(EnergyTopology.NoSource, 0);
        network.AddNode(cable, EnergyTopology.NoSource);
        network.AddNode(Red(EnergyTopology.NoSource), EnergyTopology.NoSource);
        Assert.That(network.HasProducers, Is.False);

        cable.CurrentEnergy = EnergyNetwork.SparkEnergy;
        Assert.That(network.HasProducers, Is.True);

        cable.CurrentEnergy = 0f;
        network.AddNode(new FakeGenerator(), 0);
        Assert.That(network.HasProducers, Is.True);
    }

    private static FakeCable Cable(int distance, int sparks) => new FakeCable { Distance = distance, MaxStorage = EnergyNetwork.SparkEnergy, CurrentEnergy = sparks * EnergyNetwork.SparkEnergy };

    private static FakeCable Battery(int distance, int capacity) => Battery(distance, capacity, capacity);

    private static FakeCable Battery(int distance, int capacity, int sparks)
    {
        return new FakeCable { Distance = distance, MaxStorage = capacity * EnergyNetwork.SparkEnergy, CurrentEnergy = sparks * EnergyNetwork.SparkEnergy, GivesAlone = true };
    }

    #endregion
}
