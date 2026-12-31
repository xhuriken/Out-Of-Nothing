using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The centrifuge: what it takes, what it gives and what it leaves alone.
/// </summary>
public class CentrifugeTests : BallPlayModeTests
{
    private CentrifugeMachine _machine;

    [UnityTest]
    public IEnumerator BlueAndYellow_GiveAGreenBall_OnTheSideOfTheArrow()
    {
        yield return CreateMachine();
        Spawn("BlueBallSO", Vector2.up);
        yield return Play(1f);
        Assert.AreEqual(1, CountBalls("BlueBall"), "waits for the yellow ball");
        Spawn("YellowBallSO", Vector2.left);
        yield return Play(8f);

        Assert.AreEqual(0, CountBalls("BlueBall"));
        Assert.AreEqual(0, CountBalls("YellowBall"));
        Assert.AreEqual(1, CountBalls("GreenBall"));
        Assert.AreEqual(0f, _machine.CurrentEnergy);

        // Its circle does not touch the machine
        BallEntity green = Object.FindAnyObjectByType<BallEntity>();
        Assert.IsFalse(green.IsProcessing);
        Vector2 center = ((GreenBallBehavior)green.Behavior).Center;
        Assert.Greater(center.x, 5.2f);
        Assert.AreEqual(0f, center.y, 0.3f);
    }

    [UnityTest]
    public IEnumerator WithoutEnergy_TheBallsWait()
    {
        yield return CreateMachine();
        _machine.CurrentEnergy = 0f;
        Spawn("BlueBallSO", Vector2.up);
        Spawn("YellowBallSO", Vector2.left);
        yield return Play(4f);

        Assert.AreEqual(1, CountBalls("BlueBall"));
        Assert.AreEqual(1, CountBalls("YellowBall"));
        Assert.AreEqual(0, CountBalls("GreenBall"));
    }

    /// <summary>
    /// Two generators give just enough for one strike per measure. The last two sparks leave one beat before it, when the balls must already turn.
    /// </summary>
    [UnityTest]
    public IEnumerator LastSparksStillOnTheirWay_AreEnoughToStart()
    {
        yield return CreateMachine();
        Create("Machines/GeneratorMachine", new Vector2(-3.5f, 4f));
        Create("Machines/GeneratorMachine", new Vector2(0f, 7.5f));
        Spawn("YellowBallSO", new Vector2(0f, 4f)).Rb.constraints = RigidbodyConstraints2D.FreezeAll;

        // The first measures use what the machine and the cable had
        PowerTickManager clock = PowerTickManager.Instance;
        double start = clock.BeatTime;
        float sinceStrike = 0f;
        int strikes = 0;
        while (clock.BeatTime < start + 26d)
        {
            if (CountBalls("BlueBall") == 0) Spawn("BlueBallSO", Vector2.up);
            if (CountBalls("YellowBall") == 1) ((YellowBallBehavior)Spawn("YellowBallSO", Vector2.left).Behavior).CurrentEnergy = 0f;
            yield return null;
            if (_machine.BeatsSinceStrike < sinceStrike && clock.BeatTime > start + 10d) strikes++;
            sinceStrike = _machine.BeatsSinceStrike;
        }
        Assert.AreEqual(4, strikes);
    }

    [UnityTest]
    public IEnumerator YellowBall_EntersOnlyWhenItIsThrown()
    {
        yield return CreateMachine();
        BallEntity cable = Spawn("YellowBallSO", new Vector2(0f, 2.1f));
        yield return Play(1f);
        Assert.IsFalse(cable.IsProcessing, "a cable stays outside");

        BallEntity thrown = Spawn("YellowBallSO", new Vector2(-4f, 0f));
        thrown.Rb.linearVelocity = Vector2.right * 10f;
        yield return Play(1f);
        Assert.IsTrue(thrown.IsProcessing);
        Assert.IsFalse(cable.IsProcessing);
    }

    [UnityTest]
    public IEnumerator YellowBallThatComes_KeepsItsSpark_WhenAGeneratorIsInReach()
    {
        yield return CreateMachine();
        _machine.CurrentEnergy = 0f;
        Create("Machines/GeneratorMachine", new Vector2(4.8f, 0f));
        BallEntity yellow = Spawn("YellowBallSO", new Vector2(-2.6f, 0f));
        YellowBallBehavior cable = (YellowBallBehavior)yellow.Behavior;
        yield return Play(4f);
        Assert.Greater(_machine.CurrentEnergy, 0f, "the generator feeds the machine");
        Assert.AreEqual(cable.MaxStorage, cable.CurrentEnergy, "the machine leaves the ball alone");

        yellow.Rb.linearVelocity = Vector2.right * 10f;
        yield return Play(1f);
        Assert.IsTrue(yellow.IsProcessing, "it goes in");
        Assert.AreEqual(cable.MaxStorage, cable.CurrentEnergy);
    }

    [UnityTest]
    public IEnumerator YellowBallThrownByABumper_GoesInWithItsSpark()
    {
        yield return CreateMachine();
        _machine.CurrentEnergy = 0f;
        BumperMachine bumper = Create("Machines/Bumper", new Vector2(-6f, 0f)).GetComponent<BumperMachine>();
        bumper.transform.rotation = Quaternion.FromToRotation(bumper.PushDirection, Vector2.right);
        yield return null;

        BallEntity yellow = Spawn("YellowBallSO", bumper.transform.position);
        YellowBallBehavior cable = (YellowBallBehavior)yellow.Behavior;
        yield return Play(2.5f);
        Assert.IsTrue(yellow.IsProcessing, "it is in the machine");
        Assert.AreEqual(cable.MaxStorage, cable.CurrentEnergy);
        Assert.IsNull(cable.CurrentNetwork, "the end of the second does not plug an ingredient");
    }

    [UnityTest]
    public IEnumerator YellowBallThrownByABumper_IsACableAgainAfterOneSecond()
    {
        yield return CreateMachine();
        _machine.CurrentEnergy = 0f;
        BallEntity yellow = Spawn("YellowBallSO", new Vector2(0f, 2.3f));
        YellowBallBehavior cable = (YellowBallBehavior)yellow.Behavior;
        cable.OnBumped(yellow, Vector2.up);
        for (float end = Time.time + 0.9f; Time.time < end;)
        {
            yield return null;
            Assert.IsNull(cable.CurrentNetwork);
        }
        Assert.AreEqual(cable.MaxStorage, cable.CurrentEnergy);

        yield return Play(0.5f);
        Assert.IsNotNull(cable.CurrentNetwork);
    }

    [UnityTest]
    public IEnumerator EmptyYellowBall_GoesInToo()
    {
        yield return CreateMachine();
        BallEntity yellow = Spawn("YellowBallSO", new Vector2(-4f, 0f));
        ((YellowBallBehavior)yellow.Behavior).CurrentEnergy = 0f;
        yellow.Rb.linearVelocity = Vector2.right * 10f;
        yield return Play(1f);
        Assert.IsTrue(yellow.IsProcessing);
    }

    [UnityTest]
    public IEnumerator YellowBall_IsNoCableInside_AndIsOneAgainOutside()
    {
        yield return CreateMachine();
        BallEntity yellow = Spawn("YellowBallSO", Vector2.left);
        YellowBallBehavior cable = (YellowBallBehavior)yellow.Behavior;
        yield return Play(1f);
        Assert.IsTrue(yellow.IsProcessing);
        Assert.IsNull(cable.CurrentNetwork);

        // The player takes the machine: at rest, it would catch the ball again
        Assert.IsTrue(_machine.OnDragStart());
        yield return Play(0.5f);
        Assert.IsFalse(yellow.IsProcessing);
        Assert.IsNotNull(cable.CurrentNetwork);
    }

    [UnityTest]
    public IEnumerator SecondBlueBall_StaysOutside()
    {
        yield return CreateMachine();
        BallEntity first = Spawn("BlueBallSO", Vector2.up);
        yield return Play(1f);
        BallEntity second = Spawn("BlueBallSO", new Vector2(-2.1f, 0f));
        yield return Play(1f);

        Assert.IsTrue(first.IsProcessing);
        Assert.IsFalse(second.IsProcessing);
    }

    [UnityTest]
    public IEnumerator TakenByThePlayer_DuringTheFusion_GivesTheTwoBallsBack()
    {
        yield return CreateMachine();
        BallEntity blue = Spawn("BlueBallSO", Vector2.up);
        BallEntity yellow = Spawn("YellowBallSO", Vector2.left);
        yield return Play(0.5f);
        float timeout = Time.time + 4f;
        while (blue.Renderer.ColorOuter == blue.Data.color && Time.time < timeout) yield return null;
        yield return Play(0.5f);
        Assert.AreNotEqual(blue.Data.color, blue.Renderer.ColorOuter, "the fusion runs");

        Assert.IsTrue(_machine.OnDragStart());
        Assert.IsFalse(blue.IsProcessing || yellow.IsProcessing);
        Assert.AreEqual(blue.Data.color, blue.Renderer.ColorOuter);
        Assert.AreEqual(yellow.Data.color, yellow.Renderer.ColorOuter);
        Assert.AreEqual(0, CountBalls("GreenBall"));
        Assert.AreEqual(_machine.ConsumptionPerAction, _machine.CurrentEnergy, "only a strike is paid");
    }

    [UnityTest]
    public IEnumerator Recipe_GivesTheMachine()
    {
        yield return null;
        CraftRecipeSO recipe = AssetDatabase.LoadAssetAtPath<CraftRecipeSO>("Assets/_Project/Scripts/Data/CraftData/Centrifuge.asset");
        Assert.IsNotNull(recipe.resultPrefab.GetComponent<CentrifugeMachine>());
        Assert.AreEqual(3, recipe.requirements.Count);
    }

    private IEnumerator CreateMachine()
    {
        Create("Managers/Energy&Tick");
        _machine = Create("Machines/CentrifugeMachine").GetComponent<CentrifugeMachine>();
        _machine.CurrentEnergy = _machine.ConsumptionPerAction;
        yield return null;
    }
}
