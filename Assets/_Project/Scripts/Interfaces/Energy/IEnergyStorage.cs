/// <summary>
/// Contract for objects that keep the sparks no machine wants and give them back (Yellow Balls, Batteries).
/// They are the cables of the grid.
/// </summary>
public interface IEnergyStorage : IEnergyConsumer, IEnergyProducer
{
    /// <summary>
    /// True if the node gives its sparks on its own, like a generator. The others share one spark per beat in their whole network.
    /// </summary>
    bool GivesAlone { get; }

    int IEnergyProducer.SparksPerBeat => 1;

    bool IEnergyProducer.HasSpark => CurrentEnergy >= EnergyNetwork.SparkEnergy - EnergyNetwork.Tolerance;

    void IEnergyProducer.GiveSpark() => CurrentEnergy -= EnergyNetwork.SparkEnergy;

    float IEnergyConsumer.GetNeed(int beats) => 0f;
}
