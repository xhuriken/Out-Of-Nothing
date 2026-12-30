using UnityEngine;

/// <summary>
/// A big yellow ball: it links like a cable, keeps the sparks that no machine wants, and gives them back when the generators are not enough.
/// Unlike the yellow balls, each battery gives its own spark on each beat.
/// The network does all the work, even while the player holds the battery. Its gauge has one bar for each spark it can keep.
/// </summary>
public class BatteryMachine : MachineEntity, IEnergyStorage
{
    public override int Bars => Mathf.RoundToInt(_maxStorage / EnergyNetwork.SparkEnergy);

    /// <summary>
    /// Empty, it has nothing to give: the last spark that came does not count.
    /// </summary>
    public override bool IsPowered => CurrentEnergy > EnergyNetwork.Tolerance;

    public bool GivesAlone => true;
    public float ConsumptionPerAction => 0f;

    protected override bool ActsOnTicks => false;
}
