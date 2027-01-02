using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The pinball: its force field, its targets, the life of the balls and the jackpot.
/// </summary>
public class PinballTests : BallPlayModeTests
{
    private const string Orange = "OrangeBallSO";

    // It turns along the targets, so it hits them for sure
    private const string Green = "GreenBallSO";

    private PinballCore _core;

    [UnityTest]
    public IEnumerator EveryKindOfBall_PlaysInTheCircle_ThenExplodes()
    {
        yield return CreateCore();
        for (int i = 0; i < 4; i++) CreateTarget(Quaternion.Euler(0f, 0f, 45f + 90f * i) * Vector2.right * 4f);
        string[] kinds = { "RedBallSO", "BlueBallSO", Green, Orange, "BrownBallSO", "YellowBallSO" };
        for (int i = 0; i < kinds.Length; i++)
        {
            Vector2 place = Quaternion.Euler(0f, 0f, 20f + 60f * i) * Vector2.right * 3f;
            Spawn(kinds[i], place).Passport.RequestVelocity(-place * 2f, PhysicsPriority.Machine, VelocityMode.Override);
        }
        Spawn("WhiteBallSo", new Vector2(0f, 2f));

        for (float end = Time.time + _core.BallLifetime - 0.5f; Time.time < end;)
        {
            _core.CurrentEnergy = _core.MaxStorage;
            yield return null;
            foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
            {
                if (ball.Pinball != null) Assert.Less(ball.Rb.position.magnitude, _core.FieldRadius + 0.5f, ball.Data.id);
            }
        }
        Assert.AreEqual(kinds.Length, _core.BallsInPlay, "all but the white one");

        yield return Play(2f);
        Assert.AreEqual(0, _core.BallsInPlay);
        Assert.AreEqual(1, CountBalls("WhiteBall"));
        Assert.AreEqual(0, CountBalls("GreenBall"));
    }

    [UnityTest]
    public IEnumerator Socket_SlidesAlongTheCircle_StaysFree_AndIsSaved()
    {
        yield return CreateCore();
        PinballTarget target = CreateTarget(new Vector2(0f, 4f));
        yield return Play(0.3f);
        PinballSocket socket = _core.GetComponentInChildren<PinballSocket>();
        Vector2 center = _core.transform.position;
        Assert.AreEqual(-_core.FieldRadius, socket.transform.position.x - center.x, 0.01f);

        Assert.IsTrue(socket.OnDragStart());
        _core.MoveSocket(center + new Vector2(0f, -9f));
        Vector2 place = (Vector2)socket.transform.position - center;
        Assert.AreEqual(-_core.FieldRadius, place.y, 0.01f);
        Assert.AreEqual(place, ((IEnergyNode)_core).Position - center, "the energy comes there");
        Assert.AreEqual(90f, _core.SocketTurn, 0.1f);
        Assert.AreEqual(90f, System.Array.Find(WorldCapture.Capture().machines.ToArray(), machine => machine.socketTurn != 0f).socketTurn, 0.1f);

        _core.MoveSocket(target.transform.position);
        Assert.Greater(Vector2.Distance(socket.transform.position, target.transform.position), 1.1f, "two things on the same place");
        _core.MoveSocket(center + Vector2.right * 9f);
        Assert.Greater(Vector2.Distance(socket.transform.position, center + Vector2.right * _core.FieldRadius), 1.3f, "the jackpot leaves there");
        socket.OnDragEnd();
        Assert.AreEqual(center, (Vector2)_core.transform.position, "the core stays");
    }

    [UnityTest]
    public IEnumerator Target_GivesItsPoints_TimesTheBalls()
    {
        yield return CreateCore();
        PinballTarget target = CreateTarget(new Vector2(0f, 4f));
        for (int i = 0; i < 3; i++) Spawn(Green, new Vector2(-1f + i, -2f));
        yield return WaitForScore();
        Assert.AreEqual(3 * target.Points, _core.Score);
        Assert.IsFalse(target.IsLit);
    }

    [UnityTest]
    public IEnumerator Colors_DoNotChangeThePoints()
    {
        yield return CreateCore();
        PinballTarget target = CreateTarget(new Vector2(0f, 4f));
        Spawn(Green, new Vector2(1f, -2f));
        Spawn("RedBallSO", new Vector2(-1f, -2f));
        yield return WaitForScore();
        Assert.AreEqual(2 * target.Points, _core.Score);
    }

    [UnityTest]
    public IEnumerator CopyTarget_GivesOneCopyAtMost()
    {
        yield return CreateCore();
        for (int i = 0; i < 4; i++) Create("Machines/PinballCopyTarget", Quaternion.Euler(0f, 0f, 45f + 90f * i) * Vector2.right * 4f);
        Spawn(Green, new Vector2(1f, -2f));
        int most = 0;
        for (float end = Time.time + 4f; Time.time < end;)
        {
            yield return null;
            most = Mathf.Max(most, _core.BallsInPlay);
        }
        Assert.AreEqual(2, most);
    }

    [UnityTest]
    public IEnumerator TimeTarget_MakesTheBallLiveLonger_UpToALimit()
    {
        yield return CreateCore();
        for (int i = 0; i < 4; i++) Create("Machines/PinballTimeTarget", Quaternion.Euler(0f, 0f, 45f + 90f * i) * Vector2.right * 4f);
        Spawn(Green, new Vector2(1f, -2f));
        while (_core.BallsInPlay == 0) yield return null;
        yield return PlayWithEnergy(_core.BallLifetime + 1f);
        Assert.AreEqual(1, _core.BallsInPlay);
        yield return PlayWithEnergy(5f);
        Assert.AreEqual(0, _core.BallsInPlay);
    }

    [UnityTest]
    public IEnumerator YellowBall_StaysACable_UnlessItIsThrown()
    {
        yield return CreateCore();
        BallEntity cable = Spawn("YellowBallSO", new Vector2(-4.5f, 1f));
        yield return Play(1f);
        Assert.IsNull(cable.Pinball);

        cable.Rb.linearVelocity = new Vector2(8f, 0f);
        yield return Play(0.2f);
        Assert.IsNotNull(cable.Pinball);
    }

    [UnityTest]
    public IEnumerator PurpleBall_JumpsInTheCircle_WhenItWinsPoints()
    {
        yield return CreateCore();
        for (int i = 0; i < 6; i++) CreateTarget(Quaternion.Euler(0f, 0f, 30f + 60f * i) * Vector2.right * 4f);
        BallEntity ball = Spawn("PurpleBallSO", new Vector2(1f, -2f));
        Vector2 last = ball.Rb.position;
        float longestStep = 0f;
        for (float end = Time.time + 4.5f; Time.time < end;)
        {
            yield return null;
            longestStep = Mathf.Max(longestStep, Vector2.Distance(last, ball.Rb.position));
            last = ball.Rb.position;
            Assert.Less(last.magnitude, _core.FieldRadius + 0.5f);
        }
        Assert.Greater(_core.Score, 0);
        Assert.Greater(longestStep, 1f);
    }

    [UnityTest]
    public IEnumerator YellowBall_LightsTheTargets_ButWinsNoPoints()
    {
        yield return CreateCore();
        PinballTarget target = CreateTarget(new Vector2(0f, 4f));
        yield return Play(0.1f);
        target.TurnOff();
        Spawn("YellowBallSO", new Vector2(0f, -3f)).Passport.RequestVelocity(Vector2.up * 6f, PhysicsPriority.Machine, VelocityMode.Override);
        yield return Play(2f);
        Assert.AreEqual(1, _core.BallsInPlay);
        Assert.IsTrue(target.IsLit, "it lights up before its 3 seconds");
        Assert.AreEqual(0, _core.Score);
    }

    [UnityTest]
    public IEnumerator BallsFromOutside_GoThroughTheTargets()
    {
        yield return CreateCore();
        PinballTarget target = CreateTarget(new Vector2(0f, 4f));
        yield return Play(0.1f);
        BallEntity red = Spawn("RedBallSO", new Vector2(0f, 8f));
        red.Passport.RequestVelocity(Vector2.down * 10f, PhysicsPriority.Machine, VelocityMode.Override);
        for (float end = Time.time + 2f; red.Rb.position.magnitude > 3.5f && Time.time < end;) yield return null;

        Assert.Less(red.Rb.position.magnitude, 3.6f, "nothing stopped it");
        Assert.AreEqual(0, _core.Score, "a target gives nothing on the way in");
        Assert.IsTrue(target.IsLit);
        Assert.IsNotNull(red.Pinball);
    }

    [UnityTest]
    public IEnumerator Trails_AreUsedAgain_AndLeaveWithTheCore()
    {
        yield return CreateCore();
        for (int i = 0; i < 2; i++)
        {
            Spawn(Green, new Vector2(1f, -2f));
            yield return Play(1f);
            Assert.AreEqual(1, CountTrails());
            yield return PlayWithEnergy(_core.BallLifetime + 1f);
        }

        Object.Destroy(_core.gameObject);
        yield return Play(0.1f);
        Assert.AreEqual(0, CountTrails());
    }

    [UnityTest]
    public IEnumerator Jackpot_LeavesByTheExit_AndStays()
    {
        yield return CreateCore();
        CreateTarget(new Vector2(0f, 4f));
        BallEntity jackpot = null;
        float nextBall = 0f;
        for (float end = Time.time + 13f; jackpot == null && Time.time < end;)
        {
            _core.CurrentEnergy = _core.MaxStorage;

            // Not both at once: they would explode together, and an empty pinball loses its score
            if (_core.BallsInPlay < 2 && Time.time >= nextBall)
            {
                Spawn(Green, new Vector2(0f, -2f));
                nextBall = Time.time + 2f;
            }
            yield return null;
            jackpot = FindJackpot();
        }

        Assert.IsNotNull(jackpot);
        Assert.Greater(jackpot.Behavior.GetPointValue(jackpot), jackpot.Data.pointValue);
        yield return Play(8f);

        // Still there long after, out of the circle, on the side of the exit
        Assert.IsTrue(jackpot.isActiveAndEnabled);
        Assert.IsTrue(((OrangeBallBehavior)jackpot.Behavior).IsJackpot);
        Assert.Greater(jackpot.Rb.position.x, _core.FieldRadius);

        int balls = CountBalls("OrangeBall");
        for (int i = 0; i < jackpot.Data.clicksRequiredForDuplication; i++)
        {
            jackpot.ReceiveClick();
            yield return Play(0.2f);
        }
        Assert.AreEqual(balls, CountBalls("OrangeBall"), "it never duplicates");
    }

    [UnityTest]
    public IEnumerator EmptyPinball_LosesItsScore()
    {
        yield return CreateCore();
        CreateTarget(new Vector2(0f, 4f));
        Spawn(Green, new Vector2(0f, -2f));
        yield return WaitForScore();

        yield return Play(_core.BallLifetime + 0.5f);
        Assert.AreEqual(0, _core.Score);
        Assert.IsNull(FindJackpot());
    }

    [UnityTest]
    public IEnumerator WithoutEnergy_TheBallsDoNotPlay()
    {
        yield return CreateCore();
        _core.CurrentEnergy = 0f;
        Spawn(Orange, new Vector2(3f, 0f));
        yield return Play(2f);

        Assert.AreEqual(0, _core.BallsInPlay);
        Assert.AreEqual(1, CountBalls("OrangeBall"));

        // One spark pays the ball but not the field until the next one: it would stop at once
        _core.CurrentEnergy = _core.ConsumptionPerAction;
        yield return Play(0.5f);
        Assert.AreEqual(0, _core.BallsInPlay);

        _core.CurrentEnergy = 2f * EnergyNetwork.SparkEnergy;
        yield return Play(0.5f);
        Assert.AreEqual(1, _core.BallsInPlay);
    }

    [UnityTest]
    public IEnumerator PowerCut_FreesTheBalls()
    {
        yield return CreateCore();
        BallEntity ball = Spawn(Orange, new Vector2(3f, 0f));
        while (_core.BallsInPlay == 0) yield return null;
        _core.CurrentEnergy = 0f;
        yield return Play(0.4f);

        Assert.AreEqual(0, _core.BallsInPlay);
        Assert.IsNull(ball.Pinball);
    }

    [UnityTest]
    public IEnumerator Generator_FeedsTheSocket_NotTheCenter()
    {
        yield return CreateCore();
        _core.CurrentEnergy = 0f;
        GameObject generator = Create("Machines/GeneratorMachine", new Vector2(4.5f, 0f));
        yield return Play(3f);
        Assert.AreEqual(0f, _core.CurrentEnergy, "the socket is on the other side");

        generator.transform.position = new Vector2(-9f, 0f);
        yield return Play(3f);
        Assert.Greater(_core.CurrentEnergy, 0f);
    }

    [UnityTest]
    public IEnumerator Target_SticksToTheCircle_AndFollowsTheCore()
    {
        yield return CreateCore();
        PinballTarget target = CreateTarget(new Vector2(0f, 3f));
        PinballTarget far = CreateTarget(new Vector2(0f, 9f));
        yield return Play(0.1f);
        Assert.AreEqual(_core, target.Core);
        Assert.IsNull(far.Core);
        AssertAt(new Vector2(0f, _core.FieldRadius), target);

        _core.transform.SetPositionAndRotation(new Vector2(2f, -1f), Quaternion.Euler(0f, 0f, 90f));
        yield return Play(0.1f);
        AssertAt(new Vector2(2f - _core.FieldRadius, -1f), target);
    }

    [UnityTest]
    public IEnumerator Targets_KeepTheirDistance_FromEachOther_TheExitAndTheSocket()
    {
        yield return CreateCore();
        const int Count = 30;
        PinballTarget[] targets = new PinballTarget[Count];
        for (int i = 0; i < Count; i++) targets[i] = CreateTarget(Quaternion.Euler(0f, 0f, 37f * i) * Vector2.right * 4f);
        yield return Play(0.1f);

        int stuck = 0;
        for (int i = 0; i < Count; i++)
        {
            if (targets[i].Core == null) continue;

            stuck++;
            Vector2 position = targets[i].transform.position;
            Assert.Greater(Vector2.Distance(position, Vector2.right * _core.FieldRadius), 1.3f);
            Assert.Greater(Vector2.Distance(position, Vector2.left * _core.FieldRadius), 1.1f);
            for (int j = 0; j < i; j++)
            {
                if (targets[j].Core != null) Assert.Greater(Vector2.Distance(position, targets[j].transform.position), 1.2f);
            }
        }
        Assert.Greater(stuck, 9);
        Assert.Less(stuck, 24);
    }

    [UnityTest]
    public IEnumerator TwoCores_HaveTheirOwnTargetsAndColor()
    {
        yield return CreateCore();
        PinballCore other = Create("Machines/PinballCoreMachine", new Vector2(14f, 0f)).GetComponent<PinballCore>();
        PinballTarget first = CreateTarget(new Vector2(0f, 4f));
        PinballTarget second = CreateTarget(new Vector2(14f, 4f));
        yield return Play(0.1f);

        Assert.AreEqual(_core, first.Core);
        Assert.AreEqual(other, second.Core);
        Assert.AreNotEqual(_core.Color, other.Color);

        Object.Destroy(other.gameObject);
        yield return Play(0.1f);
        Assert.IsTrue(second.Core == null);
    }

    [UnityTest]
    public IEnumerator Points_AreSaved()
    {
        BallEntity ball = Spawn(Orange);
        yield return null;
        ((OrangeBallBehavior)ball.Behavior).BonusPoints = 16;

        BallSaveData saved = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture())).balls[0];
        Assert.AreEqual(16, saved.bonusPoints);
        Assert.AreEqual(25, ball.Behavior.GetPointValue(ball));
    }

    [UnityTest]
    public IEnumerator TestSpawner_MakesItsBall_WithoutEnergy()
    {
        Create("Managers/Energy&Tick");
        RedMaterialisatorMachine spawner = Create("Machines/RedMaterialisorMachine").GetComponent<RedMaterialisatorMachine>();
        spawner.SetTestBall(Spawn(Orange, new Vector2(0f, 8f)).Data);
        yield return Play(8f);

        int balls = CountBalls("OrangeBall");
        Assert.GreaterOrEqual(balls, 3);
        Assert.LessOrEqual(balls, 4);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual("OrangeBall", WorldCapture.Capture().machines[0].testBallId);
    }

    private static int CountTrails()
    {
        int count = 0;
        foreach (TrailRenderer trail in Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None))
        {
            if (trail.name == "Pinball Trail") count++;
        }
        return count;
    }

    private IEnumerator WaitForScore()
    {
        for (float end = Time.time + 4.5f; _core.Score == 0 && Time.time < end;) yield return null;
        Assert.Greater(_core.Score, 0);
    }

    private IEnumerator PlayWithEnergy(float seconds)
    {
        for (float end = Time.time + seconds; Time.time < end;)
        {
            _core.CurrentEnergy = _core.MaxStorage;
            yield return null;
        }
    }

    private static PinballTarget CreateTarget(Vector2 position)
    {
        return Create("Machines/PinballTarget", position).GetComponent<PinballTarget>();
    }

    private static void AssertAt(Vector2 expected, PinballTarget target)
    {
        Assert.Less(Vector2.Distance(expected, target.transform.position), 0.05f);
    }

    private static BallEntity FindJackpot()
    {
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return ball;
        }
        return null;
    }

    private IEnumerator CreateCore()
    {
        Create("Managers/Energy&Tick");
        _core = Create("Machines/PinballCoreMachine").GetComponent<PinballCore>();
        _core.CurrentEnergy = _core.MaxStorage;
        yield return null;
    }
}
