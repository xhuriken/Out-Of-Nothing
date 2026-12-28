using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks that a drag is as quick from far as from close, and that what it hits is not thrown away.
/// </summary>
public class DragSpeedTests : InputPlayModeBench
{
    private const float NormalView = 9.8f;
    private const float FarView = 45f;
    private const string Machine = "Prefabs/Machines/RedMaterialisorMachine.prefab";

    private Rigidbody2D _held;

    /// <summary>
    /// Shows a square zone that fills the height of the view, and holds an object on its left side.
    /// </summary>
    private IEnumerator Hold(string prefab, float view)
    {
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab").SetSize(view * 2f, view * 2f, 0.1f);
        Camera.main.orthographicSize = view;
        Camera.main.gameObject.AddComponent<CameraController>();

        Vector2 start = new Vector2(-view * 0.7f, 0f);
        _held = prefab == null ? SpawnRedBall(start).Rb : Spawn<MachineEntity>(prefab, start).GetComponent<Rigidbody2D>();
        yield return null;
        yield return SetMouse(start, MouseButton.Right);
        Assert.That(Input.CurrentDraggedObject, Is.Not.Null);
    }

    private static BallEntity[] SpawnCrowd(Vector2 center)
    {
        BallEntity[] crowd = new BallEntity[25];
        for (int i = 0; i < crowd.Length; i++)
        {
            crowd[i] = SpawnRedBall(center + new Vector2(i % 5 - 2, i / 5 - 2) * 0.8f);
        }
        return crowd;
    }

    private static BallEntity SpawnRedBall(Vector2 position)
    {
        return BallPoolManager.Instance.SpawnBall(Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/RedBallSO.asset"), position);
    }

    [UnityTest]
    public IEnumerator NothingSlowsADragOnAFreeWay([Values(null, Machine)] string prefab, [Values(NormalView, FarView)] float view)
    {
        yield return Hold(prefab, view);
        Vector2 target = new Vector2(view * 0.7f, 0f);
        yield return SetMouse(target, MouseButton.Right);
        yield return Wait(0.15f);

        Assert.That(Vector2.Distance(_held.position, target), Is.LessThan(view * 0.05f));
    }

    [UnityTest]
    public IEnumerator ASlowFrameDoesNotCarryTheObjectPastTheMouse()
    {
        yield return Hold(null, NormalView);

        // Five physics steps in each frame
        Time.captureDeltaTime = 0.1f;
        Vector2 target = new Vector2(NormalView * 0.5f, 0f);
        yield return SetMouse(target, MouseButton.Right);
        for (int frame = 0; frame < 5; frame++)
        {
            yield return null;
            Assert.That(_held.position.x, Is.LessThan(target.x + 0.01f));
        }
        Assert.That(_held.position.x, Is.EqualTo(target.x).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator BallsHitByAFastDragStaySlow(
        [Values(null, Machine)] string prefab,
        [Values(NormalView, FarView)] float view)
    {
        yield return Hold(prefab, view);
        BallEntity[] crowd = SpawnCrowd(Vector2.zero);

        yield return SetMouse(new Vector2(view * 0.7f, 0f), MouseButton.Right);
        for (float time = 0f; time < 1f; time += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            foreach (BallEntity ball in crowd)
            {
                // The fastest thing the game does to a ball is to send it back from the black hole, at 24
                Assert.That(ball.Passport.TrueVelocity.magnitude, Is.LessThan(25.1f));
            }
        }
    }

    [UnityTest]
    public IEnumerator BallsCrushedAgainstTheWallStayInTheZone(
        [Values(null, Machine)] string prefab,
        [Values(NormalView, FarView)] float view)
    {
        yield return Hold(prefab, view);
        BallEntity[] crowd = SpawnCrowd(new Vector2(view - 2.5f, 0f));

        // The hand goes on pushing from behind the wall. A hard hit can push a ball in the wall, but it must come back at once.
        int[] stepsInWall = new int[crowd.Length];
        yield return SetMouse(new Vector2(view * 1.2f, 0f), MouseButton.Right);
        for (float time = 0f; time < 2f; time += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            for (int i = 0; i < crowd.Length; i++)
            {
                Vector2 position = crowd[i].Rb.position;
                bool isInWall = Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.y)) > view;
                stepsInWall[i] = isInWall ? stepsInWall[i] + 1 : 0;
                Assert.That(stepsInWall[i], Is.LessThan(10));
            }
        }
    }

    [UnityTest]
    public IEnumerator ABallLostBehindTheWallComesBack()
    {
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab").SetSize(NormalView * 2f, NormalView * 2f, 0.1f);
        BallEntity ball = SpawnRedBall(new Vector2(NormalView + 10f, 0f));
        yield return Wait(3f);

        Assert.That(Mathf.Abs(ball.Rb.position.x), Is.LessThan(NormalView));
    }

    [UnityTest]
    public IEnumerator AMachineThrownAtTheWallStaysInTheZone(
        [Values(Machine, "Prefabs/Machines/PressMachine.prefab")] string prefab,
        [Values(NormalView, FarView)] float view)
    {
        yield return Hold(prefab, view);
        yield return SetMouse(new Vector2(view * 1.2f, 0f), MouseButton.Right);
        yield return Wait(1f);

        Assert.That(_held.position.x, Is.InRange(view * 0.7f, view));
    }
}
