using UnityEngine;

/// <summary>
/// A machine of the beat that takes its energy from the grid. A full charge pays one strike.
/// With a fire ball it strikes twice, so it takes its energy twice as fast.
/// </summary>
public abstract class GridMachine : BeatMachine, IEnergyConsumer
{
    [Header("Grid")]
    [SerializeField]
    [Tooltip("Energy taken on each tick. The price divided by it should give 16 ticks: one measure.")]
    private float _inputTransferSpeed = 0.5f;
    [SerializeField] private float _consumptionPerAction = 8f;

    public virtual float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed * StorageFactor;
    public float ConsumptionPerAction => _consumptionPerAction;

    protected override float EnergyCost => _consumptionPerAction;
}
