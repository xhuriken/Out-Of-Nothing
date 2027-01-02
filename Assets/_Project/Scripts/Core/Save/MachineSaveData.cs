using System;
using UnityEngine;

/// <summary>
/// One machine in a save file.
/// </summary>
[Serializable]
public class MachineSaveData
{
    /// <summary>
    /// The name of its prefab.
    /// </summary>
    public string prefabName;

    /// <summary>
    /// The world position.
    /// </summary>
    public Vector2 position;

    /// <summary>
    /// The rotation in degrees.
    /// </summary>
    public float rotationZ;

    /// <summary>
    /// The energy in its internal storage, or the heat of a Sun.
    /// </summary>
    public float currentEnergy;

    /// <summary>
    /// The balls already crushed in a Press or waiting in a laser, 0 for the others.
    /// </summary>
    public int storedBalls;

    /// <summary>
    /// Whether a ball that is not red spoiled the mix of a Press.
    /// </summary>
    public bool isSpoiled;

    /// <summary>
    /// The fusions already made by the green ball of an Accelerator, 0 for the others.
    /// </summary>
    public int motorUses;

    /// <summary>
    /// The id of the ball of a test spawner or of a laser, empty for the others.
    /// </summary>
    public string testBallId;

    /// <summary>
    /// How far the socket of a pinball is from its first place, in degrees. 0 for the others.
    /// </summary>
    public float socketTurn;

    /// <summary>
    /// Whether a Sun is lit.
    /// </summary>
    public bool isLit;

    /// <summary>
    /// What a Sun adds to the least power it needs.
    /// </summary>
    public float powerOffset;

    /// <summary>
    /// Beats since the last strike of a machine, from 0 to 4.
    /// </summary>
    public int strikeAge;

    /// <summary>
    /// The beat chosen by the green pearl of a machine, from 1 to 4. 0 without a pearl.
    /// </summary>
    public int pearlBeat;

    /// <summary>
    /// The beat of the strike that a fire ball adds to a machine, from 1 to 4. 0 without a fire ball.
    /// </summary>
    public int fireBeat;

    /// <summary>
    /// The beat chosen by the timer of a machine, from 1 to 4. 0 without a timer.
    /// </summary>
    public int timerBeat;

    /// <summary>
    /// The measures of the timer.
    /// </summary>
    public int timerMeasures;

    /// <summary>
    /// The measures that the timer has already counted.
    /// </summary>
    public int timerStep;

    /// <summary>
    /// Whether the player turned the machine off.
    /// </summary>
    public bool isOff;

    /// <summary>
    /// The id of the only ball a colored bumper pushes, empty for the others.
    /// </summary>
    public string filterBallId;

    /// <summary>
    /// Whether the green or the blue ball on its gauge is cut.
    /// </summary>
    public bool isModuleCut;

    /// <summary>
    /// Whether the ball that gave its color to a bumper was cut.
    /// </summary>
    public bool isFilterCut;
}
