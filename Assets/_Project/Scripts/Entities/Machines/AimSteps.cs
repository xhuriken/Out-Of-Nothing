using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a machine by small steps that also stop on what the player aims at: far away, a step would jump over it.
/// </summary>
public static class AimSteps
{
    // A smaller turn would not show
    private const float MinTurn = 0.2f;

    /// <summary>
    /// Finds the next angle, in degrees.
    /// </summary>
    /// <param name="side">1 to turn counterclockwise, -1 for the other way.</param>
    /// <param name="stops">Angles to stop at, on top of the steps.</param>
    /// <param name="period">Turn after which the machine is the same again.</param>
    public static float GetNext(float angle, float side, float step, List<float> stops, float period)
    {
        float turn = step - Mathf.Repeat(angle * side, step);
        if (turn < MinTurn) turn += step;
        foreach (float stop in stops)
        {
            float stopTurn = Mathf.Repeat((stop - angle) * side, period);
            if (stopTurn > MinTurn && stopTurn < turn) turn = stopTurn;
        }
        return angle + turn * side;
    }
}
