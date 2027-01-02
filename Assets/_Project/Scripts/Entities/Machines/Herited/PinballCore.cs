using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using TMPro;
using UnityEngine;

/// <summary>
/// Heart of a pinball. The balls that enter its circle play for a few seconds, then explode. Each kind has its own way to move.
/// A lit target gives its points times the number of balls in play.
/// The score leaves by the exit at regular intervals, in a jackpot ball that the black hole pays. Without any ball left, the score is lost.
/// The circle is a force field: only the balls in play feel it, and it needs energy. The targets stick to it, and follow the core.
/// It takes its energy from a socket on the circle, opposite the exit: a machine out of the circle cannot reach its center.
/// The balls in play go through the core, so nothing stops them on their way to the targets.
/// A ball that comes from outside goes through the targets too: it can enter from everywhere.
/// </summary>
public class PinballCore : MachineEntity, IEnergyConsumer
{
    [Header("Game")]
    [SerializeField]
    [Tooltip("Radius of the force field.")]
    private float _fieldRadius = 5f;

    [SerializeField]
    [Tooltip("The balls that can play, and how.")]
    private BallRule[] _rules;

    [SerializeField]
    [Tooltip("Time a ball plays before it explodes, in seconds.")]
    private float _ballLifetime = 5f;

    [SerializeField]
    [Tooltip("Longest time a ball can play with the targets that give time.")]
    private float _maxBallLifetime = 10f;

    [SerializeField]
    [Tooltip("Time these targets give, in seconds.")]
    private float _bonusLifetime = 2f;

    [SerializeField]
    [Tooltip("Time between two jackpots, in seconds.")]
    private float _jackpotInterval = 10f;
    [SerializeField, Min(1)]
    [Tooltip("The points are multiplied by the number of balls in the circle, up to this.")]
    private int _maxMultiplier = 20;

    [SerializeField]
    [Tooltip("Ball that takes the score away.")]
    private BallDataSO _ballData;

    [Header("Energy Settings")]
    [SerializeField]
    [Tooltip("Energy taken by each ball that enters.")]
    private float _consumptionPerAction = 4f;
    [SerializeField]
    [Tooltip("Energy the force field takes on each tick while balls play.")]
    private float _fieldConsumption = 0.5f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("Each core of the scene takes the first free color.")]
    private Color[] _colors;
    [SerializeField] private Disc _field;
    [SerializeField] private Disc _border;
    [SerializeField]
    [Tooltip("Arc that closes until the next jackpot.")]
    private Disc _timer;
    [SerializeField] private BeatGauge _gauge;
    [SerializeField]
    [Tooltip("Where the machine takes its energy, on the edge of the circle.")]
    private Disc _socket;
    [SerializeField] private Disc _socketBackground;
    [SerializeField] private Line _cable;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _multiplierText;
    [SerializeField] private Material _trailMaterial;

    // The balls go through the core. Renewed at each physics step of the game, so it ends by itself
    private const float CrossingDuration = 0.15f;

    // A bumper holds a ball for less than this. Any other machine keeps it, and takes it out of the game
    private const float MaxHeldTime = 0.3f;

    // Time a purple ball is nowhere when it jumps. Must stay shorter than MaxHeldTime
    private const float BlinkDuration = 0.1f;

    // A ball faster than this keeps its direction when it enters
    private const float MinEntrySpeed = 2f;

    // The targets let a ball pass from this distance of the circle. A rocket moves 1.2 per physics step
    private const float EntryMargin = 2.5f;
    private const float EntryReach = 3f;

    // Aimed further than this from the core, a ball would slide along the targets. Cosine of the angle
    private const float MinEntryAim = 0.6f;
    private const float EntrySpread = 45f;

    // A yellow ball next to the circle is a cable: only one that is thrown at the core plays
    private const float MinThrowSpeed = 1.5f;

    private const float JackpotSpeed = 25f;
    private const float BumperSpeed = 25f;

    // Strength that throws a heavy ball at the edge of the circle
    private const float HeavyPull = 40f;

    // The green ball passes this close to the targets, without touching them
    private const float OrbitGap = 0.06f;
    private const float OrbitReturn = 8f;

    private const float PlayerMass = 5f;
    private const float WallMargin = 0.05f;

    // The jackpot goes from the core to the exit, over the targets, before it flies away
    private const float JackpotExitDuration = 0.5f;
    private const float JackpotExitMargin = 0.6f;

    // Room between the centers of two things on the circle
    private const float TargetClearance = 1.25f;
    private const float TargetRadius = 0.6f;
    private const float SocketClearance = 1.15f;
    private const float ExitClearance = 1.4f;
    private const float ExitAngle = 0f;
    private const float FirstSocketAngle = 180f;
    private const float PlaceTolerance = 0.01f;

    // Visibility of the force field
    private const float RestLight = 0.12f;
    private const float PlayLight = 0.6f;
    private const float FlashFading = 4f;

    // Under the targets and the core, so that the trails never hide the score
    private const int TrailOrder = -6;
    private const float TrailAlpha = 0.6f;

    // Small waves: only what matters is seen among many balls
    private const float HitWave = 0.45f;
    private const float HeavyWave = 0.9f;
    private const float ExplosionWave = 0.5f;
    private const float RelightWave = 1f;
    private const float JackpotWave = 1.6f;
    private static readonly Color JackpotColor = new Color(1f, 0.85f, 0.2f);

    // A ball keeps its color until just before it explodes
    private const float WarningDuration = 0.5f;

    private const float ScorePunch = 0.25f;
    private const float ScorePunchDuration = 0.2f;

    private enum Motion
    {
        Straight, // Bounces like light
        BackAndForth, // Stays on one line
        Orbit, // Turns around the core, along the targets
        Heavy // Falls to the edge of the circle
    }

    [System.Serializable]
    private struct BallRule
    {
        public BallDataSO ball;
        public Motion motion;
        public float speed;
        [Tooltip("Multiplies the points of its hits.")]
        public int pointsFactor;
        [Tooltip("Lights up the targets it hits, and all of them when it explodes. Its hits give no points.")]
        public bool relights;
        [Tooltip("Only plays if it is thrown at the core.")]
        public bool mustBeThrown;
        [Tooltip("Each kind of ball has its own trail. 0 for none.")]
        public float trailWidth;
        [Tooltip("Time the trail stays, in seconds.")]
        public float trailDuration;
    }

    private class Player
    {
        public BallEntity Ball;
        public BallRule Rule;
        public Vector2 Velocity;
        public float StartTime;
        public float EndTime;
        public float HeldTime;
        public bool IsEntering = true; // Goes through the targets until it is past them
        public TrailRenderer Trail; // Null for a ball without trail
        public bool HasCopy; // Also true for a copy: a ball gives one at most
    }

    private static readonly List<PinballCore> _cores = new List<PinballCore>();

    private readonly List<Player> _players = new List<Player>();
    private readonly List<PinballTarget> _targets = new List<PinballTarget>();
    private readonly List<TrailRenderer> _trails = new List<TrailRenderer>();
    private readonly List<Collider2D> _ballsInField = new List<Collider2D>();
    private int _colorIndex;
    private float _flash;
    private float _jackpotTime;
    private double _shownScore = -1d;

    private float _socketAngle = FirstSocketAngle;

    public float ConsumptionPerAction => _consumptionPerAction;

    // A ball only enters if the field can still hold until the next spark
    private float EntryEnergy => _consumptionPerAction + _fieldConsumption * PowerTickManager.TicksPerBeat;

    /// <summary>
    /// Place of the machine for the energy grid: the socket, not the center.
    /// </summary>
    Vector2 IEnergyNode.Position => _socket.transform.position;
    float IEnergyNode.PhysicalRadius => _socket.Radius;
    Vector2 IEnergyNode.GetEdge(Vector2 place) => (Vector2)_socket.transform.position + (place - (Vector2)_socket.transform.position).normalized * _socket.Radius;

    public float BallLifetime => _ballLifetime;
    public float FieldRadius => _fieldRadius;

    /// <summary>
    /// Color shared with the targets of this core.
    /// </summary>
    public Color Color => _colors[_colorIndex % _colors.Length];

    /// <summary>
    /// Balls in play. It multiplies the points of the targets.
    /// </summary>
    public int BallsInPlay => _players.Count;

    private int Multiplier => Mathf.Min(_players.Count, _maxMultiplier);

    /// <summary>
    /// Points of the next jackpot.
    /// </summary>
    public int Score { get; private set; }

    /// <summary>
    /// Finds the core a target can stick to: the one with the nearest circle.
    /// </summary>
    /// <param name="margin">How far out of a circle the target can be.</param>
    /// <returns>Null out of reach of every circle.</returns>
    public static PinballCore FindNear(Vector2 position, float margin)
    {
        PinballCore nearest = null;
        float nearestGap = float.MaxValue;
        foreach (PinballCore core in _cores)
        {
            float distance = Vector2.Distance(position, core.transform.position);
            float gap = Mathf.Abs(distance - core._fieldRadius);
            if (distance > core._fieldRadius + margin || gap >= nearestGap) continue;

            nearest = core;
            nearestGap = gap;
        }
        return nearest;
    }

    #region Targets

    public void AddTarget(PinballTarget target)
    {
        if (!_targets.Contains(target)) _targets.Add(target);
    }

    public void RemoveTarget(PinballTarget target)
    {
        _targets.Remove(target);
    }

    /// <summary>
    /// Finds the free place of the circle nearest to a position.
    /// </summary>
    /// <param name="target">What looks for a place. Null for the socket.</param>
    /// <param name="angle">Angle of the place, in degrees from the exit.</param>
    /// <returns>False if the circle is full.</returns>
    public bool TryFindPlace(PinballTarget target, Vector2 position, out float angle)
    {
        float wanted = Vector2.SignedAngle(transform.right, position - (Vector2)transform.position);
        angle = wanted;
        float nearestGap = float.MaxValue;

        TryPlace(target, wanted, wanted, ref angle, ref nearestGap);
        TryPlacesAround(target, ExitAngle, ExitClearance, wanted, ref angle, ref nearestGap);
        if (target != null) TryPlacesAround(target, _socketAngle, SocketClearance, wanted, ref angle, ref nearestGap);
        foreach (PinballTarget other in _targets)
        {
            if (other != target) TryPlacesAround(target, other.Angle, GetClearance(target), wanted, ref angle, ref nearestGap);
        }
        return nearestGap < float.MaxValue;
    }

    /// <summary>
    /// World position of a place of the circle.
    /// </summary>
    public Vector2 GetPlacePosition(float angle)
    {
        return transform.TransformPoint(Quaternion.Euler(0f, 0f, angle) * Vector3.right * _fieldRadius);
    }

    private void TryPlacesAround(PinballTarget target, float obstacle, float clearance, float wanted, ref float angle, ref float nearestGap)
    {
        float step = ToAngle(clearance) + PlaceTolerance;
        TryPlace(target, obstacle + step, wanted, ref angle, ref nearestGap);
        TryPlace(target, obstacle - step, wanted, ref angle, ref nearestGap);
    }

    private void TryPlace(PinballTarget target, float candidate, float wanted, ref float angle, ref float nearestGap)
    {
        float gap = Mathf.Abs(Mathf.DeltaAngle(candidate, wanted));
        if (gap >= nearestGap || !IsFree(target, candidate)) return;

        angle = candidate;
        nearestGap = gap;
    }

    private bool IsFree(PinballTarget target, float candidate)
    {
        if (IsTooClose(candidate, ExitAngle, ExitClearance) || target != null && IsTooClose(candidate, _socketAngle, SocketClearance)) return false;

        return !_targets.Exists(other => other != target && IsTooClose(candidate, other.Angle, GetClearance(target)));
    }

    private static float GetClearance(PinballTarget target) => target != null ? TargetClearance : SocketClearance;

    private bool IsTooClose(float first, float second, float clearance)
    {
        return Mathf.Abs(Mathf.DeltaAngle(first, second)) < ToAngle(clearance);
    }

    /// <summary>
    /// Angle between two points of the circle that are this far from each other.
    /// </summary>
    private float ToAngle(float distance)
    {
        return 2f * Mathf.Asin(distance * 0.5f / _fieldRadius) * Mathf.Rad2Deg;
    }

    #endregion

    protected override void Awake()
    {
        base.Awake();

        // The exit is on the right
        PlaceSocket(FirstSocketAngle);
        PinballSocket.Create(this, _socket.transform, _socket.Radius);
    }

    #region Socket

    /// <summary>
    /// How far the player moved the socket along the circle, in degrees. 0 in front of the exit.
    /// </summary>
    public float SocketTurn
    {
        get => Mathf.DeltaAngle(FirstSocketAngle, _socketAngle);
        set => PlaceSocket(FirstSocketAngle + value);
    }

    /// <summary>
    /// Slides the socket along the circle, to the free place nearest to a position.
    /// </summary>
    public void MoveSocket(Vector2 position)
    {
        if (TryFindPlace(null, position, out float angle)) PlaceSocket(angle);
    }

    private void PlaceSocket(float angle)
    {
        _socketAngle = angle;
        Vector3 way = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
        _socket.transform.localPosition = way * _fieldRadius;
        _socketBackground.transform.localPosition = way * _fieldRadius;
        _cable.Start = way * (_fieldRadius - _socket.Radius);
        _cable.End = way * _border.Radius;
    }

    #endregion

    protected override void OnEnable()
    {
        _colorIndex = 0;
        while (_cores.Exists(core => core._colorIndex == _colorIndex)) _colorIndex++;
        _cores.Add(this);
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        EndGame();
        foreach (TrailRenderer trail in _trails)
        {
            if (trail != null) Destroy(trail.gameObject);
        }
        _trails.Clear();
        _scoreText.transform.DOKill();
        _cores.Remove(this);
        for (int i = _targets.Count - 1; i >= 0; i--) _targets[i].Detach();
        base.OnDisable();
    }

    /// <summary>
    /// Ends the game and lets the balls go. Called when the machine is dragged or falls into the black hole.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        EndGame();
        base.ReleaseCapturedBall();
    }

    #region Game

    /// <summary>
    /// Feeds the force field while balls play.
    /// </summary>
    protected override void OnTickExecuted()
    {
        if (_players.Count == 0) return;

        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _fieldConsumption);

        // No more field: the balls fly away
        if (CurrentEnergy <= 0f) EndGame();
    }

    private void FixedUpdate()
    {
        if (!IsWorking || IsAttracted) return;

        TakeNewBalls();
        for (int i = _players.Count - 1; i >= 0; i--)
        {
            if (KeepsPlaying(_players[i]))
            {
                Move(_players[i]);
            }
            else
            {
                StopTrail(_players[i]);
                _players.RemoveAt(i);
            }
        }

        if (_players.Count == 0)
        {
            Score = 0;
        }
        else if (Time.time >= _jackpotTime)
        {
            _jackpotTime = Time.time + _jackpotInterval;
            SendJackpot();
        }
    }

    /// <summary>
    /// The balls that touch the circle start to play, whoever sent them. The targets on their way let them pass.
    /// </summary>
    private void TakeNewBalls()
    {
        if (CurrentEnergy < EntryEnergy) return;

        Physics2D.OverlapCircle(transform.position, _fieldRadius + EntryMargin, new ContactFilter2D(), _ballsInField);
        foreach (Collider2D collider in _ballsInField)
        {
            if (!collider.TryGetComponent(out BallEntity ball) || !CanEnter(ball, out BallRule rule)) continue;

            PassThroughTargets(ball);
            if (GetDistance(ball) > _fieldRadius + ball.ColliderRadius) continue;

            CurrentEnergy -= _consumptionPerAction;
            if (_players.Count == 0) _jackpotTime = Time.time + _jackpotInterval;
            AddPlayer(ball, rule, GetEntryDirection(ball, rule), Time.time + _ballLifetime);
            if (CurrentEnergy < EntryEnergy) return;
        }
    }

    private bool TryGetRule(BallDataSO data, out BallRule rule)
    {
        foreach (BallRule candidate in _rules)
        {
            if (candidate.ball != data) continue;

            rule = candidate;
            return true;
        }

        rule = default;
        return false;
    }

    private bool CanEnter(BallEntity ball, out BallRule rule)
    {
        if (!TryGetRule(ball.Data, out rule) || ball.IsBeingDragged || ball.IsProcessing || ball.IsAttracted || ball.Pinball != null) return false;
        if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return false;
        if (!rule.mustBeThrown) return true;

        Vector2 toCore = ((Vector2)transform.position - ball.Rb.position).normalized;
        return Vector2.Dot(ball.Passport.TrueVelocity, toCore) >= MinThrowSpeed;
    }

    private Vector2 GetEntryDirection(BallEntity ball, BallRule rule)
    {
        Vector2 velocity = ball.Rb.linearVelocity;
        bool isFast = velocity.magnitude > MinEntrySpeed;
        bool isLine = rule.motion == Motion.BackAndForth;

        // Dropped inside, it can go anywhere
        if (GetDistance(ball) < GetInnerRadius(ball))
        {
            if (isFast) return velocity.normalized;
            return isLine ? Vector2.up : GetRandomDirection();
        }

        Vector2 toCore = ((Vector2)transform.position - ball.Rb.position).normalized;
        if (isFast && Vector2.Dot(velocity.normalized, toCore) > MinEntryAim) return velocity.normalized;

        // Too slow or badly aimed: the core pulls it in
        return isLine ? toCore : (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-EntrySpread, EntrySpread)) * toCore);
    }

    private float GetDistance(BallEntity ball)
    {
        return Vector2.Distance(ball.Rb.position, transform.position);
    }

    /// <summary>
    /// Distance from the core under which a ball touches no target.
    /// </summary>
    private float GetInnerRadius(BallEntity ball)
    {
        return _fieldRadius - TargetRadius - ball.ColliderRadius;
    }

    private void PassThroughTargets(BallEntity ball)
    {
        foreach (PinballTarget target in _targets)
        {
            bool isNear = ((Vector2)target.transform.position - ball.Rb.position).sqrMagnitude < EntryReach * EntryReach;
            if (isNear) ball.IgnoreCollisionFor(target.PhysicsCollider, CrossingDuration);
        }
    }

    private static Vector2 GetRandomDirection()
    {
        return Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector2.right;
    }

    private Player AddPlayer(BallEntity ball, BallRule rule, Vector2 direction, float endTime)
    {
        Player player = new Player { Ball = ball, Rule = rule, Velocity = direction * rule.speed, StartTime = Time.time, EndTime = endTime };
        _players.Add(player);
        StartTrail(player);
        ball.Pinball = this;
        ball.SetTemporaryHeavyMass(_maxBallLifetime, PlayerMass);
        ball.Behavior?.OnEnterPinball(ball);
        return player;
    }

    /// <summary>
    /// Gives a ball back to its own behavior.
    /// </summary>
    private void Leave(Player player, bool isAlive)
    {
        player.Ball.Pinball = null;
        ShowAge(player.Ball, 0f);
        player.Ball.Behavior?.OnLeavePinball(player.Ball, isAlive);
    }

    /// <summary>
    /// Follows one ball of the game.
    /// </summary>
    /// <returns>False once it is out of the game.</returns>
    private bool KeepsPlaying(Player player)
    {
        BallEntity ball = player.Ball;

        // It left by itself: destroyed, or taken from the pool as a new one
        if (ball == null || !ball.isActiveAndEnabled || ball.Pinball != this) return false;

        player.HeldTime = ball.IsProcessing ? player.HeldTime + Time.deltaTime : 0f;
        if (ball.IsBeingDragged || ball.IsFrozen || ball.IsAttracted || player.HeldTime > MaxHeldTime)
        {
            Leave(player, true);
            return false;
        }

        if (Time.time >= player.EndTime && !ball.IsProcessing)
        {
            Leave(player, false);
            Explode(player);
            return false;
        }

        // It gets white just before the end
        ShowAge(ball, 1f - Mathf.Clamp01((player.EndTime - Time.time) / WarningDuration));
        ball.IgnoreCollisionFor(PhysicsCollider, CrossingDuration);
        return true;
    }

    private static void ShowAge(BallEntity ball, float whiteness)
    {
        ball.Renderer.ColorInner = Color.Lerp(ball.Data.color * 0.7f, Color.white, whiteness);
        ball.Renderer.ColorOuter = Color.Lerp(ball.Data.color, Color.white, whiteness);
    }

    private void Explode(Player player)
    {
        BallEntity ball = player.Ball;
        if (player.Rule.relights) RelightAll(ball.transform.position, ball.Data.color);

        Shockwaves.Emit(ball.transform.position, player.Rule.relights ? RelightWave : ExplosionWave, ball.Data.color);
        ball.PlayDuplicationParticles();
        BallPoolManager.Instance.ReleaseBall(ball);
    }

    /// <summary>
    /// Lights every target up. A spark goes from the explosion to each one that was off.
    /// </summary>
    private void RelightAll(Vector2 center, Color color)
    {
        foreach (PinballTarget target in _targets)
        {
            if (target.IsLit) continue;

            target.Relight();
            target.SendSpark(center, target.transform.position, color, 1f);
        }
    }

    /// <summary>
    /// Moves a ball its own way, and keeps it in the circle and in the zone.
    /// </summary>
    private void Move(Player player)
    {
        BallEntity ball = player.Ball;
        if (ball.IsProcessing) return;

        Vector2 position = ball.Rb.position;
        Vector2 offset = position - (Vector2)transform.position;
        float distance = offset.magnitude;
        Vector2 outward = distance > 0.01f ? offset / distance : player.Velocity.normalized;

        if (distance < GetInnerRadius(ball)) player.IsEntering = false;
        if (player.IsEntering) PassThroughTargets(ball);

        if (player.Rule.motion == Motion.Orbit)
        {
            float orbit = GetInnerRadius(ball) - OrbitGap;
            float correction = Mathf.Clamp((orbit - distance) * OrbitReturn, -player.Rule.speed, player.Rule.speed);
            player.Velocity = Vector2.Perpendicular(outward) * player.Rule.speed + outward * correction;
            if (!player.IsEntering) HitPassedTargets(player, position);
        }
        else
        {
            if (player.Rule.motion == Motion.Heavy) player.Velocity += outward * (HeavyPull * Time.deltaTime);
            bool hitsEdge = distance > _fieldRadius - ball.ColliderRadius && Bounce(player, -outward);
            if (hitsEdge && player.Rule.motion == Motion.Heavy)
            {
                // Only the heavy ball shakes the circle
                _flash = 1f;
                Shockwaves.Emit(position, HeavyWave, ball.Data.color, outward);
            }
            BounceOnZone(player, position);
        }

        ball.Passport.RequestVelocity(player.Velocity, PhysicsPriority.Surface, VelocityMode.Override);
    }

    /// <summary>
    /// Sends a ball back from an obstacle, if it goes towards it.
    /// </summary>
    /// <param name="normal">Direction from the obstacle to the ball.</param>
    private static bool Bounce(Player player, Vector2 normal)
    {
        if (player.Rule.motion == Motion.Orbit || Vector2.Dot(player.Velocity, normal) >= 0f) return false;

        if (player.Rule.motion == Motion.BackAndForth) player.Velocity = -player.Velocity;
        else player.Velocity = Vector2.Reflect(player.Velocity, normal);

        // The heavy ball leaves with the same speed whatever its fall
        if (player.Rule.motion == Motion.Heavy) player.Velocity = player.Velocity.normalized * player.Rule.speed;
        return true;
    }

    private static void BounceOnZone(Player player, Vector2 position)
    {
        GameZone zone = GameZone.Instance;
        if (zone == null) return;

        float margin = player.Ball.ColliderRadius + WallMargin;
        if (position.x < zone.MinX + margin) Bounce(player, Vector2.right);
        else if (position.x > zone.MaxX - margin) Bounce(player, Vector2.left);
        if (position.y < zone.MinY + margin) Bounce(player, Vector2.up);
        else if (position.y > zone.MaxY - margin) Bounce(player, Vector2.down);
    }

    /// <summary>
    /// Called by a ball in play when it touches something.
    /// </summary>
    public void OnBallCollision(BallEntity ball, Collision2D collision)
    {
        Player player = FindPlayer(ball);
        if (player == null || collision.gameObject.TryGetComponent(out GameZone _)) return;

        if (collision.gameObject.TryGetComponent(out BallEntity other))
        {
            // The heavy ball stops for nobody, and the balls that do not play are pushed away
            if (other.Pinball != this || player.Rule.motion == Motion.Heavy) return;
        }

        Bounce(player, (ball.Rb.position - collision.GetContact(0).point).normalized);
        if (collision.gameObject.TryGetComponent(out PinballTarget target) && target.Core == this) Hit(player, target);
    }

    /// <summary>
    /// Called by a ball in play when a bumper throws it.
    /// </summary>
    public void OnBallThrown(BallEntity ball, Vector2 velocity)
    {
        Player player = FindPlayer(ball);
        if (player == null) return;

        // A slow ball keeps the speed of the bumper
        if (player.Rule.motion != Motion.Heavy) player.Rule.speed = Mathf.Max(player.Rule.speed, player.Rule.motion == Motion.Orbit ? 0f : BumperSpeed);
        player.Velocity = velocity.normalized * player.Rule.speed;
    }

    private Player FindPlayer(BallEntity ball)
    {
        return _players.Find(player => player.Ball == ball);
    }

    /// <summary>
    /// The ball that turns does not touch the targets: it hits the lit ones it passes.
    /// </summary>
    private void HitPassedTargets(Player player, Vector2 position)
    {
        float reach = TargetRadius + player.Ball.ColliderRadius + OrbitGap * 2f;
        for (int i = 0; i < _targets.Count; i++)
        {
            PinballTarget target = _targets[i];
            bool isPassed = ((Vector2)target.transform.position - position).sqrMagnitude < reach * reach;
            if (isPassed && (target.IsLit || player.Rule.relights)) Hit(player, target);
        }
    }

    private void Hit(Player player, PinballTarget target)
    {
        // The ball that lights the targets up wins no points itself: it helps the others
        Color color = player.Ball.Data.color;
        if (player.Rule.relights) target.Relight();
        if (player.Rule.relights || !target.IsLit)
        {
            if (player.Rule.relights) target.Flash(color);
            target.Punch();
            return;
        }

        Score += target.Points * Multiplier * player.Rule.pointsFactor;
        target.TurnOff();
        target.Flash(color);
        target.SendSpark(target.transform.position, transform.position, color, player.Rule.pointsFactor);
        Shockwaves.Emit(target.transform.position, HitWave, color);
        if (target.Effect == PinballTargetEffect.Copy) Copy(player);
        else if (target.Effect == PinballTargetEffect.Time) player.EndTime = Mathf.Min(player.EndTime + _bonusLifetime, player.StartTime + _maxBallLifetime);
        if (player.Ball.Behavior is PurpleBallBehavior purple) JumpInField(player, purple);
    }

    /// <summary>
    /// A purple ball that wins points vanishes, and comes back anywhere in the circle, in a random direction.
    /// </summary>
    private void JumpInField(Player player, PurpleBallBehavior purple)
    {
        float innerRadius = GetInnerRadius(player.Ball);
        purple.Teleport(player.Ball, () => transform.position + (Vector3)(GetRandomDirection() * Random.Range(_physicalRadius, innerRadius)), BlinkDuration, () =>
        {
            player.Velocity = GetRandomDirection() * player.Rule.speed;

            // No line between the two places
            if (player.Trail == null) return;
            player.Trail.transform.position = player.Ball.transform.position;
            player.Trail.Clear();
        });
    }

    /// <summary>
    /// Adds a second ball like this one. It explodes at the same time, and neither gives another copy.
    /// </summary>
    private void Copy(Player player)
    {
        if (player.HasCopy) return;

        Vector2 position = Vector2.Lerp(player.Ball.Rb.position, transform.position, 0.25f);
        BallEntity ball = BallPoolManager.Instance.SpawnBall(player.Ball.Data, position);
        if (ball == null) return;

        if (player.Ball.Cut.IsCut) ball.Cut.Cut(Vector2.down, isTorn: false);
        ball.Appear();
        player.HasCopy = true;
        Vector2 direction = player.Rule.motion == Motion.BackAndForth ? -player.Velocity.normalized : GetRandomDirection();
        Player copy = AddPlayer(ball, player.Rule, direction, player.EndTime);
        copy.StartTime = player.StartTime;
        copy.HasCopy = true;
    }

    /// <summary>
    /// Sends the score out in a big golden ball. Nothing makes it disappear before the black hole eats it.
    /// </summary>
    private void SendJackpot()
    {
        if (Score == 0) return;

        BallEntity ball = BallPoolManager.Instance.SpawnBall(_ballData, transform.position);
        if (ball == null) return;

        OrangeBallBehavior orange = (OrangeBallBehavior)ball.Behavior;
        orange.BonusPoints = Score;
        Score = 0;
        _flash = 1f;
        Shockwaves.Emit(transform.position, JackpotWave, JackpotColor);

        // Locked, it goes over the targets. The core can turn, move or disappear in the meantime
        ball.Lock();
        ball.Appear(JackpotExitDuration);
        Vector3 start = transform.position;
        Vector3 exit = start;
        Vector2 direction = transform.right;
        DOVirtual.Float(0f, 1f, JackpotExitDuration, progress =>
        {
            if (this != null)
            {
                direction = transform.right;
                exit = transform.position + transform.right * (_fieldRadius + JackpotExitMargin);
                if (GameZone.Instance != null) exit = GameZone.Instance.Clamp(exit, ball.Collider.radius);
            }
            ball.transform.position = Vector3.Lerp(start, exit, progress);
        }).SetEase(Ease.InQuad).SetTarget(ball).OnComplete(() =>
        {
            ball.Throw(direction * JackpotSpeed);
            orange.Launch(ball, direction);
        });
    }

    /// <summary>
    /// Lets every ball go. The score is lost.
    /// </summary>
    private void EndGame()
    {
        foreach (Player player in _players)
        {
            StopTrail(player);
            if (player.Ball != null && player.Ball.Pinball == this) Leave(player, true);
        }
        _players.Clear();
        Score = 0;
    }

    #endregion

    #region Visuals

    private void Update()
    {
        if (!CameraController.IsInView(transform.position, _fieldRadius)) return;

        bool isPlaying = _players.Count > 0;
        _flash = Mathf.MoveTowards(_flash, 0f, FlashFading * Time.deltaTime);

        Color color = Color;
        _border.Color = color;
        _field.Color = Dim(color, Mathf.Lerp(isPlaying || IsBeingDragged ? PlayLight : RestLight, 1f, _flash));
        _field.Radius = _fieldRadius;

        // The arc starts at the top and turns clockwise
        float progress = isPlaying ? 1f - Mathf.Clamp01((_jackpotTime - Time.time) / _jackpotInterval) : 0f;
        _timer.gameObject.SetActive(isPlaying);
        _timer.AngRadiansStart = Mathf.PI * (0.5f - 2f * progress);
        _timer.AngRadiansEnd = Mathf.PI * 0.5f;

        Color energyColor = IsPowered ? _gauge.Color : Color.gray;
        _socket.Color = energyColor;
        _cable.Color = energyColor;

        _multiplierText.SetText("x{0}", Multiplier);
        ShowScore();
    }

    private void ShowScore()
    {
        if (Score == _shownScore) return;

        bool hasGrown = Score > _shownScore;
        _shownScore = Score;
        _scoreText.text = ShortNumber.Format(Score);
        if (!hasGrown) return;

        _scoreText.transform.DOKill();
        _scoreText.transform.localScale = Vector3.one;
        _scoreText.transform.DOPunchScale(Vector3.one * ScorePunch, ScorePunchDuration, 4);
    }

    private void LateUpdate()
    {
        // The numbers stay straight when the machine turns. Their common parent is the canvas
        _scoreText.transform.parent.rotation = Quaternion.identity;

        foreach (Player player in _players)
        {
            if (player.Trail != null && player.Ball != null) player.Trail.transform.position = player.Ball.transform.position;
        }
    }

    /// <summary>
    /// Gives the ball a trail with the color and the shape of its kind.
    /// </summary>
    private void StartTrail(Player player)
    {
        if (player.Rule.trailWidth <= 0f) return;

        // A trail is free again once it has faded. Unity never fades the ones out of the screen: nobody sees them, take them at once
        TrailRenderer trail = _trails.Find(candidate => !candidate.emitting && (candidate.positionCount == 0 || !candidate.isVisible));
        if (trail == null)
        {
            trail = new GameObject("Pinball Trail").AddComponent<TrailRenderer>();
            trail.sharedMaterial = _trailMaterial;
            trail.sortingOrder = TrailOrder;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.1f;
            _trails.Add(trail);
        }

        Color color = player.Ball.Data.color;
        color.a = TrailAlpha;
        trail.startColor = color;
        color.a = 0f;
        trail.endColor = color;
        trail.startWidth = player.Rule.trailWidth;
        trail.time = player.Rule.trailDuration;
        trail.transform.position = player.Ball.transform.position;
        trail.Clear();
        trail.emitting = true;
        player.Trail = trail;
    }

    /// <summary>
    /// Lets the trail fade where it is.
    /// </summary>
    private static void StopTrail(Player player)
    {
        if (player.Trail != null) player.Trail.emitting = false;
        player.Trail = null;
    }

    #endregion

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, _fieldRadius);
    }
}
