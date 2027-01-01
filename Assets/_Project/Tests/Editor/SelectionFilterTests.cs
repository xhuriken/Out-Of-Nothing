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

    /// <summary>
    /// The balls that stick together fly in one piece. A large group leaves slower than a small one.
    /// </summary>
    [UnityTest]
    public IEnumerator BallsTogether_CanBeThrown([Values(3, 24)] int count)
    {
        yield return CreateScene();
        Object.Destroy(_machine.gameObject);
        BallDataSO red = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        var balls = new System.Collections.Generic.List<BallEntity>(_balls);
        for (int i = 3; i < count; i++) balls.Add(BallPoolManager.Instance.SpawnBall(red, new Vector2(i % 7 - 3f, i / 7 - 2f)));
        yield return PressFilterKey();
        yield return DrawBox();
        yield return Wait(2f);

        Vector2 hand = balls[0].Rb.position;
        yield return SetMouse(hand, MouseButton.Right);
        for (float end = Time.time + 0.25f; Time.time < end;)
        {
            hand += Vector2.right * (18f * Time.deltaTime);
            yield return SetMouse(hand, MouseButton.Right);
        }
        yield return SetMouse(hand);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Vector2 start = GetCenter(balls);
        float speed = balls[1].Rb.linearVelocity.x;
        yield return Wait(0.5f);
        Vector2 center = GetCenter(balls);
        Debug.Log($"[SelectionFilterTests] {count} balls: speed {speed:F1}, {center.x - start.x:F1} in half a second");

        Assert.Greater(center.x - start.x, 1.5f, $"left at {speed:F1}");
        Assert.That(speed, count == 3 ? Is.InRange(8f, 15f) : Is.InRange(3f, 8f), $"{center.x - start.x:F1} in half a second");
        foreach (BallEntity ball in balls) Assert.Less(Vector2.Distance(ball.Rb.position, center), count == 3 ? 1.2f : 3.5f);
    }

    private static Vector2 GetCenter(System.Collections.Generic.List<BallEntity> balls)
    {
        Vector2 center = Vector2.zero;
        foreach (BallEntity ball in balls) center += ball.Rb.position / balls.Count;
        return center;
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
