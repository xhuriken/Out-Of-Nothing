using System;
using UnityEngine;

/// <summary>
/// Added to an object while the player holds it (selected, dragged or put in a craft).
/// Tells once when that object leaves the game: disabled, destroyed or sent back to its pool.
/// </summary>
public class HeldObjectWatcher : MonoBehaviour
{
    private Action _onLeave;

    /// <summary>
    /// Starts to watch an active object.
    /// </summary>
    /// <param name="target">Any component of the object to watch.</param>
    /// <param name="onLeave">Called while the object is being disabled. The watcher is already stopped at that time.</param>
    public static HeldObjectWatcher Watch(Component target, Action onLeave)
    {
        HeldObjectWatcher watcher = target.gameObject.AddComponent<HeldObjectWatcher>();
        watcher._onLeave = onLeave;
        return watcher;
    }

    /// <summary>
    /// Stops to watch, because the player let the object go.
    /// </summary>
    public void StopWatching()
    {
        _onLeave = null;
        Destroy(this);
    }

    private void OnDisable()
    {
        // Also called when the watcher itself is removed, once it is stopped
        if (_onLeave == null) return;

        Action onLeave = _onLeave;
        StopWatching();
        onLeave();
    }
}
