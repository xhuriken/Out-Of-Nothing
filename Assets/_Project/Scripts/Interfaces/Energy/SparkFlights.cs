using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The sparks on their way. A spark takes the same time to arrive whatever the length of the line.
/// </summary>
public sealed class SparkFlights
{
    /// <summary>One spark between two nodes.</summary>
    public readonly struct Spark
    {
        /// <summary>Node that sent it.</summary>
        public readonly IEnergyProducer Source;

        /// <summary>Node that will receive it.</summary>
        public readonly IEnergyConsumer Target;

        /// <summary>Tick on which it arrives.</summary>
        public readonly long ArrivalTick;

        /// <summary>Creates a spark that leaves now.</summary>
        public Spark(IEnergyProducer source, IEnergyConsumer target, long arrivalTick)
        {
            Source = source;
            Target = target;
            ArrivalTick = arrivalTick;
        }
    }

    private readonly List<Spark> _sparks = new List<Spark>();
    private long _turn;

    /// <summary>Number of sparks on their way.</summary>
    public int Count => _sparks.Count;

    /// <summary>Returns a spark by its index. The last ones to leave are at the end.</summary>
    public Spark this[int index] => _sparks[index];

    /// <summary>
    /// Takes a spark from a node and sends it to another one.
    /// </summary>
    public void Send(IEnergyProducer source, IEnergyConsumer target, long tick)
    {
        source.GiveSpark();
        target.Port.Pending += EnergyNetwork.SparkEnergy;
        target.Port.LastTurn = ++_turn;
        _sparks.Add(new Spark(source, target, tick + EnergyNetwork.FlightTicks));
    }

    /// <summary>
    /// Gives their energy to the targets of the sparks that arrive on this tick.
    /// </summary>
    public void Land(long tick)
    {
        int kept = 0;
        for (int i = 0; i < _sparks.Count; i++)
        {
            Spark spark = _sparks[i];
            if (spark.ArrivalTick > tick)
            {
                _sparks[kept++] = spark;
                continue;
            }

            IEnergyConsumer target = spark.Target;
            target.Port.Pending = Mathf.Max(0f, target.Port.Pending - EnergyNetwork.SparkEnergy);
            target.Port.ArrivalBeat = (double)tick / PowerTickManager.TicksPerBeat;
            target.CurrentEnergy = Mathf.Min(target.CurrentEnergy + EnergyNetwork.SparkEnergy, target.MaxStorage);
        }
        _sparks.RemoveRange(kept, _sparks.Count - kept);
    }

    /// <summary>
    /// Loses the sparks on their way to a node that leaves the grid.
    /// </summary>
    public void Forget(IEnergyNode node)
    {
        node.Port.Pending = 0f;
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(_sparks[i].Target, node)) _sparks.RemoveAt(i);
        }
    }
}
