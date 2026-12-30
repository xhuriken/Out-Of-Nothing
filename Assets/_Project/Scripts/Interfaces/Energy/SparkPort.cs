/// <summary>
/// What a node of the grid remembers of the sparks. It stays on the node: the networks are filled again each time a link changes.
/// </summary>
public sealed class SparkPort
{
    /// <summary>Index of the node in the EnergyManager, or -1 when it is not in the grid.</summary>
    public int Index = -1;

    /// <summary>Energy of the sparks on their way to the node.</summary>
    public float Pending;

    /// <summary>Rank of the last spark sent to the node. At the same distance, the one with the lowest rank has waited the longest.</summary>
    public long LastTurn;

    /// <summary>Beat on which the last spark arrived, see PowerTickManager.BeatTime. Minus infinity if there was none.</summary>
    public double ArrivalBeat = double.NegativeInfinity;

    /// <summary>Beat on which the last spark goes through the node on its way to another one. It can be a moment ahead.</summary>
    public double PassBeat = double.NegativeInfinity;
}
