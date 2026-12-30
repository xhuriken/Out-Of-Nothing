using System;
using UnityEngine;

/// <summary>
/// The clock of the factory. Everything that must stay in time with the music counts from here.
/// The energy moves on each tick. Four ticks make a beat, on which the machines strike, and four beats make a measure.
/// </summary>
[DefaultExecutionOrder(-200)]
public class PowerTickManager : MonoBehaviour
{
    public static PowerTickManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private float _tickRate = 0.1666f; // 6 ticks per second: 90 beats per minute
    [SerializeField] private bool _autoStart = true;

    public const int TicksPerBeat = 4;
    public const int BeatsPerMeasure = 4;

    public float TickRate => _tickRate;

    /// <summary>
    /// Time between two beats, in seconds.
    /// </summary>
    public float BeatDuration => _tickRate * TicksPerBeat;

    private float _timer;
    private bool _isTicking;
    private long _currentTickCount;

    public long CurrentTickCount => _currentTickCount;

    /// <summary>
    /// Part of the current cycle already done, from 0 (tick) to 1 (next tick).
    /// The ticks follow the physics: the time since its last step makes the frames between two steps smooth.
    /// </summary>
    public float TickProgress => Mathf.Clamp01((_timer + Time.time - Time.fixedTime) / _tickRate);

    /// <summary>
    /// Beats since the start, with the part of the current one already done. A double keeps its precision in a long game.
    /// </summary>
    public double BeatTime => (_currentTickCount + (double)TickProgress) / TicksPerBeat;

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
    /// Gives the place of a beat in its measure, from 1 to 4.
    /// </summary>
    public static int GetBeatInMeasure(long beat) => (int)(beat % BeatsPerMeasure) + 1;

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
