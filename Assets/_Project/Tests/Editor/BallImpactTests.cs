using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Balls that hit hard: the brown ball on the walls, the yellow ball that explodes, and their shockwaves.
/// </summary>
public class BallImpactTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator BrownBall_FallsFast_ThenBouncesLowerAndLower_UntilItRests()
    {
        Create("Main/ZONE");
        yield return null;
        GameZone zone = GameZone.Instance;
        BallEntity brown = Spawn("BrownBallSO", new Vector2(-5f, -0.5f));

        float start = Time.time;
        while (brown.Rb.position.y > zone.MinY + 1f) yield return new WaitForFixedUpdate();
        Assert.Less(Time.time - start, 0.8f, "from the middle of the zone to the wall");

        // The top of each bounce, from the wall
        var tops = new List<float>();
        float floor = zone.MinY + brown.ColliderRadius;
        float speed = brown.Rb.linearVelocity.y;
        for (float end = Time.time + 5f; Time.time < end;)
        {
            yield return new WaitForFixedUpdate();
            if (speed > 0f && brown.Rb.linearVelocity.y <= 0f) tops.Add(brown.Rb.position.y - floor);
            speed = brown.Rb.linearVelocity.y;
        }
        Debug.Log($"[BallImpactTests] Bounces of the brown ball: {string.Join(", ", tops.ConvertAll(top => top.ToString("F2")))}");
        Assert.Greater(tops[0], 2.5f, "the first one is high");
        Assert.Greater(tops[2], 0.5f, "little by little");
        for (int i = 1; i < tops.Count; i++) Assert.LessOrEqual(tops[i], tops[i - 1] + 0.01f);
        Assert.Less(brown.Rb.linearVelocity.magnitude, 0.1f, "it rests");
        Assert.AreEqual(floor, brown.Rb.position.y, 0.05f);
        Assert.AreEqual(-5f, brown.Rb.position.x, 0.01f, "it falls straight");
    }

    [UnityTest]
    public IEnumerator BrownBall_LetGoNextToAWall_HardlyBounces()
    {
        Create("Main/ZONE");
        yield return null;
        BallEntity brown = Spawn("BrownBallSO", new Vector2(0f, GameZone.Instance.MinY + 1f));
        float start = brown.Rb.position.y, top = float.MinValue;
        bool hasHit = false;
        for (float end = Time.time + 2f; Time.time < end;)
        {
            yield return new WaitForFixedUpdate();
            hasHit |= brown.Rb.linearVelocity.y > 0f;
            if (hasHit) top = Mathf.Max(top, brown.Rb.position.y);
        }
        Assert.IsTrue(hasHit);
        Assert.Less(top, start, "not as high as the place it falls from");
    }

    [UnityTest]
    public IEnumerator BrownBall_ThrownPastTheMiddle_FallsOnTheOtherSide([Values(12f, 22f)] float speed)
    {
        Create("Main/ZONE");
        yield return null;
        GameZone zone = GameZone.Instance;
        BallEntity brown = Spawn("BrownBallSO", new Vector2(0f, -3f));
        yield return new WaitForFixedUpdate();
        brown.Rb.linearVelocity = Vector2.up * speed;

        float top = float.MinValue;
        for (float end = Time.time + 1.5f; Time.time < end;)
        {
            yield return new WaitForFixedUpdate();
            top = Mathf.Max(top, brown.Rb.position.y);
        }
        bool isPastTheMiddle = speed > 15f;
        Assert.AreEqual(isPastTheMiddle, top > 0f);
        Assert.AreEqual(isPastTheMiddle, brown.Rb.position.y > 0f);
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
        yield return null;

        for (int i = 0; i < yellow.Data.clicksRequiredForDuplication; i++)
        {
            Assert.IsFalse(yellow.IsProcessing);
            yield return Play(yellow.Data.clickCooldown + 0.05f);
            yellow.ReceiveClick();
        }

        // The clicks threw it away: its neighbour comes once it is locked, just before the explosion
        Vector2 center = yellow.transform.position;
        BallEntity neighbour = Spawn("RedBallSO", center + Vector2.right);
        yield return Play(2f);

        Assert.AreEqual(0, CountBalls("YellowBall"));
        Assert.Greater(neighbour.Rb.position.x - center.x, 2f);

        // The pool gives the same ball back as a new one
        BallEntity next = Spawn("YellowBallSO");
        Assert.AreSame(yellow, next);
        Assert.IsFalse(next.IsProcessing);
        Assert.AreEqual(Vector3.one, next.transform.localScale);
        Assert.AreEqual(next.Data.color, next.Renderer.ColorOuter);
    }

    [UnityTest]
    public IEnumerator YellowBall_WhitensAndLeavesFasterAtEachClick_ThenCalmsDown()
    {
        BallEntity yellow = Spawn("YellowBallSO");
        yield return null;
        Color calm = yellow.Renderer.ColorOuter;

        // Less electricity, less speed and less white than the click after it
        int bolts = 0;
        float speed = 0f;
        float white = calm.b;
        for (int click = 1; click < yellow.Data.clicksRequiredForDuplication; click++)
        {
            yellow.Rb.linearVelocity = Vector2.zero;
            yellow.ReceiveClick();
            yield return null;
            Assert.GreaterOrEqual(CountBolts(), bolts);
            bolts = CountBolts();

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(yellow.Rb.linearVelocity.magnitude, speed + 0.5f);
            speed = yellow.Rb.linearVelocity.magnitude;

            yield return Play(yellow.Data.clickCooldown + 0.05f);
            Assert.Greater(yellow.Renderer.ColorOuter.b, white + 0.1f);
            white = yellow.Renderer.ColorOuter.b;
        }
        Assert.Greater(bolts, 3);

        // Nobody touches it: it is a new ball again, so the next click is a first click
        yield return Play(3.5f);
        Assert.AreEqual(0, yellow.CurrentClickCount);
        Assert.AreEqual(0, CountBolts());
        Assert.AreEqual(calm, yellow.Renderer.ColorOuter);
        Assert.AreEqual(Vector3.zero, yellow.Renderer.transform.localPosition);
        Assert.AreEqual(Vector3.one, yellow.transform.localScale);
    }

    [UnityTest]
    public IEnumerator YellowBall_ExplodesWithMoreLightningThanItsClicks()
    {
        BallEntity yellow = Spawn("YellowBallSO");
        yield return null;
        yellow.CurrentClickCount = yellow.Data.clicksRequiredForDuplication - 1;
        yellow.ReceiveClick();
        yield return null;
        int lastClick = CountBolts();

        int explosion = 0;
        for (float end = Time.time + 1f; Time.time < end;)
        {
            yield return null;
            explosion = Mathf.Max(explosion, CountBolts());
        }
        Assert.Greater(explosion, lastClick);
        Assert.AreEqual(0, CountBolts(), "nothing is left once it is over");
        Assert.IsFalse(Object.FindAnyObjectByType<ElectricBursts>().enabled);
    }

    private static int CountBolts() => Object.FindAnyObjectByType<ElectricBursts>().GetComponentInChildren<ElectricArcs>().Count;

    [UnityTest]
    public IEnumerator Shockwave_ShowsForAHardImpactOnly()
    {
        var renderer = Object.FindAnyObjectByType<Shockwaves>(FindObjectsInactive.Include).GetComponent<MeshRenderer>();

        Shockwaves.EmitImpact(Vector2.zero, Vector2.right * 2f, 1f, Color.red, true);
        yield return null;
        Assert.IsFalse(renderer.enabled);

        Shockwaves.EmitImpact(Vector2.zero, Vector2.right * 20f, 1f, Color.red, true);
        yield return null;
        Assert.IsTrue(renderer.enabled);

        yield return Play(1f);
        Assert.IsFalse(renderer.enabled);
    }

    [UnityTest]
    public IEnumerator Shockwave_ComesFromTheWallsOfTheZone_AndFromTheBrownBall()
    {
        Create("Main/ZONE");
        yield return null;
        bool hasWave = false;

        Spawn("RedBallSO", Vector2.zero);
        Spawn("RedBallSO", new Vector2(-3f, 0f)).Rb.linearVelocity = Vector2.right * 20f;
        yield return Watch(0.3f, wave => hasWave = wave);
        Assert.IsFalse(hasWave, "a normal ball on another ball");

        Spawn("BlueBallSO", new Vector2(6f, 0f));
        Spawn("BrownBallSO", new Vector2(6f, 3f)).Rb.linearVelocity = Vector2.down * 20f;
        yield return Watch(0.3f, wave => hasWave = wave);
        Assert.IsTrue(hasWave, "the brown ball on another ball");

        yield return RemoveBalls();
        Spawn("RedBallSO", new Vector2(0f, GameZone.Instance.MinY + 3f)).Rb.linearVelocity = Vector2.down * 20f;
        yield return Watch(0.3f, wave => hasWave = wave);
        Assert.IsTrue(hasWave, "a normal ball on the zone");
    }

    [UnityTest]
    public IEnumerator Walls_BendMoreUnderABrownBall_ThenGoBackInPlace()
    {
        Create("Main/ZONE");
        yield return null;

        float red = 0f, brown = 0f;
        yield return WatchWall("RedBallSO", bend => red = bend);
        yield return WatchWall("BrownBallSO", bend => brown = bend);
        Debug.Log($"[BallImpactTests] A wall bends by {red:F2} under a red ball, {brown:F2} under a brown one");

        Assert.Greater(red, 0.02f);
        Assert.Greater(brown, red * 3f);
    }

    /// <summary>
    /// Throws a ball at the floor, gives how far the floor went, and checks that it is straight again once the ball is gone.
    /// </summary>
    private static IEnumerator WatchWall(string data, System.Action<float> onEnd)
    {
        Spawn(data, new Vector2(0f, GameZone.Instance.MinY + 2f)).Rb.linearVelocity = Vector2.down * 15f;
        float bend = 0f;
        for (float end = Time.time + 0.4f; Time.time < end;)
        {
            yield return null;
            foreach (Vector4 shock in Shader.GetGlobalVectorArray("_ShockPlaces")) bend = Mathf.Max(bend, -shock.w);
        }
        onEnd(bend);

        yield return RemoveBalls();
        Assert.That(Shader.GetGlobalFloatArray("_ShockRadii"), Is.All.Zero);
    }

    [UnityTest]
    public IEnumerator Ground_IsPulledByTheBrownBall_AndDraggedAlong()
    {
        Create("Main/ZONE");
        yield return null;
        BallEntity brown = Spawn("BrownBallSO");
        brown.Rb.linearVelocity = Vector2.right * 10f;
        yield return Play(0.2f);
        Assert.IsTrue(brown.GetComponent<GroundWeight>().Follow(0f, out GroundBody ground));
        Assert.Greater(ground.Shape.x, brown.ColliderRadius);
        Assert.Greater(ground.Place.z, 0.2f, "the ground is late behind the ball");

        yield return RemoveBalls();
        Assert.IsEmpty(GroundWeight.All);
    }

    [UnityTest]
    public IEnumerator Balls_NeverGoThroughAThinWall_WhateverTheirSpeed()
    {
        CreateWall(new Vector2(0.2f, 60f));
        BallEntity[] balls = new BallEntity[50];
        for (int i = 0; i < balls.Length; i++)
        {
            // Not all at the same distance: each one ends its step at another place in the wall
            balls[i] = Spawn("RedBallSO", new Vector2(-1.5f - i % 7 * 0.07f, i - 25f));
            balls[i].Rb.linearVelocity = Vector2.right * (i + 1) * 0.5f;
        }

        yield return Play(1f);
        foreach (BallEntity ball in balls) Assert.Less(ball.Rb.position.x, 0f, $"{ball.Rb.position.y + 25f}");
    }

    [UnityTest]
    public IEnumerator BlueBall_ShrinksOnce_ThenGrowsOnce_InAPause()
    {
        BallEntity blue = Spawn("BlueBallSO");
        float colliderRadius = blue.Collider.radius;
        HashSet<Tween> tweens = new HashSet<Tween>();
        for (float end = Time.time + 1.9f; Time.time < end;)
        {
            yield return new WaitForFixedUpdate();
            tweens.UnionWith(DOTween.TweensByTarget(blue.Behavior) ?? new List<Tween>());
            Assert.AreEqual(colliderRadius, blue.Collider.radius, "a collider that changes its size loses its contacts");
        }
        Assert.AreEqual(2, tweens.Count);

        yield return Play(0.6f);
        Assert.AreEqual(blue.Data.radius, blue.Renderer.Radius, 0.001f);
    }

    /// <summary>
    /// Lets the game run for a time, and says if a shockwave showed.
    /// </summary>
    private static IEnumerator Watch(float seconds, System.Action<bool> onEnd)
    {
        var renderer = Object.FindAnyObjectByType<Shockwaves>(FindObjectsInactive.Include).GetComponent<MeshRenderer>();
        bool hasWave = false;
        for (float end = Time.time + seconds; Time.time < end;)
        {
            yield return null;
            hasWave |= renderer.enabled;
        }
        onEnd(hasWave);
    }

    private static IEnumerator RemoveBalls()
    {
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None)) Object.Destroy(ball.gameObject);
        yield return Play(1f); // The waves end too
    }
}
