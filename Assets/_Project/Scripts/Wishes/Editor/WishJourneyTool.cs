using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Puts the journey of Nothing in the prefabs, from the assets of the wishes: their list in the canvas, and in the shop one slot
/// for each ball, in the order in which the wishes open them. It can run again each time the journey changes.
/// </summary>
public static class WishJourneyTool
{
    private const string Canvas = "Assets/_Project/Prefabs/Canvas.prefab";
    private const string ShopPrefab = "Assets/_Project/Prefabs/Machines/Shop.prefab";
    private const string Wishes = "Assets/_Project/Scripts/Data/Wishes";

    [MenuItem("Tools/Out Of Nothing/Apply The Wish Journey")]
    public static void Apply()
    {
        // The names of the assets begin with their place
        List<WishSO> wishes = AssetDatabase.FindAssets("t:WishSO", new[] { Wishes }).Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<WishSO>).ToList();

        var order = wishes.SelectMany(wish => wish.newBalls).ToList();
        using (var canvas = new PrefabUtility.EditPrefabContentsScope(Canvas))
        {
            SerializedObject manager = new SerializedObject(canvas.prefabContentsRoot.GetComponentInChildren<WishManager>(true));
            SerializedProperty list = manager.FindProperty("_wishes");
            list.arraySize = wishes.Count;
            for (int i = 0; i < wishes.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = wishes[i];
            manager.ApplyModifiedPropertiesWithoutUndo();

            // The balls that the player finds alone come last
            SerializedProperty found = manager.FindProperty("_discoveries");
            for (int i = 0; i < found.arraySize; i++) order.Add((BallDataSO)found.GetArrayElementAtIndex(i).FindPropertyRelative("ball").objectReferenceValue);
        }

        using (var shop = new PrefabUtility.EditPrefabContentsScope(ShopPrefab))
        {
            // The balls that are sold from the start have no wish: they stay first
            BallShop[] slots = shop.prefabContentsRoot.GetComponentsInChildren<BallShop>(true);
            var sold = new HashSet<BallDataSO>();
            foreach (BallShop slot in slots.OrderBy(slot => order.IndexOf(slot.identity.BallData)))
            {
                if (sold.Add(slot.identity.BallData)) slot.transform.SetAsLastSibling();
                else UnityEngine.Object.DestroyImmediate(slot.gameObject);
            }
        }

        Debug.Log($"[WishJourneyTool] {wishes.Count} wishes are in the canvas, and the shop follows their order.");
    }
}
