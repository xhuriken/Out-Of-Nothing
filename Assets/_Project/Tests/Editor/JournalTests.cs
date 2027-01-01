using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;

/// <summary>
/// The page of an item: it scrolls from part to part, the window follows it, and a hint does not say more than it should.
/// </summary>
public class JournalTests : BallPlayModeTests
{
    // Once the two first wishes are done, the recipe of the piston is given and the player has no brown ball
    private const int WishesBeforeYellow = 2;

    /// <summary>
    /// From 16:10 to 21:9, the window is large and its dust does not reach the words.
    /// </summary>
    [Test]
    public void Window_LeavesRoomForTheWords([Values(1.6f, 16f / 9f, 21f / 9f)] float aspect)
    {
        JournalManager journal = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Canvas.prefab").GetComponentInChildren<JournalManager>(true);
        float width = 1080f * aspect + ((RectTransform)journal.transform).sizeDelta.x;
        (float left, float right) window = GetSides(journal.GetComponentInChildren<JournalViewer>(true), width);
        (float left, float right) words = GetSides(journal.GetComponentInChildren<JournalPage>(true), width);

        Assert.That(window.right - window.left, Is.GreaterThanOrEqualTo(560f));
        Assert.That(window.right, Is.EqualTo(width - 60f).Within(0.01f));
        Assert.That(words.right - words.left, Is.GreaterThanOrEqualTo(420f));
        Assert.That(window.left - words.right, Is.GreaterThanOrEqualTo(50f));
    }

    [UnityTest]
    public IEnumerator Page_RestsOnItsParts_AndOnlyShowsTheSceneWhereItStops()
    {
        Create("Managers/CraftingManager");
        new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>().orthographic = true;
        GameObject canvas = Create("Canvas");
        canvas.GetComponent<Canvas>().worldCamera = Camera.main;
        yield return null;

        ItemData red = Item("Balls/RedBall");
        JournalPage page = Open(canvas, red);
        ItemData item = Object.Instantiate(red);
        item.pages = Enumerable.Range(1, 3).Select(i => new DocPage { title = $"Part {i}", text = string.Join(" ", Enumerable.Repeat("word", 40)) }).ToList();
        page.Show(item, item.description, Color.red, new List<(ItemData, int)>(), new List<ItemData> { Item("Machines/Piston Machine") });
        List<DocPage> shown = new List<DocPage>();
        page.Reading += shown.Add;
        yield return WaitUnscaled(1f);
        JournalSection[] parts = page.GetComponentsInChildren<JournalSection>();
        Assert.AreEqual(5, parts.Length, "what it is, three pages, and what uses it");
        float top = GetDepth(parts[0]);

        page.Scroll(5f);
        yield return WaitUnscaled(1f);
        Assert.That(GetDepth(parts[0]), Is.EqualTo(top).Within(0.5f), "nothing is over the first part");

        for (int i = 1; i <= 3; i++)
        {
            page.GoTo(i);
            yield return null;
        }
        yield return WaitUnscaled(1.2f);
        CollectionAssert.AreEqual(new[] { item.pages[2] }, shown, "no scene starts on the way");
        Assert.AreSame(item.pages[2], page.Read);
        Assert.That(GetDepth(parts[3]), Is.EqualTo(top).Within(0.5f));

        page.Scroll(-0.2f);
        yield return WaitUnscaled(1f);
        Assert.That(GetDepth(parts[3]), Is.EqualTo(top).Within(0.5f), "it settles on the part that is close");

        page.Scroll(-100f);
        yield return WaitUnscaled(1.2f);
        Assert.That(GetDepth(parts[4]), Is.EqualTo(top).Within(0.5f), "the last part can be read, and nothing is after it");
        Assert.AreEqual(1, shown.Count, "the links have no scene");
    }

    [UnityTest]
    public IEnumerator Hint_ShowsWhatIsMissing_AndNoDoc()
    {
        Create("Managers/Energy&Tick");
        Create("Managers/CraftingManager");
        GameObject canvas = CreateCanvasWithVoice();
        yield return null;
        canvas.GetComponentInChildren<WishManager>().Restore(new SaveData { wish = WishesBeforeYellow });
        yield return null;

        ItemData piston = Item("Machines/Piston Machine");
        Assert.AreEqual(Knowledge.Hinted, WishManager.GetKnowledge(piston));
        JournalPage page = Open(canvas, piston);
        yield return WaitUnscaled(1.2f);

        JournalSection part = page.GetComponentsInChildren<JournalSection>().Single();
        Assert.AreEqual(WishManager.GetHint(piston), part.transform.Find("Words/Text").GetComponent<TMP_Text>().text);
        Assert.AreEqual(string.Empty, page.transform.parent.Find("Facts").GetComponent<TMP_Text>().text);
        Assert.AreEqual(CraftingManager.FindRecipe(piston.previewPrefab).requirements.Count, part.GetComponentsInChildren<JournalSlot>().Length, "its recipe");
        Assert.IsFalse(WishManager.IsNew(piston), "the player looked at it");

        Transform table = canvas.GetComponentInChildren<JournalViewer>().transform.Find("Table");
        Assert.IsFalse(IsGrey(table, "RedBallSO"));
        Assert.IsTrue(IsGrey(table, "BrownBallSO"), "the player never had this one");
    }

    /// <summary>
    /// The key of the journal needs the page of a thing of the game.
    /// </summary>
    [UnityTest]
    public IEnumerator Look_OpensThePageOfAThing_AndKeepsItOpen()
    {
        Create("Managers/Energy&Tick");
        Create("Managers/CraftingManager");
        new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>().orthographic = true;
        Create("Managers/GameInputManager"); // The title of the menu follows the mouse
        GameObject canvas = Create("Canvas");
        canvas.GetComponent<Canvas>().worldCamera = Camera.main;
        yield return null;

        JournalManager journal = canvas.GetComponentInChildren<JournalManager>(true);
        MachineEntity machine = Create("Machines/BlueMachine").GetComponent<MachineEntity>();
        Assert.AreSame(Item("Machines/Oscillateur Machine"), journal.FindItem(machine));
        Assert.AreSame(Item("Balls/RedBall"), journal.FindItem(Spawn("RedBallSO", Vector2.right * 5f)));

        MenuController menu = canvas.GetComponentInChildren<MenuController>(true);
        for (int i = 0; i < 2; i++)
        {
            Assert.IsTrue(menu.Look(machine));
            yield return WaitUnscaled(0.8f);
            Assert.IsTrue(menu.IsJournalOpen);
            Assert.IsTrue(canvas.GetComponentInChildren<JournalPage>().gameObject.activeInHierarchy);
        }
    }

    private static JournalPage Open(GameObject canvas, ItemData item)
    {
        JournalManager journal = canvas.GetComponentInChildren<JournalManager>(true);
        journal.SetOpen(true);
        journal.Choose(item);
        return journal.GetComponentInChildren<JournalPage>();
    }

    private static bool IsGrey(Transform table, string ball)
    {
        string name = AssetDatabase.LoadAssetAtPath<BallDataSO>($"Assets/_Project/Scripts/Entities/Balls/SO_Datas/{ball}.asset").prefab.name + " Look";
        Color color = table.Cast<Transform>().First(part => part.name == name).GetComponentInChildren<Shapes.Disc>().ColorOuter;
        return Mathf.Approximately(color.r, color.g) && Mathf.Approximately(color.g, color.b);
    }

    private static ItemData Item(string name) => AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/_Project/Scripts/Data/ItemData/{name}.asset");

    private static float GetDepth(JournalSection part) => -((RectTransform)part.transform).anchoredPosition.y;

    private static (float, float) GetSides(Component part, float width)
    {
        RectTransform rect = (RectTransform)part.transform;
        return (rect.anchorMin.x * width + rect.offsetMin.x, rect.anchorMax.x * width + rect.offsetMax.x);
    }

    /// <summary>
    /// The menu does not follow the time of the game, and the bench only speeds up that one.
    /// </summary>
    private static IEnumerator WaitUnscaled(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end) yield return null;
    }
}

/// <summary>
/// The wheel over the open journal, with a real mouse.
/// </summary>
public class JournalWheelTests : InputPlayModeBench
{
    [UnityTest]
    public IEnumerator Wheel_TurnsThePage_AndNotTheCamera()
    {
        Camera camera = Camera.main;
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab").SetSize(400f, 400f, 0.1f);
        camera.gameObject.AddComponent<CameraController>();
        new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Spawn<CraftingManager>("Prefabs/Managers/CraftingManager.prefab");
        MenuController menu = Spawn<MenuController>("Prefabs/Canvas.prefab");
        menu.GetComponent<Canvas>().worldCamera = camera;
        yield return HoldKey(Key.Tab);
        yield return HoldKey();
        JournalManager journal = menu.GetComponentInChildren<JournalManager>();
        journal.Choose(journal.Items.First(item => item.previewPrefab.name == "RedBall"));
        for (float end = Time.unscaledTime + 1.2f; Time.unscaledTime < end;) yield return null;

        // Over the window: the page scrolls from anywhere over the journal
        RectTransform part = (RectTransform)journal.GetComponentInChildren<JournalSection>().transform;
        Vector2 mouse = camera.WorldToScreenPoint(journal.GetComponentInChildren<JournalViewer>().transform.position);
        float depth = part.anchoredPosition.y;
        float view = camera.orthographicSize;
        InputSystem.QueueStateEvent(Mouse, new MouseState { position = mouse });
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Mouse, new MouseState { position = mouse, scroll = new Vector2(0f, -3f) });
        for (float end = Time.unscaledTime + 0.8f; Time.unscaledTime < end;) yield return null;

        Assert.That(part.anchoredPosition.y, Is.GreaterThan(depth + 50f));
        Assert.That(camera.orthographicSize, Is.EqualTo(view).Within(0.0001f));
    }
}
