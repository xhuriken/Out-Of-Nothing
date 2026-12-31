using UnityEngine;

/// <summary>
/// Points around a part of the mist, on the reference screen from its lower left corner. The mist goes a bit past them, or stays before them.
/// </summary>
public readonly struct PowderContour
{
    // The same in PowderField.shader
    public const int Count = 12;

    public readonly Vector2[] Points;
    public readonly float Swell;

    public PowderContour(float swell)
    {
        Points = new Vector2[Count];
        Swell = swell;
    }

    /// <summary>
    /// A rectangle with round corners.
    /// </summary>
    public static PowderContour Box(Vector2 center, Vector2 half, float round)
    {
        round = Mathf.Clamp(round, 0f, Mathf.Min(half.x, half.y));
        PowderContour contour = new PowderContour(round);
        Vector2[] square = PowderShape.GetSquare();
        for (int i = 0; i < Count; i++) contour.Points[i] = center + (square[i] * 2f - Vector2.one) * (half - Vector2.one * round);
        return contour;
    }

    /// <summary>
    /// Nothing, but all its points are at a place: it opens from there, or shuts there.
    /// </summary>
    /// <param name="gone">How far it stays before them.</param>
    public static PowderContour Shut(Vector2 center, float gone)
    {
        PowderContour contour = new PowderContour(-gone);
        for (int i = 0; i < Count; i++) contour.Points[i] = center;
        return contour;
    }

    /// <summary>
    /// The same contour with all its points on a line, so there is nothing left of it.
    /// </summary>
    /// <param name="height">Height of this line.</param>
    /// <param name="gone">How far it stays before the line.</param>
    public PowderContour Flatten(float height, float gone)
    {
        PowderContour contour = new PowderContour(-gone);
        for (int i = 0; i < Count; i++) contour.Points[i] = new Vector2(Points[i].x, height);
        return contour;
    }

    /// <summary>
    /// The same contour farther.
    /// </summary>
    public PowderContour Shift(Vector2 way)
    {
        PowderContour contour = new PowderContour(Swell);
        for (int i = 0; i < Count; i++) contour.Points[i] = Points[i] + way;
        return contour;
    }

    /// <summary>
    /// The same contour with each point farther on its own way.
    /// </summary>
    public PowderContour Push(Vector2[] ways, float swell, float part)
    {
        PowderContour contour = new PowderContour(Swell + swell * part);
        for (int i = 0; i < Count; i++) contour.Points[i] = Points[i] + ways[i] * part;
        return contour;
    }

    /// <summary>
    /// The same contour, that stays this far inside.
    /// </summary>
    public PowderContour Shrink(float room)
    {
        PowderContour contour = new PowderContour(Swell - room);
        Points.CopyTo(contour.Points, 0);
        return contour;
    }

    /// <summary>
    /// The size of what it holds.
    /// </summary>
    public Vector2 GetSize()
    {
        Vector2 min = Points[0];
        Vector2 max = Points[0];
        foreach (Vector2 point in Points)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return max - min + Vector2.one * (2f * Mathf.Max(0f, Swell));
    }

    /// <summary>
    /// How far a place is out of the contour, negative inside.
    /// </summary>
    public float GetDistance(Vector2 place)
    {
        float nearest = float.MaxValue;
        bool isInside = false;
        for (int i = 0; i < Count; i++)
        {
            Vector2 from = Points[i];
            Vector2 way = Points[(i + 1) % Count] - from;
            Vector2 toPlace = place - from;
            nearest = Mathf.Min(nearest, (toPlace - way * Mathf.Clamp01(Vector2.Dot(toPlace, way) / Mathf.Max(way.sqrMagnitude, 0.001f))).sqrMagnitude);
            bool isOver = place.y >= from.y;
            bool isUnder = place.y < from.y + way.y;
            bool isLeft = way.x * toPlace.y > way.y * toPlace.x;
            if (isOver && isUnder && isLeft || !isOver && !isUnder && !isLeft) isInside = !isInside;
        }
        return (isInside ? -1f : 1f) * Mathf.Sqrt(nearest) - Swell;
    }
}
