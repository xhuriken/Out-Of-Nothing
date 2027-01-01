using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The BallShit: what a machine makes with the wrong balls. A dull gray ball without life, that gives no points.
/// One click turns it into dust, by hand or in a Clicker.
/// A dead black ball leaves a big one: the bigger it was, the higher the level. A click breaks it in three of the level below, down to the normal ones.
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

    // Three pieces have the same surface as the ball they come from
    private const int PieceCount = 3;
    private const int MaxLevel = 3;

    // The pieces start next to each other, this far from the center in parts of the radius
    private const float PieceDistance = 0.68f;
    private const float PieceSpeed = 5f;
    private const float PieceGrains = 0.12f;
    private const float BreakDuration = 0.2f;
    private const float BreakSwell = 1.12f;
    private const float BreakTremble = 0.06f;
    private const float BreakWave = 0.25f;

    // A piece made inside a machine goes through it for a moment
    private const float MachineRadius = 0.1f;
    private const float MachineIgnoreDuration = 0.6f;

    private static readonly List<Collider2D> _machines = new List<Collider2D>();

    private static readonly Color DarkGrain = new Color(0.22f, 0.22f, 0.21f);
    private static readonly Color LightGrain = new Color(0.55f, 0.54f, 0.5f);

    private BallEntity _me;
    private int _level;

    /// <summary>
    /// Number of times it breaks before the dust. 0 for a normal one.
    /// </summary>
    public int Level
    {
        get => _level;
        set
        {
            _level = value;
            var ring = _me.Renderer;
            ring.Radius = _me.Data.radius * GetSize(value);
            _me.Collider.radius = ring.Radius + ring.Thickness * 0.5f;
        }
    }

    /// <summary>
    /// Size of a level, in times the normal one.
    /// </summary>
    public static float GetSize(int level) => Mathf.Pow(PieceCount, level * 0.5f);

    /// <summary>
    /// Finds the biggest level that fits in a size, in times the normal one.
    /// </summary>
    public static int FindLevel(float size) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(size, PieceCount) * 2f), 0, MaxLevel);

    /// <summary>
    /// Gives it its normal size. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _me = ball;
        Level = 0;
    }

    /// <summary>
    /// It has no life left to bounce.
    /// </summary>
    public override void OnClick(BallEntity ball) { }

    public override bool CanBeCut => false;

    /// <summary>
    /// The first click is the last one: the ball ends its life instead of splitting. A big one leaves its pieces.
    /// </summary>
    public override void OnDuplicate(BallEntity ball)
    {
        ball.Lock();
        if (Level > 0)
        {
            DOTween.Sequence().SetTarget(ball)
                .Append(ball.transform.DOScale(BreakSwell, BreakDuration).SetEase(Ease.InQuad))
                .Join(ball.transform.DOShakePosition(BreakDuration, BreakTremble, 40))
                .OnComplete(() => Break(ball));
            return;
        }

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
    /// Replaces the ball by its pieces, which fly apart.
    /// </summary>
    private void Break(BallEntity ball)
    {
        Vector2 center = ball.transform.position;
        float distance = ball.Collider.radius * PieceDistance;
        float angle = Random.Range(0f, 360f);
        FindMachines(center);
        for (int i = 0; i < PieceCount; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, angle + 360f / PieceCount * i) * Vector2.right;
            BallEntity piece = BallPoolManager.Instance.SpawnBall(ball.Data, center + direction * distance);
            if (piece == null) continue;

            BallShitBehavior behavior = (BallShitBehavior)piece.Behavior;
            behavior.Level = Level - 1;
            if (GameZone.Instance != null)
            {
                Vector2 inside = GameZone.Instance.Clamp(center + direction * distance, piece.Collider.radius);
                piece.transform.position = inside;
                piece.Rb.position = inside;
            }
            foreach (Collider2D machine in _machines) piece.IgnoreCollisionFor(machine, MachineIgnoreDuration);
            behavior.ThrowGrains(piece, direction, 0f, PieceGrains);
            piece.Throw(direction * PieceSpeed);
            piece.StopRolling(); // They stay together
        }
        Shockwaves.Emit(center, BreakWave * GetSize(Level), ball.Data.color);
        BallPoolManager.Instance.ReleaseBall(ball);
    }

    /// <summary>
    /// Finds the solid parts of a machine that broke the ball.
    /// </summary>
    private static void FindMachines(Vector2 center)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapCircle(center, MachineRadius, filter, _machines);
        _machines.RemoveAll(collider => collider.GetComponentInParent<MachineEntity>() == null);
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
