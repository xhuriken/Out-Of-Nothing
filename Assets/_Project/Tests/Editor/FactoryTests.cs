using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// A factory keeps its own pace without any module, and its ghosts only show what it can really make.
/// </summary>
public class FactoryTests : BallPlayModeTests
{
    private const float Measure = 2.67f;

    private BlueOscillator _blue;
    private RedMaterialisatorMachine _red;

    /// <summary>
    /// Makes a red ball in each measure, right in front of an oscillator.
    /// </summary>
    private IEnumerator CreateLine()
    {
        Create("Managers/Energy&Tick");
        yield return null;
        _red = Create("Machines/RedMaterialisorMachine").GetComponent<RedMaterialisatorMachine>();
        _blue = Create("Machines/BlueMachine", new Vector2(4.5f, 0f)).GetComponent<BlueOscillator>();
        yield return null;
        _red.SetTestBall(AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/RedBallSO.asset"));
    }

    [UnityTest]
    public IEnumerator AFullMachineMakesTheOneBeforeWait()
    {
        yield return CreateLine();
        yield return Play(8f * Measure);
        Assert.That(CountBalls("RedBall"), Is.InRange(2, 3), "one inside, and one or two at the door");
        Assert.AreEqual(0, CountBalls("BlueBall"));
        Assert.Greater(_red.WaitingBalls, 0);

        // With its current, everything goes again and nothing is left behind
        for (float end = Time.time + 8f * Measure; Time.time < end;)
        {
            _blue.CurrentEnergy = _blue.MaxStorage;
            yield return null;
        }
        Assert.Greater(CountBalls("BlueBall"), 5);
        Assert.That(CountBalls("RedBall"), Is.InRange(0, 3));
    }

    /// <summary>
    /// Nobody chooses a beat: each ball gives the start of the machine that takes it, and the line still makes one ball per measure.
    /// </summary>
    [UnityTest]
    public IEnumerator TheBallGivesTheStart()
    {
        yield return CreateLine();
        List<double> waits = new List<double>();
        List<double> strikes = new List<double>();
        double since = 0d;
        float last = Mathf.Infinity;
        BallCaptureHandler holder = _blue.GetComponent<BallCaptureHandler>();
        for (float end = Time.time + 6f * Measure; Time.time < end;)
        {
            _blue.CurrentEnergy = _blue.MaxStorage;
            bool isReady = holder.HoldsBall;
            yield return null;
            double now = PowerTickManager.Instance.BeatTime;
            if (!isReady && holder.HoldsBall) since = now;
            if (_blue.BeatsSinceStrike < last && !float.IsInfinity(_blue.BeatsSinceStrike))
            {
                strikes.Add(now);
                waits.Add(now - since);
            }
            last = _blue.BeatsSinceStrike;
        }
        Assert.GreaterOrEqual(strikes.Count, 4);
        for (int i = 1; i < strikes.Count; i++)
        {
            Assert.AreEqual(4d, strikes[i] - strikes[i - 1], 0.1d);
            Assert.Less(waits[i], 1.7d, "it does not wait for the next measure");
        }
    }

    [UnityTest]
    public IEnumerator AGhostOnlyLeavesAMachineThatGetsAllItsBalls()
    {
        yield return CreateLine();
        CentrifugeMachine green = Create("Machines/CentrifugeMachine", new Vector2(10f, 0f)).GetComponent<CentrifugeMachine>();
        yield return Play(0.2f);
        GhostPlan plan = new GhostPlan();
        plan.Find(true);
        Assert.IsTrue(plan.Trips.Any(trip => trip.Source == _blue && trip.Taker == green && trip.IsWaiting), "the blue ones wait for a yellow one");
        Assert.IsFalse(plan.Trips.Any(trip => trip.Source == green));

        // A yellow ball comes from the other side
        RedMaterialisatorMachine yellow = Create("Machines/RedMaterialisorMachine", new Vector2(10f, -5f)).GetComponent<RedMaterialisatorMachine>();
        yellow.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        yield return null;
        yellow.SetTestBall(AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/YellowBallSO.asset"));
        yield return Play(0.2f);
        plan.Find(true);
        GhostTrip result = plan.Trips.Single(trip => trip.Source == green);
        Assert.AreEqual("GreenBall", result.Ball.id);
        Assert.AreEqual(1f, result.Rate);
        Assert.AreEqual(1f, result.Lost, "nobody takes the green ones");
        Assert.IsFalse(plan.Trips.Any(trip => trip.Taker == green && trip.IsWaiting));
    }
}
