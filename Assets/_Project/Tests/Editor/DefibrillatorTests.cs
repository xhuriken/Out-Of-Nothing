using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The defibrillator: a red, a blue and a green ball and a body give a black ball.
/// </summary>
public class DefibrillatorTests : BallPlayModeTests
{
    private static readonly string[] Souls = { "RedBallSO", "BlueBallSO", "GreenBallSO" };

    private DefibrillatorMachine _machine;

    [UnityTest]
    public IEnumerator ThreeSouls_AndABody_GiveABlackBall()
    {
        yield return CreateMachine();
        yield return Fill();
        yield return Shock(3);
        yield return Play(7f);
        Assert.AreEqual(1, CountBalls("BlackBall"));
        Assert.AreEqual(1, Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Length, "nothing else is left");

        BallEntity black = Object.FindAnyObjectByType<BallEntity>();
        Assert.IsFalse(black.IsProcessing);
        Assert.Less(black.Rb.position.y, -3f, "it left between the blue and the green side");
        Assert.AreEqual(0, _machine.Shocks);
    }

    [UnityTest]
    public IEnumerator Colors_OnlyEnterByTheirOwnSide()
    {
        yield return CreateMachine();
        BallEntity red = Spawn("RedBallSO", GetEntry(1));
        yield return Play(0.2f);
        Assert.IsFalse(red.IsProcessing);
        BallPoolManager.Instance.ReleaseBall(red);

        red = Spawn("RedBallSO", GetEntry(0));
        yield return Play(0.2f);
        Assert.IsTrue(red.IsProcessing);
    }

    [UnityTest]
    public IEnumerator WithoutEnergy_TheHeartStops_ButKeepsItsBalls()
    {
        yield return CreateMachine();
        yield return Fill();
        yield return Shock(2);
        _machine.CurrentEnergy = 0f;
        yield return Play(4f);
        Assert.AreEqual(0, _machine.Shocks);
        Assert.AreEqual(0, CountBalls("BlackBall"));
        Assert.AreEqual(4, Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator BetweenTwoSparks_TheHeartGoesOn()
    {
        yield return CreateMachine();
        yield return Fill();
        yield return Shock(2);

        // Not enough for a shock, but a spark just came
        _machine.CurrentEnergy = EnergyNetwork.SparkEnergy;
        _machine.Port.ArrivalBeat = PowerTickManager.Instance.BeatTime;
        yield return Play(3f);
        Assert.AreEqual(2, _machine.Shocks);
    }

    [UnityTest]
    public IEnumerator OneColorMissing_NothingHappens()
    {
        yield return CreateMachine();
        yield return Fill(2);
        yield return Play(3f);
        Assert.AreEqual(0, _machine.Shocks);
        Assert.AreEqual(_machine.MaxStorage, _machine.CurrentEnergy);
    }

    private IEnumerator CreateMachine()
    {
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        _machine = Create("Machines/DefibrillatorMachine").GetComponent<DefibrillatorMachine>();
        _machine.CurrentEnergy = _machine.MaxStorage;
        yield return null;
    }

    private static Vector2 GetEntry(int entry) => Quaternion.Euler(0f, 0f, entry * 120f + 90f) * Vector2.right * 3.2f;

    private static IEnumerator Fill(int count = 3)
    {
        for (int i = 0; i < count; i++) Spawn(Souls[i], GetEntry(i));
        Spawn("BallShitSO", new Vector2(3.4f, 0f));
        yield return Play(0.7f);
    }

    /// <summary>
    /// Fills the storage again until the body got its shocks.
    /// </summary>
    private IEnumerator Shock(int count)
    {
        float timeout = Time.time + 10f;
        while (_machine.Shocks < count && Time.time < timeout)
        {
            _machine.CurrentEnergy = _machine.MaxStorage;
            yield return null;
        }
        Assert.AreEqual(count, _machine.Shocks);
    }
}
