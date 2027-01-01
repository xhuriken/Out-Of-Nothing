using System;
using UnityEngine;
using DG.Tweening;
using DG.Tweening.Core;

/// <summary>
/// Behavior for the White Ball.
/// Expands the scale of the playfield when it receives its maximum clicks (which triggers OnDuplicate).
/// </summary>
[Serializable]
public class WhiteBallBehavior : BallBehavior
{
    // The zone grows by a quarter
    private const float ZoneGrowth = 1.25f;

    [Tooltip("Seconds the zone needs to grow.")]
    [SerializeField] private float _expansionDuration = 1.5f;

    [Tooltip("Shake of the camera when the wave leaves the ball: 1 for the strongest one.")]
    [SerializeField, Range(0f, 1f)] private float _shake = 0.5f;

    [Header("Burst of the ball")]
    [SerializeField] private float _burstDuration = 0.4f;
    [Tooltip("Size of the ball when it is gone.")]
    [SerializeField] private float _burstScale = 5f;

    [Header("Camera")]
    [Tooltip("Seconds the camera waits: the player sees the first wall give way before the view opens.")]
    [SerializeField] private float _cameraDelay = 0.3f;
    [SerializeField] private float _cameraDuration = 1.1f;
    [Tooltip("How far the view goes past its new size before it comes back.")]
    [SerializeField] private float _cameraOvershoot = 1f;

    // Its growth is already in the zone: only its animation is left
    private bool _isUsed;

    /// <summary>
    /// Counts the white balls in the game, and the ones that already made the zone larger, from its size. The pushes of the black hole do not make the next ball more expensive.
    /// </summary>
    public static int CountAll()
    {
        int count = GameZone.Instance == null ? 0 : Mathf.Max(0, Mathf.RoundToInt(Mathf.Log(GameZone.Instance.Growth / GameZone.Instance.PushGrowth, ZoneGrowth)));
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (ball.Behavior is WhiteBallBehavior { _isUsed: false }) count++;
        }
        return count;
    }

    public override void Initialize(BallEntity ball)
    {
        _isUsed = false;
    }

    /// <summary>
    /// Each click fills the ball with light, and lights more ground around it.
    /// </summary>
    public override void OnClick(BallEntity ball)
    {
        base.OnClick(ball);
        float progress = (float)ball.CurrentClickCount / ball.Data.clicksRequiredForDuplication;
        ball.Renderer.ColorInner = Color.Lerp(ball.Data.color * 0.7f, ball.Data.color, progress);
        ZoneWave.Warm(ball);
    }

    public override bool CanBeCut => false;

    public override void OnDuplicate(BallEntity ball)
    {
        _isUsed = true;
        if (GameZone.Instance != null)
        {
            // Read before the zone starts to grow
            if (CameraController.Instance != null)
            {
                float viewSize = CameraController.Instance.ZoneViewSize * ZoneGrowth;
                CameraController.Instance.AnimateOrthoSize(viewSize, _cameraDuration, Ease.OutBack, _cameraOvershoot, _cameraDelay);
            }
            GameZone.Instance.ExpandScale(ZoneGrowth, _expansionDuration, ball.transform.position);
        }
        else
        {
            Debug.LogWarning("[WhiteBallBehavior] GameZone.Instance is missing!");
        }
        CameraShake.Shake(_shake, _burstDuration);

        // The ball opens and is gone: the wave goes on without it
        ball.Lock();
        ball.transform.DOScale(Vector3.one * _burstScale, _burstDuration).SetEase(Ease.OutQuad);

        // The ball owns these tweens: they end with it
        FadeOut(ball, () => ball.Renderer.ColorInner, color => ball.Renderer.ColorInner = color);
        FadeOut(ball, () => ball.Renderer.ColorOuter, color => ball.Renderer.ColorOuter = color)
            .OnComplete(() =>
            {
                // Back to the pool, where it gets its scale and its colors again
                if (BallPoolManager.Instance != null) BallPoolManager.Instance.ReleaseBall(ball);
                else Destroy(ball.gameObject);
            });
    }

    private Tween FadeOut(BallEntity ball, DOGetter<Color> getter, DOSetter<Color> setter)
    {
        Color end = getter();
        end.a = 0f;
        return DOTween.To(getter, setter, end, _burstDuration).SetEase(Ease.OutQuad).SetTarget(ball);
    }
}
