using DG.Tweening;
using UnityEngine;

/// <summary>
/// The Black Hole turns into the Nightmare Ball, and comes back if the player gives up.
/// </summary>
public class NightmareSequence
{
    // The view comes to the hole, close enough to see the eye and far enough to see the world lose its colors
    private const float MinViewSize = 14f;
    private const float MaxViewSize = 22f;
    private const float ViewDuration = 1.4f;

    // The hole closes under the black disc of the ball
    private const float CloseDuration = 0.9f;

    private const float BounceDuration = 0.7f;
    private const float BounceSize = 0.09f;

    // Without a hole, the ball comes out of a small point
    private const float PointRadius = 0.05f;
    private const float PointGround = 3f;

    private BlackHole _blackHole;
    private BlackHoleVisuals _visuals;

    /// <summary>
    /// True from the start of the nightmare until the Black Hole is back.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Puts the Nightmare Ball in the place of the Black Hole, or at the center of the view if there is none.
    /// </summary>
    public void Begin(GameObject nightmareBallPrefab)
    {
        IsRunning = true;
        _blackHole = Object.FindAnyObjectByType<BlackHole>();

        Camera camera = Camera.main;
        Vector2 center = _blackHole != null ? (Vector2)_blackHole.transform.position : camera != null ? (Vector2)camera.transform.position : Vector2.zero;
        float viewSize = Mathf.Clamp(camera != null ? camera.orthographicSize : MaxViewSize, MinViewSize, MaxViewSize);
        if (CameraController.Instance != null) CameraController.Instance.LockOn(center, viewSize, ViewDuration);

        GameObject ball = Object.Instantiate(nightmareBallPrefab, center, Quaternion.identity);
        if (_blackHole == null)
        {
            if (ball.TryGetComponent(out NightmareBall newEye)) newEye.Rise(PointRadius, PointGround, viewSize);
            return;
        }

        _blackHole.GetComponent<BlackHolePhysics>().enabled = false;

        // It can still be in its birth: it closes from what it shows now
        _visuals = _blackHole.GetComponent<BlackHoleVisuals>();
        float opening = _visuals.Opening;
        float inside = _visuals.Inside;
        float groundReach = _visuals.GroundReach;
        _blackHole.FinishAppearing();
        _visuals.Open(opening, inside, groundReach);
        if (ball.TryGetComponent(out NightmareBall eye))
        {
            // The ball now pulls the ground, in the same way
            eye.Rise(Mathf.Max(PointRadius, _visuals.BackgroundDisc.Radius), _visuals.Ground.Radius, viewSize);
            groundReach = 0f;
        }

        DOVirtual.Float(1f, 0f, CloseDuration, left => _visuals.Open(opening * left, inside * left, groundReach * left))
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .OnComplete(() => _blackHole.gameObject.SetActive(false));
    }

    /// <summary>
    /// Gives the Black Hole back, in its place and at its size, with a small bounce. The ball already has its shape and its filaments.
    /// </summary>
    public void Cancel()
    {
        if (CameraController.Instance != null) CameraController.Instance.Unlock();
        if (_blackHole == null)
        {
            IsRunning = false;
            return;
        }

        _blackHole.gameObject.SetActive(true);
        _visuals.Open(1f, 1f, 1f);
        Sequence restore = DOTween.Sequence().SetUpdate(true).SetLink(_blackHole.gameObject);

        restore.Append(DOVirtual.Float(0f, 1f, BounceDuration, time =>
        {
            float bounce = 1f + BounceSize * Mathf.Sin(time * 4f * Mathf.PI) * (1f - time) * (1f - time);
            _visuals.Open(bounce, bounce, 1f);
        }).SetEase(Ease.Linear));

        restore.OnComplete(() =>
        {
            _visuals.Open(1f, 1f, 1f);

            // The attraction only comes back with the final size
            _blackHole.GetComponent<BlackHolePhysics>().enabled = true;
            IsRunning = false;
        });
    }
}
