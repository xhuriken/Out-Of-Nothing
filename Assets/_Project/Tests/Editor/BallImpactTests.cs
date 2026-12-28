using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Balls that hit hard: the brown ball on the walls, the yellow ball that explodes, and their shockwaves.
/// </summary>
public class BallImpactTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator BrownBall_FallsFast_ThenBouncesFurtherThanTheOthers()
    {
        Create("Main/ZONE");
        yield return null;
        GameZone zone = GameZone.Instance;
        BallEntity brown = Spawn("BrownBallSO", new Vector2(-5f, -0.5f));
        BallEntity red = Spawn("RedBallSO", new Vector2(5f, zone.MinY + 1f));
        red.Rb.linearVelocity = Vector2.down * 15f;

        float start = Time.time;
        while (brown.Rb.position.y > zone.MinY + 1f) yield return new WaitForFixedUpdate();
        Assert.Less(Time.time - start, 0.8f, "from the middle of the zone to the wall");

        // The top of three bounces in a row, about 1.2 second each
        yield return Play(0.2f);
        float redTop = 0f;
        float[] tops = new float[3];
        for (int i = 0; i < tops.Length; i++)
        {
            for (float end = Time.time + 1.2f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                tops[i] = Mathf.Max(tops[i], brown.Rb.position.y - zone.MinY);
                redTop = Mathf.Max(redTop, red.Rb.position.y - zone.MinY);
            }
        }
        Assert.Greater(tops[0], redTop * 1.5f);
        Assert.AreEqual(tops[0], tops[1], 0.3f);
        Assert.AreEqual(tops[0], tops[2], 0.3f);
        Assert.AreEqual(-5f, brown.Rb.position.x, 0.01f, "it falls straight");
    }

    [UnityTest]
    public IEnumerator OtherBalls_StillBounceOnTheWall()
    {
        Create("Main/ZONE");
        yield return null;
        GameZone zone = GameZone.Instance;
        BallEntity ball = Spawn("RedBallSO", new Vector2(0f, zone.MinY + 1f));
        ball.Rb.linearVelocity = Vector2.down * 3f;

        float bounce = 0f;
        for (float end = Time.time + 1f; Time.time < end;)
        {
            yield return new WaitForFixedUpdate();
            bounce = Mathf.Max(bounce, ball.Rb.linearVelocity.y);
        }
        Assert.Greater(bounce, 10f);
    }

    [UnityTest]
    public IEnumerator YellowBall_ExplodesInsteadOfSplitting()
    {
        BallEntity yellow = Spawn("YellowBallSO");
        BallEntity neighbour = Spawn("RedBallSO", new Vector2(1f, 0f));
        yield return null;

        for (int i = 0; i < yellow.Data.clicksRequiredForDuplication; i++)
        {
            Assert.IsFalse(yellow.IsProcessing);
            yield return Play(yellow.Data.clickCooldown + 0.05f);
            yellow.ReceiveClick();
        }
        yield return Play(2f);

        Assert.AreEqual(0, CountBalls("YellowBall"));
        Assert.Greater(neighbour.Rb.position.x, 2f);

        // The pool gives the same ball back as a new one
        BallEntity next = Spawn("YellowBallSO");
        Assert.AreSame(yellow, next);
        Assert.IsFalse(next.IsProcessing);
        Assert.AreEqual(Vector3.one, next.transform.localScale);
        Assert.AreEqual(next.Data.color, next.Renderer.ColorOuter);
    }

    [UnityTest]
    public IEnumerator Shockwave_ShowsForAHardImpactOnly()
    {
        var renderer = Object.FindAnyObjectByType<Shockwaves>(FindObjectsInactive.Include).GetComponent<MeshRenderer>();

        Shockwaves.EmitImpact(Vector2.zero, Vector2.right * 2f, 1f);
        yield return null;
        Assert.IsFalse(renderer.enabled);

        Shockwaves.EmitImpact(Vector2.zero, Vector2.right * 20f, 1f);
        yield return null;
        Assert.IsTrue(renderer.enabled);

        yield return Play(1f);
        Assert.IsFalse(renderer.enabled);
    }
}
