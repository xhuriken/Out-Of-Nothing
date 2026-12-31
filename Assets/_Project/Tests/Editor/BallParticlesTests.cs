using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

/// <summary>
/// The drops the balls throw, and the real balls of the menu that throw the same ones.
/// </summary>
public class BallParticlesTests : InputPlayModeBench
{
    private const string CanvasPath = "Prefabs/Canvas.prefab";
    private const float Rim = 0.36f;

    private static readonly Vector2 Center = new Vector2(2f, 1f);

    [UnityTest]
    public IEnumerator Click_ThrowsFewDropsOfTheBall_FromItsRim()
    {
        BallParticles.EmitClick(Center, Rim, Color.blue);

        ParticleSystem.Particle[] drops = ReadDrops("ClickParticles");
        Assert.AreEqual(5, drops.Length);
        Assert.That(drops.Select(drop => drop.startSize).Distinct().Count(), Is.EqualTo(5), "they all have their own size");
        foreach (ParticleSystem.Particle drop in drops)
        {
            Color32 color = drop.startColor;
            Assert.AreEqual((0, 0, 255), (color.r, color.g, color.b));

            Vector2 way = (Vector2)drop.position - Center;
            Assert.That(way.magnitude, Is.InRange(Rim, Rim + 0.3f), "it leaves from the rim");
            Assert.That(Vector2.Angle(way, drop.velocity), Is.LessThan(1f), "it goes away from the ball");
        }
        yield return Wait(0.7f);
        Assert.IsEmpty(ReadDrops("ClickParticles"), "they do not stay");
    }

    [UnityTest]
    public IEnumerator Split_ThrowsEachHalfOfTheDrops_OnItsSide()
    {
        BallParticles.EmitSplit(Center, Rim, Color.red, Vector2.right);
        ParticleSystem.Particle[] half = ReadDrops("DupliParticles");
        Assert.AreEqual(5, half.Length);
        Assert.IsTrue(half.All(drop => drop.velocity.x > 0f), "a half throws ahead of it");

        BallParticles.EmitSplit(Center, Rim, Color.red, Vector2.left);
        Assert.AreEqual(10, ReadDrops("DupliParticles").Length, "both halves together");

        BallParticles.EmitSplit(Center, Rim, Color.red);
        Assert.AreEqual(20, ReadDrops("DupliParticles").Length, "an explosion throws them all");
        yield return null;
    }

    [Test]
    public void EveryButtonOfTheColumn_HoldsARealBall()
    {
        MenuButton[] buttons = Load<GameObject>(CanvasPath).transform.Find("MenuCanvas/Column").GetComponentsInChildren<MenuButton>(true);
        Assert.AreEqual(4, buttons.Length);
        foreach (MenuButton button in buttons)
        {
            SerializedObject fields = new SerializedObject(button);
            Assert.IsNotNull(fields.FindProperty("_ball").objectReferenceValue, button.name);
            Assert.IsNotNull(fields.FindProperty("_smoke").objectReferenceValue, button.name);
        }
    }

    [UnityTest]
    public IEnumerator ButtonOfTheColumn_ReactsLikeABall_AndStaysSelected()
    {
        MenuController menu = Spawn<MenuController>(CanvasPath);
        menu.GetComponent<Canvas>().worldCamera = Camera.main;
        yield return HoldKey(Key.Escape);
        yield return HoldKey();

        MenuButton button = menu.transform.Find("MenuCanvas/Column").GetComponentsInChildren<MenuButton>().First(other => other.name == "Settings");
        Transform icon = button.GetComponentInChildren<ItemIcon>().transform;
        Assert.AreEqual(1, icon.childCount, "only the look of the ball");

        button.OnSubmit(new BaseEventData(EventSystem.current));
        Assert.IsTrue(button.IsChosen);
        Assert.AreEqual(5, button.GetComponentInChildren<ParticleSystem>().particleCount, "the same drops as in the game");
        Assert.AreEqual(2, icon.childCount, "the look and its halo");

        PowderLight smoke = (PowderLight)new SerializedObject(button).FindProperty("_smoke").objectReferenceValue;
        button.HasNews = true;
        Assert.IsTrue(smoke.IsBreathing);
        button.HasNews = false;
        Assert.IsFalse(smoke.IsBreathing);
    }

    private static ParticleSystem.Particle[] ReadDrops(string system)
    {
        ParticleSystem drops = GameObject.Find(system).GetComponent<ParticleSystem>();
        ParticleSystem.Particle[] particles = new ParticleSystem.Particle[drops.particleCount];
        drops.GetParticles(particles);
        return particles;
    }
}
