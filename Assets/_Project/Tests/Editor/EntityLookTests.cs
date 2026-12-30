using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

/// <summary>
/// The menus, the shop and the craft previews show the real prefabs, without their logic.
/// </summary>
public class EntityLookTests : BallPlayModeTests
{
    private const string Copies = "Journal|Preview Craft Machines";

    [UnityTest]
    public IEnumerator EveryItemAndRecipe_HasALook_WithoutLogic()
    {
        yield return null;
        foreach (GameObject prefab in GetShownPrefabs())
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            StringAssert.DoesNotMatch(Copies, path);

            EntityLook look = EntityLook.Create(prefab, null);
            Assert.IsNotEmpty(look.GetComponentsInChildren<Renderer>(), path);
            foreach (Component part in look.GetComponentsInChildren<Component>(true))
            {
                bool isLook = part is Transform or Renderer or MeshFilter or SortingGroup or Shapes.ShapeRenderer or EntityLook or RainbowColorCycle or BeatGauge
                    or Canvas or CanvasRenderer or TMPro.TMP_Text;
                Assert.IsTrue(isLook, path + " keeps a " + part.GetType().Name);
            }
        }
    }

    [UnityTest]
    public IEnumerator Icons_FitTheirSlot()
    {
        yield return null;
        foreach (GameObject prefab in GetShownPrefabs())
        {
            Transform slot = new GameObject("Slot").transform;
            slot.localScale = Vector3.one * 0.02f; // As a menu in front of the camera
            slot.position = new Vector3(3f, 2f, 0f);
            EntityLook look = EntityLook.Create(prefab, slot);
            look.Fit(60f, 0, 10);

            Bounds bounds = new Bounds(slot.position, Vector3.zero);
            Shapes.ShapeRenderer[] shapes = look.GetComponentsInChildren<Shapes.ShapeRenderer>();
            foreach (Shapes.ShapeRenderer shape in shapes) bounds.Encapsulate(shape.GetWorldBounds());

            // A shader draws the whole body
            if (shapes.Length == 0) bounds.Encapsulate(look.GetComponentsInChildren<MeshRenderer>().Where(part => part.enabled && part.name != "Ground").Select(part => part.bounds).Aggregate((all, part) => { all.Encapsulate(part); return all; }));
            Assert.AreEqual(1.2f, Mathf.Max(bounds.size.x, bounds.size.y), 0.01f, prefab.name);
            Assert.AreEqual(0f, Vector2.Distance(slot.position, bounds.center), 0.01f, prefab.name);
        }
    }

    /// <summary>
    /// A transparent color shows what is behind, and two parts that overlap show it twice.
    /// </summary>
    [Test]
    public void Machines_HaveOpaqueColors()
    {
        foreach (GameObject prefab in GetShownPrefabs().Where(prefab => prefab.TryGetComponent(out MachineEntity _)))
        {
            // What is switched off is an effect, which has to fade
            foreach (Shapes.ShapeRenderer shape in prefab.GetComponentsInChildren<Shapes.ShapeRenderer>()) Assert.AreEqual(1f, shape.Color.a, $"{prefab.name}: {shape.name}");
        }
    }

    [UnityTest]
    public IEnumerator Birth_EndsOnTheLookAtRest()
    {
        yield return null;
        foreach (string prefab in new[] { "Balls/RedBall", "Machines/BlackHole", "Machines/Shop", "Machines/PressMachine" })
        {
            EntityLook born = EntityLook.Create(Load(prefab), null);
            born.Appear(0.05f);
            float end = Time.unscaledTime + 0.2f;
            while (Time.unscaledTime < end) yield return null;

            EntityLook rest = EntityLook.Create(Load(prefab), null);
            AssertSame(rest.GetComponentsInChildren<Transform>(), born.GetComponentsInChildren<Transform>(), part => part.localScale, prefab);
            AssertSame(rest.GetComponentsInChildren<Shapes.Disc>(), born.GetComponentsInChildren<Shapes.Disc>(), disc => new Vector3(disc.Radius, disc.Thickness), prefab);
        }
    }

    [UnityTest]
    public IEnumerator Glow_FollowsTheScaleOfTheMenu()
    {
        Transform slot = new GameObject("Slot").transform;
        EntityLook look = EntityLook.Create(Load("Machines/BlackHole"), slot);
        SpriteRenderer glow = look.GetComponentInChildren<SpriteRenderer>();
        yield return null;
        yield return null;
        float radius = GetRadius(glow);
        Assert.Greater(radius, 0f);
        Assert.AreEqual(radius * 2f, glow.bounds.size.x, 0.05f, "the sprite only covers its glow");

        slot.localScale = Vector3.one * 0.1f;
        yield return null;
        yield return null;
        Assert.AreEqual(radius * 0.1f, GetRadius(glow), 0.0001f);
    }

    [UnityTest]
    public IEnumerator ShopSlot_ShowsTheRealBall()
    {
        GameObject shop = Create("Machines/Shop");
        yield return null;
        yield return null;
        foreach (BallShop slot in shop.GetComponentsInChildren<BallShop>(true))
        {
            Assert.IsFalse(slot.TryGetComponent(out Shapes.Disc _), "the slot has no copy of the ball");
            Shapes.Disc[] real = slot.identity.BallData.prefab.GetComponentsInChildren<Shapes.Disc>(true);
            Shapes.Disc[] shown = slot.GetComponentInChildren<EntityLook>(true).GetComponentsInChildren<Shapes.Disc>(true);
            Assert.AreEqual(real.Length, shown.Length, slot.identity.BallData.id);
            for (int i = 0; i < real.Length; i++) Assert.AreEqual(real[i].Radius, shown[i].Radius, slot.identity.BallData.id);
        }
    }

    private static void AssertSame<T>(T[] expected, T[] actual, System.Func<T, Vector3> read, string message)
    {
        Assert.AreEqual(expected.Length, actual.Length, message);
        for (int i = 0; i < expected.Length; i++) Assert.AreEqual(0f, Vector3.Distance(read(expected[i]), read(actual[i])), 0.001f, $"{message}: {expected[i]}");
    }

    private static float GetRadius(Renderer glow)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        glow.GetPropertyBlock(block);
        return block.GetFloat("_BlackHoleRadius");
    }

    private static GameObject Load(string prefab) => AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");

    /// <summary>
    /// Gives every prefab that the journal, the creative panel and the craft previews show.
    /// </summary>
    private static HashSet<GameObject> GetShownPrefabs()
    {
        HashSet<GameObject> prefabs = new HashSet<GameObject>();
        foreach (ItemData item in LoadAll<ItemData>())
        {
            Assert.IsTrue(item.previewPrefab == null || item.previewPrefab.transform.parent == null, $"{item.name} shows a part of its prefab");
            prefabs.Add(item.previewPrefab);
        }
        foreach (CraftRecipeSO recipe in LoadAll<CraftRecipeSO>()) prefabs.Add(recipe.resultPrefab);
        foreach (BallDataSO ball in LoadAll<BallDataSO>()) prefabs.Add(ball.prefab.gameObject);
        prefabs.Add(Load("Balls/FirstBall"));

        Assert.IsFalse(prefabs.Contains(null), "an item or a recipe has no prefab");
        return prefabs;
    }

    private static IEnumerable<T> LoadAll<T>() where T : Object
    {
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project" }))
        {
            yield return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
