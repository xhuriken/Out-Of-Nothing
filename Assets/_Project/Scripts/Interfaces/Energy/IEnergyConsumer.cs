/// <summary>
/// Contract for objects that require energy to perform an action.
/// </summary>
public interface IEnergyConsumer : IEnergyNode
{
    /// <summary>False if the node wants no spark now, even with room for one.</summary>
    bool AcceptsSparks { get; }

    /// <summary>Energy spent on each action.</summary>
    float ConsumptionPerAction { get; }
}
