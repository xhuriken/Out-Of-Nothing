using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Shapes;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Checks the birth of the black hole: nothing pops, no ball is eaten before the ground feels the hole, and it can be stopped at any moment.
/// </summary>
public class BlackHoleBirthTests : BallPlayModeTests
{
    private const float MaxBirthTime = 10f;
    private const float Opened = 5.6f; // The point is growing

    private static BlackHole CreateHole() => Create("Machines/BlackHole").GetComponent<BlackHole>();

    /// <summary>
    /// Reads all that the birth changes on a hole.
    /// </summary>
    private static float[] ReadLook(BlackHole hole)
    {
        BlackHoleVisuals visuals = hole.GetComponent<BlackHoleVisuals>();
        Disc ring = hole.GetComponent<Disc>();
        var inside = new MaterialPropertyBlock();
        visuals.ShaderRenderer.GetPropertyBlock(inside);
        return new[]
        {
            ring.Radius, ring.Thickness, visuals.BackgroundDisc.Radius, inside.GetFloat("_BlackHoleRadius"), visuals.Ground.Radius,
            visuals.Ground.Pull, visuals.Ground.LightStrength, hole.GetComponent<BlackHolePhysics>().Reach
        };
    }

    [UnityTest]
    public IEnumerator Birth_GoesFromNothingToANormalHole_WithoutAJump()
    {
        BlackHole hole = CreateHole();
        float[] normal = ReadLook(hole);
        hole.Appear();

        float[] last = ReadLook(hole);
        for (int i = 0; i < last.Length; i++) Assert.AreEqual(0f, last[i], 0.0001f, $"value {i} is already there at the start");

        float end = Time.time + MaxBirthTime;
        while (hole.IsAppearing && Time.time < end)
        {
            yield return null;
            float[] look = ReadLook(hole);
            for (int i = 0; i < 5; i++)
            {
                Assert.GreaterOrEqual(look[i], 0f, $"size {i} is negative");
                Assert.Less(Mathf.Abs(look[i] - last[i]), 0.2f, $"size {i} jumps");
            }
            Assert.AreEqual(hole.StartRadius, hole.GRadius, "A save would hold a radius of the animation");
            last = look;
        }

        Assert.IsFalse(hole.IsAppearing, "The birth never ends");
        CollectionAssert.AreEqual(normal, last);
    }

    [UnityTest]
    public IEnumerator Balls_FeelNothing_BeforeThePointGrows()
    {
        BallEntity center = Spawn("RedBallSO");
        BallEntity side = Spawn("RedBallSO", Vector2.right);
        BlackHole hole = CreateHole();
        hole.Appear();

        yield return Play(4f);
        Assert.AreEqual(2, CountBalls(center.Data.id), "The hole ate a ball before it was there");
        Assert.Less(side.transform.position.magnitude, 1.5f);
        Assert.IsFalse(side.IsAttracted);
    }

    [UnityTest]
    public IEnumerator Nightmare_ClosesAHoleThatIsOpening_ThenGivesItBack()
    {
        BlackHole hole = CreateHole();
        BlackHoleVisuals visuals = hole.GetComponent<BlackHoleVisuals>();
        float[] normal = ReadLook(hole);
        hole.Appear();
        yield return Play(Opened);

        float opening = visuals.Opening;
        Assert.Greater(opening, 0f);
        var nightmare = new NightmareSequence();
        nightmare.Begin(new GameObject("Nightmare Ball"));
        Assert.IsFalse(hole.IsAppearing);
        Assert.AreEqual(opening, visuals.Opening, "The hole jumps when the nightmare starts");

        // The nightmare does not follow the time of the game
        float end = Time.realtimeSinceStartup + MaxBirthTime;
        while (hole.gameObject.activeSelf && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsFalse(hole.gameObject.activeSelf);
        Assert.AreEqual(0f, visuals.BackgroundDisc.Radius, 0.0001f, "The hole vanishes before it is closed");

        nightmare.Cancel();
        end = Time.realtimeSinceStartup + MaxBirthTime;
        while (nightmare.IsRunning && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsFalse(hole.IsAppearing);
        Assert.IsTrue(hole.GetComponent<BlackHolePhysics>().enabled);
        float[] look = ReadLook(hole);
        for (int i = 0; i < look.Length; i++) Assert.AreEqual(normal[i], look[i], 0.001f, $"value {i} did not come back");
    }

    [UnityTest]
    public IEnumerator SaveLoadedDuringTheBirth_GivesAnOpenHoleAtOnce()
    {
        BlackHole hole = CreateHole();
        float pull = hole.GetComponent<BlackHoleVisuals>().Ground.Pull;
        hole.Appear();
        yield return Play(0.5f);

        SaveData data = WorldCapture.Capture();
        Assert.AreEqual(hole.StartRadius, data.blackHoleRadius);
        data.blackHoleRadius = 0.8f;
        new WorldRestorer(new List<BallDataSO>(), new List<GameObject>(), null, null, null).Restore(data);

        BlackHoleVisuals visuals = hole.GetComponent<BlackHoleVisuals>();
        Assert.IsFalse(hole.IsAppearing);
        Assert.AreEqual(0.8f, hole.GRadius, 0.0001f);
        Assert.AreEqual(1f, visuals.Opening);
        Assert.AreEqual(1f, hole.GetComponent<BlackHolePhysics>().Reach);
        Assert.AreEqual(pull, visuals.Ground.Pull);
    }
}
