/// <summary>
/// Contract for objects that require energy to perform an action.
/// </summary>
public interface IEnergyConsumer : IEnergyNode
{
    /// <summary>Largest amount of energy the node can take on one tick.</summary>
    float InputTransferSpeed { get; }

    /// <summary>Energy spent on each action.</summary>
    float ConsumptionPerAction { get; }
}
