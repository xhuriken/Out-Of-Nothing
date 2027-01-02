using System;
using UnityEngine;

/// <summary>
/// The clock of the factory. Everything that must stay in time with the music counts from here.
/// Four ticks make a beat, on which the machines strike and the generators send their sparks, and four beats make a measure.
/// A tick always goes in the same order: the sparks land, the machines strike, new sparks leave, then the machines get ready for their next strike.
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
    /// Event fired when a new energy cycle begins. (EnergyManager gives the sparks that arrive to their machines)
    /// </summary>
    public event Action OnPrePowerTick;

    /// <summary>
    /// Event fired once the energy is there. (Machines execute their logic)
    /// </summary>
    public event Action OnPowerTick;

    /// <summary>
    /// Event fired immediately after OnPowerTick. (EnergyManager sends new sparks based on the new states)
    /// </summary>
    public event Action OnPostPowerTick;

    /// <summary>
    /// Event fired at the end of the cycle. (Machines that will have enough energy for their next strike get ready)
    /// </summary>
    public event Action OnTickEnd;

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

        OnPrePowerTick?.Invoke();

        // Trigger the synchronized update across all machines
        OnPowerTick?.Invoke();

        // Trigger the network recalculation AFTER machines consumed energy
        OnPostPowerTick?.Invoke();

        // A machine counts on the sparks that just left: before them, it would miss its beat
        OnTickEnd?.Invoke();
    }

    /// <summary>
    /// Gives the place of a beat in its measure, from 1 to 4.
    /// </summary>
    public static int GetBeatInMeasure(long beat) => (int)((beat % BeatsPerMeasure + BeatsPerMeasure) % BeatsPerMeasure) + 1;
}
