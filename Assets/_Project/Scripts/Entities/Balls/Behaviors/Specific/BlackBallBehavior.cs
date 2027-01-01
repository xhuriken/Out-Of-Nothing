using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The black ball: it moves by itself to the nearest useless ball and eats it. It goes around the black hole and the balls that it cannot eat.
/// It walks through the machines like a ghost: nothing holds it there, and it pushes nothing. In the hand or thrown, it is solid again, once it is out of them.
/// It leaves the balls that work near a machine, but not the ones that got stuck there, and the yellow balls that are linked to a generator.
/// Several black balls share the zone: each one hunts what is closer to it than to the others.
/// It leaves the new balls alone for a while, even out of control: the player has time to use them.
/// A BallShit attracts the nearest black ball, and only that one, before anything else, from anywhere and at once.
/// It holds its preys with tentacles, and opens a mouth where each one arrives (see BlackBallMeal).
/// It gets bigger and more monstrous with each meal.
/// In a pen, it only eats what is inside with it, and leaves the machines alone. Balls in a pen attract it: it enters, and stays there.
/// When two black balls meet, the bigger one eats the other, with all its points.
/// Thrown in the black hole, it gives the points of everything it ate.
/// Too big, it gets out of control for good: it hunts every ball, chews the machines and slips out of the hand.
/// Its eyes and its veins turn red before that.
/// Trapped without food, it starves: it gets gray and weak, then dies and leaves a BallShit, a big one if it was big. Its points are lost.
/// </summary>
[Serializable]
public class BlackBallBehavior : BallBehavior
{
    [Header("Hunt")]
    [SerializeField] private float _speed = 3.5f;
    [SerializeField]
    [Tooltip("Speed when it has nothing to eat.")]
    private float _calmSpeed = 1.5f;
    [SerializeField]
    [Tooltip("How fast it takes its speed. A low value lets the player throw it far.")]
    private float _acceleration = 5f;
    [SerializeField]
    [Tooltip("Time it does not hunt after the hand, a machine or a bumper throws it, in seconds.")]
    private float _stunDuration = 1f;

    [SerializeField]
    [Tooltip("Speed when it smells a BallShit.")]
    private float _baitSpeed = 6f;

    [Header("Useless balls")]
    [SerializeField]
    [Tooltip("A ball this close to the edge of a machine belongs to a factory.")]
    private float _factoryDistance = 3f;
    [SerializeField]
    [Tooltip("Near a machine, a ball that goes nowhere for this long is stuck: it is useless too. In seconds. Longer than the slowest machine. The same for a yellow ball without a generator.")]
    private float _stuckDuration = 25f;
    [SerializeField]
    [Tooltip("It leaves a new ball alone for this long, in seconds. The same after the hand, a machine or a duplication lets a ball go, and after a yellow ball loses its generator.")]
    private float _patience = 20f;

    [Header("Growth")]
    [SerializeField]
    [Tooltip("The surface grows by this part of the first one for each point eaten.")]
    private float _growth = 0.0125f;
    [SerializeField]
    [Tooltip("It never gets bigger than this many times its first size.")]
    private float _maxSize = 7f;

    [Header("Meal")]
    [SerializeField]
    [Tooltip("Time it needs to eat a ball, in seconds.")]
    private float _mealDuration = 0.55f;
    [SerializeField]
    [Tooltip("Preys it can hold at the same time at its last stage. A young ball has only one tentacle.")]
    private int _maxMeals = 8;

    [Header("Rage")]
    [SerializeField]
    [Tooltip("With this many points, it gets out of control.")]
    private int _ragePoints = 2000;
    [SerializeField]
    [Tooltip("It starts to turn red with this many points.")]
    private int _warningPoints = 1400;
    [SerializeField] private float _rageSpeed = 5f;
    [SerializeField]
    [Tooltip("Time it needs to eat a machine, in seconds. Taken away before the ball pulls it, the machine is safe.")]
    private float _machineMealDuration = 2.4f;
    [SerializeField]
    [Tooltip("Time between two machines, in seconds.")]
    private float _digestionDuration = 3f;
    [SerializeField]
    [Tooltip("The hand cannot hold it longer than this, in seconds.")]
    private float _maxHoldDuration = 1.5f;

    [Header("Hunger")]
    [SerializeField]
    [Tooltip("Trapped without food, it dies after this time, in seconds.")]
    private float _starvationDuration = 60f;
    [SerializeField]
    [Tooltip("What is left of it.")]
    private BallDataSO _corpseData;

    [Header("Look")]
    [SerializeField] private BlackBallLook _look;
    [SerializeField] private GroundWeight _ground;

    // It looks around this often, not at each physics step
    private const float SearchPeriod = 0.5f;

    // It keeps its prey, unless another one is much closer: this part of the distance
    private const float ChangeOfMind = 0.5f;

    // After this time without getting closer, it forgets its prey and what is around it for a while
    private const float MaxChaseDuration = 2.5f;
    private const float ChaseProgress = 0.3f;
    private const float GiveUpDuration = 10f;
    private const float GiveUpRadius = 3f;
    private const float MaxMachineChaseDuration = 10f;

    // It starts to turn this far from an obstacle
    private const float AvoidDistance = 2f;
    private const float AvoidStrength = 1.5f;

    // It goes around a ball that it does not eat from this close
    private const float AvoidBallDistance = 1.2f;

    // It comes closer to a machine to take a ball stuck on it
    private const float MinAvoidDistance = 0.3f;

    // Room left around the black hole and the shop
    private const float BlackHoleMargin = 3f;
    private const float ShopRadius = 3f;

    // Without a prey, it changes its mind slowly, in degrees per second, and stays this far from the walls
    private const float WanderTurn = 90f;
    private const float WallDistance = 2f;

    // Without a prey, two black balls this close go apart
    private const float RivalDistance = 14f;
    private const float RivalMealDuration = 1.3f;

    // The tentacles take the balls this far from the body: a fixed part, and a part of its radius
    private const float GrabReach = 0.35f;
    private const float GrabReachPart = 0.8f;
    private const float GrabPeriod = 0.1f;

    // It aims at where a moving ball will be, this many seconds later at most
    private const float MaxPrediction = 0.5f;

    // It reaches its last stage at this many times the points of the rage, and evolves a little faster at first
    private const float LastStage = 1.5f;
    private const float EvolutionCurve = 0.75f;

    private const float BitePunch = 0.2f;
    private const float BitePunchDuration = 0.25f;
    private const float BiteWave = 0.35f;
    private const float PokeWave = 0.25f;

    // It holds a machine from this close, and loses it a little farther
    private const float HoldDistance = 0.25f;
    private const float MaxMachineGap = 1.2f;
    private const float SwallowWave = 1.5f;
    private const float RageWave = 2f;
    private const float EscapeSpeed = 8f;
    private const float RageStunDuration = 0.4f;
    private static readonly Color PokeColor = new Color(0.42f, 0.13f, 0.62f);
    private static readonly Color RageColor = new Color(1f, 0.15f, 0.1f);

    // It is trapped in a pen, or when it goes nowhere for this long
    private const float TrappedDelay = 10f;

    // Free again, its hunger goes away in this time
    private const float ReliefDuration = 10f;

    // The hunger shows from this part of it. At the end, the ball is this much slower
    private const float VisibleHunger = 0.35f;
    private const float WeakSpeed = 0.4f;
    private const float DeathDuration = 2.6f;
    private const float DeathWave = 0.8f;

    private const string MachineLayer = "Machine";

    // In parts of the radius of the ball
    private const float GroundRadius = 2.6f;

    /// <summary>
    /// Something the black balls go around.
    /// </summary>
    private struct Obstacle
    {
        public Transform Transform;
        public float Radius;
        public MachineEntity Machine; // Null for the black hole and the shop
    }

    // The same for all the black balls
    private static readonly List<BlackBallBehavior> _all = new List<BlackBallBehavior>();
    private static readonly List<Obstacle> _obstacles = new List<Obstacle>();
    private static readonly List<Collider2D> _inReach = new List<Collider2D>();
    private static float _obstaclesTime = float.NegativeInfinity;

    private readonly List<BlackBallMeal> _meals = new List<BlackBallMeal>();
    private readonly List<BallEntity> _ballsInTheWay = new List<BallEntity>();
    private BlackBallMeal _machineMeal;
    private BallEntity _me;
    private int _eatenPoints;
    private BallEntity _prey;
    private float _chaseEnd;
    private float _chaseDistance; // The closest it got to its prey
    private Vector2 _lostPlace;
    private float _lostPlaceEnd;
    private float _nextSearch;
    private float _nextGrab;
    private float _evolution;
    private float _stunEnd;
    private float _wanderAngle;
    private MachineEntity _machine; // The one it wants to eat
    private MachineEntity _lostMachine;
    private float _machineChaseEnd;
    private float _nextMachine;
    private float _holdTime;
    private float _hunger; // 1: dead
    private bool _isGhost; // It is in a machine

    /// <summary>
    /// Points of all the balls it ate. The black hole pays them.
    /// </summary>
    public int EatenPoints
    {
        get => _eatenPoints;
        set
        {
            _eatenPoints = value;
            ShowSize();
        }
    }

    /// <summary>
    /// True once it is out of control. No machine can hold it then.
    /// </summary>
    public bool IsRaging => _eatenPoints >= _ragePoints;

    private int MaxMeals => Mathf.Min(_maxMeals, 1 + (int)(_evolution * _maxMeals));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _all.Clear();
        _obstacles.Clear();
        _obstaclesTime = float.NegativeInfinity;
    }

    /// <summary>
    /// Empties its belly. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _me = ball;
        EatenPoints = 0;
        _prey = null;
        _lostPlaceEnd = 0f;
        _ballsInTheWay.Clear();
        _machine = null;
        _lostMachine = null;
        _nextMachine = 0f;
        _holdTime = 0f;
        _hunger = 0f;
        _isGhost = false;
        ball.Rb.excludeLayers = 0;
        _look.Hunger = 0f;
        _look.Death = 0f;
        _look.Ghost = 0f;
        _stunEnd = 0f;
        _wanderAngle = Random.Range(0f, 360f);
        _nextSearch = Time.time + Random.Range(0f, SearchPeriod); // Not all at the same time
        _look.ResetLook();

        // Its own shader draws it, not the disc of the other balls
        ball.Renderer.ColorInner = Color.clear;
        ball.Renderer.ColorOuter = Color.clear;
    }

    public override void OnEnableBehavior(BallEntity ball)
    {
        _all.Add(this);
    }

    /// <summary>
    /// Lets go of what it holds: the ball leaves the scene.
    /// </summary>
    public override void OnDisableBehavior(BallEntity ball)
    {
        _all.Remove(this);
        CancelMeals();
    }

    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        UpdateGhost();

        // The black hole is stronger
        if (ball.IsAttracted || ball.IsDuplicating || Time.time < _stunEnd) return;

        if (Time.time >= _nextSearch)
        {
            _nextSearch = Time.time + SearchPeriod;
            Search();
        }
        if (Time.time >= _nextGrab)
        {
            _nextGrab = Time.time + GrabPeriod;
            GrabBalls();
        }
        if (_prey != null && !IsEdible(_prey)) _prey = null;

        Vector2 position = ball.Rb.position;
        Vector2 direction;
        if (_machineMeal != null)
        {
            direction = Vector2.zero; // It stays there to eat
        }
        else if (IsMachineEdible(_machine))
        {
            direction = Attack(position);
        }
        else if (_prey != null)
        {
            direction = _prey.Rb.position - position;
            direction += _prey.Rb.linearVelocity * Mathf.Min(direction.magnitude / _speed, MaxPrediction);
            direction.Normalize();
        }
        else
        {
            direction = Wander(position, fixedDeltaTime);
        }

        if (_machineMeal == null) direction = AvoidObstacles(position, direction);
        Vector2 wanted = direction * GetSpeed();
        Rigidbody2D rb = ball.Rb;
        Vector2 force = (wanted - rb.linearVelocity) * _acceleration + wanted * rb.linearDamping;
        ball.Passport.ApplyExternalForce(force * rb.mass, PhysicsPriority.Behavior);
    }

    /// <summary>
    /// While it walks, no machine stops it nor takes it. Inside one, it does not touch the balls either: the factory goes on.
    /// Taken by the hand there, it stays a ghost until it is out.
    /// </summary>
    private void UpdateGhost()
    {
        bool isWalking = !_me.IsAttracted && !_me.IsDuplicating && !_me.IsBeingDragged && Time.time >= _stunEnd;
        _isGhost = (isWalking || _isGhost) && !_me.IsAttracted && _machineMeal == null && IsInMachine();
        _look.Ghost = _isGhost ? 1f : 0f;

        int excluded = 0;
        if (_isGhost) excluded = 1 << LayerMask.NameToLayer(MachineLayer) | 1 << _me.gameObject.layer;
        else if (isWalking) excluded = 1 << LayerMask.NameToLayer(MachineLayer);
        if (_me.Rb.excludeLayers != excluded) _me.Rb.excludeLayers = excluded;
    }

    private bool IsInMachine()
    {
        FindObstacles();
        foreach (Obstacle obstacle in _obstacles)
        {
            if (obstacle.Machine == null) continue;

            float distance = obstacle.Radius + _me.Collider.radius;
            if (((Vector2)obstacle.Transform.position - _me.Rb.position).sqrMagnitude < distance * distance) return true;
        }
        return false;
    }

    private float GetSpeed()
    {
        float speed = _calmSpeed;
        if (IsRaging) speed = _rageSpeed;
        else if (_prey != null) speed = _prey.Behavior is BallShitBehavior ? _baitSpeed : _speed;

        return speed * Mathf.Lerp(1f, WeakSpeed, _look.Hunger);
    }

    /// <summary>
    /// It walks into the walls without a bounce. Only a throw makes it bounce.
    /// </summary>
    public override float GetWallBounceSpeed(float impactSpeed, float wallSpeed) => Mathf.Min(impactSpeed, wallSpeed);

    /// <summary>
    /// It walks away from the fence.
    /// </summary>
    public override void OnFenceImpact(BallEntity ball, Vector2 inward)
    {
        _wanderAngle = Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg + Random.Range(-60f, 60f);
        if (IsRaging) _look.Bite();
    }

    public override int GetPointValue(BallEntity ball) => base.GetPointValue(ball) + EatenPoints;

    /// <summary>
    /// A click only makes it react, where the hand touches it.
    /// </summary>
    public override void OnClick(BallEntity ball)
    {
        Vector2 offset = Vector2.zero;
        if (!ball.IsProcessing && GameInputManager.Instance != null) offset = GameInputManager.Instance.GetCursorWorldPosition() - (Vector2)ball.transform.position;
        _look.Poke(offset);
        Shockwaves.Emit(ball.transform.position, PokeWave, IsRaging ? RageColor : PokeColor);
    }

    public override bool CanBeCut => false;

    // It walks by itself
    public override bool CanRoll => false;

    /// <summary>
    /// It never splits: only the defibrillator makes one.
    /// </summary>
    public override void OnDuplicate(BallEntity ball) { }

    public override void OnDragEnd(BallEntity ball) => Stun();

    public override void OnFrozen(BallEntity ball) => Stun();

    public override void OnThrown(BallEntity ball) => Stun();

    public override void OnBumped(BallEntity ball, Vector2 direction) => Stun();

    /// <summary>
    /// Lets it rest: it does not hunt during this time.
    /// </summary>
    public void Sleep(float duration)
    {
        Stun();
        _stunEnd = Time.time + duration;
    }

    private void Stun()
    {
        _stunEnd = Time.time + (IsRaging ? RageStunDuration : _stunDuration);
        _prey = null;
        _machine = null;
    }

    #region Hunt

    /// <summary>
    /// Chooses the nearest useless ball of its part of the zone. Without one, it helps the others with a ball that nobody hunts.
    /// Out of control, it goes to a machine first.
    /// </summary>
    private void Search()
    {
        FindObstacles();
        if (IsRaging) SearchMachine();
        Vector2 position = _me.Rb.position;
        CheckChase(position);

        // Out of control, it does not smell anything anymore
        BallEntity bait = IsRaging ? null : FindBait(position);
        if (bait != null)
        {
            if (bait != _prey) Chase(bait);
            return;
        }

        BallEntity mine = null;
        BallEntity free = null;
        float mineDistance = float.MaxValue;
        float freeDistance = float.MaxValue;
        foreach (BallEntity other in BallSystem.Balls)
        {
            if (!IsRaging && other.Behavior is BallShitBehavior) continue; // FindBait() already chose

            float distance = (other.Rb.position - position).sqrMagnitude;
            if (distance >= mineDistance || other.Behavior is BlackBallBehavior || !IsEdible(other) || !IsUseless(other) || IsLost(other)) continue;

            if (IsInMyPart(other.Rb.position, distance))
            {
                mine = other;
                mineDistance = distance;
            }
            else if (distance < freeDistance && !IsHunted(other))
            {
                free = other;
                freeDistance = distance;
            }
        }

        BallEntity best = mine != null ? mine : free;
        if (best == null || best == _prey) return;

        // It does not hesitate between two balls
        if (_prey != null && (best.Rb.position - position).magnitude > (_prey.Rb.position - position).magnitude * ChangeOfMind) return;

        Chase(best);
    }

    private void Chase(BallEntity prey)
    {
        _prey = prey;
        _chaseDistance = float.MaxValue;
    }

    /// <summary>
    /// Finds the nearest BallShit that attracts this ball and no other one. Near a machine, it is protected like the other balls:
    /// a factory can carry it to a pen.
    /// </summary>
    private BallEntity FindBait(Vector2 position)
    {
        BallEntity bait = null;
        float baitDistance = float.MaxValue;
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (!(ball.Behavior is BallShitBehavior)) continue;

            float distance = (ball.Rb.position - position).sqrMagnitude;
            if (distance >= baitDistance || !IsEdible(ball) || !IsUseless(ball) || IsLost(ball) || !IsBaitForMe(ball, distance)) continue;

            bait = ball;
            baitDistance = distance;
        }
        return bait;
    }

    /// <summary>
    /// Only the nearest black ball that can eat a bait goes to it. It keeps it, even if another one comes closer.
    /// </summary>
    private bool IsBaitForMe(BallEntity bait, float sqrDistance)
    {
        if (bait == _prey) return true;
        if (IsHunted(bait)) return false;

        foreach (BlackBallBehavior other in _all)
        {
            if (other != this && other.CanSmell(bait) && (other._me.Rb.position - bait.Rb.position).sqrMagnitude < sqrDistance) return false;
        }
        return true;
    }

    private bool CanSmell(BallEntity bait)
    {
        if (IsRaging || Time.time < _stunEnd || _me.IsProcessing || _me.IsBeingDragged || _me.IsAttracted) return false;
        return IsEdible(bait) && !IsLost(bait);
    }

    /// <summary>
    /// Forgets the prey if it does not get closer: something is in the way.
    /// </summary>
    private void CheckChase(Vector2 position)
    {
        if (_prey == null) return;
        if (!IsEdible(_prey) || !IsUseless(_prey))
        {
            _prey = null;
            return;
        }

        float distance = Vector2.Distance(_prey.Rb.position, position);
        if (distance < _chaseDistance - ChaseProgress)
        {
            _chaseDistance = distance;
            _chaseEnd = Time.time + MaxChaseDuration;
        }
        else if (Time.time >= _chaseEnd)
        {
            _lostPlace = _prey.Rb.position;
            _lostPlaceEnd = Time.time + GiveUpDuration;
            _prey = null;
        }
    }

    private bool IsLost(BallEntity ball)
    {
        return Time.time < _lostPlaceEnd && Vector2.Distance(ball.Rb.position, _lostPlace) < GiveUpRadius;
    }

    /// <summary>
    /// Tells if no other black ball is closer to a place.
    /// </summary>
    private bool IsInMyPart(Vector2 place, float sqrDistance)
    {
        foreach (BlackBallBehavior other in _all)
        {
            // The fence keeps them apart
            if (other._me.Pen != null && other._me.Pen != _me.Pen) continue;
            if (other != this && (other._me.Rb.position - place).sqrMagnitude < sqrDistance) return false;
        }
        return true;
    }

    private bool IsHunted(BallEntity ball)
    {
        foreach (BlackBallBehavior other in _all)
        {
            if (other != this && other._prey == ball) return true;
        }
        return false;
    }

    /// <summary>
    /// Takes the nearest balls around the body, one for each free tentacle. Remembers the ones to go around.
    /// </summary>
    private void GrabBalls()
    {
        Vector2 position = _me.Rb.position;
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(1 << _me.gameObject.layer);
        Physics2D.OverlapCircle(position, _me.Collider.radius * (1f + GrabReachPart) + GrabReach, filter, _inReach);
        _ballsInTheWay.Clear();
        foreach (Collider2D collider in _inReach)
        {
            if (collider.TryGetComponent(out BallEntity other) && other != _me && !(IsEdible(other) && IsUseless(other))) _ballsInTheWay.Add(other);
        }

        while (_meals.Count < MaxMeals)
        {
            BallEntity nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (Collider2D collider in _inReach)
            {
                if (!collider.TryGetComponent(out BallEntity ball)) continue;

                // A ball it already holds is not edible anymore
                float distance = (ball.Rb.position - position).sqrMagnitude;
                if (distance >= nearestDistance || !IsEdible(ball) || !IsUseless(ball)) continue;

                nearest = ball;
                nearestDistance = distance;
            }
            if (nearest == null) return;

            _meals.Add(new BlackBallMeal(nearest, nearest.Behavior is BlackBallBehavior ? RivalMealDuration : _mealDuration));
            _nextSearch = Mathf.Min(_nextSearch, Time.time + GrabPeriod); // The next prey at once
        }
    }

    private void SearchMachine()
    {
        if (_me.Pen != null)
        {
            _machine = null;
            return;
        }
        if (Time.time < _nextMachine) return;
        if (_machine != null && Time.time >= _machineChaseEnd)
        {
            // It cannot reach it: another one
            _lostMachine = _machine;
            _machine = null;
        }
        if (IsMachineEdible(_machine)) return;

        _machine = null;
        float nearest = float.MaxValue;
        foreach (Obstacle obstacle in _obstacles)
        {
            if (obstacle.Machine == _lostMachine || !IsMachineEdible(obstacle.Machine) || IsAttacked(obstacle.Machine)) continue;

            float distance = Vector2.Distance(obstacle.Machine.transform.position, _me.Rb.position) - obstacle.Radius;
            if (distance >= nearest) continue;

            nearest = distance;
            _machine = obstacle.Machine;
        }
        _lostMachine = null;
        _machineChaseEnd = Time.time + MaxMachineChaseDuration;
    }

    private bool IsAttacked(MachineEntity machine)
    {
        foreach (BlackBallBehavior other in _all)
        {
            if (other != this && other._machine == machine) return true;
        }
        return false;
    }

    private static bool IsMachineEdible(MachineEntity machine)
    {
        // Nothing eats the Sun
        return machine != null && !(machine is SunMachine) && machine.isActiveAndEnabled && !machine.IsBeingDragged && !machine.IsAttracted;
    }

    private bool IsEdible(BallEntity ball)
    {
        if (!ball.isActiveAndEnabled || ball.IsProcessing || ball.IsDuplicating || ball.IsBeingDragged || ball.IsAttracted || ball.Pinball != null) return false;
        if (_me.Pen != null && ball.Pen != _me.Pen) return false;
        if (ball.Behavior is FirstBallBehavior || ball.IsUnmovable) return false;
        if (ball.Behavior is BlackBallBehavior rival) return rival._eatenPoints < _eatenPoints;
        if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return false;
        if (ball.Behavior is BallShitBehavior shit && shit.Level > 0 && ball.Collider.radius > _me.Collider.radius) return false; // Too big for its mouth

        // The current of a generator keeps it away, even out of control
        if (ball.Behavior is YellowBallBehavior { IsPowered: true }) return false;
        return CraftingManager.Instance == null || !CraftingManager.Instance.IsBallSelected(ball);
    }

    /// <summary>
    /// Tells if a ball works for no machine, or is stuck next to one. The balls of a pen are its food.
    /// Out of control, only the new balls are protected.
    /// </summary>
    private bool IsUseless(BallEntity ball)
    {
        if (ball.Pen != null) return true;
        if (ball.FreeTime < _patience && !(ball.Behavior is BallShitBehavior)) return false;
        YellowBallBehavior cable = ball.Behavior as YellowBallBehavior;
        if (cable != null && cable.UnpoweredTime < _patience) return false;
        if (IsRaging || ball.Behavior is BlackBallBehavior) return true;

        // A cable never moves: without a generator for this long, it is useless too
        if (ball.IdleTime >= _stuckDuration && (cable == null || cable.UnpoweredTime >= _stuckDuration)) return true;

        Vector2 position = ball.Rb.position;
        foreach (Obstacle obstacle in _obstacles)
        {
            if (obstacle.Transform == null) continue;

            float distance = obstacle.Radius + _factoryDistance;
            if (((Vector2)obstacle.Transform.position - position).sqrMagnitude < distance * distance) return false;
        }
        return true;
    }

    private static void FindObstacles()
    {
        if (Time.time < _obstaclesTime + SearchPeriod) return;

        _obstaclesTime = Time.time;
        _obstacles.Clear();
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            _obstacles.Add(new Obstacle { Transform = machine.transform, Radius = machine.PhysicalRadius, Machine = machine });
        }
        foreach (BlackHole hole in FindObjectsByType<BlackHole>(FindObjectsSortMode.None))
        {
            _obstacles.Add(new Obstacle { Transform = hole.transform, Radius = hole.GRadius + BlackHoleMargin });
        }
        foreach (Shop shop in FindObjectsByType<Shop>(FindObjectsSortMode.None))
        {
            _obstacles.Add(new Obstacle { Transform = shop.transform, Radius = ShopRadius });
        }
    }

    private Vector2 Wander(Vector2 position, float deltaTime)
    {
        _wanderAngle += Random.Range(-1f, 1f) * WanderTurn * Mathf.Sqrt(deltaTime);
        Vector2 direction = Quaternion.Euler(0f, 0f, _wanderAngle) * Vector2.right;

        // Pushed in a corner by the others, it leaves it
        bool isMoving = _me.IdleTime < TrappedDelay * 0.5f;
        foreach (BlackBallBehavior other in _all)
        {
            Vector2 offset = position - other._me.Rb.position;
            if (other != this && isMoving && offset.magnitude < RivalDistance) direction += offset.normalized;
        }
        direction.Normalize();

        GameZone zone = GameZone.Instance;
        if (zone == null) return direction;

        // Turns back before the walls
        float margin = _me.Collider.radius + WallDistance;
        Vector2 inside = zone.Clamp(position, margin);
        if (inside == position || Vector2.Dot(direction, inside - position) > 0f) return direction;

        direction = (inside - position).normalized;
        _wanderAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return direction;
    }

    /// <summary>
    /// Turns the direction around everything that is close.
    /// </summary>
    private Vector2 AvoidObstacles(Vector2 position, Vector2 direction)
    {
        Vector2 result = direction;
        foreach (BallEntity ball in _ballsInTheWay)
        {
            if (ball.isActiveAndEnabled && !ball.IsProcessing) TurnAround(ball.Rb.position, ball.Collider.radius, AvoidBallDistance);
        }
        foreach (Obstacle obstacle in _obstacles)
        {
            if (obstacle.Transform == null) continue;

            // It goes straight to its prey, through the machines. With nothing to eat, it leaves them alone, and in a pen the fence does it
            if (obstacle.Machine != null && (_prey != null || IsRaging || _me.Pen != null)) continue;

            float room = AvoidDistance;
            if (_prey != null)
            {
                float preyGap = Vector2.Distance(_prey.Rb.position, obstacle.Transform.position) - obstacle.Radius;
                room = Mathf.Clamp(preyGap - _me.Collider.radius, MinAvoidDistance, AvoidDistance);
            }
            TurnAround(obstacle.Transform.position, obstacle.Radius, room);
        }
        return result.normalized;

        // Pushes the direction away from something, and to the side the ball already goes to
        void TurnAround(Vector2 place, float radius, float room)
        {
            Vector2 offset = position - place;
            float gap = offset.magnitude - radius - _me.Collider.radius;
            if (gap >= room) return;

            float strength = Mathf.Clamp01(1f - gap / room) * AvoidStrength;
            Vector2 away = offset.normalized;
            Vector2 side = Vector2.Perpendicular(away);
            if (Vector2.Dot(side, direction) < 0f) side = -side;
            result += (away + side) * strength;
        }
    }

    #endregion

    #region Meal

    /// <summary>
    /// Goes to a machine, then puts its tentacles around it.
    /// </summary>
    /// <returns>Where the ball goes.</returns>
    private Vector2 Attack(Vector2 position)
    {
        Collider2D collider = _machine.PhysicsCollider;
        Vector2 contact = collider != null ? collider.ClosestPoint(position) : (Vector2)_machine.transform.position;
        if (Vector2.Distance(position, contact) > _me.Collider.radius + HoldDistance) return ((Vector2)_machine.transform.position - position).normalized;

        _machineMeal = new BlackBallMeal(_machine, _machineMealDuration);
        _meals.Add(_machineMeal);
        _look.Bite();
        return Vector2.zero;
    }

    /// <summary>
    /// Moves everything it holds, even while the player drags it.
    /// </summary>
    private void Eat()
    {
        _look.ClearGrabs();

        // Held itself, by a machine or by a bigger one
        if (_me.IsProcessing)
        {
            CancelMeals();
            return;
        }

        Vector2 center = _me.transform.position;
        float radius = _me.Collider.radius;
        for (int i = _meals.Count - 1; i >= 0; i--)
        {
            BlackBallMeal meal = _meals[i];
            if (meal.IsLost(center, radius, MaxMachineGap))
            {
                meal.Cancel();
                RemoveMeal(i);
                continue;
            }

            if (meal.Advance(center, radius, Time.deltaTime)) Swallow(meal);
            meal.Show(_look);
            if (meal.IsOver) RemoveMeal(i);
        }
    }

    private void CancelMeals()
    {
        foreach (BlackBallMeal meal in _meals) meal.Cancel();
        _meals.Clear();
        _machineMeal = null;
    }

    private void RemoveMeal(int index)
    {
        if (_meals[index] == _machineMeal)
        {
            _machineMeal = null;
            _machine = null;
            _nextMachine = Time.time + _digestionDuration;
        }
        _meals.RemoveAt(index);
    }

    /// <summary>
    /// A ball gives its points. A machine gives nothing, like in the black hole.
    /// </summary>
    private void Swallow(BlackBallMeal meal)
    {
        Vector2 center = _me.transform.position;
        _look.Bite();
        if (!_me.IsDuplicating)
        {
            DOTween.Kill(_me);
            _me.transform.localScale = Vector3.one;
            _me.transform.DOPunchScale(Vector3.one * BitePunch, BitePunchDuration, 4).SetTarget(_me);
        }

        if (meal.Machine != null)
        {
            Shockwaves.Emit(center, SwallowWave, RageColor);

            // At once, so that its network knows
            meal.Machine.gameObject.SetActive(false);
            Destroy(meal.Machine.gameObject);
            return;
        }

        _hunger = 0f;
        bool wasRaging = IsRaging;
        BallEntity ball = meal.Ball;
        Shockwaves.Emit(ball.transform.position, BiteWave, ball.Data.color);
        EatenPoints += ball.Behavior != null ? ball.Behavior.GetPointValue(ball) : ball.Data.pointValue;
        BallPoolManager.Instance.ReleaseBall(ball);
        if (IsRaging && !wasRaging) Shockwaves.Emit(center, RageWave, RageColor);
    }

    /// <summary>
    /// Out of control, it slips out of the hand after a moment.
    /// </summary>
    private void Struggle()
    {
        if (!IsRaging || !_me.IsBeingDragged)
        {
            _holdTime = 0f;
            return;
        }

        _holdTime += Time.deltaTime;
        if (_holdTime < _maxHoldDuration || GameInputManager.Instance == null) return;

        _holdTime = 0f;
        GameInputManager.Instance.ForceDrop(_me);
        _look.Bite();
        _me.Passport.RequestVelocity(Random.insideUnitCircle.normalized * EscapeSpeed, PhysicsPriority.Machine, VelocityMode.Override);
    }

    /// <summary>
    /// Counts the time without food, only while it is trapped: a free ball can wait for its next prey.
    /// </summary>
    private void Starve()
    {
        if (_me.IsProcessing || _me.IsBeingDragged) return;

        bool isTrapped = _me.Pen != null || _me.IdleTime > TrappedDelay;
        _hunger = isTrapped ? _hunger + Time.deltaTime / _starvationDuration : Mathf.Max(0f, _hunger - Time.deltaTime / ReliefDuration);
        _look.Hunger = Mathf.InverseLerp(VisibleHunger, 1f, _hunger);
        if (_hunger >= 1f) Die();
    }

    /// <summary>
    /// Its tentacles go back in, its eyes close and it shrinks. A BallShit is all that is left: the bigger the monster, the bigger the BallShit.
    /// </summary>
    private void Die()
    {
        CancelMeals();
        _look.ClearGrabs();
        _me.Lock();

        float radius = _me.Collider.radius;
        float evolution = _evolution;
        int level = BallShitBehavior.FindLevel(_me.Renderer.Radius / _corpseData.radius);
        float corpseRadius = _corpseData.radius * BallShitBehavior.GetSize(level) + _me.Renderer.Thickness * 0.5f;
        DOVirtual.Float(0f, 1f, DeathDuration, progress =>
        {
            _look.Death = progress;
            _look.SetGrowth(Mathf.Lerp(radius, corpseRadius, progress * progress), Mathf.Lerp(evolution, 0f, progress));
        }).SetTarget(_me).OnComplete(() =>
        {
            Vector2 place = _me.transform.position;
            Shockwaves.Emit(place, DeathWave, _corpseData.color);
            BallPoolManager.Instance.ReleaseBall(_me);
            BallEntity corpse = BallPoolManager.Instance.SpawnBall(_corpseData, place);
            if (corpse == null) return;

            ((BallShitBehavior)corpse.Behavior).Level = level;
            corpse.PlayDuplicationParticles();
        });
    }

    private void ShowSize()
    {
        float size = Mathf.Min(Mathf.Sqrt(1f + _growth * _eatenPoints), _maxSize);
        var ring = _me.Renderer;
        ring.Radius = _me.Data.radius * size;
        float radius = ring.Radius + ring.Thickness * 0.5f;
        _me.Collider.radius = radius;
        _evolution = Mathf.Pow(Mathf.Clamp01(_eatenPoints / (_ragePoints * LastStage)), EvolutionCurve);
        _look.SetGrowth(radius, _evolution);
        _look.Rage = IsRaging ? 1f : 0.5f * Mathf.InverseLerp(_warningPoints, _ragePoints, _eatenPoints);
        _ground.Radius = radius * GroundRadius;
    }

    /// <summary>
    /// The eyes look at the prey, or where the ball goes.
    /// </summary>
    private void Update()
    {
        if (_me == null) return;

        Struggle();
        Eat();
        Starve();
        Vector2 position = _me.Rb.position;
        if (_machine != null) _look.Target = ((Vector2)_machine.transform.position - position).normalized;
        else if (_prey != null) _look.Target = (_prey.Rb.position - position).normalized;
        else _look.Target = Vector2.ClampMagnitude(_me.Rb.linearVelocity, 1f);
    }

    #endregion
}
