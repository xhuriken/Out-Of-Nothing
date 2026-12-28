using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// What balls and machines do to each other when the hand, a wall, the shop or the black hole gets involved.
/// </summary>
public class DragStateTests : InputPlayModeBench
{
    private static readonly Vector2 OnBumper = new Vector2(0f, -0.3f);

    private static BallEntity Ball(string data, Vector2 position)
    {
        return BallPoolManager.Instance.SpawnBall(Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/" + data + ".asset"), position);
    }

    private static MachineEntity Machine(string name, Vector2 position = default)
    {
        return Spawn<MachineEntity>("Prefabs/Machines/" + name + ".prefab", position);
    }

    private static BallCaptureHandler Holder(string name, Vector2 position = default)
    {
        return Machine(name, position).GetComponent<BallCaptureHandler>();
    }

    private static GameZone Zone()
    {
        GameZone zone = Spawn<GameZone>("Prefabs/Main/ZONE.prefab");
        zone.SetSize(35.5f, 20f, 0.1f);
        return zone;
    }

    /// <summary>
    /// Takes what is at the start and carries it to the end. It stays in the hand.
    /// </summary>
    private IEnumerator Carry(Vector2 start, Vector2 end)
    {
        yield return SetMouse(start);
        for (int i = 0; i <= 30; i++)
        {
            yield return SetMouse(Vector2.Lerp(start, end, i / 30f), MouseButton.Right);
        }
    }

    [UnityTest]
    public IEnumerator Bumper_ThrowsTheBallItMeetsInTheHand()
    {
        MachineEntity bumper = Machine("Bumper", new Vector2(-6f, 0f));
        BallEntity ball = Ball("RedBallSO", OnBumper);
        yield return Wait(0.2f);

        yield return Carry(bumper.transform.position, Vector2.zero);
        Assert.IsTrue(bumper.IsBeingDragged);
        yield return Wait(0.5f);
        Assert.Less(ball.Rb.position.y, -3f);
    }

    [UnityTest]
    public IEnumerator Bumper_ThrowsTheBallThatWasAlreadyThere()
    {
        // The obstacle keeps the ball on the bumper
        Machine("Bumper");
        MachineEntity obstacle = Machine("GeneratorMachine", new Vector2(0f, -1.95f));
        BallEntity ball = Ball("RedBallSO", OnBumper);
        yield return Wait(1f);
        Assert.Greater(ball.Rb.position.y, -2f);

        Object.Destroy(obstacle.gameObject);
        yield return Wait(1f);
        Assert.Less(ball.Rb.position.y, -3f);
    }

    [UnityTest]
    public IEnumerator Bumper_TakesTheBallFromTheHand()
    {
        Machine("Bumper");
        BallEntity ball = Ball("RedBallSO", new Vector2(-5f, -0.3f));
        yield return Wait(0.2f);

        yield return Carry(ball.transform.position, OnBumper);
        yield return Wait(0.5f);
        Assert.IsFalse(ball.IsBeingDragged);
        Assert.IsNull(Input.CurrentDraggedObject);
        Assert.Less(ball.Rb.position.y, -3f);
    }

    [UnityTest]
    public IEnumerator Bumper_ThrowsABlueBallAsFarAsARedOne([Values(0f, 180f)] float angle)
    {
        BallEntity red = Ball("RedBallSO", new Vector2(-8f, 5f));
        BallEntity blue = Ball("BlueBallSO", new Vector2(8f, 5f));

        // The blue ball rests first, then it goes up and down
        yield return Wait(2.5f);
        float[] distances = new float[2];
        BallEntity[] balls = { red, blue };
        for (int i = 0; i < 2; i++)
        {
            Machine("Bumper", new Vector2(i * 8f - 4f, 0f)).transform.rotation = Quaternion.Euler(0f, 0f, angle);
            balls[i].Rb.position = new Vector2(i * 8f - 4f, angle == 0f ? -0.3f : 0.3f);
        }
        yield return Wait(0.5f);
        for (int i = 0; i < 2; i++) distances[i] = Mathf.Abs(balls[i].Rb.position.y);

        Assert.Greater(distances[0], 3f);
        Assert.AreEqual(distances[0], distances[1], 0.3f);
    }

    [UnityTest]
    public IEnumerator Machine_AgainstAWall_KeepsItsBallInTheZone([Values("ClickMachine", "BlueMachine")] string name)
    {
        Spawn<Transform>("Prefabs/Managers/Energy&Tick.prefab");
        GameZone zone = Zone();
        float halfWidth = name == "BlueMachine" ? 1.57f : 1f;
        BallCaptureHandler holder = Holder(name, new Vector2(zone.MinX + halfWidth, 0f));
        MachineEntity machine = holder.GetComponent<MachineEntity>();
        machine.CurrentEnergy = machine.MaxStorage;
        yield return null;
        Ball("RedBallSO", new Vector2(zone.MinX + halfWidth * 2f + 0.36f, 0f));
        yield return Wait(0.3f);
        Assert.IsNotNull(holder.CapturedBall);

        float farthest = 0f;
        for (int frame = 0; frame < 360; frame++)
        {
            yield return null;
            foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
            {
                Assert.IsTrue(zone.Clamp(ball.transform.position, 0f) == ball.transform.position, $"{ball.transform.position} is out of the zone");
                farthest = Mathf.Max(farthest, ball.transform.position.x - machine.transform.position.x);
            }
        }
        Assert.Greater(farthest, 2f, "The ball must leave the machine.");
    }

    [UnityTest]
    public IEnumerator Ball_LeavesByTheSideOppositeToItsWayIn()
    {
        // Place of the ball from the center of the clicker, its speed, the side it came from
        (Vector2 Place, Vector2 Speed, Vector2 Side)[] cases =
        {
            (new Vector2(-1.4f, 0.4f), new Vector2(6f, 0f), Vector2.left),    // rolls straight in, not in the middle
            (new Vector2(-1.4f, 0f), Vector2.zero, Vector2.left),             // rests there
            (new Vector2(-1.4f, -0.4f), new Vector2(1f, 6f), Vector2.left),   // passes along the machine
            (new Vector2(1.4f, 0f), new Vector2(4f, 0f), Vector2.right),      // pushed by the machine
            (Vector2.zero, new Vector2(0f, -1f), Vector2.up),                 // held when the game was saved
        };
        BallCaptureHandler[] holders = new BallCaptureHandler[cases.Length];
        for (int i = 0; i < cases.Length; i++)
        {
            Vector2 position = new Vector2(i * 7f - 14f, 0f);
            holders[i] = Holder("ClickMachine", position);
            BallEntity ball = Ball("RedBallSO", (Vector2)holders[i].GetComponent<MachineEntity>().CapturePosition + cases[i].Place);
            ball.Rb.linearVelocity = cases[i].Speed;
        }
        yield return Wait(0.1f);

        for (int i = 0; i < cases.Length; i++)
        {
            Assert.IsNotNull(holders[i].CapturedBall, "case " + i);
            Assert.Less(Vector2.Distance(cases[i].Side, holders[i].EntryDirection), 0.01f, $"case {i}: {holders[i].EntryDirection}");
        }
    }

    [UnityTest]
    public IEnumerator HeldBall_FollowsTheMachineTheShopPushes()
    {
        BallCaptureHandler holder = Holder("ClickMachine");
        MachineEntity machine = holder.GetComponent<MachineEntity>();
        BallEntity ball = Ball("RedBallSO", new Vector2(-1.3f, 0f));
        yield return Wait(0.1f);
        Assert.AreSame(ball, holder.CapturedBall);

        Spawn<Shop>("Prefabs/Machines/Shop.prefab", new Vector2(2.6f, 0f));
        Vector3 start = machine.transform.position;
        yield return Wait(1f);
        for (int frame = 0; frame < 60; frame++)
        {
            yield return new WaitForEndOfFrame();
            Assert.Less(Vector2.Distance(machine.CapturePosition, ball.transform.position), 0.01f);
        }
        Assert.Greater(Vector2.Distance(start, machine.transform.position), 0.3f);
    }

    [UnityTest]
    public IEnumerator BlackHole_TakesTheBallOfAMachineOnce()
    {
        BlackHole hole = Spawn<BlackHole>("Prefabs/Machines/BlackHole.prefab");
        yield return null;
        MachineEntity machine = Machine("ClickMachine", new Vector2(3.3f, 0f));
        BallCaptureHandler holder = machine.GetComponent<BallCaptureHandler>();
        BallEntity ball = Ball("RedBallSO", new Vector2(1.94f, 0f));

        int captures = 0;
        bool wasHeld = false;
        for (int frame = 0; frame < 30; frame++)
        {
            yield return null;
            if (holder.CapturedBall != null && !wasHeld) captures++;
            wasHeld = holder.CapturedBall != null;
        }
        Assert.LessOrEqual(captures, 1);
        Assert.IsNull(holder.CapturedBall);
        Assert.IsTrue(ball.IsAttracted || !ball.gameObject.activeSelf, "The black hole must pull or eat the ball by itself.");

        // Out of the field, the machine works again
        hole.GetComponent<BlackHolePhysics>().enabled = false;
        yield return null;
        BallEntity next = Ball("RedBallSO", (Vector2)machine.CapturePosition + new Vector2(1.3f, 0f));
        yield return Wait(0.1f);
        Assert.AreSame(next, holder.CapturedBall);
    }

    [UnityTest]
    public IEnumerator NightmareBall_IsLeftAlone()
    {
        BallCaptureHandler holder = Holder("ClickMachine", new Vector2(5f, 0f));
        Machine("Bumper", new Vector2(-5f, 0f));
        yield return null;
        BallEntity[] balls = { Ball("NightmareBallSO", new Vector2(3.6f, 0f)), Ball("NightmareBallSO", new Vector2(-5f, -0.3f)) };

        for (int frame = 0; frame < 60; frame++)
        {
            yield return null;
            Assert.IsNull(holder.CapturedBall);
            foreach (BallEntity ball in balls) Assert.IsFalse(ball.IsProcessing);
        }
    }
}
