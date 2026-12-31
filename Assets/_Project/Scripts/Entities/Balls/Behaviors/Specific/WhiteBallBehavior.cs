using System;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// Behavior for the White Ball.
/// Expands the scale of the playfield when it receives its maximum clicks (which triggers OnDuplicate).
/// </summary>
[Serializable]
public class WhiteBallBehavior : BallBehavior
{
    // The zone grows by a quarter
    private const float ZoneGrowth = 1.25f;

    [SerializeField] private float _expansionDuration = 1.5f;

    [Tooltip("Strength of the shockwave when the zone grows: 1 for the hardest impact of a normal ball.")]
    [SerializeField] private float _blastWave = 3f;

    [Header("Camera Animation Settings")]
    [Tooltip("The Ease type used for the camera zoom out animation on explosion.")]
    [SerializeField] private Ease _cameraEaseType = Ease.OutElastic;

    [Tooltip("The bounce strength/overshoot of the elastic camera animation (if using an elastic ease).")]
    [SerializeField] private float _cameraElasticAmplitude = 1.0f;

    [Tooltip("The frequency of bounces in the elastic camera animation (if using an elastic ease).")]
    [SerializeField] private float _cameraElasticPeriod = 0.3f;

    // Its growth is already in the zone: only its animation is left
    private bool _isUsed;

    /// <summary>
    /// Counts the white balls in the game, and the ones that already made the zone larger, from its size.
    /// </summary>
    public static int CountAll()
    {
        int count = GameZone.Instance == null ? 0 : Mathf.Max(0, Mathf.RoundToInt(Mathf.Log(GameZone.Instance.Growth, ZoneGrowth)));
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

    public override void OnDuplicate(BallEntity ball)
    {
        _isUsed = true;
        if (GameZone.Instance != null)
        {
            GameZone.Instance.ExpandScale(ZoneGrowth, _expansionDuration);

            // Expel the camera at the same speed/duration to fit the new GameZone size
            if (CameraController.Instance != null)
            {
                float targetOrtho = CameraController.Instance.ZoneViewSize * ZoneGrowth;
                CameraController.Instance.AnimateOrthoSize(targetOrtho, _expansionDuration, _cameraEaseType, _cameraElasticAmplitude, _cameraElasticPeriod);
            }
        }
        else
        {
            Debug.LogWarning("[WhiteBallBehavior] GameZone.Instance is missing!");
        }

        Shockwaves.Emit(ball.transform.position, _blastWave, ball.Data.color);

        // Lock the ball physics, disable its collider, and start the expansion animation
        ball.Lock();

        float duration = _expansionDuration;
        Color startColorInner = ball.Renderer.ColorInner;
        Color startColorOuter = ball.Renderer.ColorOuter;

        // Tween scale to grow "to infinity" (very large value)
        ball.transform.DOScale(Vector3.one * 150f, duration).SetEase(Ease.OutQuad);

        // Tween colors to fade out (alpha -> 0). The ball owns these tweens: they end with it.
        DOTween.To(() => ball.Renderer.ColorInner, x => ball.Renderer.ColorInner = x, new Color(startColorInner.r, startColorInner.g, startColorInner.b, 0f), duration).SetEase(Ease.OutQuad).SetTarget(ball);
        DOTween.To(() => ball.Renderer.ColorOuter, x => ball.Renderer.ColorOuter = x, new Color(startColorOuter.r, startColorOuter.g, startColorOuter.b, 0f), duration).SetEase(Ease.OutQuad).SetTarget(ball)
            .OnComplete(() =>
            {
                // Release/recycle the white ball back to the pool. It gets its scale and colors back there.
                if (BallPoolManager.Instance != null)
                {
                    BallPoolManager.Instance.ReleaseBall(ball);
                }
                else
                {
                    Destroy(ball.gameObject);
                }
            });
    }
}
