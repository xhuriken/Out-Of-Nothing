using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The machines strike in time with the music: once per measure, as soon as they can or on the beat of their pearl.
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
            if (pearlBeat > 0) Assert.AreEqual(pearlBeat, PowerTickManager.GetBeatInMeasure((long)beat));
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

    /// <summary>
    /// Three red machines around a press, on the same beat: it takes their balls at once, without moving its jaws, and keeps their pace.
    /// </summary>
    [UnityTest]
    public IEnumerator Press_KeepsThePaceOfThreeRedMachines()
    {
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        PressMachine press = Create("Machines/PressMachine").GetComponent<PressMachine>();
        yield return null;
        BallDataSO red = AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        foreach (Vector2 side in new[] { Vector2.left, Vector2.up, Vector2.down })
        {
            GameObject maker = Create("Machines/RedMaterialisorMachine", (Vector2)press.CapturePosition + side * 5f);
            maker.transform.right = -side;
            maker.GetComponent<RedMaterialisatorMachine>().SetTestBall(red);
        }

        Transform jaw = press.transform.Find("Jaw Top Right");
        Vector3 rest = jaw.localPosition;
        List<double> slams = new List<double>();
        int stored = 0;
        yield return PlayBeats(26f, () =>
        {
            press.CurrentEnergy = press.MaxStorage;
            if (press.StoredBalls is 1 or 2) Assert.Less(Vector3.Distance(rest, jaw.localPosition), 0.45f);
            if (press.StoredBalls < stored) slams.Add(PowerTickManager.Instance.BeatTime);
            stored = press.StoredBalls;
        });
        Assert.GreaterOrEqual(slams.Count, 5);
        for (int i = 1; i < slams.Count; i++) Assert.AreEqual(4d, slams[i] - slams[i - 1], BeatTolerance, "one brown ball in each measure");
        Assert.Less(CountBalls("RedBall"), 7, "none is left behind");
    }

    /// <summary>
    /// One generator gives 4 sparks per measure: a red machine wants 2 of them, an oscillator at work 4 more.
    /// </summary>
    [UnityTest]
    public IEnumerator Generator_TurnsRed_OnlyWhenTheMachinesWantMore()
    {
        Create("Managers/Energy&Tick");
        GeneratorMachine generator = Create("Machines/GeneratorMachine").GetComponent<GeneratorMachine>();
        Create("Machines/RedMaterialisorMachine", Vector2.left * 4.5f);
        Create("Machines/RedMaterialisorMachine", Vector2.up * 4.5f);
        yield return PlayBeats(16f, () => Assert.IsFalse(generator.IsOverloaded, "exactly enough"));

        GameObject third = Create("Machines/RedMaterialisorMachine", Vector2.right * 4.5f);
        yield return PlayBeats(14f, () => { });
        Assert.IsTrue(generator.IsOverloaded);
        Color color = generator.GetComponentInChildren<Shapes.Polyline>().Color;
        Assert.Greater(color.r, color.g * 1.5f);

        Object.Destroy(third);
        yield return PlayBeats(14f, () => { });
        Assert.IsFalse(generator.IsOverloaded);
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
