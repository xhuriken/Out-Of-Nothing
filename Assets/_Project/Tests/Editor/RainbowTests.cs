using System.Collections;
using NUnit.Framework;
using Shapes;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Checks the birth of the Rainbow Hole, which waits for the clicks of the player, and the moods that change her look for a while.
/// </summary>
public class RainbowTests : BallPlayModeTests
{
    private const float SceneTime = 13f;
    private static readonly Vector2 Place = new Vector2(5f, 1f);

    private static GameObject CreateShop()
    {
        GameObject root = Create("Machines/Shop");
        root.transform.position = Place;
        return root;
    }

    [UnityTest]
    public IEnumerator Birth_WaitsForTheClicks_ThenGivesANormalShop()
    {
        new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>().orthographic = true;
        RainbowBirth birth = RainbowBirth.Begin(CreateShop());
        yield return Play(2f);
        Assert.IsNull(Object.FindAnyObjectByType<Shop>(), "She is there before the clicks");
        Assert.IsFalse(RainbowBirth.Click(Place + Vector2.right * 4f), "A click far from her counts");

        for (int i = 0; i < 7; i++)
        {
            Assert.IsFalse(RainbowBirth.IsRunning, "She came out too early");
            Assert.IsTrue(RainbowBirth.Click(Place));
            yield return Play(0.1f);
        }
        Assert.IsTrue(RainbowBirth.IsRunning);
        Assert.IsFalse(RainbowBirth.Click(Place), "The player still has the hand");

        yield return Play(2.5f);
        Shop shop = Object.FindAnyObjectByType<Shop>();
        Assert.IsNotNull(shop);
        Assert.Greater(shop.GRadius, 0f); // Also false for a broken number

        yield return Play(SceneTime);
        Assert.IsFalse(RainbowBirth.IsRunning, "The scene never ends");
        Assert.IsTrue(birth == null, "The birth stays in the world");
        Assert.AreEqual(shop.BaseGRadius, shop.GRadius, 0.0001f);
        Assert.IsNull(Object.FindAnyObjectByType<RainbowTitle>());
    }

    [UnityTest]
    public IEnumerator EachMood_GivesHerRealBodyBack([Values(Mood.Joy, Mood.Anger, Mood.Sadness, Mood.Shyness, Mood.Refusal)] Mood mood)
    {
        Shop shop = CreateShop().GetComponentInChildren<Shop>();
        yield return Play(0.2f);
        Disc ring = shop.GetComponent<Disc>();
        GroundWeight ground = shop.GetComponent<GroundWeight>();
        Color light = ground.Light;

        shop.Feel(mood);
        yield return Play(0.4f);
        Assert.IsFalse(ring.enabled, "Two bodies show at once");

        yield return Play(6f);
        Assert.IsTrue(ring.enabled);
        Assert.AreEqual(Mood.Calm, shop.GetComponent<RainbowMood>().Current);
        Assert.AreEqual(light, ground.Light);
    }
}
