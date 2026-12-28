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
}
