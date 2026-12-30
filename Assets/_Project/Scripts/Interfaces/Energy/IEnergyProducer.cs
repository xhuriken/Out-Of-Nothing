/// <summary>
/// Contract for objects that send sparks (Generators).
/// </summary>
public interface IEnergyProducer : IEnergyNode
{
    /// <summary>Sparks that can leave on each beat.</summary>
    int SparksPerBeat { get; }

    /// <summary>True if a spark can leave now.</summary>
    bool HasSpark { get; }

    /// <summary>Called when a spark leaves the node.</summary>
    void GiveSpark();
}
