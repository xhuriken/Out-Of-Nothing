using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The accelerator: what it waits for, what it gives and how the green ball wears out.
/// </summary>
public class AcceleratorTests : BallPlayModeTests
{
    private AcceleratorMachine _machine;

    [UnityTest]
    public IEnumerator WithoutAGreenBall_TheBallsWait_ThenItCompletesThem()
    {
        yield return CreateMachine(1f);
        BallEntity red = Spawn("RedBallSO", new Vector2(0f, 1.8f));
        BallEntity yellow = Throw("YellowBallSO", new Vector2(0f, -3f), 8f);
        yield return Play(4f);
        Assert.IsTrue(red.IsProcessing && yellow.IsProcessing);
        Assert.AreEqual(0, CountBalls("OrangeBall"));

        Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(6.5f);
        Assert.AreEqual(1, CountBalls("OrangeBall"));
    }

    [UnityTest]
    public IEnumerator GreenBall_FusesSlowBalls_AndStays()
    {
        yield return CreateMachine(1f);
        BallEntity green = Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        Spawn("RedBallSO", new Vector2(0f, 1.8f));
        Throw("YellowBallSO", new Vector2(0f, -3f), 8f);
        yield return Play(6.5f);

        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(0, CountBalls("YellowBall"));
        BallEntity orange = FindBall("OrangeBall");
        Assert.IsNotNull(orange);
        Assert.Greater(orange.Rb.position.x, 2f);
        Assert.AreEqual(0f, _machine.CurrentEnergy);
        Assert.AreEqual(1, _machine.MotorUses);
        Assert.IsTrue(green.isActiveAndEnabled && green.IsProcessing);
    }

    [UnityTest]
    public IEnumerator OrangeBall_LeavesAsARocket_OnTheSideOfTheArrow()
    {
        yield return CreateMachine(40f);
        Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        Spawn("RedBallSO", new Vector2(0f, 1.8f));
        Throw("YellowBallSO", new Vector2(0f, -3f), 8f);

        float speed = 0f;
        for (float end = Time.time + 6.5f; Time.time < end && speed < 40f;)
        {
            yield return null;
            BallEntity orange = FindBall("OrangeBall");
            if (orange != null) speed = orange.Rb.linearVelocity.x;
        }
        Assert.Greater(speed, 40f);
    }

    [UnityTest]
    public IEnumerator RedAndBlue_GiveAPurpleBall()
    {
        yield return CreateMachine(40f);
        Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        Spawn("RedBallSO", new Vector2(0f, 1.8f));
        Spawn("BlueBallSO", new Vector2(0f, -1.8f));
        yield return Play(4f);

        Assert.AreEqual(1, CountBalls("PurpleBall"));
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(0, CountBalls("BlueBall"));
        Assert.AreEqual(0, CountBalls("OrangeBall"));
    }

    [UnityTest]
    public IEnumerator WithoutEnergy_TheBallsWait()
    {
        yield return CreateMachine(0f);
        Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        BallEntity red = Spawn("RedBallSO", new Vector2(0f, 1.8f));
        BallEntity yellow = Throw("YellowBallSO", new Vector2(0f, -3f), 8f);
        yield return Play(4f);

        Assert.IsTrue(red.IsProcessing && yellow.IsProcessing);
        Assert.AreEqual(0, CountBalls("OrangeBall"));
    }

    [UnityTest]
    public IEnumerator GreenBall_IsUsedUp_AndTheUseIsSaved()
    {
        yield return CreateMachine(1f);
        _machine.MotorUses = _machine.MotorLifetime - 1;
        Assert.AreEqual(_machine.MotorUses, WorldCapture.Capture().machines[0].motorUses);

        Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        Spawn("RedBallSO", new Vector2(0f, 1.8f));
        Throw("YellowBallSO", new Vector2(0f, -3f), 8f);
        yield return Play(6.5f);

        Assert.AreEqual(1, CountBalls("OrangeBall"));
        Assert.AreEqual(0, CountBalls("GreenBall"));
        Assert.AreEqual(0, _machine.MotorUses);
    }

    [UnityTest]
    public IEnumerator TakenByThePlayer_GivesTheThreeBallsBack()
    {
        yield return CreateMachine(0f);
        BallEntity green = Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        BallEntity red = Spawn("RedBallSO", new Vector2(0f, 1.8f));
        BallEntity yellow = Throw("YellowBallSO", new Vector2(0f, -3f), 8f);
        yield return Play(1f);
        Assert.IsNull(((YellowBallBehavior)yellow.Behavior).CurrentNetwork, "no cable inside");

        Assert.IsTrue(_machine.OnDragStart());
        yield return Play(0.5f);
        Assert.IsFalse(green.IsProcessing || red.IsProcessing || yellow.IsProcessing);
        Assert.IsNotNull(((YellowBallBehavior)yellow.Behavior).CurrentNetwork);
    }

    [UnityTest]
    public IEnumerator Recipe_GivesTheMachine()
    {
        yield return null;
        CraftRecipeSO recipe = AssetDatabase.LoadAssetAtPath<CraftRecipeSO>("Assets/_Project/Scripts/Data/CraftData/Accelerator.asset");
        Assert.IsNotNull(recipe.resultPrefab.GetComponent<AcceleratorMachine>());
        Assert.AreEqual(3, recipe.requirements.Count);
    }

    private IEnumerator CreateMachine(float charge)
    {
        Create("Managers/Energy&Tick");
        _machine = Create("Machines/AcceleratorMachine").GetComponent<AcceleratorMachine>();
        _machine.CurrentEnergy = charge * _machine.MaxStorage;
        yield return null;
    }

    /// <summary>
    /// Spawns a ball that goes up or down, towards the machine.
    /// </summary>
    private static BallEntity Throw(string data, Vector2 position, float speed)
    {
        BallEntity ball = Spawn(data, position);
        ball.Passport.RequestVelocity(Vector2.down * Mathf.Sign(position.y) * speed, PhysicsPriority.Machine, VelocityMode.Override);
        return ball;
    }

    private static BallEntity FindBall(string id)
    {
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            if (ball.Data.id == id) return ball;
        }
        return null;
    }
}
