using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Checks how the balls of a craft share the slots of the circle.
/// </summary>
public class CraftSlotsTests
{
    private const float Radius = 3f;

    [TestCase(1)]
    [TestCase(9)]
    [TestCase(20)]
    public void EachBallGetsItsOwnSlotInLessThanOneMillisecond(int count)
    {
        System.Random random = new System.Random(count);
        Vector2[] slots = CreateSlots(count, 20f);
        CraftSlots.Assign(CreateBalls(count, random), slots, Vector2.zero);

        const int samples = 200;
        double total = 0, slowest = 0;
        for (int i = 0; i < samples; i++)
        {
            Vector2[] balls = CreateBalls(count, random);
            long start = Stopwatch.GetTimestamp();
            int[] result = CraftSlots.Assign(balls, slots, Vector2.zero);
            double duration = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            total += duration;
            slowest = System.Math.Max(slowest, duration);

            Assert.That(new HashSet<int>(result).Count, Is.EqualTo(count));
            Assert.That(result, Is.All.InRange(0, count - 1));
        }
        UnityEngine.Debug.Log($"{count} balls: {total / samples:F3} ms on average, {slowest:F3} ms at worst");
        Assert.That(total / samples, Is.LessThan(1.0));
    }

    [Test]
    public void BallsAtTheSamePlaceStillGetTheirOwnSlots()
    {
        int[] result = CraftSlots.Assign(new Vector2[5], CreateSlots(5, 0f), Vector2.zero);

        Assert.That(new HashSet<int>(result).Count, Is.EqualTo(5));
    }

    [Test]
    public void DistancesAndCrossingsStayCloseToTheBestAssignment()
    {
        for (int count = 2; count <= 7; count++)
        {
            System.Random random = new System.Random(count);
            int samples = count == 7 ? 100 : 400;
            float worstRatio = 1f;
            int best = 0, crossings = 0, bestCrossings = 0;

            for (int i = 0; i < samples; i++)
            {
                Vector2[] balls = CreateBalls(count, random);
                Vector2[] slots = CreateSlots(count, Range(random, 0f, 360f));

                // The center follows the balls with a delay, so it is not always in the middle of them
                Vector2 center = new Vector2(Range(random, -1f, 1f), Range(random, -1f, 1f));
                int[] result = CraftSlots.Assign(balls, slots, center);
                int[] exhaustive = FindBestAssignment(balls, slots);

                float ratio = GetDistance(balls, slots, result) / GetDistance(balls, slots, exhaustive);
                worstRatio = Mathf.Max(worstRatio, ratio);
                if (ratio < 1.0001f) best++;
                crossings += CountCrossings(balls, slots, result);
                bestCrossings += CountCrossings(balls, slots, exhaustive);
            }

            UnityEngine.Debug.Log($"{count} balls: same as exhaustive {best}/{samples}, worst squared distance ratio {worstRatio:F3}, crossings {crossings} against {bestCrossings}");
            Assert.That(worstRatio, Is.LessThan(1.3f));
            Assert.That(crossings, Is.LessThanOrEqualTo(bestCrossings + samples / 100));
        }
    }

    private static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private static Vector2[] CreateBalls(int count, System.Random random)
    {
        Vector2[] balls = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            balls[i] = new Vector2(Range(random, -5f, 5f), Range(random, -5f, 5f));
        }
        return balls;
    }

    private static Vector2[] CreateSlots(int count, float startAngle)
    {
        Vector2[] slots = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            slots[i] = Quaternion.Euler(0f, 0f, startAngle + i * 360f / count) * Vector3.right * Radius;
        }
        return slots;
    }

    private static float GetDistance(Vector2[] balls, Vector2[] slots, int[] slotOfBall)
    {
        float distance = 0f;
        for (int i = 0; i < balls.Length; i++)
        {
            distance += (balls[i] - slots[slotOfBall[i]]).sqrMagnitude;
        }
        return distance;
    }

    private static int[] FindBestAssignment(Vector2[] balls, Vector2[] slots)
    {
        int[] current = new int[balls.Length];
        int[] best = new int[balls.Length];
        float bestDistance = float.MaxValue;
        Place(0, 0f, new bool[balls.Length]);
        return best;

        void Place(int ball, float distance, bool[] isTaken)
        {
            if (distance >= bestDistance) return;
            if (ball == balls.Length)
            {
                bestDistance = distance;
                current.CopyTo(best, 0);
                return;
            }

            for (int slot = 0; slot < slots.Length; slot++)
            {
                if (isTaken[slot]) continue;
                isTaken[slot] = true;
                current[ball] = slot;
                Place(ball + 1, distance + (balls[ball] - slots[slot]).sqrMagnitude, isTaken);
                isTaken[slot] = false;
            }
        }
    }

    private static int CountCrossings(Vector2[] balls, Vector2[] slots, int[] slotOfBall)
    {
        int crossings = 0;
        for (int i = 0; i < balls.Length; i++)
        {
            for (int j = i + 1; j < balls.Length; j++)
            {
                Vector2 a = balls[i], b = slots[slotOfBall[i]], c = balls[j], d = slots[slotOfBall[j]];
                if (GetSide(a, b, c) != GetSide(a, b, d) && GetSide(c, d, a) != GetSide(c, d, b)) crossings++;
            }
        }
        return crossings;
    }

    private static bool GetSide(Vector2 from, Vector2 to, Vector2 point)
    {
        return (to.x - from.x) * (point.y - from.y) > (to.y - from.y) * (point.x - from.x);
    }
}
