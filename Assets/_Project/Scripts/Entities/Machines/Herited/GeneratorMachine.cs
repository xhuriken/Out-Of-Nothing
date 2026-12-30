using UnityEngine;

/// <summary>
/// Machine that sends sparks in time with the music. It always has the next one ready, and keeps it as long as nobody wants it.
/// Its gauge lights one bar for each spark of the measure. When it has nobody to feed, the gauge stays full.
/// No ball improves it: a stronger generator is another machine.
/// </summary>
public class GeneratorMachine : MachineEntity, IEnergyProducer
{
    [Header("Generator Settings")]
    [SerializeField, Min(1)]
    [Tooltip("Sparks that leave on each beat. 1: 4 per measure. 2: 8 per measure. 4: 16 per measure.")]
    private int _sparksPerBeat = 1;

    private const int TicksPerMeasure = PowerTickManager.TicksPerBeat * PowerTickManager.BeatsPerMeasure;

    private long _sparkTick = long.MinValue; // Tick of the last spark that left

    public int SparksPerBeat => _sparksPerBeat;
    public bool HasSpark => _isRunning;

    /// <summary>
    /// One bar for each spark of a measure.
    /// </summary>
    public override int Bars => _sparksPerBeat * PowerTickManager.BeatsPerMeasure;

    /// <summary>
    /// On each beat, the bars of its sparks light up. They start again with the measure.
    /// </summary>
    public override float Charge
    {
        get
        {
            long tick = PowerTickManager.Instance.CurrentTickCount;
            long tickInMeasure = tick % TicksPerMeasure;

            // Nobody wanted a spark for a whole measure. The gauge was full at the end of it, and stays so
            if (_sparkTick < tick - tickInMeasure - TicksPerMeasure) return 1f;

            return PowerTickManager.GetBeatInMeasure(tick / PowerTickManager.TicksPerBeat) / (float)PowerTickManager.BeatsPerMeasure;
        }
    }

    /// <summary>
    /// The bars of the last measure are swept away when a new one starts, like the charge of a machine that strikes.
    /// </summary>
    public override float BeatsSinceStrike => Charge < 1f ? (float)(PowerTickManager.Instance.BeatTime % PowerTickManager.BeatsPerMeasure) : Mathf.Infinity;

    /// <summary>
    /// It makes its own energy: it always has some, except in the hand of the player.
    /// </summary>
    public override bool IsPowered => _isRunning;

    public void GiveSpark() => _sparkTick = PowerTickManager.Instance.CurrentTickCount;
}
