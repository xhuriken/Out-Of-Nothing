using System;
using UnityEngine;

/// <summary>
/// Orchestrates the global timing for energy processing.
/// Separates logic from frame rate to ensure synchronized machine behavior.
/// </summary>
[DefaultExecutionOrder(-200)]
public class PowerTickManager : MonoBehaviour
{
    public static PowerTickManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private float _tickRate = 0.1666f; // 6 ticks per second
    [SerializeField] private bool _autoStart = true;

    public float TickRate => _tickRate;

    private float _timer;
    private bool _isTicking;
    private long _currentTickCount;

    public long CurrentTickCount => _currentTickCount;

    /// <summary>
    /// Part of the current cycle already done, from 0 (tick) to 1 (next tick).
    /// </summary>
    public float TickProgress => Mathf.Clamp01(_timer / _tickRate);

    /// <summary>
    /// Event fired when a new energy cycle begins. (Machines execute their logic)
    /// </summary>
    public event Action OnPowerTick;

    /// <summary>
    /// Event fired immediately after OnPowerTick. (EnergyManager moves the energy based on the new states)
    /// </summary>
    public event Action OnPostPowerTick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _isTicking = _autoStart;
    }

    /// <summary>
    /// Clears the shared instance, so that nothing calls a destroyed manager while a scene closes.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void FixedUpdate()
    {
        if (!_isTicking) return;

        _timer += Time.fixedDeltaTime;
        if (_timer < _tickRate) return;

        // Keep the time that is left over, so ticks do not drift. Never keep more than one tick late.
        _timer = Mathf.Min(_timer - _tickRate, _tickRate);
        ExecuteTick();
    }

    private void ExecuteTick()
    {
        _currentTickCount++;

        if (EnergyManager.LogsEnabled) Debug.Log($"[PowerTick] --- Cycle Start at {Time.time:F2} (Tick: {_currentTickCount}) ---");

        // Trigger the synchronized update across all machines
        OnPowerTick?.Invoke();

        // Trigger the network recalculation AFTER machines consumed energy
        OnPostPowerTick?.Invoke();
    }

    /// <summary>
    /// Returns an energy as the player must see it. The real value changes at once on each tick:
    /// the last change is shown little by little until the next one, like a flow.
    /// </summary>
    public static float Smooth(float energy, float lastTransfer)
    {
        if (Instance == null) return energy;
        return energy - lastTransfer * (1f - Instance.TickProgress);
    }
}
