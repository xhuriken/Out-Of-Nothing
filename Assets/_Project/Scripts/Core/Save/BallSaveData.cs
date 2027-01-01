using System;
using UnityEngine;

/// <summary>
/// One ball in a save file. What a machine, a craft or an animation was doing with it is not kept: it comes back free.
/// </summary>
[Serializable]
public class BallSaveData
{
    /// <summary>
    /// The id of its BallDataSO.
    /// </summary>
    public string ballDataId;

    /// <summary>
    /// The world position.
    /// </summary>
    public Vector2 position;

    /// <summary>
    /// The velocity, or the direction of travel for a ball held by a machine.
    /// </summary>
    public Vector2 velocity;

    /// <summary>
    /// The clicks already received towards the next duplication.
    /// </summary>
    public int currentClickCount;

    /// <summary>
    /// Whether it is a half that a Clicker made. Always false in the old saves.
    /// </summary>
    public bool isCut;

    /// <summary>
    /// Whether a Clicker already clicked it.
    /// </summary>
    public bool isCracked;

    /// <summary>
    /// The energy stored in a battery (Yellow Ball), 0 for the others. A full one was 1 in the old saves, and is one spark now.
    /// </summary>
    public float currentEnergy;

    /// <summary>
    /// The center of the circle of a Green Ball.
    /// </summary>
    public Vector2 circleCenter;

    /// <summary>
    /// The way a Green Ball turns on its circle (1 or -1), 0 for the others and for a ball without a circle.
    /// </summary>
    public float circleTurn;

    /// <summary>
    /// The points an Orange Ball won in a pinball, or the ones a Black Ball ate, or the level of a BallShit. 0 for the others.
    /// </summary>
    public int bonusPoints;
}
