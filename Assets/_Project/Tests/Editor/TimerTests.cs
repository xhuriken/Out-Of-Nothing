using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The blue ball on a machine: a timer that lets it strike in one measure out of 2, 4 or 8. On a bumper, it counts the balls.
/// </summary>
public class TimerTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator Machine_StrikesOncePerTurnOfTheTimer([Values(2, 4)] int measures)
    {
        GridMachine machine = CreateMachine();
        yield return null;
        machine.TimerBeat = 3;
        machine.TimerMeasures = measures;
        machine.TimerStep = 0;

        var beats = new List<long>();
        yield return CollectStrikes(machine, beats, (2 * measures + 1) * PowerTickManager.BeatsPerMeasure);
        Assert.GreaterOrEqual(beats.Count, 2);
        for (int i = 0; i < beats.Count; i++)
        {
            Assert.AreEqual(3, PowerTickManager.GetBeatInMeasure(beats[i]));
            if (i > 0) Assert.AreEqual(measures * PowerTickManager.BeatsPerMeasure, beats[i] - beats[i - 1]);
        }
    }

    [UnityTest]
    public IEnumerator TimerAndFire_StrikeTwiceInTheSameMeasure()
    {
        GridMachine machine = CreateMachine();
        yield return null;
        machine.TimerBeat = 1;
        machine.FireBeat = 3;
        machine.TimerStep = 0;

        var beats = new List<long>();
        yield return CollectStrikes(machine, beats, 20);
        var measures = new Dictionary<long, int>();
        foreach (long beat in beats)
        {
            long measure = beat / PowerTickManager.BeatsPerMeasure;
            measures.TryGetValue(measure, out int count);
            measures[measure] = count + 1;
            Assert.AreEqual(0, measure % 2, "a silent measure");
        }
        Assert.AreEqual(2, measures[2]);
    }

    [UnityTest]
    public IEnumerator GreenAndBlue_NeverTogether()
    {
        BeatMachine machine = CreateMachine();
        yield return null;
        BallEntity green = Spawn("GreenBallSO", new Vector2(4f, 0f));
        BallEntity blue = Spawn("BlueBallSO", new Vector2(4f, 3f));
        Assert.IsTrue(machine.CanUpgradeWith(green));
        Assert.IsTrue(machine.CanUpgradeWith(blue));

        machine.PearlBeat = 2;
        Assert.IsFalse(machine.CanUpgradeWith(blue));
        machine.PearlBeat = 0;
        machine.TimerBeat = 2;
        Assert.IsFalse(machine.CanUpgradeWith(green));
        Assert.IsTrue(machine.CanUpgradeWith(Spawn("FireBallSO", new Vector2(4f, -3f))));
    }

    [UnityTest]
    public IEnumerator NewTimer_CountsTwoMeasures_AndEachChangeDoublesThem()
    {
        BeatMachine machine = CreateMachine();
        yield return Play(1f);
        machine.Upgrade(Spawn("BlueBallSO", new Vector2(4f, 0f)));
        Assert.AreEqual(2, machine.TimerBeat);
        foreach (int measures in new[] { 2, 4, 8, 2 })
        {
            Assert.AreEqual(measures, machine.TimerMeasures);
            Assert.Less(machine.TimerProgress, 1f / measures, "it starts again");
            machine.ChangeTimer();
        }
    }

    [UnityTest]
    public IEnumerator Save_KeepsTheTimer()
    {
        BeatMachine machine = CreateMachine();
        yield return Play(1f);
        machine.TimerBeat = 4;
        machine.TimerMeasures = 8;
        machine.TimerStep = 5;
        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        MachineSaveData saved = data.machines.Find(other => other.prefabName == "RedMaterialisorMachine");
        Assert.AreEqual(4, saved.timerBeat);
        Assert.AreEqual(8, saved.timerMeasures);
        Assert.AreEqual(5, saved.timerStep);
    }

    /// <summary>
    /// Whatever the moment they come: the music does not count.
    /// </summary>
    [UnityTest]
    public IEnumerator Bumper_TurnsOneBallOutOfTwo()
    {
        BumperMachine bumper = CreateBumper();
        BallEntity red = Spawn("RedBallSO", new Vector2(-3f, 0f));
        yield return null;
        bumper.TimerBeat = 2;
        bumper.TimerStep = 0;

        for (int ball = 0; ball < 6; ball++)
        {
            yield return PlayTo(ball * 2.3d + 1d);
            red.Rb.position = new Vector2(-3f, 0f);
            red.Throw(Vector2.right * 13f);
            yield return Play(0.65f); // It holds the ball until the next half beat

            bool isTurned = Vector2.Dot(red.Rb.linearVelocity, bumper.PushDirection) > 10f;
            Assert.AreEqual(ball % 2 == 1, isTurned, $"ball {ball}");
            if (!isTurned) Assert.AreEqual(0f, red.Rb.linearVelocity.y, 0.1f, "it goes through");
        }
    }

    [UnityTest]
    public IEnumerator Bumper_ThrowsTheBallThatWaitsOnIt_WhenItLightsUp()
    {
        BumperMachine bumper = CreateBumper();
        bumper.PearlBeat = 3;
        BallEntity red = Spawn("RedBallSO", bumper.transform.position);

        yield return PlayTo(1.9d);
        Assert.IsFalse(red.IsProcessing, "the bumper is off");
        Assert.Less(red.Rb.linearVelocity.magnitude, 0.1f);

        // Beat 3
        yield return PlayTo(2.2d);
        Assert.IsTrue(red.IsProcessing || red.Rb.linearVelocity.magnitude > 10f, $"thrown at once, awake: {red.Rb.IsAwake()}");
    }

    [UnityTest]
    public IEnumerator Bumper_IsOnlyLitOnTheBeatOfItsPearl()
    {
        BumperMachine bumper = CreateBumper();
        Shapes.ShapeRenderer edge = bumper.transform.Find("Visual").GetComponent<Shapes.ShapeRenderer>();
        Color lit = edge.Color;
        yield return PlayTo(2.5d);
        Assert.IsTrue(bumper.IsLit, "always lit without a pearl");

        bumper.PearlBeat = 2;
        for (int beat = 4; beat < 12; beat++)
        {
            yield return PlayTo(beat + 0.5d);
            bool isItsBeat = PowerTickManager.GetBeatInMeasure(beat) == 2;
            Assert.AreEqual(isItsBeat, bumper.IsLit, $"beat {beat}");
            Assert.AreEqual(lit.maxColorComponent * (isItsBeat ? 1f : BeatGauge.DarkLight), edge.Color.maxColorComponent, 0.01f, $"beat {beat}");
        }
    }

    private static BumperMachine CreateBumper()
    {
        Create("Managers/Energy&Tick");
        return Create("Machines/Bumper").GetComponent<BumperMachine>();
    }

    /// <summary>
    /// Lets the game run up to a beat, counted from the start.
    /// </summary>
    private static IEnumerator PlayTo(double beat)
    {
        while (PowerTickManager.Instance.BeatTime < beat) yield return null;
    }

    private static GridMachine CreateMachine()
    {
        Create("Managers/Energy&Tick");
        return Create("Machines/RedMaterialisorMachine").GetComponent<GridMachine>();
    }

    /// <summary>
    /// Feeds a machine for some beats, and notes the beats it makes a ball on.
    /// </summary>
    private static IEnumerator CollectStrikes(GridMachine machine, List<long> beats, int duration)
    {
        int count = CountBalls("RedBall");
        double end = PowerTickManager.Instance.BeatTime + duration;
        while (PowerTickManager.Instance.BeatTime < end)
        {
            machine.CurrentEnergy = machine.MaxStorage;
            if (CountBalls("RedBall") > count)
            {
                count++;
                beats.Add((long)PowerTickManager.Instance.BeatTime);
            }
            yield return null;
        }
    }
}
