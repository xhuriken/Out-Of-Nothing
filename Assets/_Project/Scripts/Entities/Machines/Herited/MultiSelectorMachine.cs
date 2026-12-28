using UnityEngine;

/// <summary>
/// Multi Selector machine.
/// Fully draggable but does not require or consume electricity.
/// Multi selection is available as long as one is active in the scene.
/// </summary>
public class MultiSelectorMachine : MachineEntity
{
    private static int _activeCount;

    /// <summary>
    /// Gets whether at least one Multi Selector is active in the scene.
    /// </summary>
    public static bool IsAnyActive => _activeCount > 0;

    public override bool IsDemanding => false;

    /// <summary>
    /// Static values survive between two plays when domain reload is disabled.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActiveCount()
    {
        _activeCount = 0;
    }

    protected override void OnEnable()
    {
        _activeCount++;
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        _activeCount--;
        base.OnDisable();
    }

    protected override void Start()
    {
        base.Start();
        _maxStorage = 0f;
        _currentEnergy = 0f;
    }

    protected override void OnTickExecuted()
    {
        // No tick-based behavior needed
    }
}
