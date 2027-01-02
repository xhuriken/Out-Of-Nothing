using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks the multi selection and the Multi Selector machine that opens it.
/// </summary>
public class InputSelectionTests : InputPlayModeBench
{
    private const string MachinePath = "Prefabs/Machines/MultiSelectorMachine.prefab";

    private DragSpy[] _spies;

    /// <summary>
    /// Draws a box around three objects, then drags them together.
    /// </summary>
    private IEnumerator StartMultiDrag()
    {
        Spawn<MultiSelectorMachine>(MachinePath, new Vector2(-8f, 0f));
        _spies = new[] { CreateSpy(new Vector2(0f, 0f)), CreateSpy(new Vector2(3f, 0f)), CreateSpy(new Vector2(0f, 3f)) };
        yield return null;

        yield return HoldKey(Key.LeftShift);
        yield return SetMouse(new Vector2(-2f, -2f), MouseButton.Right);
        yield return SetMouse(new Vector2(5f, 5f), MouseButton.Right);
        yield return SetMouse(new Vector2(5f, 5f));
        yield return HoldKey();

        yield return SetMouse(Vector2.zero, MouseButton.Right);
        foreach (DragSpy spy in _spies)
        {
            Assert.That(spy.StartCount, Is.EqualTo(1));
            Assert.That(spy.EndCount, Is.EqualTo(0));
        }
    }

    [UnityTest]
    public IEnumerator ClearingTheSelectionDuringAMultiDragEndsEachDragOnce()
    {
        yield return StartMultiDrag();

        Input.ClearSelection();
        yield return SetMouse(Vector2.zero);

        foreach (DragSpy spy in _spies)
        {
            Assert.That(spy.EndCount, Is.EqualTo(1));
            Assert.That(spy.GetComponent<SelectionHighlight>(), Is.Null);
            Assert.That(spy.GetComponent<HeldObjectWatcher>(), Is.Null);
        }
    }

    [UnityTest]
    public IEnumerator AnObjectThatLeavesAMultiDragDoesNotStopTheOthers()
    {
        yield return StartMultiDrag();

        _spies[1].gameObject.SetActive(false);
        yield return null;
        Assert.That(_spies[0].EndCount, Is.EqualTo(0));
        Assert.That(_spies[1].EndCount, Is.EqualTo(1));
        Assert.That(_spies[2].EndCount, Is.EqualTo(0));

        yield return SetMouse(Vector2.zero);
        foreach (DragSpy spy in _spies)
        {
            Assert.That(spy.EndCount, Is.EqualTo(1));
        }
    }

    [UnityTest]
    public IEnumerator ASelectionAndTheKeyOfTheFilterAreTold()
    {
        int selected = 0;
        SelectionFilter filter = SelectionFilter.All;
        void OnSelected(int count) => selected = count;
        void OnFilterChanged(SelectionFilter next) => filter = next;
        GameInputManager.Selected += OnSelected;
        GameInputManager.FilterChanged += OnFilterChanged;

        yield return StartMultiDrag();
        yield return SetMouse(Vector2.zero);
        yield return HoldKey(Key.C);
        yield return HoldKey();

        GameInputManager.Selected -= OnSelected;
        GameInputManager.FilterChanged -= OnFilterChanged;
        Assert.That(selected, Is.EqualTo(3));
        Assert.That(filter, Is.EqualTo(SelectionFilter.Balls));
    }

    /// <summary>
    /// The mouse is over nothing: the key turns all the selected machines off, then on again.
    /// </summary>
    [UnityTest]
    public IEnumerator TheKeyOfThePowerSwitchesTheSelection_OnTheEmptyGround()
    {
        MultiSelectorMachine selector = Spawn<MultiSelectorMachine>(MachinePath, new Vector2(-8f, 0f));
        GeneratorMachine[] generators = { Spawn<GeneratorMachine>("Prefabs/Machines/GeneratorMachine.prefab"), Spawn<GeneratorMachine>("Prefabs/Machines/GeneratorMachine.prefab", new Vector2(4f, 0f)) };
        generators[1].IsOn = false;
        yield return null;

        yield return HoldKey(Key.LeftShift);
        yield return SetMouse(new Vector2(-3f, -3f), MouseButton.Right);
        yield return SetMouse(new Vector2(7f, 4f), MouseButton.Right);
        yield return SetMouse(new Vector2(7f, 4f));
        yield return HoldKey();
        Assert.That(Input.SelectedMachines, Is.EqualTo(2));

        yield return SetMouse(new Vector2(0f, 7f));
        yield return HoldKey(Key.V);
        yield return HoldKey();
        Assert.That(generators[0].IsOn || generators[1].IsOn, Is.False);
        yield return HoldKey(Key.V);
        yield return HoldKey();
        Assert.That(generators[0].IsOn && generators[1].IsOn && selector.IsOn, Is.True);
    }

    [UnityTest]
    public IEnumerator MultiSelectorIsActiveOnlyWhileOneIsInTheScene()
    {
        Assert.That(MultiSelectorMachine.IsAnyActive, Is.False);

        MultiSelectorMachine first = Spawn<MultiSelectorMachine>(MachinePath, Vector2.left * 4f);
        MultiSelectorMachine second = Spawn<MultiSelectorMachine>(MachinePath, Vector2.right * 4f);
        Assert.That(MultiSelectorMachine.IsAnyActive, Is.True);

        first.gameObject.SetActive(false);
        Assert.That(MultiSelectorMachine.IsAnyActive, Is.True);

        Object.Destroy(second.gameObject);
        yield return null;
        Assert.That(MultiSelectorMachine.IsAnyActive, Is.False);

        first.gameObject.SetActive(true);
        Assert.That(MultiSelectorMachine.IsAnyActive, Is.True);

        first.gameObject.SetActive(false);
        Object.Destroy(first.gameObject);
        yield return null;
        Assert.That(MultiSelectorMachine.IsAnyActive, Is.False);
    }
}
