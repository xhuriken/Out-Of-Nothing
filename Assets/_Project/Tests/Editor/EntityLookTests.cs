using System.Collections;
using System.Collections.Generic;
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
                bool isLook = part is Transform or Renderer or MeshFilter or SortingGroup or Shapes.ShapeRenderer or EntityLook or RainbowColorCycle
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
            foreach (Shapes.ShapeRenderer shape in look.GetComponentsInChildren<Shapes.ShapeRenderer>()) bounds.Encapsulate(shape.GetWorldBounds());
            Assert.AreEqual(1.2f, Mathf.Max(bounds.size.x, bounds.size.y), 0.01f, prefab.name);
            Assert.AreEqual(0f, Vector2.Distance(slot.position, bounds.center), 0.01f, prefab.name);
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
        foreach (ItemData item in LoadAll<ItemData>()) prefabs.Add(item.previewPrefab);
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
