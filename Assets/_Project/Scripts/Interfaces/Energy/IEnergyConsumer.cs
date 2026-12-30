/// <summary>
/// Contract for objects that require energy to perform an action.
/// </summary>
public interface IEnergyConsumer : IEnergyNode
{
    /// <summary>False if the node wants no spark now, even with room for one.</summary>
    bool AcceptsSparks { get; }

    /// <summary>Energy spent on each action.</summary>
    float ConsumptionPerAction { get; }

    /// <summary>
    /// Energy the node must have to work during the next beats, from 1 to a measure. The storages help when the generators cannot bring it in time.
    /// </summary>
    float GetNeed(int beats);
}
