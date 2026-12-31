using UnityEngine;

/// <summary>
/// Machine that sends sparks in time with the music. It always has the next one ready, and keeps it as long as nobody wants it.
/// Its gauge has one bar for each spark of the measure. Each spark that leaves turns one off, and they all come back just before the next measure.
/// When it has nobody to feed, the gauge stays full.
/// A click turns it off, and another one turns it on again. Off, it looks like a machine without current.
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

    // Sparks that left in the last measure with some
    private int _sentSparks;
    private long _sentMeasure = -1;

    public int SparksPerBeat => _sparksPerBeat;
    public bool HasSpark => IsOn;

    /// <summary>
    /// False once the player turned it off: it keeps its links, but gives nothing.
    /// </summary>
    public bool IsOn { get; set; } = true;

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
    /// It makes its own energy: it always has some, except turned off or in the hand of the player.
    /// </summary>
    public override bool IsPowered => _isRunning && IsOn;

    public void GiveSpark()
    {
        long measure = PowerTickManager.Instance.CurrentTickCount / TicksPerMeasure;
        if (measure != _sentMeasure) _sentSparks = 0;
        _sentMeasure = measure;
        _sentSparks++;
    }
}
