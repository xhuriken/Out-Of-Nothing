using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The press: three red balls in, one brown ball out. A mix gives a BallShit.
/// </summary>
public class PressTests : BallPlayModeTests
{
    private PressMachine _press;

    [UnityTest]
    public IEnumerator ThreeRedBalls_GiveABrownBall()
    {
        yield return CreatePress();
        yield return Feed(2);
        yield return Play(1f);
        Assert.AreEqual(2, _press.StoredBalls);
        Assert.AreEqual(0, CountBalls("BrownBall"), "waits for the third one");

        yield return Feed(1);
        yield return WaitForBrownBall();
        Assert.AreEqual(0, _press.StoredBalls);
        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(1, CountBalls("BrownBall"));
        Assert.AreEqual(0f, _press.CurrentEnergy);

        BallEntity brown = Object.FindAnyObjectByType<BallEntity>();
        Assert.IsFalse(brown.IsProcessing);
        Assert.Less(Vector3.Distance(Vector3.one, brown.transform.localScale), 0.01f);
        Assert.Greater(brown.transform.position.magnitude, 2f, "out of the jaws");
    }

    /// <summary>
    /// The zone is 35.5 by 20, and the press is right next to the wall behind its exit: the ball crosses the whole zone.
    /// </summary>
    [UnityTest]
    public IEnumerator BrownBall_LeavesByTheExit_AndFallsToTheWallInFrontOfIt([Values(0, 1, 2, 3)] int side)
    {
        Vector2 direction = new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down }[side];
        yield return CreatePress(new Vector2(direction.x * -12f, direction.y * -6f), side * 90f);
        _press.StoredBalls = 3;
        yield return WaitForBrownBall();

        Transform brown = Object.FindAnyObjectByType<BallEntity>().transform;
        Vector2 travel = brown.position - _press.transform.position;
        Assert.Greater(Vector2.Dot(travel, direction), 1.5f);
        Assert.Less(Mathf.Abs(Vector2.Dot(travel, Vector2.Perpendicular(direction))), 0.3f);

        float closest = float.MaxValue;
        float timeout = Time.time + 3f;
        while (Time.time < timeout)
        {
            closest = Mathf.Min(closest, GameZone.Instance.GetDistance(brown.position, direction));
            yield return null;
        }
        Assert.Less(closest, 1f, "it must reach the wall in front of the exit");
    }

    /// <summary>
    /// The machine used to measure its reach from its lower block: a generator above it was out of range.
    /// </summary>
    [UnityTest]
    public IEnumerator Generator_FeedsIt_FromEverySide([Values(0, 1, 2, 3)] int side)
    {
        yield return CreatePress();
        _press.CurrentEnergy = 0f;
        Create("Machines/GeneratorMachine", new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down }[side] * 4.5f);
        yield return Play(2f);
        Assert.Greater(_press.CurrentEnergy, 0f);
    }

    [UnityTest]
    public IEnumerator WithoutEnergy_TheCoreWaits_AndNoOtherBallEnters()
    {
        yield return CreatePress();
        _press.CurrentEnergy = 0f;
        yield return Feed(3);
        BallEntity extra = Spawn("RedBallSO", _press.CapturePosition + Vector3.left * 1.2f);
        yield return Play(2f);

        Assert.AreEqual(3, _press.StoredBalls);
        Assert.AreEqual(0, CountBalls("BrownBall"));
        Assert.IsFalse(extra.IsProcessing);
    }

    [UnityTest]
    public IEnumerator AMix_GivesABallShit_ThenTheNextBallIsBrown()
    {
        yield return CreatePress();
        yield return Feed(2);
        yield return Feed(1, "BlueBallSO");
        Assert.IsTrue(_press.IsSpoiled);
        yield return Play(2.5f);
        Assert.AreEqual(1, CountBalls("BallShit"));
        Assert.AreEqual(0, CountBalls("BrownBall"));
        Assert.IsFalse(_press.IsSpoiled);

        _press.CurrentEnergy = _press.ConsumptionPerAction;
        yield return Feed(3);
        yield return Play(2.5f);
        Assert.AreEqual(1, CountBalls("BrownBall"));
        Assert.AreEqual(0, _press.StoredBalls, "the BallShit does not go back in");
    }

    [UnityTest]
    public IEnumerator Cables_RareBalls_AndBallShits_DoNotEnter([Values("YellowBallSO", "BrownBallSO", "BlackBallSO", "BallShitSO")] string data)
    {
        yield return CreatePress();
        BallEntity ball = Spawn(data, _press.CapturePosition);
        yield return Play(0.1f);
        Assert.IsFalse(ball.IsProcessing);
        Assert.AreEqual(0, _press.StoredBalls);
    }

    [UnityTest]
    public IEnumerator Shockwave_PushesBalls_ButNotCables()
    {
        yield return CreatePress();
        _press.StoredBalls = 3;
        BallEntity red = Spawn("RedBallSO", _press.CapturePosition + Vector3.left * 1.8f);
        BallEntity cable = Spawn("YellowBallSO", _press.CapturePosition + Vector3.right * 2.1f + Vector3.up * 1.2f); // Out of reach of the open jaws
        Vector3 redStart = red.transform.position;
        Vector3 cableStart = cable.transform.position;
        while (_press.StoredBalls > 0) yield return null;
        yield return Play(0.15f);

        Assert.Less(red.transform.position.x, redStart.x - 0.1f);
        Assert.AreEqual(0f, Vector3.Distance(cableStart, cable.transform.position), 0.01f);
    }

    [UnityTest]
    public IEnumerator Saved_KeepsTheCrushedBalls()
    {
        yield return CreatePress();
        _press.StoredBalls = 2;
        MachineSaveData saved = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture())).machines[0];
        Assert.AreEqual(2, saved.storedBalls);
    }

    [UnityTest]
    public IEnumerator Recipe_GivesTheMachine()
    {
        yield return null;
        CraftRecipeSO recipe = AssetDatabase.LoadAssetAtPath<CraftRecipeSO>("Assets/_Project/Scripts/Data/CraftData/Press.asset");
        Assert.IsNotNull(recipe.resultPrefab.GetComponent<PressMachine>());
    }

    private IEnumerator CreatePress(Vector2 position = default, float angle = 0f)
    {
        Create("Managers/Energy&Tick");
        Create("Main/ZONE"); // The brown ball looks for its nearest wall
        _press = Create("Machines/PressMachine", position).GetComponent<PressMachine>();
        _press.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        _press.CurrentEnergy = _press.ConsumptionPerAction;
        yield return null;
    }

    /// <summary>
    /// Waits until the brown ball leaves the press. Later, it bounces on the walls and can be anywhere.
    /// </summary>
    private IEnumerator WaitForBrownBall()
    {
        float timeout = Time.time + 6f;
        while (Time.time < timeout)
        {
            if (CountBalls("BrownBall") == 1)
            {
                Transform brown = Object.FindAnyObjectByType<BallEntity>().transform;
                if (Vector2.Distance(brown.position, _press.transform.position) > 2f) yield break;
            }
            yield return null;
        }
        Assert.Fail("no brown ball left the press");
    }

    /// <summary>
    /// Puts balls between the jaws, one after the other.
    /// </summary>
    private IEnumerator Feed(int count, string data = "RedBallSO")
    {
        int target = _press.StoredBalls + count;
        while (_press.StoredBalls < target)
        {
            int stored = _press.StoredBalls;
            Spawn(data, _press.CapturePosition);
            float timeout = Time.time + 2f;
            while (_press.StoredBalls == stored && Time.time < timeout) yield return null;
            Assert.AreEqual(stored + 1, _press.StoredBalls);
        }
    }
}
