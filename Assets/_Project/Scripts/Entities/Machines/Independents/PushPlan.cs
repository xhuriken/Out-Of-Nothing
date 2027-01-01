using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds where the machines go when the black hole pushes them out of its circle.
/// What is linked or side by side is one group. A group moves as one block, so the factory goes on working. If it is all around the hole, each of its parts goes straight away from it.
/// A group that would enter another one takes it along.
/// </summary>
public class PushPlan
{
    /// <summary>
    /// Something the hole can push.
    /// </summary>
    public class Thing
    {
        public Component Target;
        public Rigidbody2D Body;
        public MachineEntity Machine; // Null for a cable and for the shop
        public float Radius; // Only without a machine
        public Vector2 Place;
        public Vector2 Shift;

        public Vector2 GetEdge(Vector2 from) => Machine != null ? Machine.GetEdge(from) : Place + Vector2.ClampMagnitude(from - Place, Radius);
    }

    // Two machines this close work together, even without electricity
    private const float SideBySide = 0.4f;

    // Farther from center to center, two machines cannot touch
    private const float LargestPair = 8f;

    private const float Room = 0.1f; // Left between the circle and what it pushed
    private const float Step = 0.05f;
    private const int MaxTries = 8;

    private readonly List<Thing> _things = new List<Thing>();
    private readonly Dictionary<Component, int> _indices = new Dictionary<Component, int>();
    private int[] _groups;

    public IReadOnlyList<Thing> Things => _things;

    public void Add(Thing thing)
    {
        _indices.Add(thing.Target, _things.Count);
        _things.Add(thing);
    }

    /// <param name="links">What the electricity links. What is not in the plan is left out.</param>
    /// <param name="center">Center of the hole.</param>
    /// <param name="limit">Radius of its new circle.</param>
    /// <param name="maxShift">Nothing goes farther than this, or it would reach the walls.</param>
    public void Solve(IEnumerable<(Component, Component)> links, Vector2 center, float limit, float maxShift)
    {
        _groups = new int[_things.Count];
        for (int i = 0; i < _groups.Length; i++) _groups[i] = i;
        foreach ((Component first, Component second) in links)
        {
            if (_indices.TryGetValue(first, out int a) && _indices.TryGetValue(second, out int b)) Join(a, b);
        }
        ForEachPair((a, b) =>
        {
            if (GetGap(_things[a], _things[b]) < SideBySide) Join(a, b);
        });

        for (int i = 0; i < MaxTries; i++)
        {
            ShiftGroups(center, limit, maxShift);
            bool hasJoined = false;
            ForEachPair((a, b) =>
            {
                Vector2 shift = _things[a].Shift - _things[b].Shift;
                if (shift == Vector2.zero || Find(a) == Find(b) || GetGap(_things[a], _things[b], shift) > 0.001f) return;

                Join(a, b);
                hasJoined = true;
            });
            if (!hasJoined) return;
        }
    }

    /// <summary>
    /// Finds how each part of a group moves.
    /// </summary>
    /// <param name="places">From the center of the hole.</param>
    /// <param name="reaches">How far each part goes towards the hole, from its place.</param>
    /// <returns>Null if the circle does not touch the group.</returns>
    public static Vector2[] GetShifts(IReadOnlyList<Vector2> places, IReadOnlyList<float> reaches, float limit, float maxShift)
    {
        float deepest = 0f;
        Vector2 way = Vector2.zero;
        for (int i = 0; i < places.Count; i++)
        {
            float depth = limit - (places[i].magnitude - reaches[i]);
            if (depth <= 0f) continue;

            deepest = Mathf.Max(deepest, depth);
            way += places[i].normalized * depth;
        }
        if (deepest == 0f) return null;

        var shifts = new Vector2[places.Count];
        way.Normalize();
        for (float distance = Step; distance <= maxShift && way != Vector2.zero; distance += Step)
        {
            bool isOut = true;
            for (int i = 0; i < places.Count && isOut; i++) isOut = (places[i] + way * distance).magnitude - reaches[i] >= limit + Room;
            if (!isOut) continue;

            for (int i = 0; i < shifts.Length; i++) shifts[i] = way * distance;
            return shifts;
        }

        // The same distance for all of them: none enters the one behind it
        float push = Mathf.Min(deepest + Room, maxShift);
        for (int i = 0; i < shifts.Length; i++) shifts[i] = places[i].normalized * push;
        return shifts;
    }

    private void ShiftGroups(Vector2 center, float limit, float maxShift)
    {
        var groups = new Dictionary<int, List<Thing>>();
        for (int i = 0; i < _things.Count; i++)
        {
            int group = Find(i);
            if (!groups.TryGetValue(group, out List<Thing> members)) groups[group] = members = new List<Thing>();
            members.Add(_things[i]);
        }

        foreach (List<Thing> members in groups.Values)
        {
            List<Vector2> places = members.ConvertAll(thing => thing.Place - center);
            List<float> reaches = members.ConvertAll(thing => Mathf.Max(0f, Vector2.Distance(thing.Place, center) - Vector2.Distance(thing.GetEdge(center), center)));
            Vector2[] shifts = GetShifts(places, reaches, limit, maxShift);
            for (int i = 0; i < members.Count; i++) members[i].Shift = shifts == null ? Vector2.zero : shifts[i];
        }
    }

    /// <summary>
    /// Distance between the outlines of two things, if the first one was moved. 0 when one is inside the other.
    /// </summary>
    private static float GetGap(Thing first, Thing second, Vector2 shift = default)
    {
        Vector2 edge = first.GetEdge(second.Place - shift) + shift;
        return Vector2.Distance(edge, second.GetEdge(edge));
    }

    private void ForEachPair(System.Action<int, int> action)
    {
        for (int a = 0; a < _things.Count; a++)
        {
            for (int b = a + 1; b < _things.Count; b++)
            {
                // The cables move freely: only what has walls counts
                bool areSolid = !(_things[a].Target is BallEntity) && !(_things[b].Target is BallEntity);
                if (areSolid && (_things[a].Place - _things[b].Place).sqrMagnitude < LargestPair * LargestPair) action(a, b);
            }
        }
    }

    private int Find(int index)
    {
        while (_groups[index] != index) index = _groups[index] = _groups[_groups[index]];
        return index;
    }

    private void Join(int a, int b) => _groups[Find(a)] = Find(b);
}
