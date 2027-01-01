using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// Plays with the menu: its keys, the journal, the craft window and the settings.
/// </summary>
public class MenuTests : InputPlayModeBench
{
    private const string CanvasPath = "Prefabs/Canvas.prefab";

    [UnityTest]
    public IEnumerator EscapeOpensTheMenu_TabOpensTheJournal()
    {
        MenuController menu = Spawn<MenuController>(CanvasPath);
        JournalManager journal = menu.GetComponentInChildren<JournalManager>(true);
        yield return null;

        yield return Press(Key.Escape);
        Assert.IsTrue(menu.IsOpen, "Escape opens the menu");
        Assert.IsFalse(journal.IsOpen, "without the journal");

        yield return Press(Key.Tab);
        Assert.IsTrue(menu.IsOpen && journal.IsOpen, "Tab goes to the journal from the menu");

        journal.Choose(journal.Items[0]);
        yield return Press(Key.Escape);
        Assert.IsTrue(journal.IsOpen, "Escape closes the page first");

        yield return Press(Key.Escape);
        Assert.IsTrue(menu.IsOpen, "then goes back to the menu");
        Assert.IsFalse(journal.IsOpen);

        yield return Press(Key.Escape);
        Assert.IsFalse(menu.IsOpen, "then closes it");

        yield return Press(Key.Tab);
        Assert.IsTrue(menu.IsOpen && journal.IsOpen, "Tab opens the journal from the game");

        yield return Press(Key.Tab);
        Assert.IsFalse(menu.IsOpen || journal.IsOpen, "Tab closes it");
    }

    [UnityTest]
    public IEnumerator CraftWindow_KeepsItsBalls()
    {
        MenuController menu = Spawn<MenuController>(CanvasPath);
        menu.GetComponent<Canvas>().worldCamera = Camera.main;
        CraftingManager crafting = Spawn<CraftingManager>("Prefabs/Managers/CraftingManager.prefab");
        JournalManager journal = menu.GetComponentInChildren<JournalManager>(true);
        yield return Press(Key.Tab);

        CraftRecipeSO recipe = crafting.Recipes[0];
        journal.Choose(journal.Items.First(item => item.previewPrefab == recipe.resultPrefab));
        yield return Wait(1f);

        JournalViewer craft = menu.GetComponentInChildren<JournalViewer>();
        Transform table = craft.transform.Find("Table");
        Transform[] balls = table.Cast<Transform>().Where(part => part.TryGetComponent(out EntityLook _) && part.localPosition != Vector3.zero).ToArray(); // The machine is in the middle
        Assert.AreEqual(recipe.requirements.Sum(need => need.count), balls.Length);
        Rect window = ((RectTransform)craft.transform).rect;
        foreach (Transform ball in balls) Assert.That(ball.localPosition.magnitude, Is.EqualTo(crafting.OrbitRadius).Within(0.05f), "the balls turn around the machine");

        Vector2 far = new Vector2(20f, 16f); // Past a corner
        PointerEventData click = new PointerEventData(null)
        {
            pointerPressRaycast = new RaycastResult { gameObject = craft.gameObject, module = craft.GetComponentInParent<GraphicRaycaster>() }
        };
        click.position = Camera.main.WorldToScreenPoint(balls[0].position);
        craft.OnPointerDown(click);
        click.position = Camera.main.WorldToScreenPoint(table.TransformPoint(far));
        craft.OnDrag(click);
        yield return Wait(1f);

        Assert.That(Vector2.Angle(balls[0].localPosition, far), Is.LessThan(15f), "the ball follows the hand");
        foreach (Transform ball in balls) Assert.IsTrue(window.Contains(craft.transform.InverseTransformPoint(ball.position)), "no ball leaves the window");

        craft.OnPointerUp(click);
        yield return Wait(2f);
        foreach (Transform ball in balls) Assert.That(ball.localPosition.magnitude, Is.EqualTo(crafting.OrbitRadius).Within(0.05f), "they go back to their places");

        // The player goes fast from an item to the next: only the last one comes, behind the bank of dust
        CraftRecipeSO next = crafting.Recipes.First(other => other != recipe);
        journal.Choose(journal.Items.First(item => item.previewPrefab == next.resultPrefab));
        yield return null;
        Assert.IsTrue(balls.All(ball => ball != null), "nothing changes in front of the player");

        // What the player cannot craft shows alone, in the same place
        journal.Choose(journal.Items.First(item => crafting.Recipes.All(other => other.resultPrefab != item.previewPrefab)));
        yield return WaitUnscaled(1f);
        Transform alone = table.Cast<Transform>().Single(part => part.TryGetComponent(out EntityLook _));
        Assert.That(alone.localPosition.magnitude, Is.LessThan(0.01f));

        yield return Press(Key.Tab);
        yield return WaitUnscaled(0.4f);
        Assert.IsFalse(craft.gameObject.activeSelf, "it shuts with the menu");
    }

    [UnityTest]
    public IEnumerator TitleLetter_LeavesTheMouse_ThenComesBack()
    {
        MenuTitle title = null;
        yield return OpenMenu(menu => title = menu.GetComponentInChildren<MenuTitle>());
        RectTransform[] letters = title.transform.Cast<RectTransform>().ToArray();
        Vector3[] homes = letters.Select(letter => letter.localPosition).ToArray();

        for (int i = 0; i < letters.Length; i++)
        {
            yield return SetMouse(title.transform.TransformPoint(homes[i]));
            yield return WaitUnscaled(0.3f);

            bool isBall = letters[i].TryGetComponent(out MenuBall _);
            Rect area = GetArea(letters[i]);
            Assert.AreEqual(isBall, letters[i].localRotation == Quaternion.identity, $"{letters[i].name} turns, only the ball waits for the click");
            Assert.That(Vector2.Distance(letters[i].localPosition, homes[i]), Is.LessThan(40f), $"{letters[i].name} stays near its place");
            Assert.IsTrue(letters.All(other => other == letters[i] || isBall || !area.Overlaps(GetArea(other))), $"{letters[i].name} touches no other letter");
            Assert.AreEqual(isBall ? 0 : 1, letters.Count(letter => letter.localRotation != Quaternion.identity), "the others are back");
        }
    }

    [UnityTest]
    public IEnumerator TitleBall_DuplicatesIntoTheZone()
    {
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab");
        MenuBall ball = null;
        yield return OpenMenu(menu => ball = menu.GetComponentInChildren<MenuBall>());

        PointerEventData click = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(0, Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Length);
            ball.OnPointerDown(click);
            yield return WaitUnscaled(0.15f);
        }
        BallEntity twin = Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Single();
        Assert.AreEqual("RedBall", twin.Data.id);
        Assert.That(twin.Rb.linearVelocity.x, Is.GreaterThan(0f), "it leaves the menu");
    }

    [Test]
    public void Journal_HoldsAllTheGame()
    {
        JournalManager journal = LoadPrefab().GetComponentInChildren<JournalManager>(true);
        GameObject[] shown = journal.Items.Select(item => item.previewPrefab).ToArray();

        CollectionAssert.AllItemsAreUnique(shown);
        CollectionAssert.IsSubsetOf(SaveManagerPrefabTests.ReadList<GameObject>("_machinePrefabs"), shown);
        // The first ball and the red ball share their prefab
        CollectionAssert.IsSubsetOf(SaveManagerPrefabTests.ReadList<BallDataSO>("_ballDataList").Select(ball => ball.prefab.gameObject).Distinct(), shown);
    }

    [Test]
    public void EveryControl_IsOn()
    {
        // Unity switches off, without a word in the prefab, a component that fails in the editor
        MenuControl[] controls = LoadPrefab().GetComponentsInChildren<MenuControl>(true);
        Assert.IsNotEmpty(controls);
        foreach (MenuControl control in controls) Assert.IsTrue(control.enabled, control.name);
    }

    [Test]
    public void Setting_StaysInItsLimits()
    {
        float before = GameSettings.Get(SettingId.CursorSize);
        try
        {
            GameSettings.Set(SettingId.CursorSize, 100f);
            Assert.AreEqual(GameSettings.GetMax(SettingId.CursorSize), GameSettings.Get(SettingId.CursorSize));
        }
        finally
        {
            GameSettings.Set(SettingId.CursorSize, before);
        }
    }

    [UnityTest]
    public IEnumerator DoubleClick_PutsASliderInTheMiddle()
    {
        MenuController menu = null;
        yield return OpenMenu(opened => menu = opened);
        SettingSlider slider = menu.GetComponentInChildren<SettingSlider>(true);
        SettingId id = (SettingId)new SerializedObject(slider).FindProperty("_setting").intValue;
        float before = GameSettings.Get(id);
        try
        {
            // Far on the right of the rail
            PointerEventData click = new PointerEventData(EventSystem.current) { position = new Vector2(100000f, 0f) };
            slider.OnPointerDown(click);
            Assert.AreEqual(GameSettings.GetMax(id), GameSettings.Get(id));

            slider.OnPointerDown(click);
            slider.OnDrag(click);
            Assert.AreEqual(0.5f, Mathf.InverseLerp(GameSettings.GetMin(id), GameSettings.GetMax(id), GameSettings.Get(id)), 0.001f);
        }
        finally
        {
            GameSettings.Set(id, before);
        }
    }

    [Test]
    public void ResetSettings_PutsEverySliderInTheMiddle()
    {
        SettingId[] sliders = System.Enum.GetValues(typeof(SettingId)).Cast<SettingId>().Where(id => GameSettings.GetOptions(id) == null).ToArray();
        SettingId[] kept = sliders.Append(SettingId.FrameRate).Append(SettingId.Autosave).Append(SettingId.KeyboardLights).ToArray();
        float[] before = kept.Select(GameSettings.Get).ToArray();
        try
        {
            foreach (SettingId id in sliders) GameSettings.Set(id, GameSettings.GetMax(id));
            GameSettings.ResetAll();
            foreach (SettingId id in sliders) Assert.AreEqual(0.5f, Mathf.InverseLerp(GameSettings.GetMin(id), GameSettings.GetMax(id), GameSettings.Get(id)), 0.001f, id.ToString());
        }
        finally
        {
            for (int i = 0; i < kept.Length; i++) GameSettings.Set(kept[i], before[i]);
        }
    }

    /// <summary>
    /// The menu does not follow the time of the game, and the bench only speeds up that one.
    /// </summary>
    private static IEnumerator WaitUnscaled(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end) yield return null;
    }

    private IEnumerator OpenMenu(System.Action<MenuController> onOpen)
    {
        MenuController menu = Spawn<MenuController>(CanvasPath);
        menu.GetComponent<Canvas>().worldCamera = Camera.main;
        yield return Press(Key.Escape);
        yield return Wait(1f);
        onOpen(menu);
    }

    private static Rect GetArea(RectTransform letter)
    {
        return new Rect((Vector2)letter.localPosition - letter.rect.size * 0.5f, letter.rect.size);
    }

    private IEnumerator Press(Key key)
    {
        yield return HoldKey(key);
        yield return HoldKey();
    }

    private static GameObject LoadPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/" + CanvasPath);
}
