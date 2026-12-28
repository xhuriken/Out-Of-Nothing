using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Consumes energy to fill an internal buffer, then uses that buffer to instantiate RedBalls.
/// Implements IEnergyStorage to allow other machines to potentially draw from its reserve.
/// </summary>
public class RedMaterialisatorMachine : MachineEntity, IEnergyConsumer
{
    [Header("References")]
    [SerializeField] private Rectangle _energyRenderer;

    [Header("Animation & Timing")]
    [SerializeField] private Animator _animator;
    [SerializeField] private string _spawnTriggerName = "Spawn";
    [SerializeField] private float _animationSpeed = 1.0f;
    [SerializeField] private float _ejectionDelay = 0.2f;

    [Header("Materialisator Settings")]
    [SerializeField] private float _ejectionForce = 5f;
    [SerializeField] private float _consumptionPerAction = 10f;
    [SerializeField] private float _inputTransferSpeed = 0.5f; // Absorb slowly (0.5 per tick)
    [SerializeField] private BallDataSO _redBallData;

    [Header("Storage Settings")]
    [SerializeField] private float _animSpeed = 0.5f;

    [Header("Sequencer Settings")]
    [Tooltip("Number of global ticks before attempting an action. (e.g., 20 ticks = 1 action every 20 ticks)")]
    [SerializeField] private int _actionCadenceTicks = 20;
    [Tooltip("Offset to offset the cadence. Useful for creating alternating patterns.")]
    [SerializeField] private int _tickOffset = 0;

    [Header("Debug")]
    [SerializeField] private bool _enableLogs = false;

    private float _currentDashOffset;
    private Color _originalColor;
    private long _startFillTick;
    private int _ticksSinceLastAction;

    public override float CurrentEnergy
    {
        get { return base.CurrentEnergy; }
        set { base.CurrentEnergy = value; }
    }

    public float InputTransferSpeed
    {
        get
        {
            if (CurrentEnergy >= MaxStorage - 0.0001f) return 0f;
            return _inputTransferSpeed;
        }
    }

    public float ConsumptionPerAction => _consumptionPerAction;
    public override bool IsDemanding => true;

    protected override void Awake()
    {
        base.Awake();
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }
        if (_energyRenderer != null)
        {
            _originalColor = _energyRenderer.Color;
        }
    }

    protected override void Start()
    {
        base.Start();
        if (_maxStorage == 100f)
        {
            _maxStorage = 10f;
        }
        RecalculateStartFillTick();
    }

    public override void OnDragEnd()
    {
        base.OnDragEnd();
        RecalculateStartFillTick();
    }

    /// <summary>
    /// Kept for compatibility if anything calls it manually outside of network loop.
    /// </summary>
    public void ProvideEnergy(float amount)
    {
        CurrentEnergy = EnergyNetwork.Quantize(Mathf.Min(CurrentEnergy + amount, _maxStorage));
        if (_enableLogs) Debug.Log($"[RedMaterialisator] {gameObject.name} received {amount} energy. Total: {CurrentEnergy:F2}");
    }

    public float ExtractEnergy(float amount)
    {
        float taken = EnergyNetwork.Quantize(Mathf.Min(amount, CurrentEnergy));
        CurrentEnergy = EnergyNetwork.Quantize(CurrentEnergy - taken);
        return taken;
    }

    private void OnValidate()
    {
        if (_energyRenderer != null && _maxStorage > 0f)
        {
            float energyRatio = Mathf.Clamp01(CurrentEnergy / _maxStorage);
            _energyRenderer.DashSpacing = 1f - energyRatio;
        }
    }

    /// <summary>
    /// Synchronized logic executed only on PowerTick.
    /// </summary>
    protected override void OnTickExecuted()
    {
        if (_maxStorage < _consumptionPerAction)
        {
            Debug.LogWarning($"[RedMaterialisator] {gameObject.name} is misconfigured! MaxStorage ({_maxStorage}) is lower than ConsumptionPerAction ({_consumptionPerAction}). It will never spawn.");
        }

        _ticksSinceLastAction++;

        // Required ticks to trigger is scaled by NetworkEfficiency
        int requiredTicks = Mathf.RoundToInt(_actionCadenceTicks / NetworkEfficiency);
        if (_ticksSinceLastAction >= requiredTicks)
        {
            if (CurrentEnergy >= _consumptionPerAction - 0.001f)
            {
                Debug.Log($"[RedMaterialisator] {gameObject.name} spawned a ball. Ticks taken: {_ticksSinceLastAction} (Base cadence: {_actionCadenceTicks}, Grid Efficiency: {NetworkEfficiency:F2}, Current Energy: {CurrentEnergy:F2})");

                CurrentEnergy = EnergyNetwork.Quantize(Mathf.Max(0, CurrentEnergy - _consumptionPerAction));
                TriggerSpawnSequence();
                _ticksSinceLastAction = 0;
            }
        }
    }

    private void TriggerSpawnSequence()
    {
        if (_animator != null)
        {
            _animator.speed = _animationSpeed * NetworkEfficiency;
            _animator.SetTrigger(_spawnTriggerName);
        }

        float scaledDelay = _ejectionDelay / NetworkEfficiency;
        if (scaledDelay > 0.001f)
        {
            DOVirtual.DelayedCall(scaledDelay, () =>
            {
                if (this != null) SpawnBall();
            });
        }
        else
        {
            SpawnBall();
        }
    }

    private void Update()
    {
        if (_energyRenderer == null || !_isRunning) return;

        // 1. Visual Animation (Fluid)
        float energyRatio = Mathf.Clamp01(CurrentEnergy / _maxStorage);
        _energyRenderer.DashSpacing = 1f - energyRatio;

        float dashPeriod = _energyRenderer.DashSize + _energyRenderer.DashSpacing;

        // Only animate dashes if we are actively receiving energy
        if (dashPeriod > 0 && EnergyAllocationRate > 0.0001f)
        {
            _currentDashOffset += Time.deltaTime * _animSpeed;
            _energyRenderer.DashOffset = _currentDashOffset % dashPeriod;
        }

        // 2. Just-In-Time Feedback
        // Gray out if we are not full AND not receiving energy
        bool isFull = CurrentEnergy >= MaxStorage - 0.001f;
        bool isReceiving = EnergyAllocationRate > 0.0001f;
        _energyRenderer.Color = (isFull || isReceiving) ? _originalColor : Color.gray;
    }

    private bool IsWaiting()
    {
        if (PowerTickManager.Instance == null || !_isRunning) return false;

        // If we are completely disconnected from any producer, we cannot fill anyway. Stay in waiting state.
        if (CurrentNetwork == null || !CurrentNetwork.HasProducers)
        {
            return true;
        }

        // Only wait if the current tick is before our calculated start window.
        bool isWaiting = PowerTickManager.Instance.CurrentTickCount < _startFillTick;
        return isWaiting;
    }

    private void RecalculateStartFillTick()
    {
        if (PowerTickManager.Instance == null || _inputTransferSpeed <= 0f) return;

        long currentTick = PowerTickManager.Instance.CurrentTickCount;
        float missingEnergy = Mathf.Max(0, _consumptionPerAction - CurrentEnergy);

        int ticksRequiredToFill = Mathf.CeilToInt(missingEnergy / _inputTransferSpeed);

        long targetTick = currentTick;
        int distance = 0;

        while (targetTick % _actionCadenceTicks != _tickOffset)
        {
            targetTick++;
            distance++;
        }

        // If we missed this exact tick, target the next cycle
        if (distance == 0) distance = _actionCadenceTicks;

        // NEW FIX: If we don't have enough time to fill before this deadline, we must target a future deadline!
        while (distance < ticksRequiredToFill)
        {
            distance += _actionCadenceTicks;
        }

        _startFillTick = currentTick + distance - ticksRequiredToFill;

        if (_enableLogs)
        {
            Debug.Log($"[RedLogic] {gameObject.name} RECALCULATED -> Tick: {currentTick}, Missing: {missingEnergy:F2}, TicksReq: {ticksRequiredToFill}, Distance: {distance}, StartFillTick: {_startFillTick}");
        }
    }

    /// <summary>
    /// Spawns a ball from the pool and applies ejection force.
    /// </summary>
    private void SpawnBall()
    {
        if (_redBallData == null)
        {
            Debug.LogError("[Materialisator] RedBallDataSO is not assigned.");
            return;
        }

        // Spawn at the machine's center
        Vector3 spawnPosition = transform.position;
        Vector3 targetPosition = transform.position + transform.right * (PhysicalRadius * 1.5f);

        // Logic handled through the pool manager
        BallEntity newBall = BallPoolManager.Instance.SpawnBall(_redBallData, spawnPosition);

        if (newBall != null)
        {
            // Initial state: size 0, lock physics
            newBall.transform.localScale = Vector3.zero;
            newBall.IsProcessing = true;
            if (newBall.Passport != null)
            {
                newBall.Passport.SetLockState(true);
            }

            if (PhysicsCollider != null && newBall.Collider != null)
            {
                // Ignore collision so the ball doesn't get stuck inside the machine
                Physics2D.IgnoreCollision(PhysicsCollider, newBall.Collider, true);
            }

            // Slide out smoothly and scale up
            Sequence spawnSeq = DOTween.Sequence();
            spawnSeq.Append(newBall.transform.DOScale(Vector3.one, 0.15f).SetEase(Ease.OutQuad));
            spawnSeq.Join(newBall.transform.DOMove(targetPosition, 0.15f).SetEase(Ease.OutQuad));
            
            spawnSeq.OnComplete(() =>
            {
                if (newBall == null) return;

                newBall.IsProcessing = false;
                if (newBall.Passport != null)
                {
                    newBall.Passport.SetLockState(false);
                }

                // Temporarily increase mass to easily push other balls out of the way during ejection
                float massMultiplier = newBall.SetTemporaryHeavyMass(0.4f, 50f);

                if (newBall.Rb != null)
                {
                    newBall.Rb.linearVelocity = Vector2.zero;
                    newBall.Rb.AddForce(transform.right * (_ejectionForce * massMultiplier), ForceMode2D.Impulse);
                }

                // Re-enable collisions after a short delay (time to exit)
                DOVirtual.DelayedCall(0.2f, () =>
                {
                    if (this != null && newBall != null && PhysicsCollider != null && newBall.Collider != null)
                    {
                        Physics2D.IgnoreCollision(PhysicsCollider, newBall.Collider, false);
                    }
                });
            });
        }
    }
}
