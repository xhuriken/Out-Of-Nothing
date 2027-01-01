using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pulls the selected balls together, like magnets. They stop when they fill a disc without a hole.
/// </summary>
public static class SelectionMagnet
{
    // Balls in a disc leave holes between them: it is a bit larger than all of them
    private const float Looseness = 1.2f;

    private const float MaxSpeed = 11f;
    private const float Pull = 7f;

    /// <summary>
    /// Radius of the disc that holds all the balls.
    /// </summary>
    public static float GetReach(List<BallEntity> balls)
    {
        float surface = 0f;
        foreach (BallEntity ball in balls) surface += ball.Collider.radius * ball.Collider.radius;
        return Mathf.Sqrt(surface) * Looseness;
    }

    /// <summary>
    /// Moves the balls to the middle of their group. To be called before each physics step.
    /// </summary>
    /// <param name="flight">Speed of the whole group, when the player threw it.</param>
    public static void Gather(List<BallEntity> balls, Vector2 flight)
    {
        Vector2 center = Vector2.zero;
        foreach (BallEntity ball in balls) center += ball.Rb.position;
        center /= balls.Count;

        float reach = GetReach(balls);
        foreach (BallEntity ball in balls)
        {
            Vector2 way = center - ball.Rb.position;
            float gap = Mathf.Max(0f, way.magnitude + ball.Collider.radius - reach);
            ball.Passport.RequestVelocity(flight + way.normalized * Mathf.Min(MaxSpeed, gap * Pull), PhysicsPriority.Drag, VelocityMode.Override);
        }
    }
}
