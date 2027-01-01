using UnityEngine;

/// <summary>
/// How a machine throws its next ball.
/// </summary>
public readonly struct BallThrow
{
    /// <summary>
    /// Null when the machine does not know it yet.
    /// </summary>
    public readonly BallDataSO Ball;
    public readonly Vector2 Place;
    public readonly Vector2 Velocity;

    /// <param name="place">Where the ball is free, out of the machine.</param>
    public BallThrow(BallDataSO ball, Vector2 place, Vector2 direction, float speed)
    {
        Ball = ball;
        Place = place;
        Velocity = direction * speed;
    }
}
