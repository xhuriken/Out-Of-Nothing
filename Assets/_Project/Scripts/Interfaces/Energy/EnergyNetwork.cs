using System.Collections.Generic;

/// <summary>
/// Represents a group of connected energy nodes, and decides where each spark goes.
/// A spark goes to the machine that is the nearest to a generator and still has room. At the same distance, each one has its turn.
/// The sparks no machine wants fill the cables. They keep them as long as the generators can feed every machine in time.
/// </summary>
public class EnergyNetwork
{
    /// <summary>
    /// Energy of one spark. The storages and the prices are multiples of it.
    /// </summary>
    public const float SparkEnergy = 4f;

    /// <summary>
    /// Ticks a spark takes to arrive.
    /// </summary>
    public const int FlightTicks = 2;

    /// <summary>
    /// Smaller amounts of energy are rounding errors.
    /// </summary>
    public const float Tolerance = 0.0001f;

    /// <summary>
    /// A node that takes sparks, and its number of links to the nearest generator.
    /// </summary>
    private readonly struct Taker
    {
        public readonly IEnergyConsumer Node;
        public readonly int Distance;

        public Taker(IEnergyConsumer node, int distance)
        {
            Node = node;
            Distance = distance;
        }
    }

    private readonly List<IEnergyProducer> _generators = new List<IEnergyProducer>();
    private readonly List<IEnergyStorage> _cables = new List<IEnergyStorage>();
    private readonly List<Taker> _storages = new List<Taker>(); // The same nodes as the cables, as takers
    private readonly List<Taker> _machines = new List<Taker>();

    /// <summary>
    /// True if a generator of the network is on.
    /// </summary>
    public bool HasGenerators => _generators.Exists(generator => generator.HasSpark);

    /// <summary>
    /// True if the machines that work ask for more than what the generators make in a measure.
    /// </summary>
    public bool IsShort { get; private set; }

    /// <summary>
    /// True if the network has a generator that is on, or a cable with a spark: a machine linked to it can receive energy.
    /// </summary>
    public bool HasProducers
    {
        get
        {
            foreach (IEnergyProducer generator in _generators)
            {
                if (generator.HasSpark) return true;
            }
            foreach (IEnergyStorage cable in _cables)
            {
                if (cable.HasSpark) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Adds a node to the network. Nodes must come in order, from the nearest to a generator to the farthest.
    /// </summary>
    /// <param name="distance">Number of links to the nearest generator.</param>
    public void AddNode(IEnergyNode node, int distance)
    {
        node.CurrentNetwork = this;
        if (node is IEnergyStorage cable)
        {
            _cables.Add(cable);
            _storages.Add(new Taker(cable, distance));
        }
        else if (node is IEnergyProducer generator) _generators.Add(generator);
        else if (node is IEnergyConsumer machine) _machines.Add(new Taker(machine, distance));
    }

    /// <summary>
    /// Removes all the nodes, so that the network can be filled again.
    /// </summary>
    public void Clear()
    {
        _generators.Clear();
        _cables.Clear();
        _storages.Clear();
        _machines.Clear();
    }

    /// <summary>
    /// Sends the sparks of this beat: first the generators, then the batteries, then one yellow ball.
    /// They all leave on the beat, so that a strong generator feeds a machine in time like several small ones.
    /// </summary>
    public void Launch(long tick, SparkFlights flights)
    {
        if (tick % PowerTickManager.TicksPerBeat != 0) return;

        IsShort = FindMissing() > Tolerance;

        foreach (IEnergyProducer generator in _generators)
        {
            for (int i = 0; i < generator.SparksPerBeat && generator.HasSpark; i++)
            {
                // When nobody wants its spark, the generator keeps it
                IEnergyConsumer target = FindTarget(_machines) ?? FindTarget(_storages);
                if (target == null) return;

                flights.Send(generator, target, tick);
            }
        }

        // The cables only bring what the generators cannot. The farthest ones empty first: the energy comes back to them last
        bool hasSharedSpark = true;
        for (int i = _cables.Count - 1; i >= 0; i--)
        {
            IEnergyStorage cable = _cables[i];
            if (!cable.GivesAlone && !hasSharedSpark || !cable.HasSpark) continue;

            IEnergyConsumer machine = FindLateMachine();
            if (machine == null) return;

            flights.Send(cable, machine, tick);
            if (!cable.GivesAlone) hasSharedSpark = false;
        }
    }

    /// <summary>
    /// Energy that the working machines need in a measure, without the one that the generators make.
    /// </summary>
    private float FindMissing()
    {
        float missing = 0f;
        foreach (Taker taker in _machines)
        {
            if (taker.Node.AcceptsSparks && taker.Node.IsUsingEnergy) missing += taker.Node.GetNeed(PowerTickManager.BeatsPerMeasure);
        }
        foreach (IEnergyProducer generator in _generators)
        {
            if (generator.HasSpark) missing -= generator.SparksPerBeat * SparkEnergy * PowerTickManager.BeatsPerMeasure;
        }
        return missing;
    }

    /// <summary>
    /// Finds the nearest machine that the generators cannot feed in time: their sparks of this beat have already left.
    /// At the same distance, it is the one that has waited the longest. Null if the generators are enough for everyone.
    /// </summary>
    private IEnergyConsumer FindLateMachine()
    {
        float energyPerBeat = 0f;
        foreach (IEnergyProducer generator in _generators)
        {
            if (generator.HasSpark) energyPerBeat += generator.SparksPerBeat * SparkEnergy;
        }

        for (int beats = 1; beats <= PowerTickManager.BeatsPerMeasure; beats++)
        {
            // The nearer machines fill up first, even when they are not in a hurry
            float served = 0f;
            IEnergyConsumer late = null;
            int distance = 0;
            foreach (Taker taker in _machines)
            {
                if (late != null && taker.Distance > distance) break;
                if (!HasRoom(taker.Node)) continue;

                float energy = taker.Node.CurrentEnergy + taker.Node.Port.Pending;
                float missing = taker.Node.GetNeed(beats) - energy;
                bool isLate = missing > Tolerance && served + missing > energyPerBeat * (beats - 1) + Tolerance;
                served += taker.Node.MaxStorage - energy;
                if (!isLate || late != null && taker.Node.Port.LastTurn >= late.Port.LastTurn) continue;

                late = taker.Node;
                distance = taker.Distance;
            }
            if (late != null) return late;
        }
        return null;
    }

    private static bool HasRoom(IEnergyConsumer node)
    {
        return node.AcceptsSparks && node.CurrentEnergy + node.Port.Pending + SparkEnergy <= node.MaxStorage + Tolerance;
    }

    /// <summary>
    /// Finds the nearest node with room for a spark. At the same distance, it is the one that has waited the longest. Null if there is none.
    /// </summary>
    private static IEnergyConsumer FindTarget(List<Taker> takers)
    {
        IEnergyConsumer target = null;
        int distance = 0;
        foreach (Taker taker in takers)
        {
            if (target != null && taker.Distance > distance) break;
            if (!HasRoom(taker.Node) || target != null && taker.Node.Port.LastTurn >= target.Port.LastTurn) continue;

            target = taker.Node;
            distance = taker.Distance;
        }
        return target;
    }
}
