using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The fire ball: a ball that stays next to a lit Sun becomes one, and it makes a machine strike twice in each measure.
/// </summary>
public class FireBallTests : BallPlayModeTests
{
    // A ball born on the Sun burns at once
    private static readonly Vector2 OutOfReach = new Vector2(20f, 0f);

    [UnityTest]
    public IEnumerator CloseBall_BecomesAFireBall()
    {
        SunMachine sun = CreateSun();
        BallEntity ball = Spawn("RedBallSO", OutOfReach);
        yield return Hold(ball, sun, 1f, 10f);
        Assert.AreEqual(0, CountBalls("FireBall"), "too early");
        yield return Hold(ball, sun, 1f, 6f);
        Assert.AreEqual(1, CountBalls("FireBall"));
        Assert.AreEqual(0, CountBalls("RedBall"));
    }

    [UnityTest]
    public IEnumerator FarBall_StaysTheSame()
    {
        SunMachine sun = CreateSun();
        yield return Hold(Spawn("RedBallSO", OutOfReach), sun, 2.5f, 17f);
        Assert.AreEqual(0, CountBalls("FireBall"));
        Assert.AreEqual(1, CountBalls("RedBall"));
    }

    [UnityTest]
    public IEnumerator FireBall_BurnsTheBallItTouches_ButNotAnotherFireBall()
    {
        Spawn("RedBallSO", new Vector2(3f, 0f));
        Spawn("FireBallSO", Vector2.zero).Rb.linearVelocity = Vector2.right * 8f;
        yield return Play(1.5f);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(1, CountBalls("FireBall"));

        Spawn("FireBallSO", new Vector2(-6f, 6f));
        Spawn("FireBallSO", new Vector2(-9f, 6f)).Rb.linearVelocity = Vector2.right * 8f;
        yield return Play(1.5f);
        Assert.AreEqual(3, CountBalls("FireBall"));
    }

    [UnityTest]
    public IEnumerator Machine_BurnsDown_AfterSomeContacts()
    {
        MachineEntity machine = Create("Machines/GeneratorMachine").GetComponent<MachineEntity>();
        yield return null;
        for (int i = 1; i < MachineBurns.MaxBurns; i++)
        {
            BallEntity ball = Spawn("FireBallSO", new Vector2(0f, 4f));
            ball.Rb.linearVelocity = Vector2.down * 12f;
            yield return Play(0.6f);
            Assert.AreEqual(i, machine.GetComponent<MachineBurns>().Count);
            BallPoolManager.Instance.ReleaseBall(ball);
        }

        Spawn("FireBallSO", new Vector2(0f, 4f)).Rb.linearVelocity = Vector2.down * 12f;
        yield return Play(1f);
        Assert.IsTrue(machine == null);
    }

    [UnityTest]
    public IEnumerator Machine_BurnsDown_WhenAFireBallStaysAgainstIt()
    {
        MachineEntity machine = Create("Machines/GeneratorMachine").GetComponent<MachineEntity>();
        yield return null;
        BallEntity ball = Spawn("FireBallSO", new Vector2(0f, 3f));

        // Something keeps it against the machine
        for (float time = 0f; time < 5f; time += 0.1f)
        {
            ball.Rb.linearVelocity = Vector2.down;
            yield return Play(0.1f);
        }
        Assert.IsTrue(machine != null, "too early");
        Assert.Greater(machine.GetComponent<MachineBurns>().Count, 0);

        for (float time = 0f; time < 6f && machine != null; time += 0.1f)
        {
            ball.Rb.linearVelocity = Vector2.down;
            yield return Play(0.1f);
        }
        Assert.IsTrue(machine == null);
    }

    [UnityTest]
    public IEnumerator FireBall_DoesNotBurnOnTheSun()
    {
        CreateSun();
        Spawn("FireBallSO", new Vector2(3f, 0f)).Rb.linearVelocity = Vector2.left * 5f;
        yield return Play(3f);
        Assert.AreEqual(1, CountBalls("FireBall"));
    }

    [UnityTest]
    public IEnumerator Machine_StrikesTwicePerMeasure()
    {
        Create("Managers/Energy&Tick");
        GridMachine machine = Create("Machines/RedMaterialisorMachine").GetComponent<GridMachine>();
        yield return null;
        float storage = machine.MaxStorage;
        int bars = machine.Bars;
        machine.PearlBeat = 3;
        machine.FireBeat = 1;
        Assert.AreEqual(2f * storage, machine.MaxStorage, 0.001f);
        Assert.AreEqual(bars, machine.Bars, "the gauge shows one strike");
        machine.CurrentEnergy = storage;
        Assert.AreEqual(1f, machine.Charge);

        var beats = new List<int>();
        int count = 0;
        double end = PowerTickManager.Instance.BeatTime + 13d;
        while (PowerTickManager.Instance.BeatTime < end)
        {
            machine.CurrentEnergy = machine.MaxStorage;
            if (CountBalls("RedBall") > count)
            {
                count++;
                beats.Add(PowerTickManager.GetBeatInMeasure((long)PowerTickManager.Instance.BeatTime));
            }
            yield return null;
        }
        Assert.GreaterOrEqual(beats.Count, 5);
        for (int i = 0; i < beats.Count; i++)
        {
            Assert.That(beats[i], Is.EqualTo(1).Or.EqualTo(3));
            if (i > 0) Assert.AreNotEqual(beats[i - 1], beats[i]);
        }
    }

    [UnityTest]
    public IEnumerator FireAndPearl_NeverShareAPlace()
    {
        Create("Managers/Energy&Tick");
        BeatMachine machine = Create("Machines/ClickMachine").GetComponent<BeatMachine>();
        yield return null;

        // Without a pearl, the machine already strikes on beat 1
        machine.FireBeat = 1;
        Assert.AreEqual(3, machine.FireBeat);
        machine.PearlBeat = 3;
        Assert.AreEqual(1, machine.FireBeat);
        machine.PearlBeat = 0;
        Assert.AreEqual(3, machine.FireBeat);
    }

    [UnityTest]
    public IEnumerator Machine_TakesOneFireBall_AndOneGreen()
    {
        Create("Managers/Energy&Tick");
        BeatMachine machine = Create("Machines/ClickMachine").GetComponent<BeatMachine>();
        yield return null;
        BallEntity fire = Spawn("FireBallSO", new Vector2(4f, 0f));
        Assert.IsTrue(machine.CanUpgradeWith(fire));
        machine.Upgrade(fire);
        Assert.AreEqual(2, machine.FireBeat);
        Assert.IsFalse(machine.CanUpgradeWith(Spawn("FireBallSO", new Vector2(4f, 0f))));

        BallEntity green = Spawn("GreenBallSO", new Vector2(4f, 3f));
        Assert.IsTrue(machine.CanUpgradeWith(green));
        machine.Upgrade(green);
        Assert.AreNotEqual(2, machine.PearlBeat, "this place is taken");
        yield return Play(1f);
    }

    [UnityTest]
    public IEnumerator Generator_TakesNeitherFireNorGreen()
    {
        Create("Managers/Energy&Tick");
        MachineEntity generator = Create("Machines/GeneratorMachine").GetComponent<MachineEntity>();
        yield return null;
        Assert.IsFalse(generator.IsUpgradable);
        Assert.IsFalse(generator.CanUpgradeWith(Spawn("FireBallSO", new Vector2(4f, 0f))));
        Assert.IsFalse(generator.CanUpgradeWith(Spawn("GreenBallSO", new Vector2(4f, 3f))));
    }

    [UnityTest]
    public IEnumerator Save_KeepsTheFireBall()
    {
        Create("Managers/Energy&Tick");
        Create("Machines/ClickMachine").GetComponent<BeatMachine>().FireBeat = 4;
        yield return null;
        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        Assert.AreEqual(4, data.machines.Find(machine => machine.prefabName == "ClickMachine").fireBeat);
    }

    private static SunMachine CreateSun()
    {
        SunMachine.HasShownTitle = true;
        Create("Managers/Energy&Tick");
        SunMachine sun = Create("Machines/SunMachine").GetComponent<SunMachine>();
        sun.PowerOffset = 0f;
        sun.Heat = 60f;
        sun.IsLit = true;
        return sun;
    }

    /// <summary>
    /// Holds a ball at a distance from the edge of a Sun that stays hot.
    /// </summary>
    private static IEnumerator Hold(BallEntity ball, SunMachine sun, float distance, float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end)
        {
            sun.Heat = 60f;
            if (ball.isActiveAndEnabled)
            {
                ball.Rb.position = (Vector2)sun.transform.position + Vector2.right * (sun.PhysicalRadius + ball.ColliderRadius + distance);
                ball.Rb.linearVelocity = Vector2.zero;
            }
            yield return null;
        }
    }
}
