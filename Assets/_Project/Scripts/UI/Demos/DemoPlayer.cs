using UnityEngine;

/// <summary>
/// Plays the small scenes of the journal in a loop: real looks that move by themselves, without any logic of the game.
/// One unit of its transform is one unit of the game.
/// </summary>
public class DemoPlayer : MonoBehaviour
{
    /// <summary>
    /// Half of the size of the place that the scene needs, in units of the game. Known as soon as it plays.
    /// </summary>
    public Vector2 View { get; private set; } = new Vector2(6f, 4.4f);

    /// <summary>
    /// Starts a scene in place of the last one.
    /// </summary>
    public void Play(ItemData item, DocPage page, int sortingLayerID, int order) { }

    /// <summary>
    /// Everything shrinks and leaves.
    /// </summary>
    public void Stop() { }
}
