using System.Collections;
using DG.Tweening;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The birth of a ball: a dot that grows and opens into the ring, and what happens when something stops it.
/// </summary>
public class BallBirthTests : BallPlayModeTests
{
    private const float Precision = 0.0001f;

    [UnityTest]
    public IEnumerator Birth_OpensADotIntoTheNormalRing()
    {
        // The BrownBall falls towards the nearest side of the zone
        Create("Main/ZONE");
        string[] types = { "RedBallSO", "BlueBallSO", "GreenBallSO", "YellowBallSO", "WhiteBallSo", "BrownBallSO", "OrangeBallSO" };
        foreach (string type in types)
        {
            BallEntity ball = Spawn(type);
            float radius = ball.Renderer.Radius;
            float thickness = ball.Renderer.Thickness;
            float colliderRadius = ball.ColliderRadius;
            ball.Appear();
            Assert.AreEqual(0f, ball.transform.localScale.x, type);

            yield return Play(0.1f);
            Assert.AreEqual(0f, ball.Renderer.Radius - ball.Renderer.Thickness / 2f, Precision, type + " starts as a full dot");

            float lastScale = 0f;
            float end = Time.time + 1f;
            while (ball.IsAppearing && Time.time < end)
            {
                Assert.GreaterOrEqual(ball.transform.localScale.x, lastScale, type);
                Assert.LessOrEqual(ball.transform.localScale.x, 1f, type + " never gets larger than itself");
                Assert.AreEqual(radius + thickness / 2f, ball.Renderer.Radius + ball.Renderer.Thickness / 2f, Precision, type + " keeps its outer edge");
                Assert.AreEqual(colliderRadius, ball.ColliderRadius, type);
                lastScale = ball.transform.localScale.x;
                yield return null;
            }

            Assert.IsFalse(ball.IsAppearing, type);
            Assert.AreEqual(Vector3.one, ball.transform.localScale, type);
            Assert.AreEqual(radius, ball.Renderer.Radius, type);
            Assert.AreEqual(thickness, ball.Renderer.Thickness, type);
            BallPoolManager.Instance.ReleaseBall(ball);
        }
    }

    [UnityTest]
    public IEnumerator Click_EndsTheBirth()
    {
        BallEntity ball = Spawn("RedBallSO");
        float radius = ball.Renderer.Radius;
        float thickness = ball.Renderer.Thickness;
        ball.Appear();
        yield return Play(0.2f);
        ball.ReceiveClick();

        Assert.IsFalse(ball.IsAppearing);
        Assert.AreEqual(radius, ball.Renderer.Radius);
        Assert.AreEqual(thickness, ball.Renderer.Thickness);
    }

    [UnityTest]
    public IEnumerator AnotherScale_TakesTheBall_AndTheMachineStillGetsItsEnd()
    {
        BallEntity ball = Spawn("RedBallSO");
        float radius = ball.Renderer.Radius;
        float thickness = ball.Renderer.Thickness;
        bool isDone = false;
        ball.Appear().OnComplete(() => isDone = true);
        yield return Play(0.2f);

        ball.transform.localScale = Vector3.one * 0.5f;
        yield return Play(0.1f);
        Assert.IsFalse(ball.IsAppearing);
        Assert.AreEqual(Vector3.one * 0.5f, ball.transform.localScale);
        Assert.AreEqual(radius, ball.Renderer.Radius);
        Assert.AreEqual(thickness, ball.Renderer.Thickness);

        yield return Play(0.3f);
        Assert.IsTrue(isDone);
    }

    [UnityTest]
    public IEnumerator Release_GivesACleanBallBackToThePool()
    {
        BallEntity ball = Spawn("RedBallSO");
        float radius = ball.Renderer.Radius;
        float thickness = ball.Renderer.Thickness;
        ball.Appear();
        yield return Play(0.2f);
        BallPoolManager.Instance.ReleaseBall(ball);

        BallEntity next = Spawn("RedBallSO");
        Assert.AreSame(ball, next);
        yield return Play(0.1f);
        Assert.IsFalse(next.IsAppearing);
        Assert.AreEqual(Vector3.one, next.transform.localScale);
        Assert.AreEqual(radius, next.Renderer.Radius);
        Assert.AreEqual(thickness, next.Renderer.Thickness);
    }
}
