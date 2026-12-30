using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// What happens between a ball and the machines: walls, bumper, clicker, capture.
/// </summary>
public class BallMachineTests : BallPlayModeTests
{
    [Test]
    public void SolidThings_LookForTheBalls_WhichDoNot()
    {
        // See BallPhysicsPassport: a slow ball does not look for what is on its way, so what it can hit must do it
        List<string> prefabs = new List<string> { Prefabs + "Main/ZONE.prefab" };
        foreach (string path in Directory.GetFiles(Prefabs + "Machines", "*.prefab"))
        {
            // The black hole eats the balls it touches
            if (Path.GetFileName(path) != "BlackHole.prefab") prefabs.Add(path);
        }

        foreach (string path in prefabs)
        {
            foreach (Collider2D collider in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Collider2D>(true))
            {
                if (collider.isTrigger) continue;

                Rigidbody2D body = collider.GetComponentInParent<Rigidbody2D>(true);
                Assert.IsNotNull(body, $"{path}: {collider.name}");
                Assert.AreEqual(CollisionDetectionMode2D.Continuous, body.collisionDetectionMode, $"{path}: {collider.name}");
            }
        }
    }

    [UnityTest]
    public IEnumerator Walls_StopBalls_ExceptTheBumper(
        [Values("Bumper", "ClickMachine", "BlueMachine", "GeneratorMachine", "RedMaterialisorMachine", "PistonMachine", "PressMachine")] string machine)
    {
        GameObject instance = Create("Machines/" + machine);
        foreach (MachineColliderProxy proxy in instance.GetComponentsInChildren<MachineColliderProxy>()) Object.Destroy(proxy);
        BallEntity ball = Spawn("RedBallSO", new Vector2(50f, 0f));
        yield return null;

        int walls = 0;
        foreach (Collider2D wall in instance.GetComponentsInChildren<Collider2D>())
        {
            if (wall.isTrigger) continue;

            walls++;
            ball.Rb.position = wall is EdgeCollider2D ? new Vector3(wall.bounds.max.x, 0f) : wall.bounds.center;
            ball.Rb.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            Assert.IsTrue(ball.Collider.Distance(wall).isOverlapped);
            Physics2D.simulationMode = SimulationMode2D.Script;
            Physics2D.Simulate(0.001f);
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;

            // The footprint of the piston holds the place of its plate, for the other machines only
            bool stopsBalls = machine != "Bumper" && wall.name != "Footprint";
            Assert.AreEqual(stopsBalls, ball.Collider.IsTouching(wall), wall.name);
        }
        Assert.Greater(walls, 0);
    }

    [UnityTest]
    public IEnumerator Bumper_ThrowsTheBall()
    {
        Transform bumper = Create("Machines/Bumper").transform;
        yield return null;
        BallEntity ball = Spawn("RedBallSO");

        yield return Play(0.2f);
        Assert.IsFalse(ball.IsProcessing);
        Assert.Greater(Vector2.Dot(ball.Rb.linearVelocity, -bumper.up), 10f);
    }

    [UnityTest]
    public IEnumerator Bumper_GrowsWithoutItsColliders()
    {
        Transform bumper = Create("Machines/Bumper").transform;
        Transform visual = bumper.Find("Visual");
        yield return null;
        Spawn("RedBallSO");

        float biggest = 1f;
        for (int i = 0; i < 30; i++)
        {
            yield return null;
            biggest = Mathf.Max(biggest, visual.localScale.x);
            Assert.AreEqual(Vector3.one, bumper.localScale);
        }
        Assert.Greater(biggest, 1.1f);
        Assert.AreEqual(1f, visual.localScale.x, 0.001f);
    }

    [UnityTest]
    public IEnumerator Bumper_WaitsBeforeItPushesTheSameBallAgain()
    {
        BumperMachine bumper = Create("Machines/Bumper", new Vector2(50f, 0f)).GetComponent<BumperMachine>();
        BallEntity ball = Spawn("RedBallSO");
        yield return null;

        bumper.OnPartTriggerEnter("Bumper", ball.Collider);
        yield return Play(0.12f);
        Assert.IsFalse(ball.IsProcessing);
        bumper.OnPartTriggerEnter("Bumper", ball.Collider);
        Assert.IsFalse(ball.IsProcessing, "too early");

        yield return Play(0.12f);
        bumper.OnPartTriggerEnter("Bumper", ball.Collider);
        Assert.IsTrue(ball.IsProcessing);
        yield return Play(0.2f);
        AssertFree(ball);
    }

    [UnityTest]
    public IEnumerator Bumper_TakesTheBallThatAMachineEjects()
    {
        Transform bumper = Create("Machines/Bumper").transform;
        BallCaptureHandler handler = new GameObject("Handler", typeof(BoxCollider2D)).AddComponent<BallCaptureHandler>();
        handler.transform.position = new Vector2(1.5f, 0f);
        yield return null;
        BallEntity ball = Spawn("RedBallSO", handler.transform.position);
        handler.Capture(ball, handler.transform.position);
        yield return Play(0.5f);

        // Straight on the bumper
        handler.EntryDirection = Vector2.right;
        handler.EjectCapturedBall(6f);
        yield return Play(0.3f);
        Assert.IsFalse(ball.IsProcessing);
        Assert.Greater(Vector2.Dot(ball.Rb.linearVelocity, -bumper.up), 10f);
    }

    [UnityTest]
    public IEnumerator Bumper_LetsABallSplit()
    {
        BallEntity ball = Spawn("RedBallSO");
        ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
        yield return Play(0.2f);
        ball.ReceiveClick();
        yield return Play(0.1f);
        Create("Machines/Bumper");
        yield return Play(1.5f);

        Assert.AreEqual(2, CountBalls("RedBall"));
        foreach (BallEntity half in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None)) AssertFree(half);
    }

    [UnityTest]
    public IEnumerator Clicker_SplitsARedBallInTwoRedBalls()
    {
        ClickerMachine clicker = CreateClicker();
        BallEntity ball = Spawn("RedBallSO", clicker.CapturePosition);
        yield return Click(clicker, ball);

        Assert.AreEqual(2, CountBalls("RedBall"));
        foreach (BallEntity half in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None)) AssertFree(half);
    }

    [UnityTest]
    public IEnumerator Clicker_LetsTheFirstBallGiveARedBall()
    {
        ClickerMachine clicker = CreateClicker();
        BallEntity ball = Create("Balls/FirstBall", clicker.CapturePosition).GetComponent<BallEntity>();
        yield return Click(clicker, ball);

        Assert.AreEqual(1, CountBalls("FirstBall"));
        Assert.AreEqual(1, CountBalls("RedBall"));
        foreach (BallEntity half in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None)) AssertFree(half);
    }

    [UnityTest]
    public IEnumerator Clicker_LetsTheWhiteBallExpandTheZone()
    {
        GameZone zone = Create("Main/ZONE").GetComponentInChildren<GameZone>();
        yield return null;
        float width = zone.Width;

        ClickerMachine clicker = CreateClicker();
        BallEntity ball = Spawn("WhiteBallSo", clicker.CapturePosition);
        yield return Click(clicker, ball);

        Assert.Greater(zone.Width, width);
        Assert.AreEqual(0, CountBalls("WhiteBall"));

        // The machine is free for the next ball
        BallEntity next = Spawn("RedBallSO", clicker.CapturePosition);
        yield return Play(0.2f);
        Assert.AreSame(next, clicker.GetComponent<BallCaptureHandler>().CapturedBall);
    }

    [UnityTest]
    public IEnumerator Clicker_IsReadyAgain_WhenItsBallLeavesDuringTheDuplication()
    {
        ClickerMachine clicker = CreateClicker();
        BallCaptureHandler handler = clicker.GetComponent<BallCaptureHandler>();
        BallEntity ball = Spawn("RedBallSO", clicker.CapturePosition);
        yield return StartClick(clicker, ball);
        while (!ball.IsDuplicating) yield return null;
        yield return Play(0.5f);

        // The two halves are there, the parent leaves
        Assert.AreEqual(2, CountBalls("RedBall"));
        BallPoolManager.Instance.ReleaseBall(ball);
        Assert.AreEqual(null, handler.CapturedBall);
        yield return Play(1f);

        Assert.AreEqual(1, CountBalls("RedBall"));
        AssertFree(Object.FindAnyObjectByType<BallEntity>());
        BallEntity next = Spawn("RedBallSO", clicker.CapturePosition);
        yield return Play(0.2f);
        Assert.AreSame(next, handler.CapturedBall);
    }

    [UnityTest]
    public IEnumerator Oscillator_IsReadyAgain_WhenItsBallLeavesDuringTheConversion()
    {
        Create("Managers/Energy&Tick");
        BlueOscillator oscillator = Create("Machines/BlueMachine").GetComponent<BlueOscillator>();
        oscillator.CurrentEnergy = oscillator.ConsumptionPerAction;
        BallEntity ball = Spawn("RedBallSO", oscillator.CapturePosition);
        yield return Play(0.1f);

        // The ball gets smaller during the wind-up
        float timeout = Time.time + 4f;
        while (ball.transform.localScale.x > 0.8f && Time.time < timeout) yield return null;
        Assert.Less(ball.transform.localScale.x, 0.8f);

        // The pool gives the same ball back at once, for something else
        BallPoolManager.Instance.ReleaseBall(ball);
        BallEntity reused = Spawn("RedBallSO", new Vector2(20f, 0f));
        Assert.AreSame(ball, reused);
        yield return Play(2f);
        Assert.AreEqual(1, CountBalls("RedBall"));
        Assert.AreEqual(0, CountBalls("BlueBall"));
        AssertFree(reused);
        Assert.AreEqual(oscillator.ConsumptionPerAction, oscillator.CurrentEnergy, "only a strike is paid");

        Spawn("RedBallSO", oscillator.CapturePosition);
        yield return Play(4f);
        Assert.AreEqual(1, CountBalls("BlueBall"));
    }

    /// <summary>
    /// Physics can call a machine between its OnEnable and its Start.
    /// </summary>
    [UnityTest]
    public IEnumerator Machine_CreatedOnABall_Works(
        [Values("Bumper", "ClickMachine", "BlueMachine", "GeneratorMachine", "RedMaterialisorMachine", "PistonMachine", "PressMachine")] string machine)
    {
        Spawn("RedBallSO");
        yield return null;

        Physics2D.simulationMode = SimulationMode2D.Script;
        GameObject instance = Create("Machines/" + machine);
        Physics2D.Simulate(0.02f);
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;

        // An exception fails the test
        yield return Play(1f);
        Assert.IsTrue(instance != null);
    }

    private static ClickerMachine CreateClicker()
    {
        Create("Managers/Energy&Tick");
        ClickerMachine clicker = Create("Machines/ClickMachine").GetComponent<ClickerMachine>();
        clicker.CurrentEnergy = clicker.ConsumptionPerAction;
        return clicker;
    }

    /// <summary>
    /// Lets the machine capture the ball and give it the last click it needs.
    /// </summary>
    private static IEnumerator StartClick(ClickerMachine clicker, BallEntity ball)
    {
        ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
        yield return Play(0.2f);
        Assert.AreSame(ball, clicker.GetComponent<BallCaptureHandler>().CapturedBall);
    }

    private static IEnumerator Click(ClickerMachine clicker, BallEntity ball)
    {
        yield return StartClick(clicker, ball);
        yield return Play(6f);
        Assert.AreEqual(null, clicker.GetComponent<BallCaptureHandler>().CapturedBall);
    }

    private static void AssertFree(BallEntity ball)
    {
        Assert.IsFalse(ball.IsProcessing || ball.IsDuplicating);
        Assert.IsTrue(ball.Collider.enabled);
        Assert.AreEqual(RigidbodyType2D.Dynamic, ball.Rb.bodyType);
        Assert.AreEqual(1f, ball.Rb.mass);
        Assert.AreEqual(Vector3.one, ball.transform.localScale);
        Assert.AreEqual(0, ball.CurrentClickCount);
    }
}
