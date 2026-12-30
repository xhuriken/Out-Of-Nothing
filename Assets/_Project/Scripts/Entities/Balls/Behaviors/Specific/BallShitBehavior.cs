using System;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The BallShit: what a machine makes with the wrong balls. A dull gray ball without life, that gives no points.
/// One click turns it into dust, by hand or in a Clicker.
/// It has one use: it attracts the black balls before anything else, from anywhere in the zone.
/// </summary>
[Serializable]
public class BallShitBehavior : BallBehavior
{
    [SerializeField] private ParticleSystem _dust;
    [SerializeField]
    [Tooltip("Grains of dust. The farther the view, the fewer there are.")]
    private int _grainCount = 260;

    // The ball crumbles from one side to the other, then the grains fly for a while
    private const float CrumbleDuration = 0.4f;
    private const float MaxGrainLifetime = 1.3f;

    private static readonly Color DarkGrain = new Color(0.22f, 0.22f, 0.21f);
    private static readonly Color LightGrain = new Color(0.55f, 0.54f, 0.5f);

    /// <summary>
    /// It has no life left to bounce.
    /// </summary>
    public override void OnClick(BallEntity ball) { }

    /// <summary>
    /// The first click is the last one: the ball ends its life instead of splitting.
    /// </summary>
    public override void OnDuplicate(BallEntity ball)
    {
        ball.Lock();

        Vector2 wind = Random.insideUnitCircle.normalized;
        float shown = 0f;
        DOTween.Sequence().SetTarget(ball)
            .Append(DOVirtual.Float(0f, 1f, CrumbleDuration, progress =>
            {
                ThrowGrains(ball, wind, shown, progress);
                shown = progress;
                Show(ball, 1f - progress);
            }).SetEase(Ease.InQuad))
            .AppendInterval(MaxGrainLifetime)
            .OnComplete(() => BallPoolManager.Instance.ReleaseBall(ball));
    }

    /// <summary>
    /// Fades the two colors that every ball has. The pool gives them back.
    /// </summary>
    private static void Show(BallEntity ball, float alpha)
    {
        Color inner = ball.Data.color * 0.7f;
        Color outer = ball.Data.color;
        inner.a *= alpha;
        outer.a *= alpha;
        ball.Renderer.ColorInner = inner;
        ball.Renderer.ColorOuter = outer;
    }

    /// <summary>
    /// Throws the grains of a slice of the ball. The slices go against the wind, which carries the grains away.
    /// </summary>
    private void ThrowGrains(BallEntity ball, Vector2 wind, float from, float to)
    {
        float count = _grainCount * (1f - CameraController.Simplicity);
        int grains = Mathf.RoundToInt(count * to) - Mathf.RoundToInt(count * from);
        Vector2 side = Vector2.Perpendicular(wind);
        float radius = ball.Collider.radius;
        for (int i = 0; i < grains; i++)
        {
            float along = Mathf.Lerp(1f, -1f, Random.Range(from, to));
            float across = Random.Range(-1f, 1f) * Mathf.Sqrt(1f - along * along);
            _dust.Emit(new ParticleSystem.EmitParams
            {
                position = ball.transform.position + (Vector3)((wind * along + side * across) * radius),
                velocity = wind * Random.Range(0.3f, 1.4f) + Random.insideUnitCircle * 0.35f,
                startLifetime = Random.Range(0.5f, MaxGrainLifetime),
                startSize = Random.Range(0.014f, 0.042f),
                startColor = Color.Lerp(DarkGrain, LightGrain, Random.value)
            }, 1);
        }
    }
}
