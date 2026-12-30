using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Checks that the SaveManager prefab knows everything a save can hold.
/// </summary>
public class SaveManagerPrefabTests
{
    private const string PrefabPath = "Assets/_Project/Prefabs/Managers/SaveManager.prefab";

    // No recipe makes them, so no save can hold them. The shield comes and goes with a quasar, the targets are out of the game for now
    private static readonly string[] UnsavedMachines = { "ShieldMachine", "PinballCopyTarget", "PinballTimeTarget", "PinballGoldTarget" };

    [Test]
    public void EveryMachinePrefab_CanBeLoaded()
    {
        List<GameObject> machines = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(prefab => prefab.GetComponent<MachineEntity>() != null && !UnsavedMachines.Contains(prefab.name))
            .ToList();

        Assert.IsNotEmpty(machines);
        CollectionAssert.AreEquivalent(machines, ReadList<GameObject>("_machinePrefabs"));
        CollectionAssert.AllItemsAreUnique(machines.Select(prefab => prefab.name));

        foreach (GameObject machine in machines)
        {
            Assert.AreEqual(machine.name, WorldCapture.GetPrefabName(machine.name + "(Clone)"));
            Assert.AreEqual(machine.name, WorldCapture.GetPrefabName(machine.name + " (1)"));
        }
    }

    [Test]
    public void EveryBallType_CanBeLoaded()
    {
        // The Nightmare Ball is never saved: nothing is saved while it is there
        List<BallDataSO> types = AssetDatabase.FindAssets("t:BallDataSO")
            .Select(guid => AssetDatabase.LoadAssetAtPath<BallDataSO>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(type => type.id != "NightmareBall")
            .ToList();

        Assert.IsNotEmpty(types);
        CollectionAssert.AreEquivalent(types, ReadList<BallDataSO>("_ballDataList"));
        CollectionAssert.AllItemsAreUnique(types.Select(type => type.id));
    }

    /// <summary>
    /// Reads a list of assets from the SaveManager prefab.
    /// </summary>
    public static List<T> ReadList<T>(string field) where T : Object
    {
        SaveManager manager = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<SaveManager>();
        SerializedProperty list = new SerializedObject(manager).FindProperty(field);
        return Enumerable.Range(0, list.arraySize).Select(i => (T)list.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
    }
}
