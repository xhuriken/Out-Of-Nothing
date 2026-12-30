using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The Sun: the fusion of its body, the lasers, its life and its explosion.
/// </summary>
public class SunTests : BallPlayModeTests
{
    private static readonly string[] Colors = { "RedBallSO", "BlueBallSO", "GreenBallSO", "BrownBallSO", "OrangeBallSO", "PurpleBallSO" };

    // Six lasers of six colors are just too weak for a Sun with an average need
    private const float EasyToOverheat = -2f;

    [UnityTest]
    public IEnumerator Fusion_WithAllTheColors_MakesABody()
    {
        yield return CreateWorld();
        FusionMachine machine = Create("Machines/FusionMachine", new Vector2(-6f, 0f)).GetComponent<FusionMachine>();
        yield return Feed(machine, 6, 45f);
        Assert.AreEqual(1, SunMachine.All.Count);
        yield return Play(4f);
        SunMachine sun = SunMachine.All[0];
        Assert.IsFalse(sun.IsLit);
        Assert.Greater(Vector2.Distance(sun.transform.position, machine.transform.position), 3.5f, "it left the machine");
        Assert.AreEqual(0, CountBalls("YellowBall"), "the heart is gone");
        Assert.IsTrue(sun.OnDragStart(), "a cold body moves");
    }

    [UnityTest]
    public IEnumerator Fusion_WithOneColorMissing_DoesNotGoOn()
    {
        yield return CreateWorld();
        FusionMachine machine = Create("Machines/FusionMachine").GetComponent<FusionMachine>();
        yield return Feed(machine, 5, 8f);
        Assert.AreEqual(0f, machine.Fusion);
    }

    [UnityTest]
    public IEnumerator Fusion_StillGetsEnergy_WithItsHeart()
    {
        yield return CreateWorld();
        FusionMachine machine = Create("Machines/FusionMachine").GetComponent<FusionMachine>();

        // Close enough for the machine, too far for the heart
        Create("Machines/GeneratorMachine", new Vector2(7.5f, 0f));
        Spawn("YellowBallSO", new Vector2(4.2f, 0f));
        BallEntity heart = Spawn("YellowBallSO", new Vector2(0f, 3.6f));
        heart.Rb.linearVelocity = Vector2.down * 8f;
        yield return Play(1f);
        Assert.IsTrue(heart.IsProcessing, "the machine took the heart");

        machine.CurrentEnergy = 0f;
        yield return Play(2f);
        Assert.Greater(machine.CurrentEnergy, 3f);
    }

    [UnityTest]
    public IEnumerator Laser_KeepsTheColorOfItsFirstBall()
    {
        yield return CreateWorld();
        LaserMachine laser = Create("Machines/LaserMachine").GetComponent<LaserMachine>();
        Spawn("RedBallSO", new Vector2(-3.7f, 0f));
        yield return Play(1f);
        Assert.AreEqual(1, laser.StoredBalls);

        BallEntity blue = Spawn("BlueBallSO", new Vector2(-3.7f, 0f));
        yield return Play(1f);
        Assert.AreEqual(1, laser.StoredBalls);
        Assert.IsTrue(blue.isActiveAndEnabled);
        Assert.AreEqual("RedBall", laser.StoredData.id);
    }

    [UnityTest]
    public IEnumerator Laser_IsStrongerFromClose_AndTheMirrorsBendIt()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(0f);
        LaserMachine near = CreateLaser(0, 180f, 10f);
        LaserMachine far = CreateLaser(0, 0f, 22f);
        yield return Play(0.1f);
        Assert.AreEqual(sun, near.Target);
        Assert.AreEqual(sun, far.Target);
        Assert.Greater(near.Power, far.Power);

        // It looks up, and the mirror sends it to the Sun
        near.transform.SetPositionAndRotation(new Vector3(-12f, -14f), Quaternion.Euler(0f, 0f, 90f));
        yield return Play(0.1f);
        Assert.IsNull(near.Target);
        Create("Machines/MirrorMachine", new Vector2(-12f, 0f)).transform.rotation = Quaternion.Euler(0f, 0f, -135f);
        yield return Play(0.1f);
        Assert.AreEqual(sun, near.Target);
    }

    [UnityTest]
    public IEnumerator SixColors_WithTheRightPower_LightIt_AndItStays()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(0f);
        LaserMachine[] lasers = CreateLasers(17f);
        yield return Play(30f, lasers);
        Assert.IsTrue(sun.IsLit);
        Assert.IsFalse(sun.OnDragStart(), "a lit Sun does not move");
        float heat = sun.Heat;
        Assert.That(heat, Is.InRange(45f, 75f));
        yield return Play(10f, lasers);
        Assert.AreEqual(heat, sun.Heat, 5f);
    }

    [UnityTest]
    public IEnumerator EmptyLaser_StopsHeating_WithoutError()
    {
        yield return CreateWorld();
        CreateSun(0f);
        LaserMachine laser = CreateLaser(0, 0f, 12f);
        laser.Fill(laser.StoredData, 1);
        yield return Play(5.5f);
        Assert.AreEqual(0, laser.StoredBalls);
        Assert.IsNull(laser.StoredData);
        Assert.IsNull(laser.Target);
    }

    [UnityTest]
    public IEnumerator FourPurpleLasers_AreEnough_ButNotTwo()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(0f);
        LaserMachine[] lasers = new LaserMachine[4];
        for (int i = 0; i < 2; i++) lasers[i] = CreateLaser(5, i * 180f, 16f);
        yield return Play(10f, lasers);
        Assert.IsFalse(sun.IsLit);

        for (int i = 2; i < 4; i++) lasers[i] = CreateLaser(5, i * 180f + 90f, 16f);
        yield return Play(8f, lasers);
        Assert.IsTrue(sun.IsLit);
    }

    [UnityTest]
    public IEnumerator WithoutLasers_ItDies_AndIsAColdBodyAgain()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(8f);
        sun.IsLit = true;
        yield return Play(5f);
        Assert.IsFalse(sun.IsLit);
        Assert.IsTrue(sun != null);
        Assert.IsTrue(sun.OnDragStart());
    }

    [UnityTest]
    public IEnumerator TooHot_ItBlowsUpEverythingAround()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(99.5f);
        sun.PowerOffset = EasyToOverheat;
        sun.IsLit = true;
        LaserMachine[] lasers = CreateLasers(8f);
        GameObject near = Create("Machines/ClickMachine", new Vector2(0f, 12f));
        GameObject far = Create("Machines/ClickMachine", new Vector2(24f, 20f));
        BallEntity first = Create("Balls/FirstBall", new Vector2(3f, 9f)).GetComponent<BallEntity>();
        float end = Time.time + 6f;
        while (SunMachine.All.Count > 0 && Time.time < end)
        {
            Fuel(lasers);
            yield return null;
        }
        yield return Play(1f);
        Assert.AreEqual(0, SunMachine.All.Count);
        Assert.IsTrue(near == null);
        Assert.IsTrue(far != null);
        Assert.IsTrue(first != null && first.isActiveAndEnabled);
        foreach (string color in Colors) Assert.AreEqual(8, CountBalls(color.Replace("SO", "")), color);
    }

    [UnityTest]
    public IEnumerator LitSun_BurnsTheBallsThatTouchIt_AndPullsTheCloseOnes()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(60f);
        sun.IsLit = true;
        yield return Play(0.1f);
        BallEntity close = Spawn("RedBallSO", new Vector2(sun.Radius + 1.5f, 0f));
        BallEntity far = Spawn("BlueBallSO", new Vector2(0f, 12f));
        BallEntity first = Create("Balls/FirstBall", new Vector2(-sun.Radius - 0.4f, 0f)).GetComponent<BallEntity>();
        yield return Play(0.5f);
        Assert.IsTrue(close.isActiveAndEnabled, "the pull is slow");
        yield return Play(6f);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.IsTrue(far.isActiveAndEnabled);
        Assert.IsTrue(first != null && first.isActiveAndEnabled);
    }

    [UnityTest]
    public IEnumerator ColdSun_IsOnlyAStone()
    {
        yield return CreateWorld();
        SunMachine sun = CreateSun(0f);
        BallEntity ball = Spawn("RedBallSO", new Vector2(2f, 0f));
        ball.Rb.linearVelocity = Vector2.left * 5f;
        yield return Play(2f);
        Assert.IsTrue(ball.isActiveAndEnabled);
        Assert.IsTrue(sun.IsCold);
    }

    [UnityTest]
    public IEnumerator Explosion_SetsOffTheOtherSuns_OneAfterTheOther()
    {
        yield return CreateWorld();
        SunMachine[] suns = new SunMachine[4];
        for (int i = 0; i < 4; i++)
        {
            suns[i] = CreateSun(i == 0 ? 99.9f : 0f);
            suns[i].transform.position = new Vector3(i == 3 ? -30f : i * 11f, 0f);
        }
        suns[0].PowerOffset = EasyToOverheat;
        suns[0].IsLit = true;
        LaserMachine[] lasers = CreateLasers(8f);
        yield return Play(2f, lasers);
        Assert.IsTrue(suns[0] == null);
        Assert.IsTrue(suns[2] != null, "too far from the first one");
        yield return Play(4f);
        Assert.IsTrue(suns[1] == null);
        Assert.IsTrue(suns[2] == null, "the second one reached it");
        Assert.IsTrue(suns[3] != null && suns[3].IsCold);
    }

    private static IEnumerator CreateWorld()
    {
        SunMachine.HasShownTitle = true;
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        GameZone.Instance.SetSize(80f, 60f, 1f);
        yield return null;
    }

    private static SunMachine CreateSun(float heat)
    {
        SunMachine sun = Create("Machines/SunMachine").GetComponent<SunMachine>();
        sun.PowerOffset = 0f;
        sun.Heat = heat;
        return sun;
    }

    private static LaserMachine CreateLaser(int color, float angle, float distance)
    {
        Vector2 place = Quaternion.Euler(0f, 0f, angle) * Vector2.right * distance;
        LaserMachine laser = Create("Machines/LaserMachine", place).GetComponent<LaserMachine>();
        laser.transform.rotation = Quaternion.Euler(0f, 0f, angle + 180f);
        laser.Fill(Spawn(Colors[color], new Vector2(35f, 25f - color)).Data, 6);
        laser.CurrentEnergy = laser.MaxStorage;
        return laser;
    }

    private static LaserMachine[] CreateLasers(float distance)
    {
        LaserMachine[] lasers = new LaserMachine[6];
        for (int i = 0; i < 6; i++) lasers[i] = CreateLaser(i, i * 60f, distance);
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None)) BallPoolManager.Instance.ReleaseBall(ball);
        return lasers;
    }

    private static void Fuel(LaserMachine[] lasers)
    {
        foreach (LaserMachine laser in lasers)
        {
            if (laser == null) continue;

            laser.CurrentEnergy = laser.MaxStorage;
            laser.Fill(laser.StoredData, 6);
        }
    }

    private static IEnumerator Play(float seconds, LaserMachine[] lasers)
    {
        float end = Time.time + seconds;
        while (Time.time < end)
        {
            Fuel(lasers);
            yield return null;
        }
    }

    /// <summary>
    /// Gives a ball of each color now and then, until the body is born.
    /// </summary>
    private static IEnumerator Feed(FusionMachine machine, int colorCount, float seconds)
    {
        Vector2 center = machine.transform.position;
        BallEntity heart = Spawn("YellowBallSO", center + new Vector2(0f, 3.6f));
        heart.Rb.linearVelocity = Vector2.down * 8f;
        yield return Play(1f);
        Assert.IsTrue(heart.IsProcessing, "the machine took the yellow ball");

        float end = Time.time + seconds;
        float nextMeal = 0f;
        while (Time.time < end && SunMachine.All.Count == 0)
        {
            machine.CurrentEnergy = machine.MaxStorage;
            if (Time.time >= nextMeal)
            {
                nextMeal = Time.time + 4f;
                for (int i = 0; i < colorCount; i++)
                {
                    Vector2 side = Quaternion.Euler(0f, 0f, i * 60f + 30f) * Vector2.right;
                    Spawn(Colors[i], center + side * 3.05f);
                }
            }
            yield return null;
        }
    }
}
