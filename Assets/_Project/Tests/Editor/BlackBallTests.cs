using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The black ball: what it eats, what it leaves, how it grows and what it gives.
/// </summary>
public class BlackBallTests : BallPlayModeTests
{
    private const string Black = "BlackBallSO";

    /// <summary>
    /// Its black balls do not wait before they eat a new ball: the tests are shorter.
    /// </summary>
    private static new BallEntity Spawn(string data, Vector2 position = default)
    {
        BallEntity ball = BallPlayModeTests.Spawn(data, position);
        if (data == Black) typeof(BlackBallBehavior).GetField("_patience", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ball.Behavior, 0f);
        return ball;
    }

    [UnityTest]
    public IEnumerator ANewBall_IsSafeForAWhile([Values(0, 2400)] int points)
    {
        BallEntity ball = BallPlayModeTests.Spawn(Black);
        BallEntity red = Spawn("RedBallSO", new Vector2(4f, 0f));
        yield return null;
        ((BlackBallBehavior)ball.Behavior).EatenPoints = points;
        yield return Play(17f);
        Assert.AreEqual(1, CountBalls("RedBall"));

        // Both halves are new again
        red.PerformDefaultDuplicate();
        yield return Play(17f);
        Assert.AreEqual(2, CountBalls("RedBall"));
        yield return Play(20f);
        Assert.AreEqual(0, CountBalls("RedBall"));
    }

    [UnityTest]
    public IEnumerator It_EatsALonelyBall_AndGrows()
    {
        BallEntity ball = Spawn(Black);
        BallEntity red = Spawn("RedBallSO", new Vector2(4f, 0f));
        float radius = ball.Collider.radius;
        int points = red.Data.pointValue;
        yield return Play(4f);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(points, ball.Behavior.GetPointValue(ball), "the black hole pays what it ate");
        Assert.Greater(ball.Collider.radius, radius);
    }

    [UnityTest]
    public IEnumerator It_EatsAWholeGroup_OneByOne()
    {
        BallEntity ball = Spawn(Black);
        for (int i = 0; i < 9; i++) Spawn("RedBallSO", new Vector2(4f + i % 3 * 0.75f, (i / 3 - 1) * 0.75f));
        yield return Play(10f);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(9, ball.Behavior.GetPointValue(ball));
    }

    [UnityTest]
    public IEnumerator TwoOfThem_ShareTheZone()
    {
        BallEntity left = Spawn(Black, new Vector2(-3f, 0f));
        BallEntity right = Spawn(Black, new Vector2(3f, 0f));
        Spawn("RedBallSO", new Vector2(-7f, 0f));
        Spawn("RedBallSO", new Vector2(7f, 0f));
        yield return Play(3.5f);
        Assert.AreEqual(1, left.Behavior.GetPointValue(left));
        Assert.AreEqual(1, right.Behavior.GetPointValue(right));
        Assert.AreEqual(2, CountBalls("BlackBall"), "same size: they leave each other alone");
    }

    [UnityTest]
    public IEnumerator TheBigger_EatsTheSmaller_WithItsPoints()
    {
        BallEntity small = Spawn(Black, new Vector2(1f, 0f));
        BallEntity big = Spawn(Black);
        yield return null;
        ((BlackBallBehavior)small.Behavior).EatenPoints = 20;
        ((BlackBallBehavior)big.Behavior).EatenPoints = 50;
        yield return Play(3f);
        Assert.AreEqual(1, CountBalls("BlackBall"));
        Assert.IsTrue(big.isActiveAndEnabled);
        Assert.AreEqual(70, big.Behavior.GetPointValue(big));
    }

    [UnityTest]
    public IEnumerator It_LeavesTheBallsOfAFactory()
    {
        Create("Machines/ClickMachine", new Vector2(6f, 0f));
        BallEntity ball = Spawn(Black);
        Spawn("RedBallSO", new Vector2(6f, 2.5f));
        yield return Play(4f);
        Assert.AreEqual(1, CountBalls("RedBall"));
        Assert.IsFalse(ball.IsProcessing, "the machine did not take it");
    }

    [UnityTest]
    public IEnumerator It_TakesABallStuckOnAMachine_ButNotACable()
    {
        Create("Managers/Energy&Tick");
        Create("Machines/GeneratorMachine", new Vector2(6f, 0f));
        BallEntity red = Spawn("RedBallSO", new Vector2(6f, 1.6f));
        BallEntity cable = Spawn("YellowBallSO", new Vector2(6f, -1.8f));
        BallEntity ball = Spawn(Black);
        float end = Time.time + 20f;
        while (Time.time < end)
        {
            ((YellowBallBehavior)cable.Behavior).CurrentEnergy = 0f;
            yield return null;
        }
        Assert.IsTrue(red.isActiveAndEnabled, "it could still be waiting for the machine");

        end = Time.time + 14f;
        while (Time.time < end)
        {
            ((YellowBallBehavior)cable.Behavior).CurrentEnergy = 0f;
            yield return null;
        }
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(1, CountBalls("YellowBall"));
        Assert.IsFalse(ball.IsProcessing);
    }

    [UnityTest]
    public IEnumerator It_NeverOverlapsABallThatItCannotEat()
    {
        BallEntity ball = Spawn(Black);
        BallEntity cable = Spawn("YellowBallSO", new Vector2(4f, 0f));
        Spawn("RedBallSO", new Vector2(9f, 0f));
        float end = Time.time + 6f;
        while (Time.time < end)
        {
            ((YellowBallBehavior)cable.Behavior).CurrentEnergy = EnergyNetwork.SparkEnergy;
            float distance = Vector2.Distance(ball.Rb.position, cable.Rb.position);
            Assert.Greater(distance, ball.Collider.radius + cable.Collider.radius - 0.1f);
            yield return null;
        }
        Assert.AreEqual(0, CountBalls("RedBall"), "it went around");
        Assert.Less(Vector2.Distance(cable.Rb.position, new Vector2(4f, 0f)), 0.5f, "the cable did not move");
    }

    [UnityTest]
    public IEnumerator It_WalksThroughAMachine()
    {
        Vector2 place = new Vector2(5f, 0f);
        Create("Machines/ClickMachine", place);
        BallEntity ball = Spawn(Black);
        Spawn("RedBallSO", new Vector2(11f, 0f));
        float nearest = float.MaxValue;
        float end = Time.time + 8f;
        while (Time.time < end)
        {
            nearest = Mathf.Min(nearest, Vector2.Distance(ball.Rb.position, place));
            Assert.IsFalse(ball.IsProcessing, "the machine does not take it");
            yield return null;
        }
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.Less(nearest, 0.8f, "straight through it");
    }

    [UnityTest]
    public IEnumerator Clicked_ItDoesNotSplit_AndANewOneIsEmpty([Values(0, 12)] int points)
    {
        BallEntity ball = Spawn(Black);
        yield return null;
        ((BlackBallBehavior)ball.Behavior).EatenPoints = points;
        ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
        ball.ReceiveClick();
        yield return Play(1.5f);
        Assert.AreEqual(1, CountBalls("BlackBall"));

        BallPoolManager.Instance.ReleaseBall(ball);
        BallEntity other = Spawn(Black);
        Assert.AreEqual(0, other.Behavior.GetPointValue(other));
        Assert.AreEqual(other.ColliderRadius, other.Collider.radius, 0.001f);
    }

    [UnityTest]
    public IEnumerator TooBig_ItEatsTheGroups_AndTheMachines()
    {
        GameObject machine = Create("Machines/ClickMachine", new Vector2(6f, 0f));
        BallEntity ball = Spawn(Black);
        for (int i = 0; i < 4; i++) Spawn("RedBallSO", new Vector2(-4f - i % 2 * 0.8f, i / 2 * 0.8f));
        yield return null;
        BlackBallBehavior black = (BlackBallBehavior)ball.Behavior;
        black.EatenPoints = 2400;
        Assert.IsTrue(black.IsRaging);

        yield return Play(1.5f);
        Assert.IsTrue(machine != null, "it needs time to eat it");
        Assert.IsFalse(ball.IsProcessing, "the machine cannot hold it");
        yield return Play(9f);
        Assert.IsTrue(machine == null);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(2404, black.EatenPoints, "a machine gives no points");
    }

    [UnityTest]
    public IEnumerator Bigger_ItEatsAGroup_SeveralBallsAtOnce()
    {
        BallEntity ball = Spawn(Black);
        BallEntity[] reds = new BallEntity[4];
        for (int i = 0; i < reds.Length; i++) reds[i] = Spawn("RedBallSO", new Vector2(4f + i % 2 * 0.8f, i / 2 * 0.8f));
        yield return null;
        ((BlackBallBehavior)ball.Behavior).EatenPoints = 1000;

        int most = 0;
        float end = Time.time + 6f;
        while (Time.time < end)
        {
            int held = 0;
            foreach (BallEntity red in reds)
            {
                if (red.isActiveAndEnabled && red.IsProcessing) held++;
            }
            most = Mathf.Max(most, held);
            yield return null;
        }
        Assert.Greater(most, 1);
        Assert.AreEqual(0, CountBalls("RedBall"));
    }

    [UnityTest]
    public IEnumerator InRage_ItEatsABumper()
    {
        GameObject bumper = Create("Machines/Bumper", new Vector2(5f, 0f));
        BallEntity ball = Spawn(Black);
        yield return null;
        ((BlackBallBehavior)ball.Behavior).EatenPoints = 2400;
        yield return Play(8f);
        Assert.IsTrue(bumper == null);
    }

    [UnityTest]
    public IEnumerator Gone_ItLetsItsPreyGo()
    {
        BallEntity ball = Spawn(Black);
        BallEntity red = Spawn("RedBallSO", new Vector2(0.9f, 0f));
        while (!red.IsProcessing) yield return null;
        BallPoolManager.Instance.ReleaseBall(ball);
        yield return null;
        Assert.IsFalse(red.IsProcessing);
        Assert.IsTrue(red.Collider.enabled);
        Assert.AreEqual(1f, red.transform.localScale.x, 0.01f);
    }

    [UnityTest]
    public IEnumerator ABallShit_ComesFirst_AndGivesNoPoints()
    {
        BallEntity ball = Spawn(Black);
        Spawn("RedBallSO", new Vector2(-3f, 0f));
        Spawn("BallShitSO", new Vector2(12f, 0f));
        float end = Time.time + 6f;
        while (CountBalls("BallShit") > 0 && Time.time < end) yield return null;
        Assert.AreEqual(0, CountBalls("BallShit"));
        Assert.AreEqual(1, CountBalls("RedBall"), "it was closer, but it smells less");
        Assert.AreEqual(0, ball.Behavior.GetPointValue(ball));
    }

    [UnityTest]
    public IEnumerator ABallShit_AttractsOnlyTheNearestOne()
    {
        BallEntity far = Spawn(Black, new Vector2(-6f, 0f));
        Spawn(Black);
        BallEntity bait = Spawn("BallShitSO", new Vector2(10f, 0f));
        float end = Time.time + 5f;
        while (CountBalls("BallShit") > 0 && Time.time < end)
        {
            Assert.Greater(Vector2.Distance(far.Rb.position, bait.Rb.position), 11f, "the other one does not come");
            yield return null;
        }
        Assert.AreEqual(0, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator ABallShit_TheNearestCannotEat_AttractsTheNextOne()
    {
        Spawn(Black, new Vector2(6f, 4f)); // Too small
        BallEntity big = Spawn(Black);
        ((BlackBallBehavior)big.Behavior).EatenPoints = 1200;
        ((BallShitBehavior)Spawn("BallShitSO", new Vector2(10f, 4f)).Behavior).Level = 2;
        yield return Play(5f);
        Assert.AreEqual(0, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator AYellowBall_IsSafe_AsLongAsItHasAGenerator()
    {
        Create("Managers/Energy&Tick");
        GameObject generator = Create("Machines/GeneratorMachine", new Vector2(9f, 0f));
        BallEntity yellow = Spawn("YellowBallSO", new Vector2(6f, 0f));
        BallPlayModeTests.Spawn(Black);
        yield return Play(28f);
        Assert.IsTrue(((YellowBallBehavior)yellow.Behavior).IsPowered);
        Assert.AreEqual(1, CountBalls("YellowBall"));

        Object.Destroy(generator);
        yield return Play(10f);
        Assert.AreEqual(1, CountBalls("YellowBall"), "the player has time to bring a generator back");
        yield return Play(20f);
        Assert.AreEqual(0, CountBalls("YellowBall"));
    }

    [UnityTest]
    public IEnumerator InAPen_WithoutFood_ItStarves_AndLeavesABallShit()
    {
        PenMachine pen = Create("Machines/PenMachine").GetComponent<PenMachine>();
        pen.CurrentEnergy = pen.MaxStorage;
        BallEntity ball = Spawn(Black, pen.Center);
        yield return null;
        ((BlackBallBehavior)ball.Behavior).EatenPoints = 40;
        yield return Play(45f);
        Assert.AreEqual(1, CountBalls("BlackBall"), "hungry, but alive");

        // One meal, and it can wait again
        Spawn("RedBallSO", pen.Center + new Vector2(1.5f, 0f));
        yield return Play(30f);
        Assert.AreEqual(1, CountBalls("BlackBall"));
        Assert.AreEqual(0, CountBalls("RedBall"));

        yield return Play(38f);
        Assert.AreEqual(0, CountBalls("BlackBall"));
        Assert.AreEqual(1, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator ABigOne_LeavesABigBallShit()
    {
        PenMachine pen = Create("Machines/PenMachine").GetComponent<PenMachine>();
        BallEntity ball = Spawn(Black, pen.Center);
        yield return null;
        ((BlackBallBehavior)ball.Behavior).EatenPoints = 1000;
        float end = Time.time + 75f;
        while (CountBalls("BallShit") == 0 && Time.time < end)
        {
            pen.CurrentEnergy = pen.MaxStorage;
            yield return null;
        }
        foreach (BallEntity other in BallSystem.Balls) Assert.AreEqual(2, ((BallShitBehavior)other.Behavior).Level);
        Assert.AreEqual(1, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator ABallShitBiggerThanIt_IsNotFood()
    {
        BallEntity ball = Spawn(Black);
        ((BallShitBehavior)Spawn("BallShitSO", new Vector2(5f, 0f)).Behavior).Level = 3;
        yield return Play(4f);
        Assert.AreEqual(1, CountBalls("BallShit"));

        ((BlackBallBehavior)ball.Behavior).EatenPoints = 3000;
        yield return Play(8f);
        Assert.AreEqual(0, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator Free_WithoutFood_ItDoesNotStarve()
    {
        Create("Main/ZONE");
        Spawn(Black);
        yield return Play(90f);
        Assert.AreEqual(1, CountBalls("BlackBall"));
    }
}
