using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The purple ball: how it vanishes, where it comes back, and the Clicker.
/// </summary>
public class PurpleBallTests : BallPlayModeTests
{
    private const string Purple = "PurpleBallSO";

    [UnityTest]
    public IEnumerator Click_MakesItVanish_ThenComeBackElsewhere()
    {
        Random.InitState(3);
        BallEntity ball = Spawn(Purple);
        for (int i = 0; i < ball.Data.clicksRequiredForDuplication - 1; i++)
        {
            Vector2 start = ball.Rb.position;
            ball.ReceiveClick();
            yield return Play(0.45f);
            Assert.IsFalse(ball.Collider.enabled, "it is nowhere");
            Assert.AreEqual(0f, ball.transform.localScale.x);

            yield return Play(0.9f);
            Assert.IsTrue(ball.Collider.enabled);
            Assert.IsFalse(ball.IsProcessing);
            Assert.AreEqual(1f, ball.transform.localScale.x, 0.05f);
            Assert.Greater(Vector2.Distance(start, ball.Rb.position), 0.1f);
        }
    }

    [UnityTest]
    public IEnumerator It_ComesBackAnywhereInTheZone_ButNotOnABall()
    {
        Random.InitState(3);
        Create("Main/ZONE");
        yield return Play(0.2f);
        GameZone zone = GameZone.Instance;
        for (int x = -4; x <= 4; x += 2) Spawn("RedBallSO", new Vector2(x, 2f));
        BallEntity ball = Spawn(Purple);
        float farthest = 0f;
        for (int i = 0; i < 12; i++)
        {
            ball.CurrentClickCount = 0;
            ball.ReceiveClick();
            yield return Play(1f);

            Vector2 place = ball.Rb.position;
            farthest = Mathf.Max(farthest, place.magnitude);
            Assert.IsTrue(place.x > zone.MinX && place.x < zone.MaxX && place.y > zone.MinY && place.y < zone.MaxY);
            foreach (BallEntity other in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
            {
                if (other != ball) Assert.Greater(Vector2.Distance(place, other.Rb.position), 0.65f);
            }
        }
        Assert.Greater(farthest, zone.MaxY * 0.7f);
    }

    [UnityTest]
    public IEnumerator Released_WhileItIsNowhere_ItDoesNotComeBack()
    {
        BallEntity ball = Spawn(Purple);
        ball.ReceiveClick();
        yield return Play(0.45f);
        BallPoolManager.Instance.ReleaseBall(ball);
        yield return Play(1f);
        Assert.AreEqual(0, CountBalls("PurpleBall"));

        ball = Spawn(Purple, new Vector2(1f, 0f));
        yield return Play(1f);
        Assert.IsTrue(ball.Collider.enabled);
        Assert.AreEqual(1f, ball.transform.localScale.x, 0.01f);
    }

    [UnityTest]
    public IEnumerator LastClick_SplitsIt_AndOneHalfVanishes()
    {
        BallEntity ball = Spawn(Purple);
        ball.CurrentClickCount = ball.Data.clicksRequiredForDuplication - 1;
        ball.ReceiveClick();
        yield return Play(3f);

        Assert.AreEqual(2, CountBalls("PurpleBall"));
        Assert.IsTrue(ball.Collider.enabled);
        Assert.IsFalse(ball.IsDuplicating);
    }

    [UnityTest]
    public IEnumerator Clicker_MakesItVanish_FromTheMachine()
    {
        Create("Managers/Energy&Tick");
        ClickerMachine clicker = Create("Machines/ClickMachine").GetComponent<ClickerMachine>();
        clicker.CurrentEnergy = 10f;
        BallEntity ball = Spawn(Purple, new Vector2(-1.2f, -0.2f));
        yield return Play(1f);
        Assert.IsTrue(ball.IsProcessing);

        yield return Play(4f);
        Assert.IsFalse(ball.IsProcessing);
        Assert.AreEqual(1, ball.CurrentClickCount);
        Assert.IsTrue(ball.Collider.enabled);
    }

    [UnityTest]
    public IEnumerator TheBallsAround_ComeWithIt_InTheSamePlaces()
    {
        BallEntity ball = Spawn(Purple);
        BallEntity red = Spawn("RedBallSO", new Vector2(0.8f, 0f));
        BallEntity green = Spawn("GreenBallSO", new Vector2(0f, -0.8f));
        BallEntity otherPurple = Spawn(Purple, new Vector2(-0.8f, 0f));
        BallEntity far = Spawn("RedBallSO", new Vector2(0f, 3f));
        ball.ReceiveClick();
        yield return Play(0.45f);
        Assert.IsTrue(red.IsProcessing && green.IsProcessing);
        Assert.IsFalse(far.IsProcessing || otherPurple.IsProcessing);

        // The passengers come back one after the other
        float end = Time.time + 1f;
        while (red.IsProcessing && Time.time < end) yield return null;
        Assert.AreEqual(0f, Vector2.Distance(red.Rb.position, ball.Rb.position + new Vector2(0.8f, 0f)), 0.3f);
        yield return Play(0.3f);
        Assert.IsFalse(red.IsProcessing || green.IsProcessing);
        yield return Play(3f);
        Assert.Less(Vector2.Distance(((GreenBallBehavior)green.Behavior).Center, ball.Rb.position), 3f, "a new circle, near its new place");
    }

    [UnityTest]
    public IEnumerator Passengers_GoBack_IfThePurpleBallLeavesTheGame()
    {
        BallEntity ball = Spawn(Purple);
        BallEntity red = Spawn("RedBallSO", new Vector2(0.8f, 0f));
        ball.ReceiveClick();
        yield return Play(0.45f);
        BallPoolManager.Instance.ReleaseBall(ball);
        yield return Play(1f);

        Assert.IsFalse(red.IsProcessing);
        Assert.IsTrue(red.Collider.enabled);
        Assert.AreEqual(1f, red.transform.localScale.x, 0.05f);
        Assert.AreEqual(0.8f, red.Rb.position.x, 0.3f);
    }

    /// <summary>
    /// What the players must be able to discover: a Clicker with balls around it and a beacon make a portal.
    /// </summary>
    [UnityTest]
    public IEnumerator Clicker_AndBeacon_MakeAPortal()
    {
        Create("Managers/Energy&Tick");
        ClickerMachine clicker = Create("Machines/ClickMachine").GetComponent<ClickerMachine>();
        clicker.CurrentEnergy = 10f;
        BeaconMachine beacon = Create("Machines/BeaconMachine", new Vector2(50f, 0f)).GetComponent<BeaconMachine>();
        beacon.CurrentEnergy = 40f;

        BallEntity ball = Spawn(Purple, new Vector2(-1.2f, -0.2f));
        BallEntity[] heap = new BallEntity[4];
        for (int i = 0; i < heap.Length; i++) heap[i] = Spawn("RedBallSO", Quaternion.Euler(0f, 0f, -40f + 25f * i) * Vector2.right * 2.6f);
        BallEntity far = Spawn("RedBallSO", new Vector2(0f, 4.5f));

        // The Clicker winds up on the beat
        GameObject circle = clicker.transform.Find("Teleport Circle").gameObject;
        float end = Time.time + 4f;
        while (!circle.activeSelf && Time.time < end) yield return null;
        Assert.IsTrue(circle.activeSelf, "it warns the player");
        yield return Play(4.5f);
        Assert.IsFalse(circle.activeSelf);
        Assert.Less(far.Rb.position.x, 1f, "out of the circle");

        int arrived = 0;
        foreach (BallEntity red in heap)
        {
            if (red.Rb.position.x > 52f) arrived++;
        }
        Assert.Greater(ball.Rb.position.x, 56f, "a Clicker farther than the others can take it alone");
        Assert.AreEqual(heap.Length, arrived);
        foreach (BallEntity red in heap)
        {
            Assert.Greater(ball.Rb.position.x, red.Rb.position.x + 1f, "the purple ball goes farther");
        }
    }
}
