using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// A ball owns its state: a recycled ball is like a new one, and its animations never change its physics.
/// </summary>
public class BallLifeTests : BallPlayModeTests
{
    /// <summary>
    /// What a ball can be doing when it goes back to the pool.
    /// </summary>
    public enum Moment
    {
        Click,
        DuplicationStart,
        DuplicationSplit,
        Capture,
        CaptureEjection,
        AfterCaptureEjection,
        TemporaryMass,
        IgnoredCollision,
        Bounce,
        Drag,
        WhiteBallExpansion
    }

    [UnityTest]
    public IEnumerator RecycledBall_IsLikeANewBall([Values] Moment moment)
    {
        string data = moment == Moment.WhiteBallExpansion ? "WhiteBallSo" : "RedBallSO";
        BallEntity other = Spawn("RedBallSO", new Vector2(50f, 0f));
        BallCaptureHandler handler = new GameObject("Handler", typeof(BoxCollider2D)).AddComponent<BallCaptureHandler>();
        handler.transform.position = new Vector2(-50f, 0f);

        BallEntity ball = Spawn(data);
        string newBall = Describe(ball);

        switch (moment)
        {
            case Moment.Click:
                ball.ReceiveClick();
                break;
            case Moment.DuplicationStart:
            case Moment.DuplicationSplit:
            case Moment.WhiteBallExpansion:
                ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
                yield return Play(0.2f);
                ball.ReceiveClick();
                yield return Play(moment == Moment.DuplicationSplit ? 0.4f : 0.2f);
                break;
            case Moment.Capture:
                handler.Capture(ball, handler.transform.position);
                yield return Play(0.1f);
                break;
            case Moment.CaptureEjection:
            case Moment.AfterCaptureEjection:
                handler.Capture(ball, handler.transform.position);
                yield return Play(0.5f);
                handler.EjectCapturedBall(6f);
                yield return Play(moment == Moment.CaptureEjection ? 0.05f : 0.25f);
                break;
            case Moment.TemporaryMass:
                ball.SetTemporaryHeavyMass(0.5f);
                break;
            case Moment.IgnoredCollision:
                ball.IgnoreCollisionFor(other.Collider, 0.5f);
                break;
            case Moment.Bounce:
                ball.Rb.linearVelocity = Vector2.one * 10f;
                yield return Play(0.1f);
                break;
            case Moment.Drag:
                ball.OnDragStart();
                ball.OnDragUpdate(Vector2.one * 5f);
                break;
        }

        Assert.AreNotEqual(newBall, Describe(ball) + Physics2D.GetIgnoreCollision(ball.Collider, other.Collider), "The ball must be busy when it is released.");
        BallPoolManager.Instance.ReleaseBall(ball);
        Assert.AreEqual(null, handler.CapturedBall, "The machine must let the released ball go.");

        // Same object, new life
        Assert.AreSame(ball, Spawn(data));
        Assert.AreEqual(newBall, Describe(ball), "Just after the spawn.");
        Assert.IsFalse(Physics2D.GetIgnoreCollision(ball.Collider, other.Collider));

        // Nothing of the first life comes back later
        for (int i = 0; i < 12; i++)
        {
            yield return Play(0.1f);
            if (moment != Moment.DuplicationSplit) Assert.AreEqual(newBall, Describe(ball), "Later in its second life.");
        }
        Assert.AreEqual(1f, ball.Rb.mass);
        Assert.AreEqual(Vector3.one, ball.transform.localScale);
    }

    [UnityTest]
    public IEnumerator TemporaryEffects_EndOnTime()
    {
        BallEntity ball = Spawn("RedBallSO");
        BallEntity other = Spawn("RedBallSO", new Vector2(50f, 0f));

        // The longest of two calls wins
        ball.SetTemporaryHeavyMass(0.6f);
        ball.SetTemporaryHeavyMass(0.2f);
        ball.IgnoreCollisionFor(other.Collider, 0.6f);
        ball.IgnoreCollisionFor(other.Collider, 0.2f);

        yield return Play(0.5f);
        Assert.AreEqual(50f, ball.Rb.mass);
        Assert.IsTrue(Physics2D.GetIgnoreCollision(ball.Collider, other.Collider));

        yield return Play(0.15f);
        Assert.AreEqual(1f, ball.Rb.mass);
        Assert.IsFalse(Physics2D.GetIgnoreCollision(ball.Collider, other.Collider));
    }

    [UnityTest]
    public IEnumerator FreeDuplication_GivesTwoFreeBalls()
    {
        BallEntity ball = Spawn("RedBallSO");
        ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
        yield return Play(0.2f);
        ball.ReceiveClick();
        yield return Play(1f);

        Assert.AreEqual(2, CountBalls("RedBall"));
        foreach (BallEntity half in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            Assert.IsFalse(half.IsProcessing || half.IsDuplicating);
            Assert.AreEqual(1f, half.Rb.mass);
            Assert.AreEqual(Vector3.one, half.transform.localScale);
            Assert.AreEqual(RigidbodyType2D.Dynamic, half.Rb.bodyType);
        }
    }

    [UnityTest]
    public IEnumerator JellyBounce_MovesTheVisualAndNotTheCollider()
    {
        BallEntity ball = Spawn("RedBallSO");
        yield return Play(0.1f);
        float radius = ball.Collider.bounds.extents.x;
        ball.Rb.linearVelocity = new Vector2(9f, 12f);

        float biggestSquash = 0f;
        for (int i = 0; i < 90; i++)
        {
            yield return null;
            Assert.AreEqual(radius, ball.Collider.bounds.extents.x, 0.0001f);
            Assert.AreEqual(Vector3.one, ball.transform.localScale);
            biggestSquash = Mathf.Max(biggestSquash, ball.Renderer.transform.lossyScale.x - 1f);
        }

        Assert.AreEqual(0.25f, biggestSquash, 0.01f, "Squash of a hit at full speed.");
        Assert.AreEqual(Vector3.one, ball.Renderer.transform.localScale, "The bounce must end.");
    }

    /// <summary>
    /// Everything that makes a ball different from a new one, except its position.
    /// </summary>
    private static string Describe(BallEntity ball)
    {
        Transform visual = ball.Renderer.transform;
        return $"scale {ball.transform.localScale} rotation {ball.transform.rotation} visual {visual.localScale} {visual.localRotation}"
            + $" colors {ball.Renderer.ColorInner} {ball.Renderer.ColorOuter} mass {ball.Rb.mass} body {ball.Rb.bodyType}"
            + $" velocity {ball.Rb.linearVelocity} spin {ball.Rb.angularVelocity} collider {ball.Collider.enabled} {ball.Collider.radius}"
            + $" processing {ball.IsProcessing} duplicating {ball.IsDuplicating} dragged {ball.IsBeingDragged} attracted {ball.IsAttracted}"
            + $" clicks {ball.CurrentClickCount}";
    }
}
