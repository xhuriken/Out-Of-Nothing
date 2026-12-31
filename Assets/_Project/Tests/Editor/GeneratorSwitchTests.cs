using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// A click turns a generator off: it looks like a machine without current and feeds nobody. Another click turns it on again.
/// </summary>
public class GeneratorSwitchTests : InputPlayModeBench
{
    private const float FourBeats = 3f;

    [UnityTest]
    public IEnumerator AClickTurnsItOff_AndASaveKeepsIt()
    {
        Spawn<EnergyManager>("Prefabs/Managers/Energy&Tick.prefab");
        GeneratorMachine generator = Spawn<GeneratorMachine>("Prefabs/Machines/GeneratorMachine.prefab");
        MachineEntity battery = Spawn<MachineEntity>("Prefabs/Machines/LargeBatteryMachine.prefab", Vector2.right * 4.8f);
        yield return Wait(FourBeats);
        Assert.That(battery.CurrentEnergy, Is.GreaterThan(0f));
        Assert.That(generator.IsPowered, Is.True);

        yield return Click(generator);
        Assert.That(generator.IsOn, Is.False);
        Assert.That(generator.IsPowered, Is.False);
        Assert.That(generator.Charge, Is.EqualTo(0f));

        // Only the sparks on their way still arrive
        yield return Wait(1f);
        float energy = battery.CurrentEnergy;
        yield return Wait(FourBeats);
        Assert.That(battery.CurrentEnergy, Is.EqualTo(energy));
        Assert.That(battery.CurrentNetwork, Is.SameAs(generator.CurrentNetwork), "it keeps its links");

        // A trip in the hand does not turn it on
        generator.OnDragStart();
        generator.OnDragEnd();
        Assert.That(generator.IsPowered, Is.False);

        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        SaveWorldTests.NewRestorer().Restore(data);
        yield return null;
        generator = Object.FindAnyObjectByType<GeneratorMachine>();
        battery = Object.FindAnyObjectByType<BatteryMachine>();
        Assert.That(generator.IsOn, Is.False);

        energy = battery.CurrentEnergy;
        yield return Click(generator);
        Assert.That(generator.IsOn, Is.True);
        yield return Wait(FourBeats);
        Assert.That(battery.CurrentEnergy, Is.GreaterThan(energy));
    }

    private IEnumerator Click(MachineEntity machine)
    {
        yield return SetMouse(machine.transform.position, MouseButton.Left);
        yield return SetMouse(machine.transform.position);
    }
}
