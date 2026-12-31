using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Puts the journey of Nothing in the prefabs, from the assets of the wishes: their list in the canvas, in the shop one slot
/// for each ball, and the pages of the journal, both in the order in which the wishes give them. It can run again each time the journey changes.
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
            JournalManager journal = canvas.prefabContentsRoot.GetComponentInChildren<JournalManager>(true);
            manager.FindProperty("_journal").objectReferenceValue = journal;
            manager.ApplyModifiedPropertiesWithoutUndo();
            SortJournal(journal, manager, wishes);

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

        Debug.Log($"[WishJourneyTool] {wishes.Count} wishes are in the canvas, and the shop and the journal follow their order.");
    }

    /// <summary>
    /// The balls, then the machines, each in the order in which the player gets them. What is still locked comes last.
    /// </summary>
    private static void SortJournal(JournalManager journal, SerializedObject manager, List<WishSO> wishes)
    {
        List<GameObject> journey = GetJourney(manager, wishes);
        List<ItemData> items = journal.Items.OrderBy(item => item.type).ThenBy(item => GetPlace(item, journey)).ToList();

        SerializedObject pages = new SerializedObject(journal);
        SerializedProperty list = pages.FindProperty("_items");
        for (int i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        pages.ApplyModifiedPropertiesWithoutUndo();
    }

    private static int GetPlace(ItemData item, List<GameObject> journey)
    {
        if (!item.isUnlocked) return int.MaxValue;

        int place = journey.IndexOf(item.previewPrefab);
        if (place >= 0) return place;

        // The black hole and the shop are there before the first wish. No wish gives the Sun: it is the end of the game
        bool isMachine = item.previewPrefab.TryGetComponent(out MachineEntity _);
        return isMachine ? journey.Count : -1;
    }

    /// <summary>
    /// Gives the prefabs of the balls and of the machines, in the order in which the player gets them.
    /// </summary>
    private static List<GameObject> GetJourney(SerializedObject manager, List<WishSO> wishes)
    {
        var journey = Read<BallDataSO>(manager, "_firstBalls").Select(GetPrefab).ToList();
        journey.AddRange(Read<CraftRecipeSO>(manager, "_firstRecipes").Select(recipe => recipe.resultPrefab));
        foreach (WishSO wish in wishes)
        {
            // The player makes the ball of a dream before Nothing gives anything for it
            if (wish.kind == WishKind.Dream) journey.AddRange(wish.balls.Select(GetPrefab));
            journey.AddRange(wish.newBalls.Select(GetPrefab));
            foreach (CraftRecipeSO recipe in wish.newRecipes)
            {
                journey.Add(recipe.resultPrefab);

                // A ball found without a wish comes from a machine, which knows it
                string[] parts = AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(recipe.resultPrefab), false);
                SerializedProperty found = manager.FindProperty("_discoveries");
                for (int i = 0; i < found.arraySize; i++)
                {
                    var ball = (BallDataSO)found.GetArrayElementAtIndex(i).FindPropertyRelative("ball").objectReferenceValue;
                    if (!parts.Contains(AssetDatabase.GetAssetPath(ball))) continue;

                    journey.Add(GetPrefab(ball));
                    journey.Add(((CraftRecipeSO)found.GetArrayElementAtIndex(i).FindPropertyRelative("recipe").objectReferenceValue).resultPrefab);
                }
            }
        }
        return journey;
    }

    private static GameObject GetPrefab(BallDataSO ball) => ball.prefab.gameObject;

    private static IEnumerable<T> Read<T>(SerializedObject target, string list) where T : UnityEngine.Object
    {
        SerializedProperty property = target.FindProperty(list);
        for (int i = 0; i < property.arraySize; i++) yield return (T)property.GetArrayElementAtIndex(i).objectReferenceValue;
    }
}
