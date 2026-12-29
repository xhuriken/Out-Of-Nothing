using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Checks that the wheel zooms as much from far as from close, and that the cursor keeps its size on the screen.
/// </summary>
public class CameraZoomTests : InputPlayModeBench
{
    private Camera _camera;

    private IEnumerator CreateView(float orthoSize)
    {
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab").SetSize(400f, 400f, 0.1f);
        _camera = Camera.main;
        _camera.orthographicSize = orthoSize;
        _camera.gameObject.AddComponent<CameraController>();
        yield return null;
    }

    /// <summary>
    /// Turns the wheel within one frame, waits for the end of the move and gives the size of the view compared to before.
    /// </summary>
    private IEnumerator Scroll(float notches, System.Action<float> onRatio)
    {
        float before = _camera.orthographicSize;
        InputSystem.QueueStateEvent(Mouse, new MouseState
        {
            position = _camera.WorldToScreenPoint(Vector3.zero),
            scroll = new Vector2(0f, notches)
        });
        yield return Wait(0.5f);
        onRatio(_camera.orthographicSize / before);
    }

    [UnityTest]
    public IEnumerator OneNotchZoomsTheSameFromCloseAndFromFar()
    {
        yield return CreateView(5f);
        float close = 0f;
        yield return Scroll(-1f, ratio => close = ratio);

        // Ten times farther
        CameraController.Instance.AnimateOrthoSize(50f, 0.1f);
        yield return Wait(0.3f);
        float far = 0f;
        yield return Scroll(-1f, ratio => far = ratio);

        Assert.That(close, Is.GreaterThan(1.05f));
        Assert.That(far, Is.EqualTo(close).Within(0.001f));
    }

    [UnityTest]
    public IEnumerator NotchesOfTheSameFrameAllCount()
    {
        yield return CreateView(10f);
        float one = 0f;
        yield return Scroll(-1f, ratio => one = ratio);
        float three = 0f;
        yield return Scroll(-3f, ratio => three = ratio);

        Assert.That(three, Is.EqualTo(one * one * one).Within(0.001f));
    }

    [UnityTest]
    public IEnumerator ViewGoesPastTheZone()
    {
        yield return CreateView(10f);
        GameZone.Instance.SetSize(35.5f, 20f, 0.1f);
        yield return Scroll(-40f, _ => { });

        CameraController controller = CameraController.Instance;
        Assert.That(_camera.orthographicSize, Is.EqualTo(controller.MaxDezoomSize).Within(0.01f));
        Assert.That(controller.MaxDezoomSize, Is.GreaterThan(controller.ZoneViewSize * 1.2f));
        Assert.That(((Vector2)_camera.transform.position).magnitude, Is.LessThan(0.01f), "the zone stays in the middle");
    }

    [UnityTest]
    public IEnumerator ZoneTakesTheShapeOfTheScreen()
    {
        Camera.main.aspect = 2f;
        GameZone zone = Spawn<GameZone>("Prefabs/Main/ZONE.prefab");
        yield return null;
        Assert.That(zone.Width, Is.EqualTo(zone.Height * 2f).Within(0.001f));

        // The size of a saved world stays as it was
        zone.SetSize(30f, 20f, 0.1f);
        Assert.That(new Vector2(zone.Width, zone.Height), Is.EqualTo(new Vector2(30f, 20f)));
    }

    [UnityTest]
    public IEnumerator CursorKeepsItsScreenSizeWhateverTheFirstView()
    {
        // Same start as StressFactories, far behind the 9.8 of the game
        yield return CreateView(45f);
        GameCursor cursor = Spawn<GameCursor>("Prefabs/CursorMouse.prefab");
        yield return null;
        Assert.That(cursor.transform.localScale.x / _camera.orthographicSize, Is.EqualTo(1f / 9.8f).Within(0.0001f));

        CameraController.Instance.AnimateOrthoSize(9.8f, 0.1f);
        yield return Wait(0.3f);
        Assert.That(cursor.transform.localScale.x, Is.EqualTo(1f).Within(0.0001f));
    }
}
