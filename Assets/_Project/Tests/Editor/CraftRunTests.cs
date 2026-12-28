using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks who owns the balls at each step of a craft: selection, running craft and failure.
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
