using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The circle of the green ball: when it opens, what keeps it and what changes it.
/// </summary>
public class GreenBallTests : BallPlayModeTests
{
    private const string Green = "GreenBallSO";
    private const float CircleRadius = 2.8f;
    private const float Tolerance = 0.15f;

    [UnityTest]
    public IEnumerator Dropped_OpensItsCircleAroundThatPlace()
    {
        Vector2 place = new Vector2(3f, 1f);
        BallEntity ball = Drop(place);
        yield return Play(0.3f);
        Assert.Less(Distance(ball), CircleRadius - 0.5f, "the spiral opens little by little");

        yield return Play(2f);
        AssertOnCircle(ball, place);
    }

    [UnityTest]
    public IEnumerator Obstacle_TurnsItBackOnTheSameCircle()
    {
        BallEntity ball = Drop(Vector2.zero);
        yield return Play(2f);
        float turn = GetGreen(ball).Turn;

        // A wall right in front of the ball
        Vector2 forward = ball.Rb.linearVelocity.normalized;
        BoxCollider2D wall = new GameObject("Wall").AddComponent<BoxCollider2D>();
        wall.transform.SetPositionAndRotation(ball.Rb.position + forward * 1.2f, Quaternion.LookRotation(Vector3.forward, forward));
        wall.size = new Vector2(3f, 0.5f);
        yield return Play(0.5f);

        Assert.AreEqual(-turn, GetGreen(ball).Turn);
        yield return Play(0.5f);
        AssertOnCircle(ball, Vector2.zero);
    }

    [UnityTest]
    public IEnumerator Clicker_ClicksItAtEachTurn_AndKeepsItsCircle()
    {
        Create("Managers/Energy&Tick");
        ClickerMachine clicker = Create("Machines/ClickMachine").GetComponent<ClickerMachine>();
        clicker.transform.position -= clicker.CapturePosition - new Vector3(0f, CircleRadius);
        BallEntity ball = Drop(Vector2.zero);

        float end = Time.time + 25f;
        while (ball.CurrentClickCount < 2 && Time.time < end)
        {
            clicker.CurrentEnergy = clicker.ConsumptionPerAction;
            yield return null;
        }

        Assert.AreEqual(2, ball.CurrentClickCount);
        Assert.AreEqual(Vector2.zero, GetGreen(ball).Center);
        Assert.AreEqual(1f, GetGreen(ball).Turn);
    }

    [UnityTest]
    public IEnumerator Bumper_GivesItANewCircle()
    {
        BallEntity ball = Drop(Vector2.zero);
        yield return Play(2f);
        Create("Machines/Bumper", ball.Rb.position);
        yield return Play(0.2f);
        Assert.AreEqual(0f, GetGreen(ball).Turn, "no circle while it flies");

        yield return Play(4f);
        Assert.AreNotEqual(0f, GetGreen(ball).Turn);
        Assert.Greater(GetGreen(ball).Center.magnitude, 1f);
    }

    [UnityTest]
    public IEnumerator Duplicated_TheParentKeepsItsCircle_TheChildOpensItsOwn()
    {
        BallEntity parent = Drop(Vector2.zero);
        yield return Play(2f);
        parent.CurrentClickCount = parent.Data.clicksRequiredForDuplication - 1;
        parent.ReceiveClick();
        yield return Play(4f);

        Assert.AreEqual(2, CountBalls("GreenBall"));
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            Assert.AreNotEqual(0f, GetGreen(ball).Turn);
            Assert.AreEqual(ball == parent, GetGreen(ball).Center == Vector2.zero);
        }
    }

    [UnityTest]
    public IEnumerator Saved_ComesBackOnItsCircle()
    {
        Vector2 place = new Vector2(2f, -1f);
        BallEntity ball = Drop(place);
        yield return Play(2f);

        BallSaveData saved = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture())).balls[0];
        BallPoolManager.Instance.ReleaseBall(ball);
        ball = Spawn(Green, saved.position);
        GetGreen(ball).RestoreCircle(saved.circleCenter, saved.circleTurn);
        yield return Play(0.5f);
        AssertOnCircle(ball, place);
    }

    private static BallEntity Drop(Vector2 place)
    {
        BallEntity ball = Spawn(Green, place);
        ball.OnDragStart();
        ball.OnDragEnd();
        return ball;
    }

    private static GreenBallBehavior GetGreen(BallEntity ball) => (GreenBallBehavior)ball.Behavior;

    private static float Distance(BallEntity ball) => Vector2.Distance(ball.Rb.position, GetGreen(ball).Center);

    private static void AssertOnCircle(BallEntity ball, Vector2 center)
    {
        Assert.Less(Vector2.Distance(center, GetGreen(ball).Center), 0.01f);
        Assert.AreEqual(CircleRadius, Distance(ball), Tolerance);
    }
}
