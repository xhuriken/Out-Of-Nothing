using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks that a started drag ends exactly once, whatever stops it.
/// </summary>
public class InputDragTests : InputPlayModeBench
{
    private DragSpy _spy;

    private IEnumerator StartDrag()
    {
        _spy = CreateSpy(Vector2.right);
        yield return null;
        yield return SetMouse(Vector2.right, MouseButton.Right);

        Assert.That(_spy.StartCount, Is.EqualTo(1));
        Assert.That(_spy.EndCount, Is.EqualTo(0));
        Assert.That(Input.CurrentDraggedObject, Is.SameAs(_spy));
    }

    private IEnumerator AssertDragEndedOnce()
    {
        yield return SetMouse(Vector2.right);
        Input.ForceDrop();
        Assert.That(_spy.EndCount, Is.EqualTo(1));
        Assert.That(Input.CurrentDraggedObject, Is.Null);
    }

    [UnityTest]
    public IEnumerator ReleasingTheButtonEndsTheDragOnce()
    {
        yield return StartDrag();
        yield return SetMouse(Vector2.right);
        Assert.That(_spy.EndCount, Is.EqualTo(1));
        yield return AssertDragEndedOnce();
    }

    [UnityTest]
    public IEnumerator DisablingTheObjectEndsTheDragOnce()
    {
        yield return StartDrag();
        _spy.gameObject.SetActive(false);
        Assert.That(_spy.EndCount, Is.EqualTo(1));

        // The object comes back in the same frame, like a pooled ball: it is no longer in the hand
        _spy.gameObject.SetActive(true);
        yield return null;
        yield return AssertDragEndedOnce();
    }

    [UnityTest]
    public IEnumerator DestroyingTheObjectEndsTheDragOnce()
    {
        yield return StartDrag();
        Object.Destroy(_spy.gameObject);
        yield return null;
        yield return AssertDragEndedOnce();
    }

    [UnityTest]
    public IEnumerator LosingTheFocusEndsTheDragOnce()
    {
        yield return StartDrag();
        Input.SendMessage("OnApplicationFocus", false);
        Assert.That(_spy.EndCount, Is.EqualTo(1));
        yield return null;
        yield return AssertDragEndedOnce();
    }

    [UnityTest]
    public IEnumerator UnpluggingTheMouseAndTheKeyboardEndsTheDragWithoutError()
    {
        Spawn<GameCursor>("Prefabs/CursorMouse.prefab");
        yield return StartDrag();
        InputSystem.RemoveDevice(Mouse);
        InputSystem.RemoveDevice(Keyboard);
        yield return Wait(0.1f);

        // An error in a frame would also fail the test
        Assert.That(_spy.EndCount, Is.EqualTo(1));
        Assert.That(Vector2.Distance(Input.GetCursorWorldPosition(), Vector2.right), Is.LessThan(0.05f));
    }

    /// <summary>
    /// With its key, a dragged machine goes through the others. It cannot stay inside one.
    /// </summary>
    [UnityTest]
    public IEnumerator Ghost_GoesThroughAMachine_AndNeverStaysInIt()
    {
        MachineEntity machine = Spawn<MachineEntity>("Prefabs/Machines/SmallBatteryMachine.prefab", new Vector2(-4f, 0f));
        MachineEntity other = Spawn<MachineEntity>("Prefabs/Machines/SmallBatteryMachine.prefab");
        yield return Wait(0.2f);

        yield return SetMouse(new Vector2(-4f, 0f), MouseButton.Right);
        yield return HoldKey(Key.G);
        yield return HoldKey();
        yield return MoveTo(new Vector2(-4f, 0f), new Vector2(4f, 0f));
        Assert.Less(Vector2.Distance(machine.transform.position, new Vector2(4f, 0f)), 0.2f, "nothing stops it");
        Assert.Less(other.transform.position.magnitude, 0.01f, "it pushes nothing");

        yield return MoveTo(new Vector2(4f, 0f), new Vector2(0.5f, 0f));
        yield return SetMouse(new Vector2(0.5f, 0f));
        yield return Wait(0.5f);
        Assert.IsTrue(machine.HasRoom, "it goes back out of the other one");
        Assert.AreEqual(0, machine.GetComponent<Rigidbody2D>().excludeLayers.value, "solid again");
    }

    private IEnumerator MoveTo(Vector2 start, Vector2 end)
    {
        for (float way = 0f; way < 1f; way += 0.04f) yield return SetMouse(Vector2.Lerp(start, end, way), MouseButton.Right);
        yield return SetMouse(end, MouseButton.Right);
        yield return Wait(0.3f);
    }
}
