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
    private const int Blues = 1;
    private const int Light = 2;
    private const int RedPace = 3;
    private const int RedBlue = 8;
    private const int Feast = 13;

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
            Assert.IsTrue(wish.needs.All(recipes.Contains), $"{wish.name} waits for a machine that no wish gave yet");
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

    [Test]
    public void Journal_FollowsTheOrderOfTheWishes()
    {
        JournalManager journal = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Canvas.prefab").GetComponentInChildren<JournalManager>(true);
        string[] order =
        {
            "FirstBall", "RedBall", "BlueBall", "BrownBall", "YellowBall", "WhiteBall", "GreenBall", "OrangeBall", "PurpleBall", "BallShit", "BlackBall", "FireBall", "NightmareBall",
            "BlackHole", "Shop", "Bumper", "PistonMachine", "GeneratorMachine", "RedMaterialisorMachine", "BlueMachine", "PressMachine", "MultiSelectorMachine", "ClickMachine",
            "SmallBatteryMachine", "CentrifugeMachine", "DoubleGeneratorMachine", "MediumBatteryMachine", "AcceleratorMachine", "PinballCoreMachine", "PinballTarget", "BeaconMachine",
            "QuadGeneratorMachine", "MirrorMachine", "DefibrillatorMachine", "PenMachine", "BlueprintMachine", "FusionMachine", "LargeBatteryMachine", "LaserMachine", "SunMachine"
        };
        CollectionAssert.AreEqual(order, journal.Items.Select(item => item.previewPrefab.name), "Run Tools > Out Of Nothing > Apply The Wish Journey");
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

    /// <summary>
    /// The case of the bug: Nothing asked for a yellow ball, and the journal said nothing of it, nor of the piston that makes it.
    /// </summary>
    [UnityTest]
    public IEnumerator Journal_ShowsWhatIsMissing_AsAHint()
    {
        ItemData piston = Item("Machines/Piston Machine");
        ItemData yellow = Item("Balls/Yellow Ball");
        ItemData brown = Item("Balls/BrownBall");
        yield return StartWishes(Blues);
        Assert.AreEqual(Knowledge.Hidden, WishManager.GetKnowledge(piston));
        Assert.AreEqual(Knowledge.Hidden, WishManager.GetKnowledge(brown));
        Assert.AreEqual(Knowledge.Hinted, WishManager.GetSlotKnowledge(Data("BrownBallSO")), "the reward of this wish");
        Assert.AreEqual(Knowledge.Hidden, WishManager.GetSlotKnowledge(Data("GreenBallSO")), "the reward of another wish");
        for (int i = 0; i < 8; i++) Feed("BlueBallSO");
        Assert.AreEqual(Knowledge.Known, WishManager.GetSlotKnowledge(Data("BrownBallSO")));
        Assert.AreEqual(Knowledge.Hinted, WishManager.GetKnowledge(brown));
        Assert.AreEqual(Knowledge.Hinted, WishManager.GetKnowledge(piston));
        Assert.AreEqual(Knowledge.Hidden, WishManager.GetKnowledge(yellow));

        // Nothing dreams of the yellow ball. It keeps its name for itself, even in a save
        SaveData data = Capture();
        data.hasWishBegun = true;
        _wishes.Restore(data);
        Assert.AreEqual(Knowledge.Hinted, WishManager.GetKnowledge(yellow));
        Assert.AreEqual("???", WishManager.GetTitle(yellow));
        Assert.AreEqual("Piston", WishManager.GetTitle(piston));
        Assert.IsNotEmpty(WishManager.GetHint(yellow));
        Assert.IsNotEmpty(WishManager.GetHint(piston));

        Spawn("BrownBallSO");
        Assert.AreEqual(Knowledge.Known, WishManager.GetKnowledge(piston));
        Spawn("YellowBallSO");
        Assert.AreEqual(Knowledge.Known, WishManager.GetKnowledge(yellow));
        Assert.AreEqual(yellow.itemName, WishManager.GetTitle(yellow));
        Assert.IsEmpty(WishManager.GetHint(yellow));
    }

    /// <summary>
    /// Each step is told once: the slot of a ball and its page do not come together. A save that loads tells nothing, but keeps what the player did not look at.
    /// </summary>
    [UnityTest]
    public IEnumerator News_AreToldOnce_AndWaitForThePlayer()
    {
        ItemData piston = Item("Machines/Piston Machine");
        ItemData brown = Item("Balls/BrownBall");
        var told = new List<string>();
        void Listen(News news) => told.Add($"{news.Item.previewPrefab.name} {news.Knowledge} {news.IsInShop}{(news.IsSilent ? " silent" : string.Empty)}");
        yield return StartWishes(Blues);
        Assert.IsFalse(WishManager.HasNews);
        WishManager.Learned += Listen;
        try
        {
            for (int i = 0; i < 8; i++) Feed("BlueBallSO");
            yield return Play(0.1f);
            CollectionAssert.AreEqual(new[] { "BlueBall Known False", "BrownBall Known True", "PistonMachine Hinted False silent" }, told, "the piston comes with the brown ball");

            told.Clear();
            Spawn("BrownBallSO");
            Spawn("BrownBallSO");
            yield return Play(0.1f);
            CollectionAssert.AreEqual(new[] { "BrownBall Known False silent", "PistonMachine Known False" }, told, "never the same thing twice");

            told.Clear();
            WishManager.MarkSeen(piston);
            _wishes.Restore(Capture());
            yield return Play(0.1f);
            Assert.IsEmpty(told);
            Assert.IsFalse(WishManager.IsNew(piston));
            Assert.IsTrue(WishManager.IsNew(brown));
            Assert.IsTrue(WishManager.HasNews);
            Assert.IsTrue(WishManager.IsNewInShop(Data("BrownBallSO")));

            _wishes.Restore(JsonUtility.FromJson<SaveData>("{\"wish\":2}"));
            yield return Play(0.1f);
            Assert.IsEmpty(told);
            Assert.IsFalse(WishManager.HasNews);
        }
        finally
        {
            WishManager.Learned -= Listen;
        }
    }

    /// <summary>
    /// The case of the bug: the next wish came with the last words of the one before.
    /// </summary>
    [UnityTest]
    public IEnumerator Silence_ComesBetweenTwoWishes_AndStartsAgainWithEachLine()
    {
        Assert.GreaterOrEqual(new SerializedObject(FindInCanvas()).FindProperty("_silence").floatValue, 30f);
        yield return StartWishes(Light);
        SaveData data = Capture();
        data.knownItems.Add("RedMaterialisorMachine"); // The next wish needs it
        _wishes.Restore(data);
        yield return Play(6.5f);
        Object.Destroy(NothingGames.Instance); // The free time after a gift is longer than this test
        SerializedObject wishes = new SerializedObject(_wishes);
        wishes.FindProperty("_silence").floatValue = 3f;
        wishes.ApplyModifiedPropertiesWithoutUndo();
        Feed("YellowBallSO");
        yield return WaitForSilence();
        yield return Play(2f);
        MonologueManager.Instance.TriggerMonologueDirect("Boing.", 0f);
        yield return WaitForSilence();
        yield return Play(2.5f);
        Assert.IsNull(_wishes.Current);
        yield return Play(1f);
        Assert.IsNotNull(_wishes.Current);
    }

    /// <summary>
    /// The case of the play test: Nothing wanted purple balls before the player bought one.
    /// </summary>
    [UnityTest]
    public IEnumerator Wish_WaitsUntilThePlayerHadItsBall()
    {
        yield return StartWishes(Reds);
        Object.Destroy(NothingGames.Instance);
        SerializedObject wishes = new SerializedObject(_wishes);
        wishes.FindProperty("_silence").floatValue = 1f;
        wishes.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < 30; i++) Feed("RedBallSO");
        yield return Play(12f);
        Assert.IsNull(_wishes.Current, "the player never had a blue ball");

        Spawn("BlueBallSO", new Vector2(-40f, 0f));
        yield return Play(8f);
        Assert.IsNull(_wishes.Current, "he just got it");
        yield return Play(8f);
        Assert.IsNotNull(_wishes.Current);
    }

    /// <summary>
    /// A save of the first journey keeps all it had in the longer one.
    /// </summary>
    [UnityTest]
    public IEnumerator SaveOfTheFirstJourney_FindsItsPlace()
    {
        yield return StartWishes(Reds);
        _wishes.Restore(new SaveData { version = 1, wish = 5 });
        Assert.AreEqual(12, Capture().wish);
        Assert.IsTrue(WishManager.IsSold(Data("GreenBallSO")));
        Assert.IsFalse(WishManager.IsSold(Data("PurpleBallSO")));
        _wishes.Restore(Capture());
        Assert.AreEqual(12, Capture().wish);
    }

    /// <summary>
    /// The ground breathes in the color of the new ball until the shop opens, then the ball itself, until the player points at it.
    /// </summary>
    [UnityTest]
    public IEnumerator Shop_ShowsItsNewBall()
    {
        yield return StartWishes(Blues);
        Shop shop = Object.FindAnyObjectByType<Shop>();
        GroundWeight ground = shop.transform.root.GetComponentInChildren<GroundWeight>();
        Color rest = ground.Light;
        for (int i = 0; i < 8; i++) Feed("BlueBallSO");
        yield return Play(1f);
        Assert.AreNotEqual(rest, ground.Light);

        shop.ToggleShopActiveState();
        yield return Play(1.5f);
        Assert.AreEqual(rest, ground.Light);
        BallShop brown = GetSlot(shop, "BrownBallSO");
        Assert.IsTrue(brown.IsNew);
        brown.SetHovered(true);
        Assert.IsFalse(brown.IsNew);
        Assert.IsFalse(WishManager.IsShopNew);
    }

    /// <summary>
    /// An empty ring, then a grey ball, then its colors. The shop is open, so the player sees each change.
    /// </summary>
    [UnityTest]
    public IEnumerator Slot_FollowsTheJourney()
    {
        yield return StartWishes(Blues);
        Shop shop = Object.FindAnyObjectByType<Shop>();
        shop.ToggleShopActiveState();
        yield return Play(1f);
        BallShop green = GetSlot(shop, "GreenBallSO");
        EntityLook look = green.GetComponentInChildren<EntityLook>(true);
        Assert.IsFalse(look.gameObject.activeSelf);
        Assert.IsTrue(green.IsLocked);

        // The green ball is the reward of this one
        _wishes.Restore(Save(RedBlue));
        yield return Play(1f);
        Color shown = look.GetComponentInChildren<Shapes.Disc>().ColorOuter;
        Assert.IsTrue(look.gameObject.activeSelf);
        Assert.IsTrue(green.IsLocked);
        Assert.AreEqual(shown.r, shown.g, 0.001f);

        _wishes.Restore(Save(RedBlue + 1));
        yield return Play(1f);
        Assert.IsFalse(green.IsLocked);
        shown = look.GetComponentInChildren<Shapes.Disc>().ColorOuter;
        Color real = green.identity.BallData.prefab.Renderer.ColorOuter;
        Assert.AreEqual(0f, Vector4.Distance(real, shown), 0.001f);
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
        _wishes.Restore(new SaveData { version = SaveData.CurrentVersion, wish = RedPace, wishProgress = 3 });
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
        _wishes.Restore(Save(int.MaxValue));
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
        _wishes.Restore(Save(done));
        yield return Play(6.5f);
        Assert.IsNotNull(_wishes.Current);
    }

    private static SaveData Save(int done) => new SaveData { version = SaveData.CurrentVersion, wish = done };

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

    private static IEnumerator WaitForSilence()
    {
        yield return Play(0.1f);
        while (MonologueManager.Instance.IsSpeaking) yield return null;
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

    private static BallShop GetSlot(Shop shop, string ball) => shop.GetComponentsInChildren<BallShop>(true).Single(slot => slot.identity.BallData == Data(ball));

    private static ItemData Item(string name) => AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/_Project/Scripts/Data/ItemData/{name}.asset");

    private static BallDataSO Data(string name) => AssetDatabase.LoadAssetAtPath<BallDataSO>($"Assets/_Project/Scripts/Entities/Balls/SO_Datas/{name}.asset");

    private static IEnumerable<Object> Read(SerializedObject target, string list)
    {
        SerializedProperty property = target.FindProperty(list);
        for (int i = 0; i < property.arraySize; i++) yield return property.GetArrayElementAtIndex(i).objectReferenceValue;
    }
}
