using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// The filter of the Multi Selector: everything, only the balls, or only the machines.
/// </summary>
public class SelectionFilterTests : InputPlayModeBench
{
    private BallEntity[] _balls;
    private MachineEntity _machine;

    [UnityTest]
    public IEnumerator EachPressOfC_ChangesWhatTheBoxTakes()
    {
        yield return CreateScene();
        yield return DrawBox();
        AssertSelected(true, true);

        yield return PressFilterKey();
        AssertSelected(true, false);
        yield return DrawBox();
        AssertSelected(true, false);

        yield return PressFilterKey();
        yield return DrawBox();
        AssertSelected(false, true);

        yield return PressFilterKey();
        yield return DrawBox();
        AssertSelected(true, true);
    }

    [UnityTest]
    public IEnumerator BallsAlone_StickTogether()
    {
        yield return CreateScene();
        yield return PressFilterKey();
        yield return DrawBox();
        yield return Wait(2f);
        Vector2 center = (_balls[0].Rb.position + _balls[1].Rb.position + _balls[2].Rb.position) / 3f;
        foreach (BallEntity ball in _balls) Assert.Less(Vector2.Distance(ball.Rb.position, center), 1f);
    }

    [UnityTest]
    public IEnumerator AClickOnASelectedMachine_SwitchesThemAll()
    {
        yield return CreateScene();
        MachineEntity second = Spawn<MachineEntity>("Prefabs/Machines/GeneratorMachine.prefab", new Vector2(-4f, -4f));
        MachineEntity alone = Spawn<MachineEntity>("Prefabs/Machines/GeneratorMachine.prefab", new Vector2(12f, -4f));
        second.IsOn = false;
        yield return DrawBox();

        yield return SetMouse(_machine.transform.position, MouseButton.Left);
        yield return SetMouse(_machine.transform.position);
        Assert.IsFalse(_machine.IsOn);
        Assert.IsFalse(second.IsOn, "it was already off");
        Assert.IsTrue(alone.IsOn, "not selected");

        yield return SetMouse(_machine.transform.position, MouseButton.Left);
        yield return SetMouse(_machine.transform.position);
        Assert.IsTrue(_machine.IsOn);
        Assert.IsTrue(second.IsOn);
    }

    private IEnumerator CreateScene()
    {
        Spawn<MultiSelectorMachine>("Prefabs/Machines/MultiSelectorMachine.prefab", new Vector2(-12f, 0f));
        _machine = Spawn<MachineEntity>("Prefabs/Machines/GeneratorMachine.prefab", new Vector2(0f, -4f));
        BallDataSO red = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        _balls = System.Array.ConvertAll(new[] { new Vector2(-3f, 1f), new Vector2(3f, 1f), new Vector2(0f, 4f) }, place => BallPoolManager.Instance.SpawnBall(red, place));
        yield return Wait(0.2f);
    }

    private IEnumerator DrawBox()
    {
        yield return HoldKey(Key.LeftShift);
        yield return SetMouse(new Vector2(-6f, -7f), MouseButton.Right);
        yield return SetMouse(new Vector2(6f, 7f), MouseButton.Right);
        yield return null;
        yield return SetMouse(new Vector2(6f, 7f));
        yield return HoldKey();
        yield return null;
    }

    private IEnumerator PressFilterKey()
    {
        yield return HoldKey(Key.C);
        yield return HoldKey();
    }

    private void AssertSelected(bool areBalls, bool isMachine)
    {
        foreach (BallEntity ball in _balls) Assert.AreEqual(areBalls, ball.GetComponent<SelectionHighlight>() != null);
        Assert.AreEqual(isMachine, _machine.GetComponent<SelectionHighlight>() != null);
    }
}
