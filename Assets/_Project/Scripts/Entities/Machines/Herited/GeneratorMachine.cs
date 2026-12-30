using UnityEngine;

/// <summary>
/// Machine that produces energy over time and stores it in an internal buffer.
/// Currently produces a fixed amount as the liquid system is not yet implemented.
/// </summary>
public class GeneratorMachine : MachineEntity, IEnergyProducer
{
    [Header("Generator Settings")]
    [SerializeField] private float _productionPerTick = 1.0f; // Can sustain 2 Reds (0.50 each) but not 3 (1.50)
    [SerializeField] private float _outputTransferSpeed = 5.0f;

    public float ProductionPerTick => _productionPerTick;
    public float OutputTransferSpeed => _outputTransferSpeed;

    // Production that still fits in the buffer
    private float NextProduction => _isRunning ? Mathf.Min(_productionPerTick, _maxStorage - CurrentEnergy) : 0f;

    /// <summary>
    /// The energy of the next tick is already being produced: it shows little by little.
    /// </summary>
    protected override float ShownEnergy => base.ShownEnergy + NextProduction * PowerTickManager.Instance.TickProgress;

    /// <summary>
    /// It makes its own energy: it always has some, except in the hand of the player.
    /// </summary>
    public override bool IsPowered => _isRunning;

    /// <summary>
    /// Stores the energy produced since the last tick.
    /// </summary>
    protected override void OnTickExecuted()
    {
        CurrentEnergy += NextProduction;
    }
}
