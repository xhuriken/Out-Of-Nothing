using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Two Suns that melt together: the burst, the rhythm game and the cold body that is left.
/// </summary>
public class PulsarTests : BallPlayModeTests
{
    // From the start to the burst
    private const float FusionDuration = 12.3f;

    [UnityTest]
    public IEnumerator FarSuns_AreLeftAlone()
    {
        yield return CreateWorld();
        CreateSun(-10f);
        CreateSun(10f);
        yield return Play(1f);
        Assert.IsNull(Pulsar.Current);
    }

    [UnityTest]
    public IEnumerator CloseSuns_Burst_AndOneColdBodyIsLeft()
    {
        yield return CreateWorld();
        CreateSun(-3f);
        CreateSun(3f);
        yield return Play(FusionDuration);
        Pulsar pulsar = Pulsar.Current;
        Assert.IsNotNull(pulsar);
        Assert.AreEqual(1, SunMachine.All.Count);
        Assert.AreEqual(14, CountBalls("RedBall"), 1);

        float end = Time.time + 55f;
        while (pulsar != null && Time.time < end) yield return null;
        Assert.IsTrue(pulsar == null);
        Assert.AreEqual(1, SunMachine.All.Count);
        SunMachine sun = SunMachine.All[0];
        Assert.IsTrue(sun.IsCold);
        Assert.IsTrue(sun.OnDragStart(), "a cold body moves");
    }

    [UnityTest]
    public IEnumerator GoodClicks_SplitBalls_AndAMissBreaksTheChain()
    {
        yield return CreateWorld();
        CreateSun(-3f);
        CreateSun(3f);
        yield return Play(FusionDuration);
        Pulsar pulsar = Pulsar.Current;
        for (int i = 0; i < 6; i++)
        {
            float end = Time.time + 6f;
            while (pulsar.TimeToBeat > 0f && Time.time < end) yield return null;
            pulsar.Tap();
            Assert.AreEqual(i + 1, pulsar.Chain);
        }
        yield return Play(0.4f);
        Assert.Greater(pulsar.Splits, 0);
        Assert.Greater(pulsar.Score, 0d);
        yield return Play(1.5f);
        Assert.AreEqual(0, pulsar.Chain);
    }

    private static IEnumerator CreateWorld()
    {
        SunMachine.HasShownTitle = true;
        Pulsar.HasShownTitle = true;
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        GameZone.Instance.SetSize(80f, 60f, 1f);
        yield return null;
    }

    private static void CreateSun(float x)
    {
        SunMachine sun = Create("Machines/SunMachine", new Vector2(x, 0f)).GetComponent<SunMachine>();
        sun.PowerOffset = 0f;
        sun.Heat = 60f;
        sun.IsLit = true;
    }
}
