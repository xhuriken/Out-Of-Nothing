using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// The smoke of the menus answers what the player does, and the slots of the journal tell what they know.
/// </summary>
public class PowderTests : BallPlayModeTests
{
    // Once the two first wishes are done, the shop sells the brown ball, and the player never had one
    private const int WishesBeforeYellow = 2;

    [Test]
    public void Contour_KnowsItsInside()
    {
        PowderContour box = PowderContour.Box(new Vector2(500f, 400f), new Vector2(300f, 200f), 50f);
        Assert.That(box.GetDistance(new Vector2(500f, 400f)), Is.EqualTo(-200f).Within(0.1f));
        Assert.That(box.GetDistance(new Vector2(900f, 400f)), Is.EqualTo(100f).Within(0.1f));
        Assert.Greater(box.GetDistance(new Vector2(800f, 600f)), 0f, "its corners are round");
        Assert.Greater(PowderContour.Shut(new Vector2(500f, 400f), 200f).GetDistance(new Vector2(500f, 400f)), 0f, "nothing is left of it");
        Assert.Greater(box.Flatten(600f, 200f).GetDistance(new Vector2(500f, 600f)), 0f);
    }

    [Test]
    public void Motion_GoesThroughItsShapes_AndMirrorsThem()
    {
        PowderContour from = PowderContour.Box(Vector2.zero, Vector2.one * 50f, 0f);
        PowderContour goal = from.Shift(Vector2.up * 100f);
        PowderMotion motion = new PowderMotion();
        PowderMotion.Pass pass = new PowderMotion.Pass { time = 0.5f };
        pass.ways[0] = Vector2.right;
        motion.passes.Add(pass);

        Assert.AreEqual(from.Points, motion.Blend(from, goal, 0f, 0f).Points);
        Assert.AreEqual(goal.Points, motion.Blend(from, goal, 1f, 0f).Points);
        Vector2 straight = (from.Points[0] + goal.Points[0]) * 0.5f;
        Assert.Less(Vector2.Distance(motion.Blend(from, goal, 0.5f, 0f).Points[0], straight + Vector2.right * 100f), 0.01f);

        // The lower right corner does it to the left
        straight = (from.Points[3] + goal.Points[3]) * 0.5f;
        Assert.Less(Vector2.Distance(motion.Blend(from, goal, 0.5f, 0f, PowderFlip.Sideways).Points[3], straight + Vector2.left * 100f), 0.01f);
    }

    [UnityTest]
    public IEnumerator Mist_IsWhereTheMenuIs_AndLeavesWithIt()
    {
        Create("Managers/CraftingManager");
        GameObject canvas = CreateCanvasWithVoice();
        yield return null;
        JournalManager journal = canvas.GetComponentInChildren<JournalManager>(true);
        PowderGraphic mist = canvas.GetComponentInChildren<PowderGraphic>(true);
        Vector3 window = journal.GetComponentInChildren<JournalViewer>(true).transform.position;
        journal.SetOpen(true);
        yield return WaitUnscaled(1f);
        Vector3 strip = journal.GetComponentsInChildren<JournalSlot>()[0].transform.position;
        Assert.Greater(mist.GetDepth(strip), 0f);
        Assert.Less(mist.GetDepth(window), 0f, "the game stays visible beside the items");

        journal.Choose(journal.Items[0]);
        yield return WaitUnscaled(2f);
        Assert.IsTrue(mist.HasSheet);
        Assert.Less(mist.GetDepth(window), 0f, "the window is open");
        Assert.Greater(mist.GetDepth(window + (strip - window) * 0.6f), 0f);

        Assert.IsTrue(journal.Fold());
        yield return WaitUnscaled(1.5f);
        Assert.IsFalse(mist.HasSheet);
        Assert.Greater(mist.GetDepth(strip), 0f, "the items stay");
        Assert.IsFalse(journal.Fold(), "there is no page any more");

        mist.Dissolve();
        yield return WaitUnscaled(1f);
        Assert.Less(mist.GetDepth(strip), 0f);
    }

    [UnityTest]
    public IEnumerator Slot_ShowsWhatThePlayerKnows()
    {
        Create("Managers/Energy&Tick");
        Create("Managers/CraftingManager");
        GameObject canvas = CreateCanvasWithVoice();
        yield return null;
        canvas.GetComponentInChildren<WishManager>().Restore(new SaveData { wish = WishesBeforeYellow });
        yield return null;
        JournalManager journal = canvas.GetComponentInChildren<JournalManager>(true);
        journal.SetOpen(true);
        yield return WaitUnscaled(1f);

        JournalSlot yellow = FindSlot(journal, "YellowBall");
        Assert.IsTrue(IsOn(yellow, "Mystery"), $"{WishManager.GetKnowledge(yellow.Item)}, in {yellow.transform.parent.name}, {yellow.isActiveAndEnabled}");
        Assert.IsEmpty(yellow.GetComponentsInChildren<EntityLook>());

        JournalSlot brown = FindSlot(journal, "BrownBall");
        PowderLight smoke = brown.GetComponentInChildren<PowderLight>();
        Assert.IsFalse(IsOn(brown, "Mystery"));
        Assert.IsTrue(IsGrey(brown), "only a hint");
        Assert.AreEqual(0f, smoke.Strength);

        Spawn("BrownBallSO");
        yield return WaitUnscaled(1.5f);
        Assert.IsFalse(IsGrey(brown), "the grey one is gone, and the real one is there");
        Assert.IsTrue(smoke.IsBreathing, "its page is new");

        journal.Choose(brown.Item);
        yield return WaitUnscaled(0.6f);
        Assert.IsFalse(smoke.IsBreathing, "the player opened it");
        Assert.Greater(smoke.Strength, 0f, "it is chosen");
    }

    [UnityTest]
    public IEnumerator Slot_LightsItsSmoke_AndLeansToTheMouse()
    {
        Create("Managers/CraftingManager");
        GameObject canvas = CreateCanvasWithVoice();
        yield return null;
        JournalManager journal = canvas.GetComponentInChildren<JournalManager>(true);
        journal.SetOpen(true);
        yield return WaitUnscaled(1f);

        JournalSlot slot = FindSlot(journal, "RedBall");
        PowderLight smoke = slot.GetComponentInChildren<PowderLight>();
        RectTransform icon = (RectTransform)slot.transform.Find("Pop/Body/Icon Body");
        PointerEventData mouse = new PointerEventData(null)
        {
            position = Camera.main.WorldToScreenPoint(slot.transform.TransformPoint(40f, 20f, 0f)),
            pointerCurrentRaycast = new RaycastResult { gameObject = slot.gameObject, module = slot.GetComponentInParent<GraphicRaycaster>() }
        };
        slot.OnPointerEnter(mouse);
        yield return WaitUnscaled(0.6f);
        Assert.That(smoke.Strength, Is.EqualTo(1f).Within(0.01f));
        Assert.That(icon.anchoredPosition.x, Is.InRange(2f, 8f), "a few pixels");
        Assert.That(icon.anchoredPosition.y, Is.InRange(1f, 4f));
        Assert.AreEqual(Vector3.one, icon.localScale, "it does not grow");

        slot.OnPointerExit(mouse);
        yield return WaitUnscaled(0.8f);
        Assert.AreEqual(0f, smoke.Strength);
        Assert.That(icon.anchoredPosition.magnitude, Is.LessThan(0.1f), "it comes back");
    }

    private static JournalSlot FindSlot(JournalManager journal, string prefab)
    {
        return journal.GetComponentsInChildren<JournalSlot>(true).First(slot => slot.Item.previewPrefab.name == prefab);
    }

    private static bool IsOn(JournalSlot slot, string part) => slot.transform.Find("Pop/Body/" + part).gameObject.activeSelf;

    private static bool IsGrey(JournalSlot slot)
    {
        Color color = slot.GetComponentsInChildren<EntityLook>().Single().GetComponentInChildren<Shapes.Disc>().ColorOuter;
        return Mathf.Approximately(color.r, color.g) && Mathf.Approximately(color.g, color.b);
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
