using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.TestTools;

/// <summary>
/// Checks what shakes the camera, how much from each zoom, and that the camera itself never moves.
/// </summary>
public class CameraShakeTests : BallPlayModeTests
{
    private const float ClosestView = 3f;
    private const float CloseView = 6f;
    private const float NormalView = 9.8f;
    private const float FarView = 40f;

    private Camera _camera;
    private PostProcessVolume _volume;

    // The effects follow the force of the shake
    private float Force => _volume.weight;

    private IEnumerator CreateView(float orthoSize)
    {
        Create("Main/ZONE");
        _camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        _camera.tag = "MainCamera";
        _camera.orthographic = true;
        _camera.orthographicSize = orthoSize;
        _camera.transform.position = new Vector3(0f, 0f, -10f);
        _camera.gameObject.AddComponent<CameraController>();
        _volume = Object.FindAnyObjectByType<CameraShake>(FindObjectsInactive.Include).GetComponent<PostProcessVolume>();
        yield return null;
    }

    [UnityTest]
    public IEnumerator Proximity_GoesFromTheClosestZoomToTheNormalView()
    {
        yield return CreateView(ClosestView);
        Assert.AreEqual(1f, CameraController.Proximity, 0.001f);

        _camera.orthographicSize = CloseView;
        Assert.That(CameraController.Proximity, Is.InRange(0.3f, 0.6f));

        _camera.orthographicSize = NormalView;
        Assert.AreEqual(0f, CameraController.Proximity);

        _camera.orthographicSize = FarView;
        Assert.AreEqual(0f, CameraController.Proximity);
    }

    [UnityTest]
    public IEnumerator Shock_IsStrongerFromCloseAndGoneFromTheNormalView([Values(NormalView, FarView)] float farView)
    {
        yield return CreateView(farView);
        var wave = Object.FindAnyObjectByType<Shockwaves>(FindObjectsInactive.Include).GetComponent<MeshRenderer>();
        Shockwaves.Emit(Vector2.zero, 2f, Color.white, Vector2.right);
        yield return null;
        Assert.AreEqual(0f, Force);
        Assert.IsFalse(wave.enabled);

        _camera.orthographicSize = CloseView;
        Shockwaves.Emit(Vector2.zero, 2f, Color.white, Vector2.right);
        yield return null;
        float close = Force;
        Assert.Greater(close, 0f);
        Assert.IsTrue(wave.enabled);

        _camera.orthographicSize = ClosestView;
        yield return null;
        Shockwaves.Emit(Vector2.zero, 2f, Color.white, Vector2.right);
        yield return null;
        Assert.Greater(Force, close);

        yield return new WaitForSecondsRealtime(0.6f);
        Assert.AreEqual(0f, Force);
    }

    [UnityTest]
    public IEnumerator Shock_IgnoresNormalBallsAndWhatIsOutOfTheView()
    {
        yield return CreateView(ClosestView);

        // The hardest impact of a normal ball
        Shockwaves.EmitImpact(Vector2.zero, Vector2.right * 25f, 1f, Color.red, true);
        yield return null;
        Assert.AreEqual(0f, Force);

        Shockwaves.EmitImpact(new Vector2(15f, 0f), Vector2.right * 25f, 2f, Color.red, true);
        yield return null;
        Assert.AreEqual(0f, Force);
    }

    [UnityTest]
    public IEnumerator WeakShock_DoesNotReplaceAStrongOne()
    {
        yield return CreateView(ClosestView);
        CameraShake.Shake(1f, 10f);
        CameraShake.Shake(0.2f, 0.01f);
        yield return null;
        yield return null;
        Assert.Greater(Force, 0.5f);
    }

    [UnityTest]
    public IEnumerator BrownBall_ShakesTheCameraWhenItSlams()
    {
        yield return CreateView(CloseView);
        _camera.transform.position = new Vector3(0f, GameZone.Instance.MinY + CloseView, -10f);
        Spawn("BrownBallSO", new Vector2(1f, 0f));

        float strongest = 0f;
        for (float end = Time.time + 3f; Time.time < end;)
        {
            yield return null;
            strongest = Mathf.Max(strongest, Force);
        }
        Debug.Log($"[CameraShakeTests] Force of a brown ball that slams, close view: {strongest:F2}");
        Assert.Greater(strongest, 0.1f);
    }

    [UnityTest]
    public IEnumerator Shake_MovesThePictureAndNotTheCamera()
    {
        yield return CreateView(NormalView);
        Vector3 position = _camera.transform.position;
        Vector3 aim = _camera.WorldToViewportPoint(Vector3.one);

        // The shake was there first, so this reads the picture after it
        CameraShake.Shake(1f, 10f);
        float moved = 0f;
        Camera.CameraCallback read = camera => moved = Mathf.Max(moved, Vector2.Distance(aim, camera.WorldToViewportPoint(Vector3.one)));
        Camera.onPreCull += read;
        _camera.targetTexture = new RenderTexture(160, 90, 24);
        aim = _camera.WorldToViewportPoint(Vector3.one);
        for (int i = 0; i < 20; i++)
        {
            yield return new WaitForSecondsRealtime(0.01f);
            _camera.Render();
        }
        Camera.onPreCull -= read;

        Assert.Greater(moved, 0.001f);
        Assert.AreEqual(position, _camera.transform.position);
        Assert.Less(Vector2.Distance(aim, _camera.WorldToViewportPoint(Vector3.one)), 0.0001f);
    }
}
