/// <summary>
/// Contract for objects that generate energy continuously (Generators).
/// </summary>
public interface IEnergyProducer : IEnergyNode
{
    /// <summary>Energy created on each tick.</summary>
    float ProductionPerTick { get; }

    /// <summary>Largest amount of energy the node can give on one tick.</summary>
    float OutputTransferSpeed { get; }
}
