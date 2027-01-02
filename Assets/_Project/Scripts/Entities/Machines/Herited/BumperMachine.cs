using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// A machine that push balls on contact.
/// Requires no energy or storage. It also works in the hand of the player.
/// Improved with a ball, it takes the color of this ball and pushes nothing else: the others go through it.
/// With a pearl, it is only lit on its beat. The rest of the time it is dark, and every ball goes through it.
/// With a timer, it counts the balls and not the music: it lets them go through, and turns one out of 2, 4 or 8. So it works whatever the moment they come.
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
    [SerializeField]
    [Tooltip("Speed it gives to a ball that always brakes the same way, like a brown one.")]
    private float _repulsionForce = 10f;
    [SerializeField]
    [Tooltip("Speed it gives to a ball that rolls. They go twice as far.")]
    private float _rollingForce = 16f;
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
    private const float GiveBackSpeed = 3.5f;
    private const float GiveBackSpread = 35f;

    // Time before the bumper can push the same ball again
    private const float PushCooldown = 0.2f;

    // It catches the ball, then pulls back like a spring, and lets it go on the next half beat. The next balls leave one tick after the other
    private const float CatchDuration = 0.08f;
    private const float SpringPull = 0.3f;
    private const int ThrowsPerBeat = 2;
    private const float MaxWait = 1f; // In beats. In a crowd, the music waits
    private const double CrowdGap = 0.125; // In beats: a ball has the time to leave before the next one

    // Every ball that a bumper holds: two bumpers on the same place would take it from each other for ever
    private static readonly HashSet<BallEntity> _heldBalls = new HashSet<BallEntity>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ForgetBalls() => _heldBalls.Clear();

    // With a timer: the balls that it let through, until they are far enough
    private const float PassedDistance = 2f;
    private const float CountSpeed = 8f; // In parts of the face per second
    private readonly List<BallEntity> _letThrough = new List<BallEntity>();
    private int _passed;
    private float _shownCount;

    // Beats of the throws to come
    private readonly List<double> _throwBeats = new List<double>();
    private float _pull;

    // Balls pushed a moment ago, the oldest first
    private readonly List<(BallEntity Ball, Vector2 Direction, float Time)> _recentPushes = new List<(BallEntity Ball, Vector2 Direction, float Time)>();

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
    /// True if the ball that gave its color was cut: it comes back as it was.
    /// </summary>
    public bool IsFilterCut { get; set; }

    /// <summary>
    /// False when the bumper is off, waits for the beat of its pearl, or lets the next ball go through.
    /// </summary>
    public bool IsLit => IsOn && (CountsBalls ? _passed >= TimerMeasures - 1 : IsPlayed(CurrentBeat));

    /// <summary>
    /// Balls that went through since the last one it pushed, with a timer.
    /// </summary>
    public override int TimerStep
    {
        get => _passed;
        set => _passed = Mathf.Clamp(value, 0, TimerMeasures - 1);
    }

    /// <summary>
    /// One part for each ball, and the whole face when the next one is for it.
    /// </summary>
    public override float TimerProgress => _shownCount / TimerMeasures;

    private bool CountsBalls => TimerBeat > 0;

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
        _letThrough.RemoveAll(ball => ball == null || !ball.isActiveAndEnabled || Vector2.Distance(ball.transform.position, transform.position) > PassedDistance);
        _shownCount = Mathf.MoveTowards(_shownCount, _passed + 1, CountSpeed * Time.deltaTime);
        bool isLit = IsLit;
        float light = Mathf.MoveTowards(_light, isLit ? 1f : 0f, Time.deltaTime / LightDuration);
        if (light == _light) return;

        _light = light;
        Light.Current = Mathf.Lerp(BeatGauge.DarkLight, 1f, light);
        if (isLit) PhysicsCollider.attachedRigidbody.WakeUp();
    }

    protected override bool PlaysOn(int beatInMeasure) => PearlBeat == 0 || base.PlaysOn(beatInMeasure);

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
    /// A bumper throws a ball.
    /// </summary>
    public static event System.Action<BumperMachine, BallEntity> Pushed;

    /// <summary>
    /// Brings the ball to the center of the bumper, then throws it on the next half beat.
    /// </summary>
    /// <param name="isComingBack">True if the ball surely comes back from its last push: it needs no cooldown.</param>
    public void Push(BallEntity ball, bool isComingBack = false)
    {
        if (!IsLit && !(IsOn && CountsBalls) || ball.IsUnmovable || _filter != null && ball.Data != _filter) return;
        if (ball.Behavior is BlackBallBehavior black && black.IsRaging) return; // Too heavy: it eats the bumper

        // A ball about to split or used by a craft stays on its way. Any other ball is taken over, even from the machine that ejects it.
        if (ball.IsProcessing && ball.IsDuplicating) return;
        if (CraftingManager.Instance != null && CraftingManager.Instance.OwnsBall(ball)) return;

        if (_heldBalls.Contains(ball)) return;
        if (WasJustPushed(ball) && !isComingBack) return; // Cooldown active, prevent double-push

        if (CountsBalls && !IsForIt(ball)) return;

        // The player cannot hold it back
        GameInputManager.Instance?.ForceDrop(ball);

        if (ball.IsProcessing) ball.Free();

        // Several balls wait on the same place: none of them must stop the one that leaves
        ball.Lock();

        // The ball owns this tween: whatever takes the ball over ends it
        Vector3 start = ball.transform.position;
        float wait = FindWait();
        _heldBalls.Add(ball);
        DOVirtual.Float(0f, wait, wait, time => Hold(ball, start, time, wait))
            .SetEase(Ease.Linear)
            .SetTarget(ball.transform)
            .OnKill(() => _heldBalls.Remove(ball))
            .OnComplete(() =>
            {
                _heldBalls.Remove(ball);

                // Thrown away in the middle of a push: the ball goes on alone
                if (this == null)
                {
                    ball.Free();
                    return;
                }

                // The spring is back: what is right behind the bumper must not take the ball
                ball.transform.position = HoldPlace;

                // The machine it comes from let it go through its walls for a moment. Sent back there, it must go in or bounce
                ball.CollideWithMachines();
                Vector2 pushDirection = PushDirection;
                _recentPushes.Add((ball, pushDirection, Time.time));
                if (ShowsMotion) PlayBump();
                Pushed?.Invoke(this, ball);
                ball.Throw(pushDirection * GetThrowSpeed(ball.CanRoll));
                ball.Behavior?.OnBumped(ball, pushDirection);
            });
    }

    /// <summary>
    /// Counts a ball that comes, only once. The last one of each turn of the timer is for the bumper.
    /// </summary>
    private bool IsForIt(BallEntity ball)
    {
        if (_letThrough.Contains(ball)) return false;
        if (IsLit)
        {
            _passed = 0;
            return true;
        }

        _passed++;
        _letThrough.Add(ball);
        return false;
    }

    protected override void StartTimer()
    {
        _passed = 0;
        OnBeatsChanged();
    }

    /// <summary>
    /// Place where the bumper holds a ball.
    /// </summary>
    public Vector2 HoldPlace => transform.TransformPoint(_localCenterOffset);

    /// <summary>
    /// Speed of a ball that leaves the bumper.
    /// </summary>
    public float GetThrowSpeed(bool canRoll) => canRoll ? _rollingForce : _repulsionForce;

    /// <summary>
    /// True if the bumper would push this ball on a beat of the measure, from 1 to 4. It can be off now: for the ghosts.
    /// </summary>
    public bool Takes(BallDataSO ball, int beatInMeasure) => PlaysOn(beatInMeasure) && (_filter == null || _filter == ball);

    /// <summary>
    /// Finds when a ball caught at a moment leaves, in beats, if it is alone.
    /// </summary>
    public static double FindThrowBeat(double caught, float beatDuration) => System.Math.Ceiling((caught + CatchDuration / beatDuration) * ThrowsPerBeat) / ThrowsPerBeat;

    /// <summary>
    /// Finds how long the bumper holds a new ball, in seconds: until the next half beat where no other ball leaves. Two balls never leave together.
    /// </summary>
    private float FindWait()
    {
        PowerTickManager ticks = PowerTickManager.Instance;
        if (ticks == null) return CatchDuration;

        double now = ticks.BeatTime;
        _throwBeats.RemoveAll(beat => beat < now);
        double first = FindThrowBeat(now, ticks.BeatDuration);
        while (_throwBeats.Exists(beat => System.Math.Abs(beat - first) < CrowdGap * 0.5)) first += first - now < MaxWait ? 1d / PowerTickManager.TicksPerBeat : CrowdGap;

        _throwBeats.Add(first);
        return (float)(first - now) * ticks.BeatDuration;
    }

    /// <summary>
    /// Brings the ball to the center, then pulls it back with the bumper.
    /// </summary>
    private void Hold(BallEntity ball, Vector3 start, float time, float wait)
    {
        if (this == null) return;

        float caught = DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01(time / CatchDuration), Ease.OutQuad);
        float pull = wait > CatchDuration ? SpringPull * Mathf.Sin(Mathf.Clamp01((time - CatchDuration) / (wait - CatchDuration)) * Mathf.PI * 0.5f) : 0f;
        ball.transform.position = Vector3.Lerp(start, HoldPlace, caught) - (Vector3)PushDirection * pull;
        _pull = Mathf.Max(_pull, pull);
    }

    /// <summary>
    /// The arrow follows the ball that is pulled back the most, then jumps back in place.
    /// </summary>
    private void ShowPull()
    {
        Vector3 place = ShowsMotion ? -transform.InverseTransformDirection(PushDirection) * (_pull * 0.6f) : Vector3.zero;
        if (_visual.localPosition != place) _visual.localPosition = place;
        _pull = 0f;
    }

    // After the tweens, which move the balls
    private void LateUpdate() => ShowPull();

    /// <summary>
    /// True if the bumper pushed this ball a moment ago, and the ball still goes away. One that bounced on a wall is taken again.
    /// </summary>
    private bool WasJustPushed(BallEntity ball)
    {
        while (_recentPushes.Count > 0 && Time.time - _recentPushes[0].Time >= PushCooldown) _recentPushes.RemoveAt(0);

        for (int i = 0; i < _recentPushes.Count; i++)
        {
            if (ReferenceEquals(_recentPushes[i].Ball, ball)) return Vector2.Dot(ball.Rb.linearVelocity, _recentPushes[i].Direction) >= 0f;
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
        bool wasCut = IsFilterCut;
        IsFilterCut = newFilter != null && ball.Cut.IsCut;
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

            if (oldFilter != null)
            {
                BallEntity old = BallPoolManager.Instance.SpawnBall(oldFilter, transform.position);
                if (wasCut) old.Cut.Cut(Vector2.down, isTorn: false);
                ThrowOut(old);
            }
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
        _recentPushes.Add((ball, side, Time.time));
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
        _visual.localPosition = Vector3.zero;
        base.OnDisable();
    }
}
