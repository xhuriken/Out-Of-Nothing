using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A motion drawn for one side can play on the other.
/// </summary>
public enum PowderFlip { None, Sideways, Upside }

/// <summary>
/// How the points of a contour of the mist go from a shape to another: their speed, the delay of each one, and the shapes they take on their way.
/// The first and the last shapes come from the menu, so they are not here.
/// </summary>
[Serializable]
public class PowderMotion
{
    /// <summary>
    /// A shape on the way, as how far it takes each point from its straight path. 1 is the size of the contour, so it follows a window or a screen of any size.
    /// </summary>
    [Serializable]
    public class Pass
    {
        public float time;
        public Vector2[] ways = new Vector2[PowderContour.Count];
    }

    [Tooltip("From 0, the first shape, to 1, the last one.")]
    public AnimationCurve speed;
    [Tooltip("Which points come last, times the disorder. Their numbers are in the picture."), Range(0f, 1f)]
    public float[] delays = new float[PowderContour.Count];
    public List<Pass> passes = new List<Pass>();

    public PowderMotion() : this(0f, 0f) { }

    /// <param name="start">Speed at the start: 0 to start slowly.</param>
    /// <param name="end">Speed at the end.</param>
    public PowderMotion(float start, float end)
    {
        speed = GetCurve(start, end);

        // The corners come last: what opens or shuts is round on its way
        for (int i = 0; i < delays.Length; i++) delays[i] = i % 3 == 0 ? 1f : Mathf.Repeat(i * 0.618f, 0.7f);
    }

    public static AnimationCurve GetCurve(float start, float end) => new AnimationCurve(new Keyframe(0f, 0f, start, start), new Keyframe(1f, 1f, end, end));

    /// <summary>
    /// Gives the contour at a moment of the motion, from 0 to 1.
    /// </summary>
    /// <param name="disorder">How much the delays count.</param>
    public PowderContour Blend(PowderContour from, PowderContour goal, float progress, float disorder, PowderFlip flip = PowderFlip.None)
    {
        if (progress >= 1f) return goal;

        Vector2 size = GetSize(from, goal);
        PowderContour now = new PowderContour(Mathf.LerpUnclamped(from.Swell, goal.Swell, speed.Evaluate(progress)));
        for (int i = 0; i < PowderContour.Count; i++)
        {
            int drawn = Flip(i, flip);
            float part = Mathf.Clamp01(progress * (1f + disorder) - delays[drawn] * disorder);
            Vector2 way = GetWay(drawn, progress);
            if (flip == PowderFlip.Sideways) way.x = -way.x;
            if (flip == PowderFlip.Upside) way.y = -way.y;
            now.Points[i] = Vector2.LerpUnclamped(from.Points[i], goal.Points[i], speed.Evaluate(part)) + way * size;
        }
        return now;
    }

    /// <summary>
    /// The size that the ways of the passes are drawn for.
    /// </summary>
    public static Vector2 GetSize(PowderContour from, PowderContour goal) => Vector2.Max(from.GetSize(), goal.GetSize());

    /// <summary>
    /// How far a point is from its straight path: a smooth way through the shapes.
    /// </summary>
    public Vector2 GetWay(int point, float progress)
    {
        int next = 0;
        while (next < passes.Count && passes[next].time < progress) next++;
        (float time, Vector2 way) before = GetKey(next - 1, point);
        (float time, Vector2 way) after = GetKey(next, point);
        float span = after.time - before.time;
        float t = Mathf.Clamp01((progress - before.time) / span);
        float last = t * t * (3f - 2f * t);
        return before.way * (1f - last) + after.way * last + span * t * (1f - t) * ((1f - t) * GetSlope(next - 1, point) - t * GetSlope(next, point));
    }

    private (float time, Vector2 way) GetKey(int pass, int point)
    {
        if (pass < 0) return (0f, Vector2.zero);
        return pass < passes.Count ? (passes[pass].time, passes[pass].ways[point]) : (1f, Vector2.zero);
    }

    private Vector2 GetSlope(int pass, int point)
    {
        if (pass < 0 || pass >= passes.Count) return Vector2.zero;

        (float time, Vector2 way) before = GetKey(pass - 1, point);
        (float time, Vector2 way) after = GetKey(pass + 1, point);
        return (after.way - before.way) / (after.time - before.time);
    }

    // The point that is there in the mirror. They turn from the lower left corner
    private static int Flip(int point, PowderFlip flip)
    {
        if (flip == PowderFlip.None) return point;

        int corner = flip == PowderFlip.Sideways ? 3 : 9;
        return (corner - point + PowderContour.Count) % PowderContour.Count;
    }
}
