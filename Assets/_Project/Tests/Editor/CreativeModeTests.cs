using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// The creative panel: it holds everything, and gives it to the hand of the player.
/// </summary>
public class CreativeModeTests : InputPlayModeBench
{
    private const Key ToggleKey = Key.T;

    [Test]
    public void Panel_HasEveryBallAndMachineOfTheSave()
    {
        HashSet<Object> offered = new HashSet<Object>();
        SerializedProperty items = new SerializedObject(Load<GameObject>("Prefabs/Managers/GameInputManager.prefab").GetComponentInChildren<CreativeMode>(true)).FindProperty("_items");
        for (int i = 0; i < items.arraySize; i++)
        {
            SerializedProperty item = items.GetArrayElementAtIndex(i);
            GameObject prefab = item.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
            offered.Add(item.FindPropertyRelative("ball").objectReferenceValue);
            offered.Add(prefab);
            if (prefab != null && prefab.TryGetComponent(out BallEntity ball)) offered.Add(ball.Data);
            Assert.IsNotNull(item.FindPropertyRelative("icon").objectReferenceValue, item.FindPropertyRelative("name").stringValue);
        }

        SerializedObject save = new SerializedObject(Load<GameObject>("Prefabs/Managers/SaveManager.prefab").GetComponentInChildren<SaveManager>(true));
        foreach (string list in new[] { "_ballDataList", "_machinePrefabs" })
        {
            SerializedProperty things = save.FindProperty(list);
            for (int i = 0; i < things.arraySize; i++)
            {
                Object thing = things.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsTrue(offered.Contains(thing), thing.name + " is not in the creative panel");
            }
        }
    }

    [UnityTest]
    public IEnumerator Slot_GivesTheObjectToTheHand_ThenDropsIt()
    {
        yield return OpenPanel();
        yield return DragOut("Slot Red ball", new Vector2(6f, 0f));

        BallEntity ball = Object.FindAnyObjectByType<BallEntity>();
        Assert.IsNotNull(ball);
        Assert.IsTrue(ball.IsBeingDragged);
        Assert.Less(Vector2.Distance(ball.Rb.position, new Vector2(6f, 0f)), 0.5f);

        yield return SetMouse(new Vector2(6f, 0f));
        yield return null;
        Assert.IsFalse(ball.IsBeingDragged);
        Assert.IsTrue(ball.isActiveAndEnabled);
    }

    [UnityTest]
    public IEnumerator DroppedOnThePanel_TheObjectDisappears()
    {
        yield return OpenPanel();
        yield return DragOut("Slot Bumper", new Vector2(6f, 0f));
        Assert.IsNotNull(Object.FindAnyObjectByType<BumperMachine>());

        Vector2 slot = GameObject.Find("Slot Bumper").transform.position;
        yield return SetMouse(slot, MouseButton.Left);
        yield return SetMouse(slot);
        yield return null;
        yield return null;
        Assert.IsNull(Object.FindAnyObjectByType<BumperMachine>());
    }

    private IEnumerator OpenPanel()
    {
        yield return SetMouse(Vector2.zero);
        yield return HoldKey(ToggleKey);
        yield return HoldKey();
        yield return Wait(0.5f);
    }

    private IEnumerator DragOut(string slotName, Vector2 place)
    {
        Vector2 slot = GameObject.Find(slotName).transform.position;
        yield return SetMouse(slot);
        yield return SetMouse(slot, MouseButton.Left);
        yield return SetMouse(place, MouseButton.Left);
        yield return Wait(0.3f);
    }
}
