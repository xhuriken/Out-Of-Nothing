using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Consumes energy to fill an internal buffer, then uses that buffer to instantiate RedBalls.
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

    private float _currentDashOffset;
    private Color _originalColor;
    private int _ticksSinceLastAction;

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
        if (_maxStorage < _consumptionPerAction)
        {
            Debug.LogWarning($"[RedMaterialisator] {gameObject.name} is misconfigured! MaxStorage ({_maxStorage}) is lower than ConsumptionPerAction ({_consumptionPerAction}). It will never spawn.");
        }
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
        _ticksSinceLastAction++;

        // Required ticks to trigger is scaled by NetworkEfficiency
        int requiredTicks = Mathf.RoundToInt(_actionCadenceTicks / NetworkEfficiency);
        if (_ticksSinceLastAction >= requiredTicks)
        {
            if (CurrentEnergy >= _consumptionPerAction - 0.001f)
            {
                if (EnergyManager.LogsEnabled) Debug.Log($"[RedMaterialisator] {gameObject.name} spawned a ball. Ticks taken: {_ticksSinceLastAction} (Base cadence: {_actionCadenceTicks}, Grid Efficiency: {NetworkEfficiency:F2}, Current Energy: {CurrentEnergy:F2})");

                CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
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
        float energyRatio = Mathf.Clamp01(ShownEnergy / _maxStorage);
        _energyRenderer.DashSpacing = 1f - energyRatio;

        float dashPeriod = _energyRenderer.DashSize + _energyRenderer.DashSpacing;

        // Only animate dashes if we are actively receiving energy
        bool isReceiving = LastTransfer > EnergyNetwork.Tolerance;
        if (dashPeriod > 0 && isReceiving)
        {
            _currentDashOffset += Time.deltaTime * _animSpeed;
            _energyRenderer.DashOffset = _currentDashOffset % dashPeriod;
        }

        // 2. Just-In-Time Feedback
        // Gray out if we are not full AND not receiving energy
        bool isFull = CurrentEnergy >= MaxStorage - 0.001f;
        _energyRenderer.Color = (isFull || isReceiving) ? _originalColor : Color.gray;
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
