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
    /// Gets whether at least one Multi Selector is on in the scene.
    /// </summary>
    public static bool IsAnyActive => _activeCount > 0;

    public override bool IsUnique => true;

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
        if (IsOn) _activeCount++;
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        if (IsOn) _activeCount--;
        base.OnDisable();
    }

    protected override void OnSwitched() => _activeCount += IsOn ? 1 : -1;
}
