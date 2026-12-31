using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The Nightmare Ball: one lash per click, and it falls asleep when the clicks stop.
/// </summary>
public class NightmareTests : InputPlayModeBench
{
    private const float MaxTime = 14f;

    [UnityTest]
    public IEnumerator EachClick_LiftsOneLash_AndTheyLieDownAlone()
    {
        NightmareBall eye = Spawn<NightmareBall>("Prefabs/Balls/NightmareBall.prefab");
        BallEntity ball = eye.GetComponent<BallEntity>();
        eye.Rise(1f, 3f, 10f);
        yield return WaitReal(2.4f);
        for (int i = 1; i <= 5; i++)
        {
            eye.OnClick(ball);
            Assert.AreEqual(i, eye.Clicks);
        }

        yield return WaitReal(3.5f);
        Assert.Less(eye.Clicks, 5);
        Assert.Greater(eye.Clicks, 0);

        // It leaves by itself
        float end = Time.realtimeSinceStartup + MaxTime;
        while (eye != null && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(eye == null);
    }

    [UnityTest]
    public IEnumerator Click_DoesNothing_DuringTheBirth()
    {
        NightmareBall eye = Spawn<NightmareBall>("Prefabs/Balls/NightmareBall.prefab");
        eye.Rise(1f, 3f, 10f);
        yield return null;
        eye.OnClick(eye.GetComponent<BallEntity>());
        Assert.AreEqual(0, eye.Clicks);
    }

    [UnityTest]
    public IEnumerator Threads_TakeEverything_ButTheNightmare()
    {
        NightmareBall eye = Spawn<NightmareBall>("Prefabs/Balls/NightmareBall.prefab");
        BallEntity ball = BallPoolManager.Instance.SpawnBall(Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/RedBallSO.asset"), new Vector2(5f, 0f));
        yield return null;
        NightmareThreads threads = NightmareThreads.Create(eye.ThreadMaterial, Vector2.zero);
        while (!threads.IsReady) threads.Prepare(1f);
        Assert.AreEqual(0f, threads.Show(0f, out _));
        Assert.IsTrue(ball.gameObject.activeSelf);

        Assert.AreEqual(1f, threads.Show(threads.Duration + 0.01f, out _));
        Assert.IsFalse(ball.gameObject.activeSelf);
        Assert.IsTrue(eye.gameObject.activeSelf);
    }

    private static IEnumerator WaitReal(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }
}
