using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks who owns the balls at each step of a craft: selection, running craft and failure. A ball of a craft does not move by itself.
/// Uses the Bumper recipe, made of three balls of the same kind.
/// </summary>
public class CraftRunTests : InputPlayModeBench
{
    private const float LongerThanACraft = 0.8f;

    private CraftingManager _crafting;
    private BallDataSO _ballData;

    /// <summary>
    /// Creates the crafting system and a line of balls, far enough to click them one by one.
    /// </summary>
    private List<BallEntity> CreateBalls(int count)
    {
        _crafting = Spawn<CraftingManager>("Prefabs/Managers/CraftingManager.prefab");
        _ballData = Load<CraftRecipeSO>("Scripts/Data/CraftData/Bumper.asset").requirements[0].ballData;

        List<BallEntity> balls = new List<BallEntity>();
        for (int i = 0; i < count; i++)
        {
            balls.Add(BallPoolManager.Instance.SpawnBall(_ballData, new Vector2(i * 1.5f - count, 0f)));
        }
        return balls;
    }

    private IEnumerator PressCraftKey()
    {
        yield return HoldKey(Key.Space);
        yield return HoldKey();
    }

    /// <summary>
    /// Presses the craft key and clicks balls. The key is pressed again to craft.
    /// </summary>
    private IEnumerator Select(IEnumerable<BallEntity> balls)
    {
        yield return PressCraftKey();
        Assert.That(_crafting.IsCrafting, Is.True);
        foreach (BallEntity ball in balls)
        {
            yield return SetMouse(ball.transform.position, MouseButton.Left);
            yield return SetMouse(ball.transform.position);
            Assert.That(_crafting.IsBallSelected(ball), Is.True);
            Assert.That(ball.IsProcessing, Is.True);
        }
    }

    private static int CountResults()
    {
        return Object.FindObjectsByType<BumperMachine>(FindObjectsSortMode.None).Length;
    }

    private static void AssertIsFree(BallEntity ball)
    {
        Assert.That(ball.gameObject.activeInHierarchy, Is.True);
        Assert.That(ball.IsProcessing, Is.False);
        Assert.That(ball.transform.localScale.x, Is.EqualTo(1f).Within(0.2f));
        Assert.That(ball.Rb.bodyType, Is.EqualTo(RigidbodyType2D.Dynamic));
        Assert.That(ball.GetComponent<HeldObjectWatcher>(), Is.Null);
    }

    [UnityTest]
    public IEnumerator CraftConsumesItsBallsAndMakesOneResult()
    {
        List<BallEntity> balls = CreateBalls(3);
        yield return Select(balls);
        yield return Wait(0.6f);
        yield return PressCraftKey();
        yield return Wait(LongerThanACraft);

        Assert.That(CountResults(), Is.EqualTo(1));
        Assert.That(balls, Has.All.Matches<BallEntity>(ball => !ball.gameObject.activeInHierarchy && !ball.IsProcessing));
    }

    /// <summary>
    /// Each ball is selected in the middle of what it does best: clicked just before, and thrown.
    /// </summary>
    [UnityTest]
    public IEnumerator EveryBallStaysStillOnceSelected_AndStartsFromRestOnceFree()
    {
        CreateBalls(0);
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab");
        yield return null;

        // The black ball first: it would eat the others. The green one has time to open its circle
        string[] types = { "BlackBallSO", "GreenBallSO", "OrangeBallSO", "PurpleBallSO", "BlueBallSO", "YellowBallSO", "WhiteBallSo", "RedBallSO", "FireBallSO", "BallShitSO", "BrownBallSO" };
        yield return PressCraftKey();
        List<BallEntity> balls = new List<BallEntity>();
        for (int i = 0; i < types.Length; i++)
        {
            Vector2 place = new Vector2(i % 4 * 1.6f - 2.4f, 1.6f - i / 4 * 1.6f);
            BallEntity ball = BallPoolManager.Instance.SpawnBall(Load<BallDataSO>($"Scripts/Entities/Balls/SO_Datas/{types[i]}.asset"), place);
            if (types[i] == "GreenBallSO") yield return Wait(0.3f);
            ball.Rb.linearVelocity = new Vector2(1f, 1.5f);
            if (types[i] != "BallShitSO") ball.ReceiveClick(); // It would end its life
            yield return Wait(0.1f);
            yield return SetMouse(ball.transform.position, MouseButton.Left);
            yield return SetMouse(ball.transform.position);
            Assert.That(_crafting.IsBallSelected(ball), Is.True, types[i]);
            balls.Add(ball);
        }

        // Longer than an ignition, the delay of a purple ball and the pause of a blue one
        yield return Wait(0.3f);
        Vector2[] places = balls.Select(ball => ball.Rb.position).ToArray();
        yield return Wait(3f);
        for (int i = 0; i < types.Length; i++)
        {
            Assert.That(_crafting.IsBallSelected(balls[i]), Is.True, types[i]);
            Assert.That(Vector2.Distance(places[i], balls[i].Rb.position), Is.LessThan(0.001f), types[i]);
            AssertLooksNormal(balls[i], types[i]);
        }

        // Eleven kinds match no recipe
        yield return PressCraftKey();
        while (balls[0].IsProcessing) yield return null;
        yield return Wait(0.1f);
        for (int i = 0; i < types.Length; i++)
        {
            Assert.That(Vector2.Distance(places[i], balls[i].Rb.position), Is.LessThan(0.5f), types[i]);
            AssertLooksNormal(balls[i], types[i]);
            AssertIsFree(balls[i]);
        }
        Assert.That(balls[2].Behavior.GetMaxSpeed(1f), Is.EqualTo(1f), "the rocket does not start again");
        yield return Wait(1.2f);
        Assert.That(balls[3].IsProcessing, Is.False, "the purple ball does not go on with its trip");
    }

    private static void AssertLooksNormal(BallEntity ball, string type)
    {
        Assert.That(ball.transform.localScale.x, Is.EqualTo(1f).Within(0.001f), type);
        Assert.That(ball.transform.rotation, Is.EqualTo(Quaternion.identity), type);
        Assert.That(ball.Renderer.transform.localPosition.magnitude, Is.LessThan(0.001f), type);
    }

    [UnityTest]
    public IEnumerator ABallCaughtWhileItSplits_IsWholeAndStill()
    {
        BallEntity parent = CreateBalls(1)[0];
        for (int i = 0; i < _ballData.clicksRequiredForDuplication; i++)
        {
            yield return Wait(_ballData.clickCooldown + 0.02f);
            parent.ReceiveClick();
        }
        Assert.That(parent.IsDuplicating, Is.True);
        while (parent.IsProcessing) yield return null; // Then the two balls fly apart
        yield return Select(new[] { parent });
        Vector2 place = parent.Rb.position;
        yield return Wait(1f);

        Assert.That(parent.IsDuplicating, Is.False);
        Assert.That(Vector2.Distance(place, parent.Rb.position), Is.LessThan(0.001f));
        AssertLooksNormal(parent, "parent");
    }

    [UnityTest]
    public IEnumerator AddingOrRemovingABall_DoesNotPushTheOthers()
    {
        List<BallEntity> balls = CreateBalls(4);
        yield return Select(balls.GetRange(0, 3));
        yield return Wait(0.6f);
        Assert.That(Vector2.Distance(balls[0].Rb.position, new Vector2(-4f, 0f)), Is.GreaterThan(0.1f), "three balls match: they turn");

        yield return SetMouse(balls[3].transform.position, MouseButton.Left);
        yield return SetMouse(balls[3].transform.position);
        yield return null;
        Vector2[] places = balls.Select(ball => ball.Rb.position).ToArray();
        yield return Wait(1f);
        for (int i = 0; i < balls.Count; i++)
        {
            Assert.That(_crafting.IsBallSelected(balls[i]), Is.True);
            Assert.That(Vector2.Distance(places[i], balls[i].Rb.position), Is.LessThan(0.001f));
        }

        // The fourth one leaves again: it stays there, and the three others still match
        _crafting.DeselectBall(balls[3]);
        yield return Wait(0.6f);
        AssertIsFree(balls[3]);
        Assert.That(Vector2.Distance(places[3], balls[3].Rb.position), Is.LessThan(0.5f));
        yield return PressCraftKey();
        yield return Wait(LongerThanACraft);
        Assert.That(CountResults(), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator ASelectedBallStaysWhereTheHandDropsIt_EvenNearTheBlackHole()
    {
        // Close enough to be attracted
        BlackHole hole = Spawn<BlackHole>("Prefabs/Machines/BlackHole.prefab", new Vector2(6f, 0f));
        yield return Wait(0.5f);
        BallEntity ball = CreateBalls(1)[0];
        yield return Select(new[] { ball });

        Vector2 start = ball.transform.position;
        Vector2 end = new Vector2(6f - hole.GRadius - 1f, 0f);
        for (int i = 0; i <= 30; i++) yield return SetMouse(Vector2.Lerp(start, end, i / 30f), MouseButton.Right);
        Assert.That(ball.IsBeingDragged, Is.True);
        yield return Wait(0.2f);
        yield return SetMouse(end);
        Vector2 place = ball.Rb.position;
        Assert.That(Vector2.Distance(end, place), Is.LessThan(0.2f));
        yield return Wait(1f);

        Assert.That(_crafting.IsBallSelected(ball), Is.True);
        Assert.That(Vector2.Distance(place, ball.Rb.position), Is.LessThan(0.001f));

        // Free again, it falls into the hole like any other ball
        yield return PressCraftKey();
        yield return Wait(1f);
        Assert.That(ball.Rb.position.x, Is.GreaterThan(place.x + 0.1f));
    }

    [UnityTest]
    public IEnumerator TheFirstBallIsNotAnIngredient()
    {
        CreateBalls(0);
        BallEntity first = Spawn<BallEntity>("Prefabs/Balls/FirstBall.prefab");
        yield return PressCraftKey();
        yield return SetMouse(first.transform.position, MouseButton.Left);
        yield return SetMouse(first.transform.position);

        Assert.That(_crafting.IsBallSelected(first), Is.False);
        Assert.That(first.IsProcessing, Is.False);
    }

    [UnityTest]
    public IEnumerator PistonIsCraftable()
    {
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab");
        List<BallEntity> balls = CreateBalls(0);

        // The brown balls come first: they are selected before the wall pulls them away
        List<CraftRecipeSO.BallRequirement> requirements = Load<CraftRecipeSO>("Scripts/Data/CraftData/Piston.asset").requirements;
        foreach (CraftRecipeSO.BallRequirement requirement in Enumerable.Reverse(requirements))
        {
            for (int i = 0; i < requirement.count; i++)
            {
                balls.Add(BallPoolManager.Instance.SpawnBall(requirement.ballData, new Vector2(balls.Count * 1.5f - 4f, 0f)));
            }
        }
        yield return Select(balls);
        yield return Wait(0.6f);
        yield return PressCraftKey();
        yield return Wait(LongerThanACraft);

        PistonMachine piston = Object.FindAnyObjectByType<PistonMachine>();
        Assert.That(piston, Is.Not.Null);
        Assert.That(piston.CurrentEnergy, Is.EqualTo(0f));
    }

    [UnityTest]
    public IEnumerator ABallThatLeavesDuringTheCraftCancelsItAndFreesTheOthers()
    {
        List<BallEntity> balls = CreateBalls(3);
        yield return Select(balls);
        yield return PressCraftKey();
        yield return Wait(0.2f);

        // The pool gives back the same ball at once, for something else
        BallPoolManager.Instance.ReleaseBall(balls[1]);
        BallEntity reused = BallPoolManager.Instance.SpawnBall(_ballData, new Vector2(0f, 6f));
        Assert.That(reused, Is.SameAs(balls[1]));
        yield return Wait(LongerThanACraft);

        Assert.That(CountResults(), Is.EqualTo(0));
        foreach (BallEntity ball in balls)
        {
            AssertIsFree(ball);
        }
    }

    [UnityTest]
    public IEnumerator SelectingAgainDuringACraftKeepsTheTwoSetsApart()
    {
        List<BallEntity> balls = CreateBalls(5);
        yield return Select(balls.GetRange(0, 3));
        yield return PressCraftKey();
        yield return Wait(0.1f);

        yield return Select(balls.GetRange(3, 2));
        yield return Wait(LongerThanACraft);

        Assert.That(CountResults(), Is.EqualTo(1));
        Assert.That(balls.GetRange(0, 3), Has.All.Matches<BallEntity>(ball => !ball.gameObject.activeInHierarchy));
        foreach (BallEntity ball in balls.GetRange(3, 2))
        {
            Assert.That(ball.gameObject.activeInHierarchy, Is.True);
            Assert.That(_crafting.IsBallSelected(ball), Is.True);
        }

        // Two balls match no recipe: the craft fails and frees them
        yield return PressCraftKey();
        yield return Wait(LongerThanACraft);
        Assert.That(CountResults(), Is.EqualTo(1));
        AssertIsFree(balls[3]);
        AssertIsFree(balls[4]);
    }

    [UnityTest]
    public IEnumerator ABallThatLeavesTheSelectionOrAFailedCraftIsForgotten()
    {
        List<BallEntity> balls = CreateBalls(5);
        yield return Select(balls);

        BallPoolManager.Instance.ReleaseBall(balls[0]);
        Assert.That(_crafting.IsBallSelected(balls[0]), Is.False);
        yield return null;

        // Four balls match no recipe. The next loss leaves three, which would match, but it is too late to craft.
        yield return PressCraftKey();
        BallPoolManager.Instance.ReleaseBall(balls[1]);
        yield return Wait(LongerThanACraft);

        Assert.That(CountResults(), Is.EqualTo(0));
        foreach (BallEntity ball in balls.GetRange(2, 3))
        {
            Assert.That(_crafting.IsBallSelected(ball), Is.False);
            AssertIsFree(ball);
        }
    }

    [UnityTest]
    public IEnumerator DisablingTheCraftingSystemFreesEveryBall()
    {
        List<BallEntity> balls = CreateBalls(5);
        yield return Select(balls.GetRange(0, 3));
        yield return PressCraftKey();
        yield return Wait(0.1f);
        yield return Select(balls.GetRange(3, 2));

        _crafting.gameObject.SetActive(false);
        yield return Wait(LongerThanACraft);

        Assert.That(CountResults(), Is.EqualTo(0));
        foreach (BallEntity ball in balls)
        {
            AssertIsFree(ball);
        }
    }

    [UnityTest]
    public IEnumerator ABumperDoesNotTakeTheBallsOfACraft()
    {
        List<BallEntity> balls = CreateBalls(3);
        yield return Select(balls);
        BumperMachine bumper = Spawn<BumperMachine>("Prefabs/Machines/Bumper.prefab", balls[1].transform.position);
        yield return Wait(0.3f);
        Assert.That(balls, Has.All.Matches<BallEntity>(ball => ball.IsProcessing && _crafting.IsBallSelected(ball)));

        yield return PressCraftKey();
        yield return Wait(0.2f);
        Assert.That(balls, Has.All.Matches<BallEntity>(ball => ball.IsProcessing));

        Object.Destroy(bumper.gameObject);
        yield return Wait(LongerThanACraft);
        Assert.That(CountResults(), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator CraftTakesTheBallFromTheHand()
    {
        List<BallEntity> balls = CreateBalls(3);
        yield return Select(balls);
        yield return SetMouse(balls[0].transform.position, MouseButton.Right);
        Assert.That(balls[0].IsBeingDragged, Is.True);

        yield return PressCraftKey();
        Assert.That(balls[0].IsBeingDragged, Is.False);
        Assert.That(Input.CurrentDraggedObject, Is.Null);
        yield return Wait(LongerThanACraft);
        Assert.That(CountResults(), Is.EqualTo(1));
    }
}
