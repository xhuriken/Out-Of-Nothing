using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// With Control, a click removes what is under the cursor.
/// </summary>
public class TrashTests : InputPlayModeBench
{
    [UnityTest]
    public IEnumerator ControlAndClick_RemoveABall_ButNotTheFirstOne()
    {
        BallEntity red = SpawnBall("RedBallSO", new Vector2(3f, 0f));
        BallEntity first = SpawnBall("FirstBallSO", new Vector2(-3f, 0f));
        yield return Click(red.transform.position, true);
        yield return Click(first.transform.position, true);
        yield return Wait(0.5f);
        Assert.IsFalse(red.isActiveAndEnabled);
        Assert.IsTrue(first.isActiveAndEnabled);
        Assert.IsFalse(first.IsProcessing);
    }

    [UnityTest]
    public IEnumerator ControlAndClick_RemoveAMachine()
    {
        Spawn<EnergyManager>("Prefabs/Managers/Energy&Tick.prefab");
        MachineEntity machine = Spawn<MachineEntity>("Prefabs/Machines/GeneratorMachine.prefab");
        yield return Wait(0.2f);
        yield return Click(Vector2.zero, false);
        yield return Wait(0.5f);
        Assert.IsTrue(machine != null, "a click alone does nothing");

        yield return Click(Vector2.zero, true);
        yield return Wait(0.5f);
        Assert.IsTrue(machine == null);
    }

    [UnityTest]
    public IEnumerator HalfOfThePoints_ComesBack_RoundedDown()
    {
        LogAssert.ignoreFailingMessages = true; // The score has no text here
        new GameObject("Score").AddComponent<IncrementManager>();
        Spawn<EnergyManager>("Prefabs/Managers/Energy&Tick.prefab");
        Spawn<CraftingManager>("Prefabs/Managers/CraftingManager.prefab");
        BallEntity green = SpawnBall("GreenBallSO", new Vector2(4f, 0f));
        MachineEntity machine = Spawn<MachineEntity>("Prefabs/Machines/GeneratorMachine.prefab", new Vector2(-4f, 0f));
        yield return Wait(0.2f);
        double before = IncrementManager.Instance.Points;
        yield return Click(green.transform.position, true);
        Assert.AreEqual(before + green.Data.pointValue / 2, IncrementManager.Instance.Points);

        before = IncrementManager.Instance.Points;
        yield return Click(machine.transform.position, true);
        Assert.AreEqual(before + Load<CraftRecipeSO>("Scripts/Data/CraftData/Generator.asset").Points / 2, IncrementManager.Instance.Points);
    }

    private static BallEntity SpawnBall(string data, Vector2 place)
    {
        return BallPoolManager.Instance.SpawnBall(Load<BallDataSO>($"Scripts/Entities/Balls/SO_Datas/{data}.asset"), place);
    }

    private IEnumerator Click(Vector2 place, bool withControl)
    {
        yield return HoldKey(withControl ? Key.LeftCtrl : Key.None);
        yield return SetMouse(place);
        yield return SetMouse(place, MouseButton.Left);
        yield return SetMouse(place);
        yield return HoldKey();
    }
}
