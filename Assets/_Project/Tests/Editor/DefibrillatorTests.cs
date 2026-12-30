using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The defibrillator: six souls and a body give a black ball.
/// </summary>
public class DefibrillatorTests : BallPlayModeTests
{
    private static readonly string[] Souls = { "RedBallSO", "BlueBallSO", "GreenBallSO", "BrownBallSO", "OrangeBallSO", "PurpleBallSO" };

    private DefibrillatorMachine _machine;

    [UnityTest]
    public IEnumerator SixSouls_AndABody_GiveABlackBall()
    {
        yield return CreateMachine();
        yield return Fill();
        yield return Shock(3);
        yield return Play(6f);
        Assert.AreEqual(1, CountBalls("BlackBall"));
        Assert.AreEqual(1, Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Length, "nothing else is left");

        BallEntity black = Object.FindAnyObjectByType<BallEntity>();
        Assert.IsFalse(black.IsProcessing);
        Assert.Greater(black.Rb.position.x, 3f, "it left on the side of the arrow");
        Assert.AreEqual(0, _machine.Shocks);
    }

    [UnityTest]
    public IEnumerator Colors_OnlyEnterByTheirOwnSide()
    {
        yield return CreateMachine();
        BallEntity red = Spawn("RedBallSO", GetEntry(3));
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
        Assert.AreEqual(7, Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator OneColorMissing_NothingHappens()
    {
        yield return CreateMachine();
        yield return Fill(5);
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

    private static Vector2 GetEntry(int entry) => Quaternion.Euler(0f, 0f, entry * 60f + 30f) * Vector2.right * 3.05f;

    private static IEnumerator Fill(int count = 6)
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
