using Shapes;
using UnityEngine;

/// <summary>
/// Machine that produces energy over time and stores it in an internal buffer.
/// Currently produces a fixed amount as the liquid system is not yet implemented.
/// </summary>
public class GeneratorMachine : MachineEntity, IEnergyProducer
{
    [Header("References")]
    [SerializeField] private Rectangle _energyRenderer;

    [Header("Generator Settings")]
    [SerializeField] private float _productionPerTick = 1.0f; // Can sustain 2 Reds (0.50 each) but not 3 (1.50)
    [SerializeField] private float _outputTransferSpeed = 5.0f;
    [SerializeField] private float _animSpeed = 0.5f;

    private float _currentDashOffset;

    public float ProductionPerTick => _productionPerTick;
    public float OutputTransferSpeed => _outputTransferSpeed;

    // Production that still fits in the buffer
    private float NextProduction => _isRunning ? Mathf.Min(_productionPerTick, _maxStorage - CurrentEnergy) : 0f;

    /// <summary>
    /// Stores the energy produced since the last tick.
    /// </summary>
    protected override void OnTickExecuted()
    {
        CurrentEnergy += NextProduction;
    }

    private void Update()
    {
        if (!IsOnScreen) return;

        // The energy of the next tick is already being produced: show it little by little
        float energy = ShownEnergy;
        if (PowerTickManager.Instance != null) energy += NextProduction * PowerTickManager.Instance.TickProgress;

        // The dashes turn faster while the generator produces, and faster again while it gives energy
        int turnSpeed = 1;
        if (_isRunning) turnSpeed++;
        if (LastTransfer < -EnergyNetwork.Tolerance) turnSpeed++;
        _currentDashOffset += Time.deltaTime * _animSpeed * turnSpeed;

        ShowEnergy(energy);
    }

    private void OnValidate()
    {
        ShowEnergy(CurrentEnergy);
    }

    private void ShowEnergy(float energy)
    {
        _energyRenderer.DashSpacing = 1f - Mathf.Clamp01(energy / _maxStorage);
        float dashPeriod = _energyRenderer.DashSize + _energyRenderer.DashSpacing;
        if (dashPeriod > 0) _energyRenderer.DashOffset = _currentDashOffset % dashPeriod;
    }
}
