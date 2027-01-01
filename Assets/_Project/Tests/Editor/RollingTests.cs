using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// A thrown ball rolls far, a pushed one does not. A bumper plays on the music.
/// </summary>
public class RollingTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator AThrownBallRollsThenRests()
    {
        BallEntity ball = Spawn("RedBallSO", Vector2.zero);
        float brake = ball.Rb.linearDamping;
        ball.Throw(Vector2.right * 8f);
        yield return Play(4f);

        Assert.Greater(ball.transform.position.x, 5.5f);
        Assert.Less(ball.transform.position.x, 8f);
        Assert.IsFalse(ball.IsRolling);
        Assert.AreEqual(brake, ball.Rb.linearDamping);
    }

    [UnityTest]
    public IEnumerator ABlastStaysAsShortAsBefore()
    {
        BallEntity ball = Spawn("RedBallSO", Vector2.zero);
        ball.Throw(Vector2.right * 8f, 0.5f);
        yield return Play(3f);
        Assert.Less(ball.transform.position.x, 3.2f);
    }

    [UnityTest]
    public IEnumerator AHitMakesTheOtherBallRoll()
    {
        BallEntity ball = Spawn("RedBallSO", Vector2.zero);
        BallEntity other = Spawn("RedBallSO", Vector2.right * 2f);
        BallEntity cable = Spawn("YellowBallSO", Vector2.left * 2f);
        ball.Throw(Vector2.right * 12f);
        yield return Play(0.5f);
        Assert.Greater(other.transform.position.x, 3f);

        BallEntity second = Spawn("RedBallSO", Vector2.left * 4f);
        second.Throw(Vector2.right * 12f);
        yield return Play(0.3f);
        Assert.IsFalse(cable.IsRolling, "a hit would break the factory");
    }
}
