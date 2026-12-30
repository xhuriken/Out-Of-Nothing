using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Every machine takes any ball. The wrong ones come out as BallShits, but a machine never takes back what it makes.
/// </summary>
public class WrongBallTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator Oscillator_GivesABallShit()
    {
        MachineEntity machine = CreateMachine("BlueMachine");
        Spawn("OrangeBallSO", machine.CapturePosition);
        yield return Play(3f);
        Assert.AreEqual(0, CountBalls("OrangeBall"));
        Assert.AreEqual(1, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator Piston_GivesABallShit()
    {
        MachineEntity machine = CreateMachine("PistonMachine");
        Spawn("BlueBallSO", new Vector2(1.2f, 0f));
        yield return Play(3f);
        Assert.AreEqual(0, CountBalls("BlueBall"));
        Assert.AreEqual(1, CountBalls("BallShit"));
        Assert.AreEqual(0f, machine.CurrentEnergy);
    }

    [UnityTest]
    public IEnumerator Centrifuge_WithOneWrongBall_GivesABallShit()
    {
        CreateMachine("CentrifugeMachine");
        Spawn("BlueBallSO", Vector2.up);
        yield return Play(0.6f);
        Spawn("RedBallSO", Vector2.left);
        yield return Play(5f);
        Assert.AreEqual(1, CountBalls("BallShit"));
        Assert.AreEqual(0, CountBalls("GreenBall"));
        Assert.AreEqual(0, CountBalls("BlueBall") + CountBalls("RedBall"));
    }

    [UnityTest]
    public IEnumerator Accelerator_WithOneWrongBall_GivesABallShit()
    {
        CreateMachine("AcceleratorMachine");
        Spawn("GreenBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        Spawn("RedBallSO", new Vector2(0f, 1.8f));
        yield return Play(0.6f);
        Spawn("WhiteBallSo", new Vector2(0f, -1.8f));
        yield return Play(5f);
        Assert.AreEqual(1, CountBalls("BallShit"));
        Assert.AreEqual(0, CountBalls("OrangeBall") + CountBalls("PurpleBall"));
    }

    [UnityTest]
    public IEnumerator Machine_DoesNotTakeBackWhatItMakes([Values("BlueMachine:BlueBallSO", "CentrifugeMachine:GreenBallSO", "AcceleratorMachine:PurpleBallSO", "AcceleratorMachine:OrangeBallSO")] string pair)
    {
        string[] names = pair.Split(':');
        MachineEntity machine = CreateMachine(names[0]);
        BallEntity ball = Spawn(names[1], machine.CapturePosition);
        yield return Play(0.3f);
        Assert.IsFalse(ball.IsProcessing);
    }

    [UnityTest]
    public IEnumerator OneClick_TurnsABallShitIntoDust()
    {
        BallEntity ball = Spawn("BallShitSO");
        yield return null;
        ball.ReceiveClick();
        Assert.IsFalse(ball.Collider.enabled, "nothing touches it anymore");
        yield return Play(2f);
        Assert.AreEqual(0, CountBalls("BallShit"));

        // The next one from the pool is whole
        BallEntity next = Spawn("BallShitSO");
        Assert.AreEqual(1f, next.Renderer.ColorOuter.a);
        Assert.IsTrue(next.Collider.enabled);
    }

    [UnityTest]
    public IEnumerator ABigBallShit_BreaksInThree_DownToTheNormalSize()
    {
        BallEntity big = Spawn("BallShitSO");
        float radius = big.Collider.radius;
        ((BallShitBehavior)big.Behavior).Level = 2;
        Assert.Greater(big.Collider.radius, radius * 2f);
        for (int level = 1; level >= 0; level--)
        {
            yield return null;
            FindBallShit().ReceiveClick();
            yield return Play(1f);
            Assert.AreEqual(level == 1 ? 3 : 5, CountBalls("BallShit"));
        }

        // The normal ones still turn into dust
        BallEntity small = FindBallShit();
        Assert.AreEqual(radius, small.Collider.radius, 0.001f);
        small.ReceiveClick();
        yield return Play(2f);
        Assert.AreEqual(4, CountBalls("BallShit"));

        // The last one made
        static BallEntity FindBallShit()
        {
            BallEntity smallest = null;
            foreach (BallEntity ball in BallSystem.Balls)
            {
                if (smallest == null || ball.Collider.radius < smallest.Collider.radius) smallest = ball;
            }
            return smallest;
        }
    }

    [UnityTest]
    public IEnumerator Clicker_BreaksABigBallShit()
    {
        MachineEntity clicker = CreateMachine("ClickMachine");
        ((BallShitBehavior)Spawn("BallShitSO", clicker.CapturePosition).Behavior).Level = 1;
        float end = Time.time + 6f;
        while (CountBalls("BallShit") == 1 && Time.time < end) yield return null;
        yield return null;
        Assert.AreEqual(3, CountBalls("BallShit"));
    }

    [UnityTest]
    public IEnumerator Clicker_TurnsABallShitIntoDust_AndIsReadyAgain()
    {
        MachineEntity clicker = CreateMachine("ClickMachine");
        Spawn("BallShitSO", clicker.CapturePosition);
        yield return Play(4.5f);
        Assert.AreEqual(0, CountBalls("BallShit"));

        BallEntity red = Spawn("RedBallSO", clicker.CapturePosition);
        yield return Play(0.3f);
        Assert.IsTrue(red.IsProcessing);
    }

    private static MachineEntity CreateMachine(string name)
    {
        Create("Managers/Energy&Tick");
        MachineEntity machine = Create("Machines/" + name).GetComponent<MachineEntity>();
        machine.CurrentEnergy = machine.MaxStorage;
        return machine;
    }
}
