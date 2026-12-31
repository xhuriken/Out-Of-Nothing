using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The wishes of Nothing: they follow what the black hole eats, open the slots of the shop and fill the journal.
/// </summary>
public class WishTests : BallPlayModeTests
{
    // Places in the journey
    private const int Reds = 0;
    private const int Light = 2;
    private const int RedPace = 3;
    private const int RedBlue = 4;
    private const int Feast = 6;

    private WishManager _wishes;
    private BlackHole _hole;

    /// <summary>
    /// Every craft of the game has its place, and a wish never asks for something out of reach.
    /// </summary>
    [Test]
    public void Journey_IsComplete_AndAlwaysPossible()
    {
        SerializedObject manager = new SerializedObject(FindInCanvas());
        SerializedProperty found = manager.FindProperty("_discoveries");
        var balls = new HashSet<Object>(Read(manager, "_firstBalls"));
        var recipes = new List<Object>(Read(manager, "_firstRecipes"));
        foreach (WishSO wish in Read(manager, "_wishes").Cast<WishSO>())
        {
            Assert.IsNotNull(wish, "The journey is not in the canvas: run Tools > Out Of Nothing > Apply The Wish Journey");
            if (wish.kind == WishKind.Feast) Assert.Greater(wish.points, 0d, wish.name);
            else Assert.IsNotEmpty(wish.balls, wish.name);

            // The player makes the ball of a dream
            if (wish.kind == WishKind.Dream) balls.UnionWith(wish.balls);
            Assert.IsTrue(wish.balls.All(balls.Contains), $"{wish.name} asks for a ball that the player cannot have");
            Assert.IsNotEmpty(wish.ask, wish.name);
            Assert.IsNotEmpty(wish.again, wish.name);

            balls.UnionWith(wish.newBalls);
            foreach (CraftRecipeSO recipe in wish.newRecipes)
            {
                Assert.IsNotNull(recipe, $"{wish.name} has a lost recipe");
                Assert.IsTrue(recipe.requirements.All(need => balls.Contains(need.ballData)), $"{recipe.name} needs a ball that the player cannot have");
                recipes.Add(recipe);
            }
        }

        for (int i = 0; i < found.arraySize; i++) recipes.Add(found.GetArrayElementAtIndex(i).FindPropertyRelative("recipe").objectReferenceValue);
        SerializedObject crafting = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Managers/CraftingManager.prefab").GetComponentInChildren<CraftingManager>(true));
        CollectionAssert.AreEquivalent(Read(crafting, "_recipes"), recipes);
    }

    [Test]
    public void Shop_HasOneSlotPerBall_InTheOrderOfTheWishes()
    {
        IEnumerable<BallDataSO> given = Read(new SerializedObject(FindInCanvas()), "_wishes").Cast<WishSO>().SelectMany(wish => wish.newBalls);
        BallShop[] slots = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Machines/Shop.prefab").GetComponentsInChildren<BallShop>(true);
        CollectionAssert.AreEqual(given.Prepend(Data("RedBallSO")).Append(Data("BlackBallSO")), slots.Select(slot => slot.identity.BallData));
    }

    [UnityTest]
    public IEnumerator Quantity_OpensTheNextSlot_AndTheJournalWaitsForTheBall()
    {
        yield return StartWishes(Reds);
        BallDataSO blue = Data("BlueBallSO");
        for (int i = 0; i < 29; i++) Feed("RedBallSO");
        Assert.IsFalse(WishManager.IsSold(blue));
        Feed("RedBallSO");
        Assert.IsNull(_wishes.Current);
        Assert.IsTrue(WishManager.IsSold(blue));
        Assert.IsFalse(WishManager.IsKnown(blue));

        Spawn("BlueBallSO");
        Assert.IsTrue(WishManager.IsKnown(blue));
    }

    /// <summary>
    /// A machine shows once its wish is done and all its balls are known. The ball alone does not open anything.
    /// </summary>
    [UnityTest]
    public IEnumerator Dream_WaitsForItsBall_AndShowsTheMachines()
    {
        yield return StartWishes(Light);
        ItemData generator = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Scripts/Data/ItemData/Machines/GeneratorMachine.asset");
        Spawn("BlueBallSO");
        Feed("RedBallSO");
        Assert.AreEqual(Light, Capture().wish);
        Spawn("YellowBallSO");
        Assert.IsTrue(WishManager.IsKnown(Data("YellowBallSO")));
        Assert.IsFalse(WishManager.IsKnown(generator));
        Feed("YellowBallSO");
        Assert.IsTrue(WishManager.IsKnown(generator));
    }

    [UnityTest]
    public IEnumerator Pace_CountsOneBallPerMeasure_AndLosesOneWhenMissed()
    {
        yield return StartWishes(RedPace);
        yield return WaitForMeasure();
        Feed("RedBallSO");
        Assert.AreEqual(1, _wishes.Progress);

        // The next ones are for the next measure, and only for it
        Feed("RedBallSO");
        Feed("RedBallSO");
        Assert.AreEqual(1, _wishes.Progress);
        yield return WaitForMeasure();
        Assert.AreEqual(2, _wishes.Progress);
        yield return WaitForMeasure();
        Assert.AreEqual(2, _wishes.Progress);
        yield return WaitForMeasure();
        Assert.AreEqual(1, _wishes.Progress);
    }

    /// <summary>
    /// A loaded wish comes in the middle of a measure: this one cannot be missed, the next one can.
    /// </summary>
    [UnityTest]
    public IEnumerator Pace_ForgivesTheMeasureThatHadAlreadyBegun()
    {
        yield return StartWishes(RedPace);
        _wishes.Restore(new SaveData { wish = RedPace, wishProgress = 3 });
        while (_wishes.Current == null) yield return null;
        yield return WaitForMeasure();
        Assert.AreEqual(3, _wishes.Progress);
        yield return WaitForMeasure();
        Assert.AreEqual(2, _wishes.Progress);
    }

    [UnityTest]
    public IEnumerator Order_OnlyTakesTheNextBall_AndLosesNothing()
    {
        yield return StartWishes(RedBlue);
        Feed("RedBallSO");
        Feed("RedBallSO");
        Assert.AreEqual(Time.time, _wishes.RefusalTime);
        Assert.AreEqual(1, _wishes.Progress);
        for (int i = 0; i < 3; i++)
        {
            Feed("BlueBallSO");
            Feed("RedBallSO");
        }
        Feed("BlueBallSO");
        Assert.IsNull(_wishes.Current);
    }

    /// <summary>
    /// The bonus of a quasar counts too.
    /// </summary>
    [UnityTest]
    public IEnumerator Feast_MustFitInOneMeasure()
    {
        yield return StartWishes(Feast);
        double points = _wishes.Current.points;
        yield return WaitForMeasure();
        double given = _hole.ConsumeEntity(Spawn("RedBallSO", new Vector2(-50f, 0f)).gameObject, points * 0.6);
        Assert.AreEqual(points * 0.6, given, 0.001);
        Assert.AreEqual(0.6f, _wishes.Fill, 0.001f);
        yield return WaitForMeasure();
        Assert.AreEqual(0f, _wishes.Fill);
        _hole.ConsumeEntity(Spawn("RedBallSO", new Vector2(-50f, 0f)).gameObject, points);
        Assert.IsNull(_wishes.Current);
    }

    [UnityTest]
    public IEnumerator Save_KeepsTheWish_AndWhatThePlayerKnows()
    {
        yield return StartWishes(Reds);
        ItemData piston = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Scripts/Data/ItemData/Machines/Piston Machine.asset");
        for (int i = 0; i < 5; i++) Feed("RedBallSO");
        Assert.IsFalse(WishManager.IsKnown(piston));

        // Crafted before its time
        SaveData data = Capture();
        data.knownItems.Add(piston.previewPrefab.name);
        _wishes.Restore(data);
        yield return Play(6.5f);
        Assert.AreEqual(5, _wishes.Progress);
        Assert.IsTrue(WishManager.IsKnown(piston));
        Assert.IsFalse(WishManager.IsSold(Data("BlueBallSO")));
    }

    /// <summary>
    /// A game from before the wishes had everything: it keeps it, even once saved again, and starts the first wish.
    /// </summary>
    [UnityTest]
    public IEnumerator OldSave_KeepsEverythingOpen_AndStartsTheFirstWish()
    {
        yield return StartWishes(Feast);
        _wishes.Restore(JsonUtility.FromJson<SaveData>("{}"));
        _wishes.Restore(Capture());
        Assert.IsTrue(WishManager.IsSold(Data("BlackBallSO")));
        Assert.IsTrue(WishManager.IsKnown(Data("FireBallSO")));
        Assert.AreEqual(0, Capture().wish);
        yield return Play(6.5f);
        Assert.IsNotNull(_wishes.Current);
    }

    /// <summary>
    /// Nothing is sated after the last wish.
    /// </summary>
    [UnityTest]
    public IEnumerator LastWish_IsTheEnd()
    {
        yield return StartWishes(Feast);
        _wishes.Restore(new SaveData { wish = int.MaxValue });
        yield return Play(6.5f);
        Assert.IsNull(_wishes.Current);
        Assert.IsTrue(WishManager.IsSold(Data("PurpleBallSO")));
    }

    /// <summary>
    /// Starts the story with some wishes already done, and waits for the next one.
    /// </summary>
    private IEnumerator StartWishes(int done)
    {
        Create("Managers/Energy&Tick");
        Create("Managers/CraftingManager");
        _hole = Create("Machines/BlackHole", new Vector2(50f, 50f)).GetComponent<BlackHole>();
        Create("Machines/Shop", new Vector2(-50f, 50f));
        _wishes = CreateCanvasWithVoice().GetComponentInChildren<WishManager>();
        yield return null;
        _wishes.Restore(new SaveData { wish = done });
        yield return Play(6.5f);
        Assert.IsNotNull(_wishes.Current);
    }

    private void Feed(string ball) => _hole.ConsumeEntity(Spawn(ball, new Vector2(-50f, 0f)).gameObject);

    /// <summary>
    /// What a save on the disk would hold.
    /// </summary>
    private SaveData Capture()
    {
        SaveData data = new SaveData();
        _wishes.Capture(data);
        return JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
    }

    private static IEnumerator WaitForMeasure()
    {
        float last = WishManager.MeasureProgress;
        while (WishManager.MeasureProgress >= last)
        {
            last = WishManager.MeasureProgress;
            yield return null;
        }
        yield return null;
    }

    private static WishManager FindInCanvas() => AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Canvas.prefab").GetComponentInChildren<WishManager>(true);

    private static BallDataSO Data(string name) => AssetDatabase.LoadAssetAtPath<BallDataSO>($"Assets/_Project/Scripts/Entities/Balls/SO_Datas/{name}.asset");

    private static IEnumerable<Object> Read(SerializedObject target, string list)
    {
        SerializedProperty property = target.FindProperty(list);
        for (int i = 0; i < property.arraySize; i++) yield return property.GetArrayElementAtIndex(i).objectReferenceValue;
    }
}
