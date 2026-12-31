using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Defines the allowed rotation behavior during drag operations.
/// </summary>
public enum MachineRotationMode
{
    None,
    Free
}

/// <summary>
/// Base class for all machines. 
/// Handles common state management, drag-and-drop mechanics, and delegates specific logic.
/// </summary>
public abstract class MachineEntity : MonoBehaviour, IDraggable, IEnergyNode
{
    [Header("Rotation Settings")]
    [SerializeField] protected MachineRotationMode _rotationMode = MachineRotationMode.Free;
    [SerializeField] protected float _freeRotationSpeed = 2f;

    [Header("Energy Settings")]
    [SerializeField] protected float _connectionRadius = 3.5f;
    [SerializeField] protected float _physicalRadius = 1.0f;
    [SerializeField] protected float _maxStorage = 100f;

    [Header("Debug/Live")]
    [SerializeField] private bool _isBeingDragged;
    [SerializeField] protected float _currentEnergy;
    private Rigidbody2D _rb;
    private bool _isAttracted;
    private bool _isOn = true;
    private Animator[] _animators;
    private Collider2D[] _outline;

    // Every machine is drawn within this distance of its center
    private const float LookRadius = 4f;

    // One notch of the wheel
    private const float TurnStep = 15f;
    private const float TurnDuration = 0.05f;

    // A slower yellow ball next to the machine is a cable
    private const float MinCableSpeed = 1.5f;

    // A machine at the end of the line gets a spark from time to time. After two measures without one, it has no current
    protected const float PoweredBeats = 2f * PowerTickManager.BeatsPerMeasure;

    // Holds the ball that is inside the machine. Null for a machine that never takes one
    protected BallCaptureHandler _captureHandler;

    /// <summary>
    /// The switch of the player: a click on the machine turns it off, or on again. Off, it keeps its links and its energy, but takes nothing, gives nothing and does nothing.
    /// </summary>
    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (_isOn == value) return;

            _isOn = value;
            if (!value) ReleaseCapturedBall();
            UpdateCapture();
            OnSwitched();
        }
    }

    /// <summary>
    /// False for a machine that has no switch.
    /// </summary>
    public virtual bool HasSwitch => true;

    /// <summary>
    /// The light of its shapes: it goes down without current, and lower when the machine is off.
    /// </summary>
    public MachineLight Light { get; private set; }

    public bool IsBeingDragged => _isBeingDragged;

    /// <summary>
    /// Set by the black hole while it pulls the machine. The machine lets its ball go and takes no other one.
    /// </summary>
    public bool IsAttracted
    {
        get => _isAttracted;
        set
        {
            if (_isAttracted == value) return;

            _isAttracted = value;
            if (value) ReleaseCapturedBall();
            UpdateCapture();
        }
    }

    /// <summary>
    /// Main collider of the machine.
    /// </summary>
    public Collider2D PhysicsCollider { get; private set; }

    /// <summary>
    /// Stored energy as the player must see it, for the gauges.
    /// </summary>
    protected virtual float ShownEnergy => _currentEnergy;

    /// <summary>
    /// Bars of the gauge: one for each spark that the machine can hold. Works on a prefab too.
    /// </summary>
    public virtual int Bars => this is IEnergyConsumer ? Mathf.RoundToInt(_maxStorage / EnergyNetwork.SparkEnergy) : PowerTickManager.BeatsPerMeasure;

    /// <summary>
    /// Part of the gauge that is full, from 0 to 1. With a fire ball, the gauge still shows one strike: the storage without the factor.
    /// </summary>
    public virtual float Charge => Mathf.Clamp01(ShownEnergy / _maxStorage);

    /// <summary>
    /// Quarter of the gauge the charge starts from, from 1 to 4.
    /// </summary>
    public virtual int ChargeStart => 1;

    /// <summary>
    /// Beats since the last strike. Infinite if there was none, or for a machine that does not follow the music.
    /// </summary>
    public virtual float BeatsSinceStrike => Mathf.Infinity;

    /// <summary>
    /// Beats before the strike the machine gets ready for. Infinite if there is none.
    /// </summary>
    public virtual float BeatsBeforeStrike => Mathf.Infinity;

    /// <summary>
    /// Beats since the last spark arrived. Infinite if there was none.
    /// </summary>
    public float BeatsSinceSpark => double.IsNegativeInfinity(Port.ArrivalBeat) ? Mathf.Infinity : (float)(PowerTickManager.Instance.BeatTime - Port.ArrivalBeat);

    /// <summary>
    /// True if the machine is on and has current.
    /// </summary>
    public bool IsPowered => _isOn && HasCurrent;

    /// <summary>
    /// True if the machine has energy, or got some not long ago.
    /// </summary>
    protected virtual bool HasCurrent => CurrentEnergy > EnergyNetwork.Tolerance || BeatsSinceSpark < PoweredBeats;

    /// <summary>
    /// True if the machine has enough energy, but not the balls it needs.
    /// </summary>
    public virtual bool IsWaitingForBalls => false;

    /// <summary>
    /// How many times its normal storage the machine has now.
    /// </summary>
    protected virtual float StorageFactor => 1f;

    /// <summary>
    /// True if only one machine of this kind can be in the game.
    /// </summary>
    public virtual bool IsUnique => false;

    /// <summary>
    /// Points of the balls that the player put on the machine.
    /// </summary>
    public virtual int ModulePoints => 0;

    /// <summary>
    /// True if the player can see the machine. Its gauge and its animations have nothing to do out of the screen.
    /// </summary>
    protected bool IsOnScreen => CameraController.IsInView(transform.position, LookRadius);

    /// <summary>
    /// True if the player can see the machine move: it is on the screen, and not too far.
    /// </summary>
    protected bool ShowsMotion => CameraController.ShowsMotion && IsOnScreen;

    // Only machines that take or give energy belong to the grid
    private bool UsesGrid => this is IEnergyConsumer || this is IEnergyProducer;

    /// <summary>
    /// True if the machine has something to do on each tick.
    /// </summary>
    protected virtual bool ActsOnTicks => UsesGrid;

    /// <summary>
    /// False when the player turned the machine off, or has it in the hand: it does nothing then.
    /// </summary>
    protected bool IsWorking => _isOn && !_isBeingDragged;

    #region IEnergyNode Implementation
    public virtual Vector2 Position => transform.position;
    public float ConnectionRadius => _connectionRadius;
    public float PhysicalRadius => _physicalRadius;
    public EnergyNetwork CurrentNetwork { get; set; }
    public SparkPort Port { get; } = new SparkPort();
    public bool AcceptsSparks => _isOn && WantsSparks;
    public float MaxStorage => _maxStorage * StorageFactor;
    public float CurrentEnergy
    {
        get => _currentEnergy;
        set => _currentEnergy = value;
    }
    public virtual Vector3 CapturePosition => transform.position;

    /// <summary>
    /// False for a machine that works without the grid.
    /// </summary>
    protected virtual bool WantsSparks => true;

    /// <summary>
    /// Energy the machine must have to work during the next beats. Out of the beat, half of its storage is a safe reserve.
    /// </summary>
    public virtual float GetNeed(int beats) => MaxStorage / 2f;
    #endregion

    /// <summary>
    /// Gets the point of the machine that is the nearest to a place, on its real outline.
    /// </summary>
    public Vector2 GetEdge(Vector2 place)
    {
        // A machine in the player's hand is drawn between two physics steps
        Vector2 lag = _rb.position - (Vector2)transform.position;
        Vector2 edge = Position + (place - Position).normalized * _physicalRadius;
        float nearest = Mathf.Infinity;
        foreach (Collider2D part in _outline)
        {
            if (!part.isActiveAndEnabled) continue;

            Vector2 point = part.ClosestPoint(place + lag) - lag;
            float distance = (point - place).sqrMagnitude;
            if (distance >= nearest) continue;

            nearest = distance;
            edge = point;
        }
        return edge;
    }

    /// <summary>
    /// Gets what a color looks like on matte black with only a part of its light. The machines use it in place of transparency, which shows what is behind.
    /// </summary>
    protected static Color Dim(Color color, float light)
    {
        float part = Mathf.LinearToGammaSpace(light);
        return new Color(color.r * part, color.g * part, color.b * part);
    }

    /// <summary>
    /// Tells if a collider has the shape of something the player sees.
    /// </summary>
    protected virtual bool IsBody(Collider2D part) => !part.isTrigger;

    /// <summary>
    /// Finds the components. Physics can call the machine between OnEnable and Start, so lookups belong here.
    /// </summary>
    protected virtual void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        PhysicsCollider = GetComponent<Collider2D>();
        _outline = Array.FindAll(GetComponentsInChildren<Collider2D>(true), IsBody);
        _captureHandler = GetComponent<BallCaptureHandler>();
        _animators = GetComponentsInChildren<Animator>(true);
    }

    /// <summary>
    /// Enters the energy grid and starts to act on ticks, if the machine needs them.
    /// </summary>
    protected virtual void OnEnable()
    {
        // Not before: some machines make their shapes when they wake up
        if (Light == null) Light = gameObject.AddComponent<MachineLight>();
        if (_animators.Length > 0)
        {
            CameraController.ShowsMotionChanged += RunAnimators;
            RunAnimators();
        }
        if (UsesGrid) EnergyManager.Instance?.RegisterNode(this);
        if (ActsOnTicks && PowerTickManager.Instance != null) PowerTickManager.Instance.OnPowerTick += HandleTick;
    }

    /// <summary>
    /// Leaves the energy grid and gives the captured ball back to the pool.
    /// </summary>
    protected virtual void OnDisable()
    {
        CameraController.ShowsMotionChanged -= RunAnimators;
        EnergyManager.Instance?.UnregisterNode(this);
        if (PowerTickManager.Instance != null) PowerTickManager.Instance.OnPowerTick -= HandleTick;

        // Clean up and release any captured ball to the pool so it doesn't get orphaned/stuck in the scene
        if (_captureHandler != null && _captureHandler.CapturedBall != null)
        {
            BallEntity ball = _captureHandler.CapturedBall;
            _captureHandler.ClearReference();

            if (BallPoolManager.Instance != null)
            {
                BallPoolManager.Instance.ReleaseBall(ball);
            }
            else
            {
                Destroy(ball.gameObject);
            }
        }
    }

    /// <summary>
    /// From far, the animations stop where they are, so nothing jumps. They go on from there when the view comes back.
    /// </summary>
    private void RunAnimators()
    {
        foreach (Animator animator in _animators) animator.enabled = CameraController.ShowsMotion;
    }

    private void HandleTick()
    {
        if (IsWorking) OnTickExecuted();
    }

    /// <summary>
    /// The player just turned the machine on or off.
    /// </summary>
    protected virtual void OnSwitched() { }

    private void UpdateCapture()
    {
        if (_captureHandler != null) _captureHandler.enabled = _isOn && !_isAttracted;
    }

    /// <summary>
    /// Work done on each tick, once the sparks have arrived and just before new ones leave. Only called for a machine that acts on ticks.
    /// </summary>
    protected virtual void OnTickExecuted() { }

    #region Physics & Collisions
    public virtual void OnPartCollisionEnter(string partId, Collision2D collision) { }
    public virtual void OnPartTriggerEnter(string partId, Collider2D collider) { }
    public virtual void OnPartTriggerStay(string partId, Collider2D collider) { }
    #endregion

    /// <summary>
    /// Tells if a machine takes a ball that is not one of its ingredients. It comes out as a BallShit.
    /// A machine never takes what it makes: that is for the machine to check.
    /// </summary>
    protected virtual bool CanSpoil(BallEntity ball)
    {
        BallBehavior behavior = ball.Behavior;
        if (ball.IsUnmovable || behavior is FirstBallBehavior || behavior is BlackBallBehavior || behavior is BallShitBehavior || behavior is FireBallBehavior) return false;
        if (behavior is OrangeBallBehavior orange && orange.IsJackpot) return false;

        // At rest, a yellow ball is a cable
        return !(behavior is YellowBallBehavior) || IsThrown(ball, MinCableSpeed);
    }

    /// <summary>
    /// Tells if a ball goes to the center of the machine.
    /// </summary>
    protected bool IsThrown(BallEntity ball, float minSpeed)
    {
        Vector2 toCenter = (Vector2)transform.position - ball.Passport.TruePosition;
        return Vector2.Dot(ball.Passport.TrueVelocity, toCenter.normalized) >= minSpeed;
    }

    /// <summary>
    /// Stops what the machine does to its ball and lets it go.
    /// </summary>
    public virtual void ReleaseCapturedBall()
    {
        if (_captureHandler != null) _captureHandler.ReleaseCapturedBall();
    }

    #region Upgrade
    /// <summary>
    /// True if some balls can improve this machine in craft mode.
    /// </summary>
    public virtual bool IsUpgradable => false;

    /// <summary>
    /// Tells if a ball can improve this machine now.
    /// </summary>
    public virtual bool CanUpgradeWith(BallEntity ball) => false;

    /// <summary>
    /// Shows what a ball would change, as long as the player selects both.
    /// </summary>
    /// <param name="ball">Null when there is nothing to show anymore.</param>
    public virtual void ShowUpgrade(BallEntity ball) { }

    /// <summary>
    /// Uses a free ball to improve the machine, which plays its own animation.
    /// </summary>
    public virtual void Upgrade(BallEntity ball) { }
    #endregion

    #region Drag & Drop Implementation
    public virtual bool OnDragStart()
    {
        _isBeingDragged = true;

        SetMovable(true);
        _rb.linearVelocity = Vector2.zero;

        // Release any captured ball when dragging starts
        ReleaseCapturedBall();

        return true;
    }

    public virtual void OnDragUpdate(Vector2 velocity)
    {
        _rb.linearVelocity = velocity;
    }

    public virtual void OnDragEnd()
    {
        _isBeingDragged = false;
        _rb.linearVelocity = Vector2.zero;
        SetMovable(false);
    }

    /// <summary>
    /// Gives the machine to physics, or holds it in place.
    /// Only a machine that moves is smoothed between two physics steps: it costs as much for one that rests.
    /// </summary>
    protected void SetMovable(bool isMovable)
    {
        _rb.bodyType = isMovable ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
        _rb.interpolation = isMovable ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;
    }

    public virtual void OnDragRotate(float scrollDelta)
    {
        if (_rotationMode == MachineRotationMode.None || Mathf.Approximately(scrollDelta, 0f)) return;

        DOTween.Kill(transform);
        float targetZ = (Mathf.Round(transform.eulerAngles.z / TurnStep) + Mathf.Sign(scrollDelta)) * TurnStep;

        transform.DORotate(new Vector3(0f, 0f, targetZ), TurnDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.OutBack)
            .SetTarget(transform);
    }
    #endregion

    protected virtual void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, _connectionRadius);
    }
}