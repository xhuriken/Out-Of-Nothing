using UnityEngine;

/// <summary>
/// A machine of the beat that takes its energy from the grid, spark by spark. A full charge pays one strike.
/// It keeps what it has: not full on its beat, it misses the strike and goes on filling.
/// </summary>
public abstract class GridMachine : BeatMachine, IEnergyConsumer
{
    [Header("Grid")]
    [SerializeField]
    [Tooltip("Price of a strike. A multiple of 4, the energy of one spark, and the same as the storage.")]
    private float _consumptionPerAction = 8f;

    public float ConsumptionPerAction => _consumptionPerAction;

    /// <summary>
    /// One bar for each spark of the price.
    /// </summary>
    public override int Bars => Mathf.Max(1, Mathf.RoundToInt(_consumptionPerAction / EnergyNetwork.SparkEnergy));

    /// <summary>
    /// With a part of its price and no spark for a while, the machine will not strike: it has no current.
    /// </summary>
    protected override bool HasCurrent => CurrentEnergy >= EnergyCost - EnergyNetwork.Tolerance || BeatsSinceSpark < PoweredBeats;

    // Between two balls of a factory, it still works
    public bool IsUsingEnergy => IsReady || BeatsSinceStrike <= PowerTickManager.BeatsPerMeasure + 1f;

    protected override float EnergyCost => _consumptionPerAction;
}
