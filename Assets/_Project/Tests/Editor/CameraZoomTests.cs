using System.Collections;
using NUnit.Framework;
using Shapes;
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

    /// <summary>
    /// The bar fades in real time, which the length of the test frames does not change.
    /// </summary>
    private static IEnumerator WaitRealTime(float seconds)
    {
        for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return null;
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
    public IEnumerator VisualsGetSimplerWithTheDistance_WithoutAJump()
    {
        Assert.AreEqual(0f, CameraController.Simplicity, "no camera controller: all the details");
        yield return CreateView(5f);
        float normal = CameraController.Instance.NormalViewSize;
        Assert.AreEqual(0f, CameraController.Simplicity);

        float before = 0f;
        for (float size = normal; size < normal * 4f; size *= 1.05f)
        {
            _camera.orthographicSize = size;
            yield return null;
            Assert.That(CameraController.Simplicity - before, Is.InRange(0f, 0.1f));
            Assert.AreEqual(CameraController.Simplicity, Shader.GetGlobalFloat("_Simplicity"), 0.001f);
            before = CameraController.Simplicity;
        }
        Assert.AreEqual(1f, before);

        Object.Destroy(CameraController.Instance);
        yield return null;
        Assert.AreEqual(0f, Shader.GetGlobalFloat("_Simplicity"), "the shaders keep what they got last");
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
    public IEnumerator ViewGoesFartherPastTheWallsFromClose()
    {
        yield return CreateView(3f);
        GameZone.Instance.SetSize(35.5f, 20f, 0.1f);

        // Part of the screen that is behind the right wall when the camera goes as far as it can
        float[] outside = new float[2];
        float[] sizes = { 3f, 9.8f };
        for (int i = 0; i < sizes.Length; i++)
        {
            _camera.orthographicSize = sizes[i];
            _camera.transform.position = new Vector3(500f, 0f, -10f);
            yield return null;
            outside[i] = 1f - _camera.WorldToViewportPoint(new Vector3(GameZone.Instance.MaxX, 0f)).x;
        }

        Assert.That(outside[0], Is.InRange(0.25f, 0.45f));
        Assert.That(outside[1], Is.InRange(0.1f, outside[0]));
    }

    [UnityTest]
    public IEnumerator ZoomBarMovesTheSameForEachNotchThenHides()
    {
        yield return CreateView(9.8f);
        GameObject bar = Object.Instantiate(Load<GameObject>("Prefabs/Canvas.prefab").transform.Find("ZoomBar").gameObject);
        Transform thumb = bar.transform.Find("Thumb");
        yield return null;
        Assert.That(bar.GetComponent<ShapeGroup>().Color.a, Is.Zero, "hidden until the zoom changes");

        float start = thumb.localPosition.y;
        yield return Scroll(-1f, _ => { });
        float firstStep = start - thumb.localPosition.y;
        Assert.That(bar.GetComponent<ShapeGroup>().Color.a, Is.GreaterThan(0f), "it shows while the zoom changes");

        yield return Scroll(-6f, _ => { });
        float far = thumb.localPosition.y;
        yield return Scroll(-1f, _ => { });
        Assert.That(firstStep, Is.GreaterThan(1f));
        Assert.That(far - thumb.localPosition.y, Is.EqualTo(firstStep).Within(0.05f));

        yield return WaitRealTime(1.2f);
        Assert.That(bar.GetComponent<ShapeGroup>().Color.a, Is.Zero, "gone once the zoom rests");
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
