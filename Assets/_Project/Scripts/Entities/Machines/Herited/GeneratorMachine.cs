using UnityEngine;

/// <summary>
/// Machine that sends sparks in time with the music. It always has the next one ready, and keeps it as long as nobody wants it.
/// Its gauge has one bar for each spark of the measure. Each spark that leaves turns one off, and they all come back just before the next measure.
/// When it has nobody to feed, the gauge stays full. When the machines want more than it can give, it turns red.
/// No ball improves it: a stronger generator is another machine.
/// </summary>
public class GeneratorMachine : MachineEntity, IEnergyProducer
{
    [Header("Generator Settings")]
    [SerializeField, Min(1)]
    [Tooltip("Sparks that leave on each beat. 1: 4 per measure. 2: 8 per measure. 4: 16 per measure.")]
    private int _sparksPerBeat = 1;

    private const int TicksPerMeasure = PowerTickManager.TicksPerBeat * PowerTickManager.BeatsPerMeasure;

    // The gauge is full again half a beat before the measure, so the player sees all of its sparks before the first one leaves
    private const int RefillTicks = PowerTickManager.TicksPerBeat / 2;

    // It must be short for a while: a new machine first fills up. The red breathes with the music
    private const float AlarmDelay = 4f; // In seconds
    private const float AlarmFade = 0.6f;
    private const float LowAlarm = 0.6f;

    private float _shortTime;
    private float _alarm;
    private bool _isAlarmed;

    // Sparks that left in the last measure with some
    private int _sentSparks;
    private long _sentMeasure = -1;

    public int SparksPerBeat => _sparksPerBeat;
    public bool HasSpark => IsOn;

    /// <summary>
    /// One bar for each spark of a measure.
    /// </summary>
    public override int Bars => _sparksPerBeat * PowerTickManager.BeatsPerMeasure;

    /// <summary>
    /// The sparks that can still leave in this measure.
    /// </summary>
    public override float Charge
    {
        get
        {
            if (!IsOn) return 0f;

            long tick = PowerTickManager.Instance.CurrentTickCount;
            bool isRefilled = _sentMeasure != tick / TicksPerMeasure || tick % TicksPerMeasure >= TicksPerMeasure - RefillTicks;
            return isRefilled ? 1f : 1f - (float)_sentSparks / Bars;
        }
    }

    /// <summary>
    /// It makes its own energy: it always has some, except in the hand of the player.
    /// </summary>
    protected override bool HasCurrent => !IsBeingDragged;

    /// <summary>
    /// True if the machines it feeds want more than what the generators make.
    /// </summary>
    public bool IsOverloaded => _isAlarmed;

    private void Update()
    {
        bool isShort = IsOn && !IsBeingDragged && CurrentNetwork != null && CurrentNetwork.IsShort;
        _shortTime = Mathf.Clamp(_shortTime + (isShort ? Time.deltaTime : -Time.deltaTime), 0f, AlarmDelay);
        if (_shortTime == AlarmDelay) _isAlarmed = true;
        else if (_shortTime == 0f || !IsOn) _isAlarmed = false;

        _alarm = Mathf.MoveTowards(_alarm, _isAlarmed ? 1f : 0f, Time.deltaTime / AlarmFade);
        float breath = PowerTickManager.Instance == null ? 1f : 0.5f + 0.5f * Mathf.Cos((float)(PowerTickManager.Instance.BeatTime % 2d) * Mathf.PI);
        Light.Alarm = _alarm * Mathf.Lerp(LowAlarm, 1f, breath);
    }

    public void GiveSpark()
    {
        long measure = PowerTickManager.Instance.CurrentTickCount / TicksPerMeasure;
        if (measure != _sentMeasure) _sentSparks = 0;
        _sentMeasure = measure;
        _sentSparks++;
    }
}
