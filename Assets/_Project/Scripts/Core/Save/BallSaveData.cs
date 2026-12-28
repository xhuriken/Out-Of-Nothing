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
    /// The energy stored in a battery (Yellow Ball), 0 for the others.
    /// </summary>
    public float currentEnergy;
}
