using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks the new controls: the left button clicks or takes, the right one puts back, and Ctrl Z takes a move back.
/// </summary>
public class NewControlsTests : InputPlayModeBench
{
    private static readonly Vector2 Far = new Vector2(4f, 2f);

    private DragSpy _spy;

    private IEnumerator Prepare()
    {
        GameSettings.Try(SettingId.Controls, GameSettings.NewControls);
        _spy = CreateSpy(Vector2.zero);
        yield return null;
    }

    private IEnumerator Take()
    {
        yield return Prepare();
        yield return SetMouse(Vector2.zero, MouseButton.Left);
        yield return SetMouse(Far, MouseButton.Left);
        yield return null;
        Assert.That(_spy.StartCount, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator AShortClickTakesNothing()
    {
        yield return Prepare();
        yield return SetMouse(Vector2.zero, MouseButton.Left);
        yield return SetMouse(Vector2.zero);
        Assert.That(_spy.StartCount, Is.EqualTo(0));
    }

    [UnityTest]
    public IEnumerator TheLeftButtonTakesOnceTheMouseMoves()
    {
        yield return Take();
        Assert.That(_spy.EndCount, Is.EqualTo(0));
        yield return SetMouse(Far);
        Assert.That(_spy.EndCount, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator TheRightButtonPutsBackWhatTheHandHolds()
    {
        yield return Take();
        _spy.transform.position = Far;
        InputSystem.QueueStateEvent(Mouse, new MouseState { position = Camera.main.WorldToScreenPoint(Far) }.WithButton(MouseButton.Left).WithButton(MouseButton.Right));
        yield return Wait(0.8f);
        Assert.That(_spy.EndCount, Is.EqualTo(1));
        Assert.That(Vector2.Distance(_spy.transform.position, Vector2.zero), Is.LessThan(0.05f));
    }

    [UnityTest]
    public IEnumerator UndoBringsAMoveBack()
    {
        yield return Take();
        _spy.transform.position = Far;
        yield return SetMouse(Far);

        InputSystem.QueueStateEvent(Keyboard, new KeyboardState(Key.LeftCtrl, Key.Z));
        yield return Wait(0.8f);
        Assert.That(Vector2.Distance(_spy.transform.position, Vector2.zero), Is.LessThan(0.05f));
        Assert.That(_spy.EndCount, Is.EqualTo(2));
    }
}
