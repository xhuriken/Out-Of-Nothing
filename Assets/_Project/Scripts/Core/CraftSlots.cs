using System;
using UnityEngine;

/// <summary>
/// Shares the slots of the craft circle between the balls, so that they travel little and do not cross.
/// </summary>
public static class CraftSlots
{
    /// <summary>
    /// Gives each ball its own slot. The balls keep their order around the center, every rotation of the circle is tried,
    /// and the one with the smallest total of squared distances is kept.
    /// </summary>
    /// <param name="balls">Position of each ball.</param>
    /// <param name="slots">Position of each slot, in angular order around the center. As many as the balls.</param>
    /// <param name="center">Center of the circle.</param>
    /// <returns>The slot index of each ball.</returns>
    public static int[] Assign(Vector2[] balls, Vector2[] slots, Vector2 center)
    {
        int count = balls.Length;
        int[] ballsByAngle = new int[count];
        float[] angles = new float[count];
        for (int i = 0; i < count; i++)
        {
            ballsByAngle[i] = i;
            angles[i] = Mathf.Atan2(balls[i].y - center.y, balls[i].x - center.x);
        }
        Array.Sort(angles, ballsByAngle);

        int[] bestSlots = new int[count];
        int[] triedSlots = new int[count];
        float bestDistance = float.MaxValue;
        for (int rotation = 0; rotation < count; rotation++)
        {
            for (int i = 0; i < count; i++)
            {
                triedSlots[ballsByAngle[i]] = (i + rotation) % count;
            }
            UncrossPaths(balls, slots, triedSlots);

            float distance = 0f;
            for (int i = 0; i < count; i++)
            {
                distance += (balls[i] - slots[triedSlots[i]]).sqrMagnitude;
            }

            if (distance < bestDistance)
            {
                bestDistance = distance;
                triedSlots.CopyTo(bestSlots, 0);
            }
        }
        return bestSlots;
    }

    /// <summary>
    /// Swaps the slots of two balls as long as a swap makes them travel less.
    /// The angular order alone is not enough when several balls are on the same side of the circle.
    /// </summary>
    private static void UncrossPaths(Vector2[] balls, Vector2[] slots, int[] slotOfBall)
    {
        bool hasSwapped;
        do
        {
            hasSwapped = false;
            for (int i = 0; i < balls.Length; i++)
            {
                for (int j = i + 1; j < balls.Length; j++)
                {
                    // Negative when the slots are the wrong way round compared to the balls: a swap is then shorter.
                    // The margin keeps a rounding error from swapping the same pair forever.
                    Vector2 betweenSlots = slots[slotOfBall[i]] - slots[slotOfBall[j]];
                    if (Vector2.Dot(balls[i] - balls[j], betweenSlots) < -0.0001f)
                    {
                        (slotOfBall[i], slotOfBall[j]) = (slotOfBall[j], slotOfBall[i]);
                        hasSwapped = true;
                    }
                }
            }
        }
        while (hasSwapped);
    }
}
