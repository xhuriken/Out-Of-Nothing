using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The machines strike in time with the music: once per measure, on the first beat or on the one of their pearl.
/// </summary>
public class BeatTests : BallPlayModeTests
{
    // A strike shows on the frame that follows its beat
    private const float BeatTolerance = 0.1f;

    [Test]
    public void Measure_HasFourBeats()
    {
        long[] beats = { 0, 1, 2, 3, 4, 9 };
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 1, 2 }, System.Array.ConvertAll(beats, PowerTickManager.GetBeatInMeasure));
    }

    [UnityTest]
    public IEnumerator Machine_StrikesOncePerMeasure_OnItsBeat([Values(0, 1, 2, 3, 4)] int pearlBeat)
    {
        Create("Managers/Energy&Tick");
        BeatMachine machine = Create("Machines/RedMaterialisorMachine").GetComponent<BeatMachine>();
        machine.PearlBeat = pearlBeat;
        List<double> strikes = new List<double>();
        yield return PlayBeats(13f, () =>
        {
            machine.CurrentEnergy = machine.MaxStorage;
            if (CountBalls("RedBall") > strikes.Count) strikes.Add(PowerTickManager.Instance.BeatTime);
        });

        Assert.GreaterOrEqual(strikes.Count, 3);
        for (int i = 0; i < strikes.Count; i++)
        {
            double beat = System.Math.Floor(strikes[i]);
            Assert.AreEqual(beat, strikes[i], BeatTolerance, "exactly on a beat");
            Assert.AreEqual(Mathf.Max(1, pearlBeat), PowerTickManager.GetBeatInMeasure((long)beat));
            if (i > 0) Assert.AreEqual(PowerTickManager.BeatsPerMeasure, strikes[i] - strikes[i - 1], BeatTolerance);
        }
    }

    /// <summary>
    /// The journal shows the gauge of a prefab: nothing wakes the machine up here.
    /// </summary>
    [Test]
    public void Gauge_HasOneBarPerSparkOfThePrice()
    {
        (string Prefab, int Bars)[] machines =
        {
            ("RedMaterialisorMachine", 2), ("ClickMachine", 2), ("BlueMachine", 4), ("PressMachine", 4), ("CentrifugeMachine", 8), ("AcceleratorMachine", 8)
        };
        foreach ((string prefab, int bars) in machines)
        {
            GridMachine machine = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Machines/" + prefab + ".prefab").GetComponent<GridMachine>();
            Assert.AreEqual(bars, machine.Bars, prefab);
            Assert.AreEqual(bars * EnergyNetwork.SparkEnergy, machine.ConsumptionPerAction, prefab);
            Assert.AreEqual(machine.ConsumptionPerAction, machine.MaxStorage, prefab);
        }
    }

    [UnityTest]
    public IEnumerator TestSpawner_TakesNoSpark_AndKeepsItsGauge()
    {
        Create("Managers/Energy&Tick");
        RedMaterialisatorMachine machine = Create("Machines/RedMaterialisorMachine").GetComponent<RedMaterialisatorMachine>();
        Assert.IsTrue(machine.AcceptsSparks);

        BallEntity blue = Spawn("BlueBallSO", new Vector2(8f, 0f));
        machine.SetTestBall(blue.Data);
        yield return null;
        Assert.IsFalse(machine.AcceptsSparks);
        Assert.AreEqual(2, machine.Bars);
        Assert.AreEqual(1f, machine.Charge);
    }

    [UnityTest]
    public IEnumerator Beats_StayInTheSpaces_ClockwiseFromTheHighest([Values(0f, 30f, 45f, 60f, 180f, 285f)] float angle)
    {
        Transform machine = Create("Machines/ClickMachine").transform;
        machine.rotation = Quaternion.Euler(0f, 0f, angle);
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        yield return Play(0.6f);

        Vector2 center = gauge.transform.position;
        Assert.LessOrEqual(Vector2.Angle(Vector2.up, (Vector2)gauge.GetPlace(1) - center), 45.1f);
        for (int beat = 1; beat <= PowerTickManager.BeatsPerMeasure; beat++)
        {
            Vector2 place = gauge.GetPlace(beat);
            Vector2 onGauge = gauge.transform.InverseTransformPoint(place);
            Assert.AreEqual(0f, Mathf.Min(Mathf.Abs(onGauge.x), Mathf.Abs(onGauge.y)), 0.01f, $"beat {beat} is between two quarters");
            Assert.AreEqual(-90f, Vector2.SignedAngle(place - center, (Vector2)gauge.GetPlace(beat + 1) - center), 0.1f);
            Assert.AreEqual(beat, gauge.GetNearestBeat(place));
        }
    }

    [UnityTest]
    public IEnumerator Generator_TurnsOneBarOffPerSpark_AndStaysFullWithNobodyToFeed()
    {
        Create("Managers/Energy&Tick");
        GeneratorMachine generator = Create("Machines/GeneratorMachine").GetComponent<GeneratorMachine>();
        Assert.AreEqual(4, generator.Bars);
        yield return PlayBeats(5f, () => Assert.AreEqual(1f, generator.Charge, "nobody to feed"));

        // Always empty, the machine takes every spark
        MachineEntity machine = Create("Machines/BlueMachine", Vector2.right * 4.5f).GetComponent<MachineEntity>();
        yield return PlayBeats(5f, () => machine.CurrentEnergy = 0f);
        yield return PlayBeats(8f, () =>
        {
            machine.CurrentEnergy = 0f;
            long tick = PowerTickManager.Instance.CurrentTickCount;
            bool isRefilled = tick % 16 >= 14;
            Assert.AreEqual(isRefilled ? 1f : 1f - PowerTickManager.GetBeatInMeasure(tick / PowerTickManager.TicksPerBeat) / 4f, generator.Charge);
        });
        Object.Destroy(machine.gameObject);

        // This one wants two sparks per measure: two bars go off, no more
        machine = Create("Machines/RedMaterialisorMachine", Vector2.right * 4.5f).GetComponent<MachineEntity>();
        yield return PlayBeats(8f, () => { });
        float lowest = 1f;
        yield return PlayBeats(8f, () => lowest = Mathf.Min(lowest, generator.Charge));
        Assert.AreEqual(0.5f, lowest);
        Object.Destroy(machine.gameObject);
        yield return PlayBeats(8.5f, () => { });
        yield return PlayBeats(5f, () => Assert.AreEqual(1f, generator.Charge, "nobody wants its sparks anymore"));
    }

    [UnityTest]
    public IEnumerator YellowBall_IsDarkWithoutItsSpark_ThenTakesItsOwnColorBack()
    {
        BallEntity ball = Spawn("YellowBallSO");
        YellowBallBehavior battery = (YellowBallBehavior)ball.Behavior;
        Color full = ball.Renderer.ColorOuter;
        Assert.AreEqual(EnergyNetwork.SparkEnergy, battery.CurrentEnergy, "a new ball is full");

        battery.CurrentEnergy = 0f;
        yield return Play(0.5f);
        Color empty = ball.Renderer.ColorOuter;
        Assert.Less(empty.maxColorComponent, full.maxColorComponent * 0.6f, "dark");
        Assert.Less(empty.b, empty.g * 0.5f, "and still yellow: gray is for the BallShit");

        battery.CurrentEnergy = battery.MaxStorage;
        yield return Play(0.5f);
        Assert.IsTrue(ball.Renderer.ColorOuter == full);
    }

    [UnityTest]
    public IEnumerator Press_BitesOneBallPerBeat_ThenSlamsOnTheFirst()
    {
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        PressMachine press = Create("Machines/PressMachine").GetComponent<PressMachine>();
        BallCaptureHandler handler = press.GetComponent<BallCaptureHandler>();
        press.CurrentEnergy = press.MaxStorage;
        yield return null;

        List<double> bites = new List<double>();
        double slam = 0;
        int stored = 0;
        yield return PlayBeats(12f, () =>
        {
            if (press.StoredBalls > stored) bites.Add(PowerTickManager.Instance.BeatTime);
            if (press.StoredBalls < stored && slam == 0) slam = PowerTickManager.Instance.BeatTime;
            stored = press.StoredBalls;
            if (slam == 0 && stored < 3 && handler.CapturedBall == null && CountBalls("RedBall") == 0) Spawn("RedBallSO", press.CapturePosition);
        });

        Assert.AreEqual(3, bites.Count);
        foreach (double bite in bites) Assert.AreEqual(System.Math.Floor(bite), bite, BeatTolerance, "exactly on a beat");
        Assert.AreEqual(1d, bites[1] - bites[0], BeatTolerance);
        Assert.AreEqual(1d, bites[2] - bites[1], BeatTolerance);
        Assert.AreEqual(1, PowerTickManager.GetBeatInMeasure((long)slam));
        Assert.AreEqual(1, CountBalls("BrownBall"));
        Assert.AreEqual(0f, press.CurrentEnergy);
    }

    [UnityTest]
    public IEnumerator ColoredBumper_PushesOnlyItsColor()
    {
        BumperMachine bumper = Create("Machines/Bumper").GetComponent<BumperMachine>();
        BallEntity red = Spawn("RedBallSO", new Vector2(-3f, 0f));
        BallEntity blue = Spawn("BlueBallSO", new Vector2(-3f, 6f));
        bumper.Filter = blue.Data;
        yield return null;

        red.Throw(Vector2.right * 13f);
        yield return Play(0.3f);
        Assert.Greater(red.Rb.linearVelocity.x, 5f, "the red ball goes through");
        Assert.AreEqual(0f, red.Rb.linearVelocity.y, 0.1f);

        blue.Rb.position = new Vector2(-3f, 0f);
        blue.Throw(Vector2.right * 13f);
        yield return Play(0.45f);
        Assert.Greater(Vector2.Dot(blue.Rb.linearVelocity, bumper.PushDirection), 10f);
    }

    private static IEnumerator PlayBeats(float beats, System.Action onFrame)
    {
        double end = PowerTickManager.Instance.BeatTime + beats;
        while (PowerTickManager.Instance.BeatTime < end)
        {
            yield return null;
            onFrame();
        }
    }
}
