using UnityEngine;

/// <summary>
/// Defines the contract for any object that can be dragged by the input system. The object needs a Rigidbody2D.
/// </summary>
public interface IDraggable
{
    /// <summary>
    /// Triggered when the drag interaction starts.
    /// </summary>
    /// <returns>True if the object accepts being dragged, false to reject the interaction. (If the ball IsProcessing !)</returns>
    bool OnDragStart();

    /// <summary>
    /// Triggered before each physics step while the object is being dragged.
    /// </summary>
    /// <param name="velocity">The velocity that brings the object to the hand of the player.</param>
    void OnDragUpdate(Vector2 velocity);

    /// <summary>
    /// Triggered when the drag interaction ends, exactly once for each accepted OnDragStart.
    /// The object may already be disabled, when leaving the game is what ended the drag.
    /// </summary>
    void OnDragEnd();

    /// <summary>
    /// Triggered when a rotation input is received during a drag.
    /// </summary>
    /// <param name="scrollDelta">The raw scroll value from the input system.</param>
    void OnDragRotate(float scrollDelta);
}