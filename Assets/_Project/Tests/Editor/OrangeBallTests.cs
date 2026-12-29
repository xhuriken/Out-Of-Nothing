using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The rocket of the orange ball: its takeoff, its flight between obstacles, the Clicker and the duplication.
/// </summary>
public class OrangeBallTests : BallPlayModeTests
{
    private const string Orange = "OrangeBallSO";

    // Faster than any other ball (25)
    private const float RocketSpeed = 45f;

    [UnityTest]
    public IEnumerator Click_IgnitesThenFlies_ThenStops()
    {
        BallEntity ball = Spawn(Orange);
        yield return Play(0.5f);
        ball.ReceiveClick();
        yield return Play(0.08f);
        Assert.Less(ball.Rb.linearVelocity.magnitude, 1f, "it trembles before the takeoff");

        yield return Play(0.25f);
        Assert.Greater(ball.Rb.linearVelocity.magnitude, RocketSpeed);

        yield return Play(2f);
        Assert.Less(ball.Rb.linearVelocity.magnitude, 0.5f);
        Assert.Greater(ball.Rb.position.magnitude, 15f);
    }

    [UnityTest]
    public IEnumerator Trail_StaysWhenTheBallDies_ThenFades()
    {
        BallEntity ball = Spawn(Orange);
        yield return Play(0.1f);
        ball.ReceiveClick();
        yield return Play(0.4f);
        ParticleSystem flames = GameObject.Find("RocketParticles").GetComponent<ParticleSystem>();
        Assert.Greater(flames.particleCount, 0, "the rocket has a trail");

        BallPoolManager.Instance.ReleaseBall(ball);
        yield return null;
        Assert.Greater(flames.particleCount, 0, "the trail outlives the ball");

        yield return Play(1.5f);
        Assert.AreEqual(0, flames.particleCount, "nothing feeds the trail any more");
    }

    [UnityTest]
    public IEnumerator Clicks_GiveDifferentDirections()
    {
        Random.InitState(1);
        BallEntity ball = Spawn(Orange);
        Vector2 firstDirection = Vector2.zero;
        float widestAngle = 0f;
        for (int i = 0; i < ball.Data.clicksRequiredForDuplication - 1; i++)
        {
            yield return Play(0.7f);
            ball.ReceiveClick();
            yield return Play(0.3f);
            Vector2 direction = ball.Rb.linearVelocity.normalized;
            if (i == 0) firstDirection = direction;
            widestAngle = Mathf.Max(widestAngle, Vector2.Angle(firstDirection, direction));
        }

        Assert.Greater(widestAngle, 20f);
    }

    [UnityTest]
    public IEnumerator Flight_StaysInTheZone()
    {
        GameZone zone = Create("Main/ZONE").GetComponentInChildren<GameZone>();
        zone.SetSize(12f, 8f, 0.1f);
        BallEntity ball = Spawn(Orange);
        yield return Launch(ball, 15, () =>
        {
            Vector3 position = ball.Rb.position;
            Assert.Less(Vector3.Distance(position, zone.Clamp(position, 0f)), 0.01f);
        });
    }

    [UnityTest]
    public IEnumerator Flight_StaysInAPen()
    {
        const float Half = 2.5f;
        for (int i = 0; i < 4; i++)
        {
            Transform wall = CreateWall(new Vector2(Half * 2f + 0.3f, 0.3f));
            wall.rotation = Quaternion.Euler(0f, 0f, 90f * i);
            wall.position = wall.up * Half;
        }

        BallEntity ball = Spawn(Orange);
        yield return Launch(ball, 15, () =>
        {
            Vector2 position = ball.Rb.position;
            Assert.Less(Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.y)), Half);
        });
    }

    [UnityTest]
    public IEnumerator Clicker_LaunchesItWhenItLetsItGo()
    {
        Create("Managers/Energy&Tick");
        ClickerMachine clicker = Create("Machines/ClickMachine").GetComponent<ClickerMachine>();
        BallEntity ball = Spawn(Orange, clicker.CapturePosition);

        float end = Time.time + 15f;
        while ((ball.CurrentClickCount == 0 || ball.IsProcessing) && Time.time < end)
        {
            clicker.CurrentEnergy = clicker.ConsumptionPerAction;
            yield return null;
        }

        Assert.AreEqual(1, ball.CurrentClickCount);
        yield return Play(0.3f);
        Assert.Greater(ball.Rb.linearVelocity.magnitude, RocketSpeed);
    }

    [UnityTest]
    public IEnumerator Bumper_LaunchesItInItsDirection()
    {
        BallEntity ball = Spawn(Orange);
        yield return Play(0.1f);
        Create("Machines/Bumper", ball.Rb.position);

        float end = Time.time + 1f;
        while (ball.Rb.linearVelocity.magnitude < RocketSpeed && Time.time < end) yield return null;

        Assert.Greater(ball.Rb.linearVelocity.magnitude, RocketSpeed);
        Assert.Less(Vector2.Angle(Vector2.down, ball.Rb.linearVelocity), 1f);
        Assert.AreEqual(0, ball.CurrentClickCount);
    }

    [UnityTest]
    public IEnumerator Bumper_NeverMissesIt()
    {
        BumperMachine bumper = Create("Machines/Bumper", new Vector2(20f, 0f)).GetComponent<BumperMachine>();
        bumper.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
        BallEntity ball = Spawn(Orange);
        var rocket = (OrangeBallBehavior)ball.Behavior;

        // Across the bumper, from its middle to its tip, from places that do not end their steps at the same points
        for (int i = 0; i < 24; i++)
        {
            ball.Passport.SetLockState(true);
            yield return Play(0.25f);
            ball.transform.position = new Vector3(20f + Mathf.Lerp(-0.7f, 0.7f, i % 4 / 3f), -8f - i * 0.17f);
            ball.Passport.SetLockState(false);
            yield return Play(0.05f);
            rocket.Launch(ball, Vector2.up);
            bool isTaken = false;
            for (float end = Time.time + 0.35f; Time.time < end && !isTaken; isTaken = ball.IsProcessing) yield return null;
            Assert.IsTrue(isTaken, $"flight {i} went through");
            while (ball.IsProcessing) yield return null;
        }
    }

    [UnityTest]
    public IEnumerator Bumper_TakesItBackFromACloseWall()
    {
        CreateWall(new Vector2(10f, 1f)).position = new Vector3(0f, -3f);
        BallEntity ball = Spawn(Orange);
        yield return Play(0.1f);
        Create("Machines/Bumper");

        for (float end = Time.time + 3f; Time.time < end;)
        {
            yield return null;
            Assert.Less(ball.Rb.position.y, 1.5f, "it went through the bumper");
        }
    }

    [UnityTest]
    public IEnumerator LastClick_DuplicatesIt()
    {
        BallEntity ball = Spawn(Orange);
        ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
        ball.ReceiveClick();
        yield return Play(3f);

        Assert.AreEqual(2, CountBalls("OrangeBall"));
    }

    /// <summary>
    /// Launches the ball several times without duplicating it, and checks it at each frame.
    /// </summary>
    private static IEnumerator Launch(BallEntity ball, int count, System.Action check)
    {
        Random.InitState(1);
        for (int i = 0; i < count; i++)
        {
            ball.CurrentClickCount = 0;
            ball.ReceiveClick();
            float end = Time.time + 0.8f;
            while (Time.time < end)
            {
                yield return null;
                check();
            }
        }
    }
}
