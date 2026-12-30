using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The wishes of Nothing: they follow what the black hole eats, and open the balls and the recipes.
/// </summary>
public class WishTests : BallPlayModeTests
{
    private WishManager _wishes;
    private BlackHole _hole;

    [Test]
    public void EveryRecipe_ComesOnce_WithBallsThePlayerKnows()
    {
        SerializedObject manager = new SerializedObject(FindInCanvas());
        var known = new HashSet<Object>(Read(manager, "_firstBalls"));
        var recipes = new List<Object>(Read(manager, "_firstRecipes"));
        foreach (WishSO wish in Read(manager, "_wishes").Cast<WishSO>())
        {
            if (wish.kind != WishKind.Dream) Assert.IsTrue(wish.balls.All(known.Contains), $"{wish.name} asks for an unknown ball");
            known.UnionWith(wish.newBalls);
            foreach (CraftRecipeSO recipe in wish.newRecipes)
            {
                Assert.IsTrue(recipe.requirements.All(need => known.Contains(need.ballData)), $"{recipe.name} needs an unknown ball");
                recipes.Add(recipe);
            }
        }

        SerializedProperty discoveries = manager.FindProperty("_discoveries");
        for (int i = 0; i < discoveries.arraySize; i++) recipes.Add(discoveries.GetArrayElementAtIndex(i).FindPropertyRelative("recipe").objectReferenceValue);
        SerializedObject crafting = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Managers/CraftingManager.prefab").GetComponentInChildren<CraftingManager>(true));
        CollectionAssert.AreEquivalent(Read(crafting, "_recipes").Where(recipe => recipe != null), recipes);
    }

    [UnityTest]
    public IEnumerator Quantity_OpensTheNextBall()
    {
        yield return StartWishes(0);
        Assert.IsFalse(WishManager.IsKnown(Data("BlueBallSO")));
        for (int i = 0; i < 30; i++) Feed("RedBallSO");
        Assert.IsNull(_wishes.Current);
        Assert.IsTrue(WishManager.IsKnown(Data("BlueBallSO")));
    }

    [UnityTest]
    public IEnumerator Dream_IgnoresTheOtherBalls()
    {
        yield return StartWishes(2);
        CraftRecipeSO generator = AssetDatabase.LoadAssetAtPath<CraftRecipeSO>("Assets/_Project/Scripts/Data/CraftData/Generator.asset");
        Feed("RedBallSO");
        Assert.AreEqual(0, _wishes.Progress);
        Assert.IsFalse(WishManager.IsOpen(generator));
        Feed("YellowBallSO");
        Assert.IsTrue(WishManager.IsOpen(generator));
    }

    [UnityTest]
    public IEnumerator Pace_CountsOneBallPerMeasure_AndLosesOneWhenMissed()
    {
        yield return StartWishes(3);
        yield return WaitForMeasure();
        Feed("RedBallSO");
        Assert.AreEqual(1, _wishes.Progress);
        yield return WaitForMeasure();
        Feed("RedBallSO");
        Assert.AreEqual(2, _wishes.Progress);
        yield return WaitForMeasure();
        yield return WaitForMeasure();
        Assert.AreEqual(1, _wishes.Progress);
    }

    [UnityTest]
    public IEnumerator Order_OnlyTakesTheNextBall()
    {
        yield return StartWishes(4);
        Feed("RedBallSO");
        Feed("RedBallSO");
        Assert.AreEqual(1, _wishes.Progress);
        Feed("BlueBallSO");
        Assert.AreEqual(2, _wishes.Progress);
    }

    [UnityTest]
    public IEnumerator Feast_MustFitInOneMeasure()
    {
        yield return StartWishes(6);
        yield return WaitForMeasure();
        for (int i = 0; i < 10; i++) Feed("GreenBallSO");
        Assert.AreEqual(0.4f, _wishes.Fill, 0.001f);
        yield return WaitForMeasure();
        Assert.AreEqual(0f, _wishes.Fill);
        for (int i = 0; i < 25; i++) Feed("GreenBallSO");
        Assert.IsNull(_wishes.Current);
    }

    [UnityTest]
    public IEnumerator Save_KeepsTheWish_AndAnOldOneOpensEverything()
    {
        yield return StartWishes(0);
        for (int i = 0; i < 5; i++) Feed("RedBallSO");
        SaveData data = new SaveData();
        _wishes.Capture(data);
        data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
        _wishes.Restore(data);
        yield return Play(7f);
        Assert.AreEqual(5, _wishes.Progress);
        Assert.IsFalse(WishManager.IsKnown(Data("BlueBallSO")));

        _wishes.Restore(JsonUtility.FromJson<SaveData>("{}"));
        Assert.IsTrue(WishManager.IsKnown(Data("FireBallSO")));
        Assert.IsTrue(WishManager.IsKnown(Data("BlackBallSO")));
    }

    /// <summary>
    /// Starts the story with some wishes already done, and waits for the next one.
    /// </summary>
    private IEnumerator StartWishes(int done)
    {
        LogAssert.ignoreFailingMessages = true; // There is no panel for the lines
        Create("Managers/Energy&Tick");
        new GameObject("Monologue").AddComponent<MonologueManager>().RestoreState(null, true);
        _hole = Create("Machines/BlackHole", new Vector2(50f, 50f)).GetComponent<BlackHole>();
        _wishes = Object.Instantiate(FindInCanvas().gameObject).GetComponent<WishManager>();
        yield return null;
        _wishes.Restore(new SaveData { wish = done });
        yield return Play(6.5f);
        Assert.IsNotNull(_wishes.Current);
    }

    private void Feed(string ball) => _hole.ConsumeEntity(Spawn(ball, new Vector2(-50f, 0f)).gameObject);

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
