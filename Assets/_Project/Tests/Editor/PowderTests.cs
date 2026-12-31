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

    /// <summary>
    /// A dust whose mesh can be read.
    /// </summary>
    private class Probe : PowderGraphic
    {
        public UIVertex Read()
        {
            using VertexHelper mesh = new VertexHelper();
            OnPopulateMesh(mesh);
            UIVertex corner = default;
            mesh.PopulateUIVertex(ref corner, 0);
            return corner;
        }

        public float WaveStrength => Read().uv2.w;
    }

    [UnityTest]
    public IEnumerator Tint_LeavesThePanelsApart()
    {
        Probe light = CreateDust(new Color(0.8f, 0.8f, 0.9f));
        Probe dark = CreateDust(new Color(0.4f, 0.4f, 0.45f));
        light.Tint(Color.red, 1f, 0.05f);
        dark.Tint(Color.red, 1f, 0.05f);
        yield return WaitUnscaled(0.2f);

        Color32 near = light.Read().color;
        Color32 far = dark.Read().color;
        Assert.Greater(near.r, near.b, "it takes the color");
        Assert.That(near.r, Is.EqualTo(far.r * 2).Within(3), "one is still twice as bright as the other");

        light.Tint(Color.black, 0f, 0.05f);
        yield return WaitUnscaled(0.2f);
        Assert.AreEqual((Color32)light.color, light.Read().color);
    }

    /// <summary>
    /// The player goes fast from an item to the next: the smoke never jumps.
    /// </summary>
    [UnityTest]
    public IEnumerator Wave_FallsBeforeTheNextOne()
    {
        Probe dust = CreateDust(Color.white);
        dust.Stir();
        yield return WaitUnscaled(0.5f);
        float strength = dust.WaveStrength;
        Assert.Greater(strength, 0.6f);

        dust.Stir();
        yield return null;
        Assert.That(dust.WaveStrength, Is.EqualTo(strength).Within(0.35f));
        yield return WaitUnscaled(3f);
        Assert.AreEqual(0f, dust.WaveStrength);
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
        Assert.IsTrue(IsOn(yellow, "Mystery"));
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

    private static Probe CreateDust(Color light)
    {
        Probe dust = new GameObject("Dust", typeof(RectTransform)).AddComponent<Probe>();
        dust.color = light;
        return dust;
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
