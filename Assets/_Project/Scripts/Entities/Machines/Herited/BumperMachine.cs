using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// A machine that push balls on contact.
/// Requires no energy or storage. It also works in the hand of the player.
/// Improved with a ball, it takes the color of this ball and pushes nothing else: the others go through it.
/// With a timer or a pearl, it is only lit on their beat. The rest of the time it is dark, and every ball goes through it.
/// Its solid collider only stops machines (Exclude Layers on the prefab): balls go through it and meet the "Bumper" trigger.
/// </summary>
public class BumperMachine : TimedMachine
{
    public enum BumperPushDirection
    {
        BumperFacingUp,
        BumperFacingDown
    }

    [Header("Bumper Settings")]
    [SerializeField] private float _repulsionForce = 10f;
    [SerializeField] private BumperPushDirection _pushDirectionMode = BumperPushDirection.BumperFacingDown;
    [SerializeField] private Vector2 _localCenterOffset = new Vector2(0f, -0.4f);
    [SerializeField]
    [Tooltip("The only ball the bumper pushes. Empty: it pushes them all.")]
    private BallDataSO _filter;

    [Header("Animation Settings")]
    [SerializeField]
    [Tooltip("Child that grows when the bumper pushes. Never the root: the colliders must keep their shape.")]
    private Transform _visual;
    [SerializeField] private float _bumpScale = 1.15f;
    [SerializeField] private float _bumpDuration = 0.23f;

    [Header("Color")]
    [SerializeField]
    [Tooltip("Edge of the arrow. It takes a darker shade of the color.")]
    private ShapeRenderer _edge;
    [SerializeField] private ShapeRenderer _heart;

    private const float EdgeShade = 0.65f;
    private const float ColorDuration = 0.3f;

    // Short: the light must say when the bumper pushes
    private const float LightDuration = 0.12f;

    // The ball that improves the bumper melts in its center
    private const float MeltDuration = 0.25f;

    // A ball that leaves the bumper goes to its back, more or less
    private const float GiveBackSpeed = 7f;
    private const float GiveBackSpread = 35f;

    // Time before the bumper can push the same ball again
    private const float PushCooldown = 0.2f;

    // Balls pushed a moment ago, the oldest first
    private readonly List<(BallEntity Ball, float Time)> _recentPushes = new List<(BallEntity Ball, float Time)>();

    private Color _neutralEdge;
    private Color _neutralHeart;

    // The colors of a lit bumper: its shapes can be darker
    private Color _edgeColor;
    private Color _heartColor;
    private float _light = 1f;

    public override int ModulePoints => base.ModulePoints + (_filter == null ? 0 : _filter.pointValue);

    /// <summary>
    /// The only ball the bumper pushes. Null: it pushes them all.
    /// </summary>
    public BallDataSO Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            FadeTo(value);
        }
    }

    /// <summary>
    /// False when the bumper is off, or waits for the beat of its timer or its pearl: it pushes nothing.
    /// </summary>
    public bool IsLit => IsOn && IsPlayed(CurrentBeat);

    // It needs none
    protected override bool HasCurrent => true;

    // A bumper is lit or not: a second beat is a second bumper
    protected override bool TakesFire => false;

    /// <summary>
    /// Direction the balls leave in.
    /// </summary>
    public Vector2 PushDirection => _pushDirectionMode == BumperPushDirection.BumperFacingUp ? transform.up : -transform.up;

    protected override void Awake()
    {
        base.Awake();
        _neutralEdge = _edge.Color;
        _neutralHeart = _heart.Color;
        (_heartColor, _edgeColor) = GetColors(_filter);
        (_heart.Color, _edge.Color) = (_heartColor, _edgeColor);
    }

    /// <summary>
    /// Between two of its beats, the bumper is as dark as a machine without current. A ball that sleeps on it must feel that it lights up.
    /// </summary>
    protected override void Update()
    {
        base.Update();
        bool isLit = IsLit;
        float light = Mathf.MoveTowards(_light, isLit ? 1f : 0f, Time.deltaTime / LightDuration);
        if (light == _light) return;

        _light = light;
        Light.Current = Mathf.Lerp(BeatGauge.DarkLight, 1f, light);
        if (isLit) PhysicsCollider.attachedRigidbody.WakeUp();
    }

    protected override bool PlaysOn(int beatInMeasure) => PearlBeat + TimerBeat == 0 || base.PlaysOn(beatInMeasure);

    protected override void OnDrawGizmos()
    {
        // Bumper doesn't need energy connection radius gizmo, so we override it to do nothing.
    }

    /// <summary>
    /// Handles trigger with ball forwarded by proxy.
    /// </summary>
    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (partId == "Bumper" && collider.gameObject.TryGetComponent(out BallEntity ball))
        {
            Push(ball);
        }
    }

    /// <summary>
    /// Pushes a ball that was already there: the bumper was put on it, or it came back during the cooldown.
    /// </summary>
    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// Brings the ball to the center of the bumper, then throws it.
    /// </summary>
    /// <param name="isComingBack">True if the ball surely comes back from its last push: it needs no cooldown.</param>
    public void Push(BallEntity ball, bool isComingBack = false)
    {
        if (!IsLit || ball.IsUnmovable || _filter != null && ball.Data != _filter) return;
        if (ball.Behavior is BlackBallBehavior black && black.IsRaging) return; // Too heavy: it eats the bumper

        // A ball about to split or used by a craft stays on its way. Any other ball is taken over, even from the machine that ejects it.
        if (ball.IsProcessing && ball.IsDuplicating) return;
        if (CraftingManager.Instance != null && CraftingManager.Instance.OwnsBall(ball)) return;

        if (WasJustPushed(ball) && !isComingBack) return; // Cooldown active, prevent double-push
        _recentPushes.Add((ball, Time.time));

        if (ShowsMotion) PlayBump();

        // The player cannot hold it back
        GameInputManager.Instance?.ForceDrop(ball);

        // Lock physics state
        if (ball.IsProcessing) ball.Free();
        ball.IsProcessing = true;
        ball.Passport.SetLockState(true);

        // Smoothly center the ball
        ball.transform.DOMove(transform.TransformPoint(_localCenterOffset), 0.08f)
            .SetEase(Ease.OutQuad)
            .SetRecyclable(true)
            .OnComplete(() =>
            {
                // Thrown away in the middle of a push: the ball goes on alone
                if (this == null)
                {
                    ball.Free();
                    return;
                }

                Vector2 pushDirection = PushDirection;
                ball.Throw(pushDirection * _repulsionForce);
                ball.Behavior?.OnBumped(ball, pushDirection);
            });
    }

    private bool WasJustPushed(BallEntity ball)
    {
        while (_recentPushes.Count > 0 && Time.time - _recentPushes[0].Time >= PushCooldown) _recentPushes.RemoveAt(0);

        for (int i = 0; i < _recentPushes.Count; i++)
        {
            if (ReferenceEquals(_recentPushes[i].Ball, ball)) return true;
        }
        return false;
    }

    /// <summary>
    /// The bumper grows, then takes its normal size again.
    /// </summary>
    private void PlayBump()
    {
        _visual.DOKill();
        _visual.localScale = Vector3.one;
        _visual.DOScale(_bumpScale, _bumpDuration / 2f).SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo).SetRecyclable(true);
    }

    #region Color

    // The first ball is red too, but there is only one
    public override bool CanUpgradeWith(BallEntity ball) => !ball.IsUnmovable && !(ball.Behavior is FirstBallBehavior);

    public override void ShowUpgrade(BallEntity ball)
    {
        FadeTo(ball != null ? GetNextFilter(ball.Data) : _filter);
    }

    /// <summary>
    /// A ball gives its color to the bumper. The same color again takes it away.
    /// </summary>
    private BallDataSO GetNextFilter(BallDataSO ball) => ball == _filter ? null : ball;

    /// <summary>
    /// The ball melts in the bumper, which takes its color and gives the ball of the old color back.
    /// </summary>
    public override void Upgrade(BallEntity ball)
    {
        BallDataSO oldFilter = _filter;
        BallDataSO newFilter = GetNextFilter(ball.Data);
        Filter = newFilter;

        ball.Free();
        ball.Lock();
        ball.transform.DOMove(transform.position, MeltDuration).SetEase(Ease.InQuad);
        ball.transform.DOScale(0f, MeltDuration).SetEase(Ease.InBack).OnComplete(() =>
        {
            // The bumper can leave the game before the end
            if (this == null || !isActiveAndEnabled)
            {
                BallPoolManager.Instance.ReleaseBall(ball);
                return;
            }

            // Nothing keeps a ball that gives no color
            if (newFilter == null) ThrowOut(ball);
            else BallPoolManager.Instance.ReleaseBall(ball);

            if (oldFilter != null) ThrowOut(BallPoolManager.Instance.SpawnBall(oldFilter, transform.position));
            if (ShowsMotion) PlayBump();
        });
    }

    /// <summary>
    /// Gives a ball back to the game, on the side the bumper does not push.
    /// </summary>
    private void ThrowOut(BallEntity ball)
    {
        ball.Free();
        ball.Appear();
        Vector2 side = Quaternion.Euler(0f, 0f, Random.Range(-GiveBackSpread, GiveBackSpread)) * -PushDirection;
        _recentPushes.Add((ball, Time.time));
        ball.Throw(side * GiveBackSpeed);
    }

    private void FadeTo(BallDataSO filter)
    {
        (Color heart, Color edge) = GetColors(filter);
        Color heartStart = _heartColor;
        Color edgeStart = _edgeColor;

        DOTween.Kill(this);
        DOVirtual.Float(0f, 1f, ColorDuration, progress =>
        {
            _heart.Color = _heartColor = Color.Lerp(heartStart, heart, progress);
            _edge.Color = _edgeColor = Color.Lerp(edgeStart, edge, progress);
        }).SetTarget(this);
    }

    private (Color Heart, Color Edge) GetColors(BallDataSO filter)
    {
        if (filter == null) return (_neutralHeart, _neutralEdge);

        Color color = filter.color;
        return (color, new Color(color.r * EdgeShade, color.g * EdgeShade, color.b * EdgeShade));
    }

    #endregion

    protected override void OnDisable()
    {
        DOTween.Kill(this, true);
        _visual.DOKill();
        _visual.localScale = Vector3.one;
        base.OnDisable();
    }
}
