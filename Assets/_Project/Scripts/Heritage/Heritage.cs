using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What passes from a world to the next one when Nothing eats everything: the First Ball, alone, all that the player knows,
/// and an appetite that makes each ball worth more. The rules only, HeritageSequence plays the scene.
/// </summary>
public static class Heritage
{
    private const string FirstBallId = "FirstBall";

    // In the new world, the First Ball stays away from the walls, and out of the pull of the young hole
    private const float WallRoom = 2.5f;
    private const float HoleRoom = 5.5f;

    /// <summary>
    /// How many worlds Nothing already ate.
    /// </summary>
    public static int Count { get; private set; }

    /// <summary>
    /// How many times its points a ball gives.
    /// </summary>
    public static int Appetite { get; private set; } = 1;

    /// <summary>
    /// The drawing of a blueprint machine that is gone. The next one gets it.
    /// </summary>
    public static Blueprint Drawing { get; set; }

    /// <summary>
    /// Nothing only eats the shop once it has nothing left to ask. Before, it spits it out.
    /// </summary>
    public static bool CanBegin => SaveManager.Instance != null && !HeritageSequence.IsRunning && !Quasar.IsRunning && !Pulsar.IsRunning
        && (WishManager.Instance == null || WishManager.Instance.IsSated);

    /// <summary>
    /// The appetite after a world: each digit of its score adds one. The first world gives exactly its digits, and it always goes up.
    /// </summary>
    public static int GetAppetite(int count, int appetite, double points)
    {
        int digits = points < 1d ? 1 : (int)Math.Floor(Math.Log10(points) + 1e-9) + 1;
        return Math.Max(count == 0 ? digits : appetite + digits, appetite + 1);
    }

    /// <summary>
    /// Forgets the other worlds, for a new game.
    /// </summary>
    public static void Forget()
    {
        Count = 0;
        Appetite = 1;
        Drawing = null;
    }

    public static void Capture(SaveData data)
    {
        data.heritages = Count;
        data.appetite = Appetite;
    }

    public static void Restore(SaveData data)
    {
        Count = Mathf.Max(0, data.heritages);
        Appetite = Mathf.Max(1, data.appetite);
        Drawing = data.blueprint;
    }

    /// <summary>
    /// Finds where the First Ball goes in the new zone: about the same place, but never too close to the walls or to the hole.
    /// </summary>
    /// <param name="place">Its place in the old zone.</param>
    /// <param name="from">Half of the size of the old zone.</param>
    /// <param name="to">Half of the size of the new one.</param>
    public static Vector2 GetNewPlace(Vector2 place, Vector2 from, Vector2 to)
    {
        Vector2 limit = to - Vector2.one * WallRoom;
        place = Clamp(place * (to / from), limit);
        if (place.magnitude >= HoleRoom) return place;

        Vector2 direction = place.sqrMagnitude < 0.01f ? Vector2.left : place.normalized;
        place = Clamp(direction * HoleRoom, limit);
        if (place.magnitude >= HoleRoom) return place;

        // No room over or under the hole: next to it, then
        place.x = Mathf.Sqrt(HoleRoom * HoleRoom - place.y * place.y) * (place.x > 0f ? 1f : -1f);
        return Clamp(place, limit);
    }

    /// <summary>
    /// Turns the world of a save into the next one. Only the First Ball is still there.
    /// </summary>
    /// <param name="points">What Nothing ate.</param>
    /// <param name="place">Where the First Ball goes.</param>
    public static void Pass(SaveData data, double points, Vector2 place, Vector3 zoneSize, float holeRadius)
    {
        data.machines.Clear();
        data.balls.Clear();
        data.balls.Add(new BallSaveData { ballDataId = FirstBallId, position = place });

        data.points = 0d;
        data.zoneWidth = zoneSize.x;
        data.zoneHeight = zoneSize.y;
        data.zoneThickness = zoneSize.z;
        data.blackHoleExists = true;
        data.blackHolePosition = Vector2.zero;
        data.blackHoleRadius = holeRadius;
        data.blackHoleStage = 1;
        data.zonePushGrowth = 1f;

        // The shop comes back like the first time, with the first points
        data.shopExists = false;
        data.hasTriggered20PointsEvent = false;
        data.heritages = Count + 1;
        data.appetite = GetAppetite(Count, Appetite, points);
    }

    private static Vector2 Clamp(Vector2 place, Vector2 limit)
    {
        return new Vector2(Mathf.Clamp(place.x, -limit.x, limit.x), Mathf.Clamp(place.y, -limit.y, limit.y));
    }
}
