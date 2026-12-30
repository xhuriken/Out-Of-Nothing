using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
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

    [UnityTest]
    public IEnumerator FullCharge_TakesOneMeasure(
        [Values("RedMaterialisorMachine", "ClickMachine", "BlueMachine", "PressMachine", "CentrifugeMachine", "AcceleratorMachine")] string prefab)
    {
        GridMachine machine = Create("Machines/" + prefab).GetComponent<GridMachine>();
        yield return null;

        Assert.AreEqual(machine.MaxStorage, machine.ConsumptionPerAction);
        Assert.AreEqual(PowerTickManager.TicksPerBeat * PowerTickManager.BeatsPerMeasure, machine.ConsumptionPerAction / machine.InputTransferSpeed, 0.001f);
    }

    [UnityTest]
    public IEnumerator Places_DoNotTurnWithTheMachine([Values(0f, 90f, 180f, 270f)] float angle)
    {
        Transform machine = Create("Machines/ClickMachine").transform;
        machine.rotation = Quaternion.Euler(0f, 0f, angle);
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        yield return null;

        Vector2[] sides = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        for (int i = 0; i < sides.Length; i++)
        {
            Vector2 place = gauge.GetPlace(i + 1) - gauge.transform.position;
            Assert.AreEqual(1f, Vector2.Dot(place.normalized, sides[i]), 0.001f, $"beat {i + 1}");
            Assert.AreEqual(i + 1, gauge.GetNearestBeat((Vector2)gauge.transform.position + sides[i] * 3f));
        }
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
