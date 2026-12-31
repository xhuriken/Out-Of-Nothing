using UnityEngine;

/// <summary>
/// Finds the real shape of an object, from its solid parts.
/// </summary>
public static class ObjectShape
{
    private static readonly Vector2[] BoxCorners = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };

    /// <summary>
    /// Finds the rectangle around the solid parts of an object, turned like it.
    /// </summary>
    /// <param name="isRound">True for a ball: the rectangle is around its circle.</param>
    public static Rect Find(Transform target, out bool isRound)
    {
        if (target.TryGetComponent(out CircleCollider2D circle))
        {
            isRound = true;
            return new Rect(circle.offset - Vector2.one * circle.radius, Vector2.one * (circle.radius * 2f));
        }

        isRound = false;
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (Collider2D part in target.GetComponentsInChildren<Collider2D>())
        {
            if (part.isTrigger) continue;

            switch (part)
            {
                case BoxCollider2D box:
                    foreach (Vector2 corner in BoxCorners) Add(box.transform.TransformPoint(box.offset + Vector2.Scale(corner, box.size)));
                    break;
                case PolygonCollider2D polygon:
                    foreach (Vector2 point in polygon.points) Add(polygon.transform.TransformPoint(polygon.offset + point));
                    break;
                default:
                    foreach (Vector2 corner in BoxCorners) Add((Vector2)part.bounds.center + Vector2.Scale(corner, part.bounds.size));
                    break;
            }
        }
        return min.x > max.x ? new Rect(-0.5f, -0.5f, 1f, 1f) : Rect.MinMaxRect(min.x, min.y, max.x, max.y);

        void Add(Vector2 place)
        {
            Vector2 local = target.InverseTransformPoint(place);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }
    }
}
