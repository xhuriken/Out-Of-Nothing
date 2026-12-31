using UnityEngine;

/// <summary>
/// The little that Nothing remembers of a game that the player deleted. It is out of the save, which is gone.
/// </summary>
public static class PastGame
{
    private const string PointsKey = "PastGame.Points";
    private const string MachineKey = "PastGame.Machine";

    /// <summary>
    /// True if the player already deleted a real game.
    /// </summary>
    public static bool Exists => PlayerPrefs.HasKey(PointsKey);

    public static double Points => PlayerPrefs.GetFloat(PointsKey);

    /// <summary>
    /// The first machine the player made there. Empty without one.
    /// </summary>
    public static string FirstMachine => PlayerPrefs.GetString(MachineKey, string.Empty);

    /// <summary>
    /// Keeps a memory of a game that ends. A game that has barely begun leaves none.
    /// </summary>
    public static void Remember(VoiceMemory memory)
    {
        if (memory.crafted.Count == 0) return;

        PlayerPrefs.SetFloat(PointsKey, (float)memory.bestPoints);
        PlayerPrefs.SetString(MachineKey, memory.crafted[0]);
        PlayerPrefs.Save();
    }
}
