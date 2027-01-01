using DG.Tweening;
using Shapes;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A ball of the playfield. It owns its state: clicks, drag, duplication and every effect that ends by itself.
/// All of it ends when the ball is disabled, so a ball taken from the pool is always like a new one.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(BallJellyBounce))]
public class BallEntity : MonoBehaviour, IDraggable
{
    // Part of the shockwave that is left when the ball hits something else than the wall: it must not hide the machine
    private const float OffWallWave = 0.5f;

    // Time of a birth, and part of it at which the hole of the ring starts to open
    private const float BirthDuration = 0.45f;
    private const float HoleStart = 0.35f;

    // A ball that stays this close to a place goes nowhere. A bit more than the circle of a green ball and the swing of a blue one
    private const float IdleDistance = 6f;

    [Required]
    [SerializeField] private BallDataSO _data;

    [Header("References")]
    [SerializeField] private Disc _renderer;

    [Header("States")]
    [SerializeField] private bool _isProcessing;
    [SerializeField] private bool _isDuplicating;

    [Header("Duplication Feel Settings (Mitosis)")]
    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The duration of the initial preparation/elongation phase.")]
    private float _prepDuration = 0.35f;

    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The duration of the actual split/separation phase.")]
    private float _splitDuration = 0.45f;


    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The intensity of the preparatory vibration/shake effect before splitting.")]
    private float _vibrationIntensity = 0.08f;

    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The maximum visual stretch applied to the balls along the split axis.")]
    private float _maxStretch = 1.4f;

    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The minimum visual squash applied to the balls perpendicular to the split axis.")]
    private float _minSquash = 0.6f;

    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The parting impulse force applied immediately after the split concludes to restore natural momentum.")]
    private float _partingImpulse = 4f;


    [SerializeField, FoldoutGroup("Duplication Settings")]
    [Tooltip("The ease function used for the scale recovery.")]
    private Ease _scaleEase = Ease.OutElastic;

    private float _lastClickTime = float.NegativeInfinity; // Nobody clicked it yet
    private int _currentClickCount;
    private Rigidbody2D _rb;
    private CircleCollider2D _collider;
    private BallBehavior _behavior; // Found on the prefab
    private bool _isBeingDragged;
    private float _originalMass;
    private float _ringThickness;
    private float _openRadius; // Radius the ring gets back at the end of the birth, 0 when there is none
    private Vector2 _idlePlace;
    private float _idleStart;
    private float _freeStart;
    private float _boostEnd;
    private float _restBrake; // The one of the prefab
    private float _rollStart;
    private SortingGroup _front; // Null until the player takes the ball

    // A push reaches the body one physics step late: before this time, a slow ball may not have left yet
    private const float MinRollTime = 0.1f;

    // Under these speeds, the player puts the ball down, and a hit only pushes it
    private const float HandThrowSpeed = 6f;
    private const float HitSpeed = 3f;

    // In the hand, the ball is over the machines, just under the places of their gauges (see BeatPearl). Let go, it stays there until a machine can take it
    private const string FrontLayer = "SomeParts";
    private const int FrontOrder = 90;
    private const float FrontDuration = 0.15f;

    /// <summary>
    /// A collider this ball does not collide with for a moment.
    /// </summary>
    private struct IgnoredCollider
    {
        public Collider2D Collider;
        public float EndTime;
    }

    /// <summary>
    /// How a machine wants the ball it holds to split.
    /// </summary>
    private sealed class MachineSplit
    {
        public Vector2 ChildDirection;
        public float Speed;
        public System.Action<BallEntity> OnSplit;
    }

    // Effects that end by themselves. Step() watches their end time (game time).
    private readonly List<IgnoredCollider> _ignoredColliders = new List<IgnoredCollider>();
    private float _heavyMassEndTime;

    // Request of the machine that duplicates the ball, null when the ball is free
    private MachineSplit _machineSplit;

    // When the hand of the player last let the ball go
    private float _handTime = float.NegativeInfinity;

    // A throw takes some time to arrive
    private const float HandDuration = 6f;

    /// <summary>
    /// Raised when the player clicks on a ball that takes the click.
    /// </summary>
    public static event System.Action<BallEntity> Clicked;

    /// <summary>
    /// Raised when the ball leaves the scene, to the pool or for good. Whatever holds the ball must let it go.
    /// </summary>
    public event System.Action Removed;

    public BallDataSO Data => _data;
    public Rigidbody2D Rb => _rb;
    public Disc Renderer => _renderer;
    public bool IsBeingDragged => _isBeingDragged;
    public BallBehavior Behavior => _behavior; // Exposed for EnergyManager

    private BallPhysicsPassport _passport;
    public BallPhysicsPassport Passport => _passport;

    /// <summary>
    /// Squishy look of the ball.
    /// </summary>
    public BallJellyBounce Jelly { get; private set; }

    /// <summary>
    /// Place of this ball in the list of BallSystem.
    /// </summary>
    public int SystemIndex { get; set; }

    public float ColliderRadius => _data.radius + (_ringThickness / 2);

    /// <summary>
    /// True during the birth of the ball: its ring is not open yet, and nothing else may change it.
    /// </summary>
    public bool IsAppearing => _openRadius > 0f;

    public bool IsProcessing
    {
        get => _isProcessing;
        set => _isProcessing = value;
    }

    public bool IsDuplicating => _isDuplicating;

    /// <summary>
    /// True while a craft keeps the ball still. Only the craft and the hand of the player move it.
    /// </summary>
    public bool IsFrozen { get; private set; }

    /// <summary>
    /// Time of a whole duplication, in seconds.
    /// </summary>
    public float DuplicationDuration => _prepDuration + _splitDuration;

    /// <summary>
    /// True for the Nightmare Ball: no hand, no machine and no black hole can take it.
    /// </summary>
    public bool IsUnmovable => _behavior is NightmareBall;

    public int CurrentClickCount
    {
        get => _currentClickCount;
        set => _currentClickCount = value;
    }

    /// <summary>
    /// Gets or sets whether the ball is currently attracted by a black hole.
    /// </summary>
    public bool IsAttracted { get; set; }

    /// <summary>
    /// The core that plays with the ball, null outside of a pinball.
    /// </summary>
    public PinballCore Pinball { get; set; }

    /// <summary>
    /// The fence that holds the ball, null outside.
    /// </summary>
    public PenMachine Pen { get; set; }

    public CircleCollider2D Collider => _collider;

    /// <summary>
    /// The last machine that threw the ball. Null once the player took it: it is his own then.
    /// </summary>
    public MachineEntity Maker { get; set; }

    /// <summary>
    /// The slit that a Clicker leaves in the ring.
    /// </summary>
    public BallCut Cut { get; private set; }

    /// <summary>
    /// Time the ball has been going nowhere, in seconds. Starts again when a machine or the player takes it.
    /// </summary>
    public float IdleTime => Time.time - _idleStart;

    /// <summary>
    /// Time since the ball was made, or since the hand, a machine or a duplication let it go, in seconds.
    /// </summary>
    public float FreeTime => Time.time - _freeStart;

    /// <summary>
    /// True for a ball that the player holds, or has just thrown.
    /// </summary>
    public bool IsFromHand => _isBeingDragged || Time.time - _handTime < HandDuration;

    /// <summary>
    /// Real weight of the ball. The mass of its body is higher for a moment when it leaves a machine or splits.
    /// </summary>
    public float Weight => _originalMass;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<CircleCollider2D>();
        _passport = GetComponent<BallPhysicsPassport>();
        Jelly = GetComponent<BallJellyBounce>();
        // Find the behavior component added to the prefab
        _behavior = GetComponent<BallBehavior>();

        _originalMass = _rb.mass;
        _restBrake = _rb.linearDamping;
        _ringThickness = _renderer.Thickness;
        Cut = new BallCut(_renderer);

        if (_data != null) ApplyData(_data);
    }

    /// <summary>
    /// Does what the ball has to do before each physics step. Called by BallSystem.
    /// </summary>
    /// <param name="maxSpeed">Speed a free ball never passes. A dragged ball follows the hand, however fast it is.</param>
    public void Step(float time, float deltaTime, float maxSpeed)
    {
        EndExpiredEffects(time);
        if (_isProcessing || _isDuplicating || _isBeingDragged) _freeStart = time;
        if (_isProcessing || _isBeingDragged || (_rb.position - _idlePlace).sqrMagnitude > IdleDistance * IdleDistance)
        {
            _idlePlace = _rb.position;
            _idleStart = time;
        }

        // Skip behavior execution if being dragged
        // In a pinball, the core moves the ball
        if (!_isProcessing && !_isBeingDragged && Pinball == null) _behavior?.ExecuteFixedUpdate(this, deltaTime);

        if (_behavior != null) maxSpeed = _behavior.GetMaxSpeed(maxSpeed);

        // In a dragged pile, every ball would look for all the others on its way
        float sweptRadius = _isBeingDragged && GameInputManager.DragsMany ? Mathf.Infinity : ColliderRadius;
        _passport.ApplyRequests(_isBeingDragged || time < _boostEnd ? Mathf.Infinity : maxSpeed, sweptRadius);
        Jelly.DetectImpact(_passport.TrueVelocity, time);

        bool isSlow = _passport.TrueVelocity.sqrMagnitude < BallSystem.RestSpeed * BallSystem.RestSpeed;
        if (IsRolling && isSlow && !_isProcessing && time - _rollStart > MinRollTime) StopRolling();
        if (_front != null && _front.enabled && !_isBeingDragged && time - _handTime > FrontDuration) _front.enabled = false;
    }

    /// <summary>
    /// Turns this ball into a new ball of the given type.
    /// </summary>
    public void Initialize(BallDataSO newData)
    {
        ResetState();
        ApplyData(newData);
    }

    /// <summary>
    /// Gives the ball the look, the size and the behavior of its type.
    /// </summary>
    private void ApplyData(BallDataSO newData)
    {
        _data = newData;

        if (newData != null && newData.id == "NightmareBall")
        {
            var behaviors = GetComponents<BallBehavior>();
            foreach (var b in behaviors)
            {
                if (!(b is NightmareBall))
                {
                    if (Application.isPlaying) Destroy(b);
                    else DestroyImmediate(b);
                }
            }

            _behavior = GetComponent<NightmareBall>();
            if (_behavior == null)
            {
                _behavior = gameObject.AddComponent<NightmareBall>();
            }
        }

        UpdateVisualsAndPhysics();
        _behavior?.Initialize(this);
    }

    /// <summary>
    /// Stops everything that runs on this ball and gives it back the state of a new one.
    /// </summary>
    private void ResetState()
    {
        Free();
        EndEffects();
        StopRolling();
        Maker = null;
        if (_front != null) _front.enabled = false;

        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _currentClickCount = 0;
        Cut.Reset();
        _lastClickTime = float.NegativeInfinity;
        _isBeingDragged = false;
        _handTime = float.NegativeInfinity;
        IsAttracted = false;
        Pinball = null;
        Pen = null;
        _idleStart = Time.time;
        _freeStart = Time.time;
        _boostEnd = 0f;
    }

    #region Interaction Relay

    public void ReceiveClick()
    {
        if (_isProcessing || _isDuplicating) return;
        if (Time.time - _lastClickTime < _data.clickCooldown) return;

        Clicked?.Invoke(this);
        if (CountClick())
        {
            _behavior?.OnDuplicate(this);
        }
    }

    /// <summary>
    /// Counts one click and plays its feedback.
    /// </summary>
    /// <returns>True if the ball got all its clicks: it must duplicate now, and its count starts again.</returns>
    public bool CountClick()
    {
        _lastClickTime = Time.time;
        _currentClickCount++;
        _behavior?.OnClick(this);
        if (Cut.IsCracked) ShowCrack(Vector2.zero);

        if (_currentClickCount < _data.clicksRequiredForDuplication) return false;

        _currentClickCount = 0;
        return true;
    }

    /// <summary>
    /// Counts the click of a machine: it cracks the ring of the ball.
    /// </summary>
    /// <param name="side">Where the ball would split.</param>
    /// <returns>True if the ball must duplicate now.</returns>
    public bool CountMachineClick(Vector2 side)
    {
        bool isLast = CountClick();
        if (!isLast && _behavior != null && _behavior.CanBeCut) ShowCrack(side);
        return isLast;
    }

    /// <summary>
    /// Shows the crack of a ball that a Clicker already clicked.
    /// </summary>
    public void ShowCrack(Vector2 side) => Cut.Crack(side, (float)_currentClickCount / Mathf.Max(1, _data.clicksRequiredForDuplication - 1));

    private void OnCollisionEnter2D(Collision2D collision)
    {
        ContactPoint2D contact = collision.GetContact(0);
        Vector2 impactVelocity = contact.normal * Vector2.Dot(_passport.TrueVelocity, contact.normal);
        // PLAY SOUND EFFECT (LATER)
        bool isWall = collision.gameObject.TryGetComponent(out GameZone _);
        if (isWall) ElasticGround.Push(contact.point, impactVelocity * Weight);

        // Hit by a thrown ball, it rolls too
        bool canStart = !IsRolling && !_isBeingDragged && !_isProcessing && !IsCable;
        if (canStart && collision.gameObject.TryGetComponent(out BallEntity other) && other.IsRolling)
        {
            // Not the relative velocity of the collision: in a slow one, it is the one after the hit
            Vector2 hit = other._passport.TrueVelocity - _passport.TrueVelocity;
            if (hit.sqrMagnitude > HitSpeed * HitSpeed) Roll();
        }

        // In a pinball there are too many impacts: the core shows the ones that count
        if (Pinball == null && (isWall || _data.shocksEverything))
        {
            float power = isWall ? _data.shockwavePower : _data.shockwavePower * OffWallWave;
            Shockwaves.EmitImpact(contact.point, impactVelocity, power, _data.color, isWall);
        }

        if (Pinball != null) Pinball.OnBallCollision(this, collision);
        else _behavior?.OnBallCollisionEnter(this, collision);
    }

    #endregion

    #region Drag Logic

    public bool OnDragStart()
    {
        if (_isDuplicating) return false;
        if (IsUnmovable) return false;

        if (_isProcessing)
        {
            if (CraftingManager.Instance == null || !CraftingManager.Instance.IsCrafting || !CraftingManager.Instance.IsBallSelected(this))
            {
                return false;
            }
        }

        _isBeingDragged = true;
        Maker = null;
        // The walls and the machines stop it in the hand, like any other ball
        if (IsFrozen) _passport.SetLockState(false);
        _behavior?.OnDragStart(this);
        return true;
    }

    public void OnDragUpdate(Vector2 velocity)
    {
        // In a large selection, each ball would be sorted alone
        if (!GameInputManager.DragsMany) BringToFront();

        // Use the passport instead of direct RB access
        _passport.RequestVelocity(velocity, PhysicsPriority.Drag, VelocityMode.Override);
    }

    /// <summary>
    /// Draws the ball over the machines, as long as the player holds it.
    /// </summary>
    private void BringToFront()
    {
        if (_front == null)
        {
            _front = gameObject.AddComponent<SortingGroup>();
            _front.sortingLayerName = FrontLayer;
            _front.sortingOrder = FrontOrder;
        }
        if (!_front.enabled) _front.enabled = true;
    }

    public void OnDragEnd()
    {
        _isBeingDragged = false;
        _handTime = Time.time;
        if (IsFrozen)
        {
            // The craft still has it: it stays where the player puts it
            _passport.SetLockState(true);
            return;
        }
        if (!IsCable && _passport.TrueVelocity.sqrMagnitude > HandThrowSpeed * HandThrowSpeed) Roll();
        _behavior?.OnDragEnd(this);
    }

    public void OnDragRotate(float scrollDelta) { }

    #endregion

    #region Visuals and Gizmos

    private void UpdateVisualsAndPhysics()
    {
        if (_data == null) return;

        _renderer.ColorInner = _data.color * 0.7f;
        _renderer.ColorOuter = _data.color;
        _renderer.Radius = _data.radius;

        if (_collider != null) _collider.radius = ColliderRadius;
        if (_rb != null) _rb.gravityScale = 0f;
    }

    private void OnEnable()
    {
        BallSystem.Add(this);
        _behavior?.OnEnableBehavior(this);
    }

    private void OnDisable()
    {
        // Debug.Log($"[DIAGNOSTIC] Ball {gameObject.name} (ID: {(_data != null ? _data.id : "null")}) was deactivated. Stack Trace:\n{System.Environment.StackTrace}");

        BallSystem.Remove(this);
        Removed?.Invoke();
        ResetState();
        _behavior?.OnDisableBehavior(this);
    }

    private void OnDrawGizmos()
    {
        _behavior?.OnDrawGizmosBehavior(this);
    }

    private void OnValidate()
    {
        UpdateVisualsAndPhysics();
    }

    #endregion

    #region Physics Modifiers

    /// <summary>
    /// Takes the ball out of the game: no physics, no collision, no input. Only its owner moves it.
    /// </summary>
    public void Lock()
    {
        _isProcessing = true;
        _collider.enabled = false;
        _passport.SetLockState(true);
    }

    /// <summary>
    /// Gives a locked ball back to the game.
    /// </summary>
    public void Unlock()
    {
        IsFrozen = false;
        _isProcessing = false;
        _collider.enabled = true;
        _passport.SetLockState(false);
    }

    /// <summary>
    /// Gives a locked ball back to the game with the speed a machine throws it at, whatever its mass. It rolls until it is almost still.
    /// </summary>
    public void Throw(Vector2 velocity)
    {
        Roll();
        Launch(velocity);
    }

    private void Launch(Vector2 velocity)
    {
        Unlock();
        _behavior?.OnThrown(this);
        _passport.RequestVelocity(velocity, PhysicsPriority.Machine, VelocityMode.Override);
        if (Pinball != null) Pinball.OnBallThrown(this, velocity);
    }

    /// <summary>
    /// Throws the ball faster than the common speed limit, for a moment. It does not roll: it stops near its blast.
    /// </summary>
    /// <param name="boostDuration">Time without the limit, in seconds.</param>
    public void Throw(Vector2 velocity, float boostDuration)
    {
        _boostEnd = Time.time + boostDuration;
        StopRolling();
        Launch(velocity);
    }

    /// <summary>
    /// True while the ball goes where something threw it: its brake is low, and it bounces. At rest, it is heavy again.
    /// </summary>
    public bool IsRolling { get; private set; }

    /// <summary>
    /// False for a ball that always brakes the same way.
    /// </summary>
    public bool CanRoll => _restBrake > BallSystem.RollingBrake && (_behavior == null || _behavior.CanRoll);

    // A cable only rolls out of a machine: a hit would break the factory
    private bool IsCable => _behavior is YellowBallBehavior;

    private void Roll()
    {
        if (!CanRoll) return;

        _rollStart = Time.time;
        if (IsRolling) return;

        IsRolling = true;
        _rb.linearDamping = BallSystem.RollingBrake;
        _collider.sharedMaterial = BallSystem.RollingMaterial;
    }

    /// <summary>
    /// The ball brakes as if nothing threw it.
    /// </summary>
    public void StopRolling()
    {
        if (!IsRolling) return;

        IsRolling = false;
        _rb.linearDamping = _restBrake;
        _collider.sharedMaterial = null;
    }

    /// <summary>
    /// Birth of a ball that comes out of nothing: a small dot grows, and opens into the ring of the ball, like a cell.
    /// It is only a look: the ball is already in the game. A machine that makes a ball calls it once it holds the ball.
    /// </summary>
    /// <returns>The time of the birth. It completes even if something takes the ball over, so a machine never waits for nothing.</returns>
    public Tween Appear(float duration = BirthDuration)
    {
        ResetShape();
        _openRadius = _renderer.Radius;
        Vector3 scale = transform.localScale = Vector3.zero;

        return DOVirtual.Float(0f, 1f, duration, progress =>
        {
            // A craft, a machine or the black hole wrote another scale: the ball is theirs
            if (transform.localScale != scale) OpenRing();
            if (!IsAppearing) return;

            transform.localScale = scale = Vector3.one * Mathf.SmoothStep(0f, 1f, progress);
            if (progress < 1f) ShowBirth(_renderer, _openRadius, _ringThickness, progress);
            else OpenRing();
        }).SetEase(Ease.Linear).SetTarget(this);
    }

    /// <summary>
    /// Opens the hole in the middle of a ball that is born. The outer edge does not move. The menus use it too.
    /// </summary>
    /// <param name="radius">Radius of the ring once it is born.</param>
    /// <param name="thickness">Its thickness once it is born.</param>
    /// <param name="progress">0 for a full dot, 1 for the normal ring.</param>
    public static void ShowBirth(Disc ring, float radius, float thickness, float progress)
    {
        float edge = radius + thickness / 2f;
        float hole = (radius - thickness / 2f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HoleStart, 1f, progress));
        ring.Radius = (edge + hole) / 2f;
        ring.Thickness = edge - hole;
    }

    /// <summary>
    /// Ends the birth: the ring is exactly the normal one.
    /// </summary>
    private void OpenRing()
    {
        if (!IsAppearing) return;

        _renderer.Radius = _openRadius;
        _renderer.Thickness = _ringThickness;
        _openRadius = 0f;
    }

    /// <summary>
    /// Stops what changes the shape of the ball (birth, click, duplication) and gives it its normal shape back.
    /// </summary>
    public void ResetShape()
    {
        DOTween.Kill(this);
        OpenRing();
        transform.localScale = Vector3.one;
    }

    /// <summary>
    /// Stops every animation of the ball and gives it back to the game with its normal shape.
    /// </summary>
    public void Free()
    {
        ResetShape();
        DOTween.Kill(transform);
        transform.rotation = Quaternion.identity;
        _isDuplicating = false;
        Unlock();
    }

    /// <summary>
    /// Stops all that the ball does and keeps it still, until Free(). The player can still click it and drag it.
    /// Whatever its type, it is then a ball at rest: nothing it was doing starts again.
    /// </summary>
    public void Freeze()
    {
        Free();
        Jelly.ResetJellyState();
        EndHeavyMass();
        _behavior?.OnFrozen(this);

        IsFrozen = true;
        _isProcessing = true;
        _passport.SetLockState(!_isBeingDragged);
    }

    /// <summary>
    /// Stops the collisions between this ball and a collider for a moment.
    /// They come back at the end of the duration, or as soon as the ball leaves the scene.
    /// To let two balls overlap, call it on both: the first one to leave gives the collisions back.
    /// </summary>
    public void IgnoreCollisionFor(Collider2D other, float duration)
    {
        if (other == null) return;

        var ignored = new IgnoredCollider { Collider = other, EndTime = Time.time + duration };
        Physics2D.IgnoreCollision(_collider, other, true);

        for (int i = 0; i < _ignoredColliders.Count; i++)
        {
            if (_ignoredColliders[i].Collider != other) continue;

            // Already ignored: keep the end that comes last
            if (_ignoredColliders[i].EndTime < ignored.EndTime) _ignoredColliders[i] = ignored;
            return;
        }

        _ignoredColliders.Add(ignored);
    }

    /// <summary>
    /// Every machine stops the ball again, even the one that has just ejected it.
    /// </summary>
    public void CollideWithMachines()
    {
        for (int i = _ignoredColliders.Count - 1; i >= 0; i--)
        {
            Collider2D other = _ignoredColliders[i].Collider;
            if (other != null && other.GetComponentInParent<MachineEntity>() != null) EndIgnoredCollision(i);
        }
    }

    /// <summary>
    /// Temporarily makes the ball heavier for a duration, so it pushes other balls easily.
    /// An impulse that must give a speed has to be multiplied by the mass of the body, after this call.
    /// </summary>
    public void SetTemporaryHeavyMass(float duration, float massMultiplier = 50f)
    {
        // Use the cached original mass to prevent compounding mass issues when called multiple times
        _rb.mass = _originalMass * massMultiplier;
        _heavyMassEndTime = Mathf.Max(_heavyMassEndTime, Time.time + duration);
    }

    /// <summary>
    /// Ends the temporary effects whose time is over.
    /// </summary>
    private void EndExpiredEffects(float time)
    {
        if (time >= _heavyMassEndTime) EndHeavyMass();

        for (int i = _ignoredColliders.Count - 1; i >= 0; i--)
        {
            if (time >= _ignoredColliders[i].EndTime) EndIgnoredCollision(i);
        }
    }

    /// <summary>
    /// Ends all the temporary effects now.
    /// </summary>
    private void EndEffects()
    {
        EndHeavyMass();

        for (int i = _ignoredColliders.Count - 1; i >= 0; i--)
        {
            EndIgnoredCollision(i);
        }
    }

    private void EndHeavyMass()
    {
        if (_heavyMassEndTime == 0f) return;

        _heavyMassEndTime = 0f;
        _rb.mass = _originalMass;
    }

    private void EndIgnoredCollision(int index)
    {
        Collider2D other = _ignoredColliders[index].Collider;
        _ignoredColliders.RemoveAt(index);

        // The other object can be destroyed in the meantime
        if (other != null) Physics2D.IgnoreCollision(_collider, other, false);
    }

    #endregion

    #region Default Performers

    /// <summary>
    /// Performs a high-fidelity mitosis-style duplication animation using DOTween.
    /// During the division, the parent and child balls ignore collision between each other
    /// but continue to interact physically with other dynamic objects.
    /// </summary>
    public void PerformDefaultDuplicate()
    {
        PerformDuplicate(_data);
    }

    /// <summary>
    /// Duplicates a ball held by a machine, following the rule of its behavior.
    /// The two balls do not fly apart: they stay locked on the spot and the machine ejects them.
    /// </summary>
    /// <param name="childDirection">Where the machine will eject the child: the ball stretches that way.</param>
    /// <param name="speed">Speed of the animation, 1 for the speed of a free ball.</param>
    /// <param name="onSplit">Receives the child, locked, once it has its normal size.</param>
    /// <returns>False if the ball ends its life instead of splitting (white ball): the machine must let it go.</returns>
    public bool DuplicateInMachine(Vector2 childDirection, float speed, System.Action<BallEntity> onSplit)
    {
        _isProcessing = false;
        _machineSplit = new MachineSplit { ChildDirection = childDirection, Speed = speed, OnSplit = onSplit };
        _behavior?.OnDuplicate(this);
        _machineSplit = null;

        bool endsItsLife = _isProcessing && !_isDuplicating;
        _isProcessing = true;
        return !endsItsLife;
    }

    /// <summary>
    /// Performs a high-fidelity mitosis-style duplication animation using DOTween, spawning the specified child ball.
    /// </summary>
    public void PerformDuplicate(BallDataSO childData)
    {
        if (_isProcessing || _isDuplicating)
        {
            return;
        }

        // Kill active tweens on this object to prevent overlap conflicts
        ResetShape();

        // A free ball splits in a random direction
        MachineSplit machineSplit = _machineSplit;
        Vector2 splitDirection = machineSplit != null ? machineSplit.ChildDirection : Random.insideUnitCircle.normalized;
        float prepDuration = machineSplit != null ? _prepDuration / machineSplit.Speed : _prepDuration;
        float angle = Mathf.Atan2(splitDirection.y, splitDirection.x) * Mathf.Rad2Deg;

        // Lock the parent's physics state and make it Kinematic so we can control its path
        _isProcessing = true;
        _isDuplicating = true;
        _passport.SetLockState(true);

        // Visual orientation: Align local X axis with split direction
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Define target squashed/stretched scales
        Vector3 stretchedScale = new Vector3(_maxStretch, _minSquash, 1f);

        // Sequence 1: Preparation (Elongate and shake/vibrate like a high-tension cell)
        Sequence prepSeq = DOTween.Sequence();
        prepSeq.SetTarget(this);

        prepSeq.Append(transform.DOScale(stretchedScale, prepDuration).SetEase(Ease.InQuad));
        prepSeq.Join(transform.DOShakePosition(prepDuration, _vibrationIntensity, 30, 90f, false, false));

        prepSeq.OnComplete(() =>
        {
            // Spawn the child ball from the pool
            BallEntity newBall = BallPoolManager.Instance.SpawnBall(childData, transform.position);
            // A half that a Clicker made, or half of a cut ball, is cut
            bool isCut = machineSplit != null || Cut.IsCut || Cut.IsCracked;
            if (newBall == null)
            {
                Free();
            }
            else if (machineSplit != null)
            {
                SplitInMachine(newBall, machineSplit);
            }
            else
            {
                // Both balls start with the stretched shape
                newBall.transform.localScale = transform.localScale;
                FlyApartFrom(newBall, splitDirection);
                newBall.FlyApartFrom(this, -splitDirection);
            }
            if (newBall == null || !isCut) return;

            if (newBall._behavior.CanBeCut) newBall.Cut.Cut(-splitDirection, isTorn: true);
            if (_behavior.CanBeCut) Cut.Cut(splitDirection, isTorn: true);
        });
    }

    /// <summary>
    /// One half of a free duplication: gives the ball back to physics and pushes it away from the other half.
    /// </summary>
    private void FlyApartFrom(BallEntity other, Vector2 direction)
    {
        // Active physics immediately: the ball flies while its shape recovers
        _isProcessing = false;
        _passport.SetLockState(false);
        transform.rotation = Quaternion.identity;
        PlayDuplicationParticles(direction);

        // The two halves overlap at first. Heavier for a moment, they push the other balls away easily.
        IgnoreCollisionFor(other.Collider, _splitDuration);
        SetTemporaryHeavyMass(_splitDuration);

        // Apply a single powerful parting impulse immediately to fly them apart naturally!
        _passport.ApplyImpulse(direction * (_partingImpulse * _rb.mass), PhysicsPriority.Behavior);

        RecoverShape(_splitDuration);
    }

    /// <summary>
    /// End of a duplication inside a machine: both balls take their normal size on the spot, then the machine gets the child.
    /// </summary>
    private void SplitInMachine(BallEntity child, MachineSplit machineSplit)
    {
        float duration = _splitDuration / machineSplit.Speed;

        PlayDuplicationParticles(-machineSplit.ChildDirection);
        child.PlayDuplicationParticles(machineSplit.ChildDirection);

        // The child runs its own animation: it leaves the machine even if its parent is taken away before
        child.Lock();
        child.transform.localScale = Vector3.zero;
        child.RecoverShape(duration, () => machineSplit.OnSplit(child));
        RecoverShape(duration, StandUp);
    }

    /// <summary>
    /// Gives the ball the rotation of the others, without moving its slit.
    /// </summary>
    private void StandUp()
    {
        Cut.KeepPlace(transform.eulerAngles.z);
        transform.rotation = Quaternion.identity;
    }

    /// <summary>
    /// Brings the scale back to normal (1,1,1) with an elastic wobble. The duplication of this ball ends with it.
    /// </summary>
    private void RecoverShape(float duration, System.Action onRecovered = null)
    {
        _isDuplicating = true;
        transform.DOScale(Vector3.one, duration).SetEase(_scaleEase).SetTarget(this).OnComplete(() =>
        {
            _isDuplicating = false;
            onRecovered?.Invoke();
        });
    }

    /// <summary>
    /// Throws the particles of a duplication or of an explosion. They stay when the ball leaves.
    /// </summary>
    /// <param name="side">Where this half of a duplication goes. Zero for an explosion, which throws them all around.</param>
    public void PlayDuplicationParticles(Vector2 side = default) => BallParticles.EmitSplit(transform.position, ColliderRadius, _data.color, side);

    public void PerformDefaultClick()
    {
        ResetShape();
        this.transform.DOScale(Vector3.one * 0.90f, _data.clickCooldown)
                      .From().SetEase(Ease.InOutElastic).SetTarget(this);
        BallParticles.EmitClick(transform.position, ColliderRadius, _data.color);
    }

    #endregion
}