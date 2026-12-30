using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The black hole eats a Sun: the meal, the shield and the ray.
/// </summary>
public class QuasarTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator FarSun_IsLeftAlone()
    {
        yield return CreateWorld();
        CreateHole();
        CreateSun(25f);
        yield return Play(1f);
        Assert.IsNull(Quasar.Current);
    }

    [UnityTest]
    public IEnumerator CloseSun_IsEaten_ThenThereIsAShield()
    {
        yield return CreateWorld();
        CreateHole();
        SunMachine sun = CreateSun(6f);
        float end = Time.time + 40f;
        while (sun != null && Time.time < end)
        {
            if (sun.CanBeEaten) sun.Heat = 60f;
            yield return null;
        }
        Assert.IsTrue(sun == null, "the hole ate it");
        yield return Play(2.5f);
        Assert.IsNotNull(Object.FindAnyObjectByType<ShieldMachine>());
        Assert.IsNotNull(Quasar.Current);
    }

    [UnityTest]
    public IEnumerator Shield_StopsTheRay_FromTheFront_NotFromTheSide()
    {
        yield return CreateWorld();
        ShieldMachine shield = Create("Machines/ShieldMachine", new Vector2(8f, 0f)).GetComponent<ShieldMachine>();
        shield.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Assert.IsTrue(shield.FindHit(Vector2.zero, Vector2.right, 0.6f, out float distance));
        Assert.AreEqual(8f, distance, 0.1f);
        Assert.IsFalse(shield.FindHit(Vector2.zero, Vector2.left, 0.6f, out _));
        shield.transform.rotation = Quaternion.identity;
        Assert.IsFalse(shield.FindHit(Vector2.zero, Vector2.right, 0.6f, out _));
    }

    [UnityTest]
    public IEnumerator Ray_BurnsAMachine_ButNotBehindTheShield()
    {
        yield return CreateWorld();
        BlackHole hole = CreateHole();
        GameObject open = Create("Machines/ClickMachine", new Vector2(0f, 14f));
        GameObject hidden = Create("Machines/ClickMachine", new Vector2(14f, 0f));
        hole.StartQuasar(null);
        Quasar quasar = Quasar.Current;
        yield return Play(3f);

        ShieldMachine shield = Object.FindAnyObjectByType<ShieldMachine>();
        shield.transform.SetPositionAndRotation(new Vector3(7f, 0f), Quaternion.Euler(0f, 0f, 90f));
        yield return Aim(quasar, 0f, 4f);
        Assert.IsTrue(quasar.IsFiring);
        Assert.IsTrue(hidden != null, "behind the shield");
        yield return Aim(quasar, 90f, 1f);
        Assert.IsTrue(open == null, "in the ray");
    }

    [UnityTest]
    public IEnumerator FirstTime_TheRayWaitsForTheShield()
    {
        yield return CreateWorld();
        Quasar.HasShownTitle = false;
        BlackHole hole = CreateHole();
        GameObject target = Create("Machines/ClickMachine", new Vector2(13f, 0f));
        hole.StartQuasar(null);
        Quasar quasar = Quasar.Current;
        yield return Play(12f);
        Assert.IsFalse(quasar.IsFiring, "it waits");
        Assert.IsTrue(target != null, "it does not burn yet");

        ShieldMachine shield = Object.FindAnyObjectByType<ShieldMachine>();
        shield.transform.SetPositionAndRotation(new Vector3(9f, 0f), Quaternion.Euler(0f, 0f, 90f));
        yield return Play(1f);
        Assert.IsTrue(quasar.IsFiring);
        Assert.IsTrue(target != null, "behind the shield");
    }

    [UnityTest]
    public IEnumerator Quasar_GivesPoints_ThenLeavesEverythingClean()
    {
        yield return CreateWorld();
        BlackHole hole = CreateHole();
        hole.StartQuasar(null);
        Quasar quasar = Quasar.Current;
        yield return Play(25f);
        Assert.Greater(quasar.Score, 0d);
        yield return Play(20f);
        Assert.IsTrue(quasar == null);
        Assert.IsNull(Object.FindAnyObjectByType<ShieldMachine>());
        Assert.AreEqual(1.8f, hole.GRadius, 0.2f);
    }

    private static IEnumerator CreateWorld()
    {
        SunMachine.HasShownTitle = true;
        Quasar.HasShownTitle = true;
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        GameZone.Instance.SetSize(80f, 60f, 1f);
        yield return null;
    }

    private static BlackHole CreateHole()
    {
        BlackHole hole = Create("Machines/BlackHole").GetComponent<BlackHole>();
        hole.GRadius = 1.5f;
        return hole;
    }

    private static SunMachine CreateSun(float distance)
    {
        SunMachine sun = Create("Machines/SunMachine", new Vector2(distance, 0f)).GetComponent<SunMachine>();
        sun.PowerOffset = 0f;
        sun.Heat = 60f;
        sun.IsLit = true;
        return sun;
    }

    /// <summary>
    /// Holds the ray in one direction.
    /// </summary>
    private static IEnumerator Aim(Quasar quasar, float angle, float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end)
        {
            quasar.Angle = angle;
            yield return null;
        }
    }
}
