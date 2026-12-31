using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// An electric fence with eight sides, held by a post. A ball enters by itself, but only the hand of the player,
/// a teleportation or a black hole takes it out. The balls inside follow the fence when the player moves it.
/// Each ball makes it use more energy, and a big black ball much more. Without energy, the fence falls.
/// It comes after BallSystem: it has the last word on the speed of the balls.
/// </summary>
[DefaultExecutionOrder(101)]
public class PenMachine : MachineEntity, IEnergyConsumer
{
    [Header("Fence")]
    [SerializeField]
    [Tooltip("Distance from the center to the middle of a side.")]
    private float _size = 4.4f;
    [SerializeField]
    [Tooltip("Center of the fence, from the post.")]
    private Vector2 _centerOffset = new Vector2(0f, 5.15f);
    [SerializeField] private LayerMask _ballLayers;
    [SerializeField]
    [Tooltip("Part of the speed a ball keeps when it hits the fence.")]
    private float _bounce = 0.7f;

    [Header("Energy, for each tick")]
    [SerializeField]
    [Tooltip("Used by the empty fence.")]
    private float _upkeep = 0.1f;
    [SerializeField]
    [Tooltip("Added for each ball inside.")]
    private float _upkeepPerBall = 0.02f;
    [SerializeField]
    [Tooltip("Added for each point that a black ball ate.")]
    private float _upkeepPerPoint = 0.0005f;
    [SerializeField]
    [Tooltip("A black ball out of control uses this many times more.")]
    private float _rageFactor = 2f;
    [SerializeField]
    [Tooltip("After a cut, the fence waits for this much energy.")]
    private float _restartEnergy = 15f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("One for each side. The first one looks to the right, then counterclockwise.")]
    private Line[] _sides;
    [SerializeField]
    [Tooltip("Second wire of each side, in the same order.")]
    private Line[] _wires;
    [SerializeField]
    [Tooltip("Lights on top of the posts.")]
    private ShapeRenderer[] _lights;

    private const int SideCount = 8;

    // Cost over the empty fence that turns it all red, for each tick
    private const float MaxStrain = 3f;

    // A ball farther than this out of the fence did not cross it: it was teleported
    private const float LostDistance = 2f;

    // The balls outside are looked for once every few physics steps
    private const int ScanPeriod = 3;

    // Below this speed, a ball leans on the fence: no impact
    private const float MinImpactSpeed = 1.5f;
    private const float MaxImpactSpeed = 20f;
    private const float ImpactWave = 0.4f;

    private const float FlashDuration = 0.35f;
    private const float WireLight = 0.45f;
    private const float HumSpeed = 5f;
    private const float HumDepth = 0.2f;

    // The fence blinks when it is about to fall
    private const float LowEnergy = 0.3f;
    private const float BlinkSpeed = 14f;
    private static readonly Color OffColor = new Color(0.35f, 0.35f, 0.35f, 0.35f);
    private static readonly Color WarmColor = new Color(1f, 0.7f, 0.1f);
    private static readonly Color StrainColor = new Color(1f, 0.2f, 0.13f);

    // Reused by the search of the balls
    private static readonly List<Collider2D> _found = new List<Collider2D>();

    private readonly List<BallEntity> _balls = new List<BallEntity>();
    private readonly float[] _hitTimes = new float[SideCount];
    private Color _color;
    private bool _isHolding;
    private bool _wasPlaced;
    private int _step;
    private float _strain; // From 0 to 1, how heavy the balls are to hold
    private Vector2 _lastPosition;
    private float _lastAngle;

    public float ConsumptionPerAction => _upkeep;

    /// <summary>
    /// Center of the fence.
    /// </summary>
    public Vector2 Center => transform.TransformPoint(_centerOffset);

    /// <summary>
    /// True while the fence holds the balls.
    /// </summary>
    public bool IsHolding => _isHolding;

    // From the center to a corner
    private float CornerDistance => _size / Mathf.Cos(Mathf.PI / SideCount);

    protected override void Awake()
    {
        base.Awake();
        _color = _sides[0].Color;
        for (int i = 0; i < SideCount; i++) _hitTimes[i] = float.NegativeInfinity;
    }

    protected override void OnDisable()
    {
        LetGo();
        _isHolding = false;
        _wasPlaced = false;
        base.OnDisable();
    }

    /// <summary>
    /// Pays for the balls inside.
    /// </summary>
    protected override void OnTickExecuted()
    {
        float cost = _upkeep;
        foreach (BallEntity ball in _balls)
        {
            cost += _upkeepPerBall;
            if (ball.Behavior is BlackBallBehavior black) cost += black.EatenPoints * _upkeepPerPoint * (black.IsRaging ? _rageFactor : 1f);
        }
        _strain = Mathf.Clamp01((cost - _upkeep) / MaxStrain);

        if (_isHolding) CurrentEnergy = Mathf.Max(0f, CurrentEnergy - cost);
        else if (CurrentEnergy >= Mathf.Min(_restartEnergy, MaxStorage)) _isHolding = true;
    }

    private void FixedUpdate()
    {
        // The fence of a save holds its balls at once
        if (!_wasPlaced)
        {
            _wasPlaced = true;
            _isHolding = CurrentEnergy > 0f;
            RememberPlace();
            _step = 0;
        }

        if (CurrentEnergy <= 0f || IsAttracted || !IsOn) _isHolding = false;
        if (!_isHolding)
        {
            LetGo();
            RememberPlace();
            return;
        }

        CarryBalls();
        if (_step++ % ScanPeriod == 0) TakeBalls();
        for (int i = _balls.Count - 1; i >= 0; i--)
        {
            BallEntity ball = _balls[i];
            if (CanHold(ball)) Hold(ball);
            else Remove(i);
        }
    }

    #region Balls

    private void TakeBalls()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(_ballLayers);
        Physics2D.OverlapCircle(Center, CornerDistance, filter, _found);
        foreach (Collider2D collider in _found)
        {
            if (!collider.TryGetComponent(out BallEntity ball) || ball.Pen != null || ball.IsProcessing || !CanHold(ball)) continue;
            if (GetGap(ball.Rb.position, out int _) < ball.Collider.radius) continue; // Not inside yet

            ball.Pen = this;
            _balls.Add(ball);
        }
    }

    private bool CanHold(BallEntity ball)
    {
        if (ball == null || !ball.isActiveAndEnabled || (ball.Pen != null && ball.Pen != this)) return false;
        if (ball.IsBeingDragged || ball.IsAttracted || ball.IsUnmovable || ball.Pinball != null) return false;
        return GetGap(ball.transform.position, out int _) > -LostDistance;
    }

    /// <summary>
    /// Distance from a place to the nearest side, under 0 outside.
    /// </summary>
    /// <param name="side">The nearest side.</param>
    private float GetGap(Vector2 place, out int side)
    {
        Vector2 local = (Vector2)transform.InverseTransformPoint(place) - _centerOffset;
        side = 0;
        float farthest = float.MinValue;
        for (int i = 0; i < SideCount; i++)
        {
            float distance = Vector2.Dot(local, GetDirection(i));
            if (distance <= farthest) continue;

            farthest = distance;
            side = i;
        }
        return _size - farthest;
    }

    /// <summary>
    /// Direction from the center to a side, for a post that is not turned.
    /// </summary>
    private static Vector2 GetDirection(int side)
    {
        float angle = side * 2f * Mathf.PI / SideCount;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    /// <summary>
    /// Sends a ball back inside.
    /// </summary>
    private void Hold(BallEntity ball)
    {
        // A machine or a black ball moves it
        if (ball.IsProcessing) return;

        // In a corner, it touches two sides
        float radius = ball.Collider.radius;
        for (int i = 0; i < 2; i++)
        {
            // Where it is after this step: even a rocket never passes the fence
            Vector2 next = ball.Rb.position + ball.Rb.linearVelocity * Time.fixedDeltaTime;
            if (GetGap(next, out int side) >= radius) return;

            Vector2 inward = -(Vector2)transform.TransformDirection(GetDirection(side));
            float overlap = radius - GetGap(ball.Rb.position, out int _);
            if (overlap > 0f) ball.Rb.position += inward * overlap;

            float speed = -Vector2.Dot(ball.Rb.linearVelocity, inward);
            if (speed <= 0f) continue;

            ball.Rb.linearVelocity += inward * (speed * (1f + _bounce));
            if (speed >= MinImpactSpeed) ShowImpact(ball, side, inward, speed);
            if (ball.Behavior != null) ball.Behavior.OnFenceImpact(ball, inward);
        }
    }

    /// <summary>
    /// The balls inside follow the fence.
    /// </summary>
    private void CarryBalls()
    {
        Vector2 position = transform.position;
        float turn = Mathf.DeltaAngle(_lastAngle, transform.eulerAngles.z);
        if (position == _lastPosition && turn == 0f) return;

        Quaternion rotation = Quaternion.Euler(0f, 0f, turn);
        GameZone zone = GameZone.Instance;
        foreach (BallEntity ball in _balls)
        {
            if (ball == null || ball.IsProcessing || ball.IsBeingDragged) continue;

            Vector2 place = position + (Vector2)(rotation * (ball.Rb.position - _lastPosition));
            if (zone != null) place = zone.Clamp(place, ball.Collider.radius);
            ball.Rb.position = place;
        }
        RememberPlace();
    }

    private void RememberPlace()
    {
        _lastPosition = transform.position;
        _lastAngle = transform.eulerAngles.z;
    }

    private void Remove(int index)
    {
        if (_balls[index] != null && _balls[index].Pen == this) _balls[index].Pen = null;
        _balls.RemoveAt(index);
    }

    private void LetGo()
    {
        for (int i = _balls.Count - 1; i >= 0; i--) Remove(i);
    }

    #endregion

    #region Visuals

    private void ShowImpact(BallEntity ball, int side, Vector2 inward, float speed)
    {
        _hitTimes[side] = Time.time;
        if (!CameraController.ShowsMotion) return;

        float force = Mathf.Clamp01(speed / MaxImpactSpeed);
        Vector2 place = ball.Rb.position - inward * ball.Collider.radius;
        ElectricBursts.Emit(place, 0.1f, force);
        Shockwaves.Emit(place, ImpactWave * force, _color);
    }

    private void Update()
    {
        if (!CameraController.IsInView(Center, CornerDistance + 1f)) return;

        // Orange, then red under a big black ball
        Color color = _strain < 0.5f ? Color.Lerp(_color, WarmColor, _strain * 2f) : Color.Lerp(WarmColor, StrainColor, _strain * 2f - 1f);
        bool isLow = CurrentEnergy < MaxStorage * LowEnergy;
        float light = isLow && Mathf.Sin(Time.time * BlinkSpeed) < 0f ? 0.35f : 1f;
        for (int i = 0; i < SideCount; i++)
        {
            float flash = 1f - Mathf.Clamp01((Time.time - _hitTimes[i]) / FlashDuration);
            float hum = 1f - HumDepth * (0.5f + 0.5f * Mathf.Sin(Time.time * HumSpeed + i * 2.4f));
            Color side = _isHolding ? Color.Lerp(color, Color.white, flash) : OffColor;
            if (_isHolding) side = Dim(side, Mathf.Lerp(light * hum, 1f, flash));
            _sides[i].Color = side;
            _wires[i].Color = Dim(side, WireLight);
            _lights[i].Color = _isHolding ? color : Color.gray;
        }
    }

    #endregion

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        Gizmos.DrawWireSphere(Center, _size);
    }
}
