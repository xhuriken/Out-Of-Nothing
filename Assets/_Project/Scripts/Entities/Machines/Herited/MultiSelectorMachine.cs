using UnityEngine;

/// <summary>
/// Multi Selector machine.
/// Fully draggable but does not require or consume electricity.
/// </summary>
public class MultiSelectorMachine : MachineEntity
{
    public override bool IsDemanding => false;
}
