/// <summary>
/// Contract for objects that take energy, keep it and give it back (Yellow Balls).
/// They are the cables of the grid.
/// </summary>
public interface IEnergyStorage : IEnergyConsumer, IEnergyProducer
{
}
