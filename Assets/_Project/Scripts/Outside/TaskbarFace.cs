using System;
using System.Threading;
using UnityEngine;

/// <summary>
/// The icon of the game is Nothing itself: it grows with it, closes its eye when the player goes to another window, and looks again if he stays there.
/// The window keeps its name, with a few words after it. In the editor, nothing touches the window of Unity: see TaskbarPreview.
/// </summary>
public class TaskbarFace : IDisposable
{
    /// <summary>
    /// How open the eye is: with the player, just after he leaves, and long after.
    /// </summary>
    public static readonly float[] Eyes = { 1f, 0.06f, 0.4f };

    private const int Sizes = 12;
    private const float SmallestSize = 0.6f;
    private const float FullGrowth = 5f; // Times its first radius
    private const int LonelyDelay = 300000; // Milliseconds

    // The look, as parts of the icon
    private const float BorderWidth = 0.022f;
    private const float RingWidth = 0.036f;
    private const float ThreadWidth = 0.022f;
    private const float ThreadSlope = 0.85f;
    private const float ThreadEnd = 0.42f;
    private const float NoiseScale = 3.1f;
    private const int Points = 3;
    private static readonly Vector2 _noisePlace = new Vector2(21.3f, 8.7f);
    private static readonly Color32 _violet = new Color32(98, 84, 222, 255);

    private readonly WindowIcon _window = new WindowIcon();
    private Timer _timer;
    private int _size = -1;
    private volatile bool _isAway;
    private bool _isFresh = true;

    /// <summary>
    /// What the window is called, for each eye.
    /// </summary>
    public static string GetTitle(int eye)
    {
        string name = Application.productName;
        return eye switch
        {
            0 => name,
            1 => $"{name}...",
            _ => $"{name}: {Words.In("I can hear you.")}"
        };
    }

    /// <summary>
    /// Finds which icon fits the hole, from 0 to 1.
    /// </summary>
    public static float GetSize(BlackHole hole)
    {
        float growth = Mathf.Clamp01(Mathf.Log(Mathf.Max(1f, hole.GRadius / hole.StartRadius)) / Mathf.Log(FullGrowth));
        return Mathf.Lerp(SmallestSize, 1f, Mathf.Round(growth * Sizes) / Sizes);
    }

    /// <summary>
    /// Follows its size. Call it a few times per second.
    /// </summary>
    public void Look(BlackHole hole)
    {
        int size = Mathf.RoundToInt(GetSize(hole) * 1000f);
        if (!Application.isFocused) return;

        if (size != _size)
        {
            _size = size;
            _window.Prepare(size / 1000f, Eyes);
            _isFresh = true;
        }
        if (!_isFresh) return;

        _isFresh = false;
        _window.Show(0, GetTitle(0));
    }

    /// <summary>
    /// The game sleeps behind another window, so everything is decided when the player leaves.
    /// </summary>
    public void OnFocusChanged(bool hasFocus)
    {
        _timer?.Dispose();
        _timer = null;
        _isAway = !hasFocus;
        _isFresh = true; // Once more a bit later: the timer could be in the middle of its work
        if (_size < 0) return;

        if (hasFocus)
        {
            _window.Show(0, GetTitle(0));
            return;
        }

        _window.Show(1, GetTitle(1));
        string title = GetTitle(2);
        _timer = new Timer(_ =>
        {
            if (_isAway) _window.Show(2, title);
        }, null, LonelyDelay, Timeout.Infinite);
    }

    /// <summary>
    /// Gives the window its own icon and name back.
    /// </summary>
    public void Dispose()
    {
        _isAway = false;
        _timer?.Dispose();
        _window.Restore(Application.productName);
    }

    /// <summary>
    /// Draws the icon with the look of the hole in the game: a black edge, a thin violet ring, and violet threads that fade before the middle.
    /// </summary>
    /// <param name="size">From 0 to 1, 1 fills the icon.</param>
    /// <param name="open">1 for a circle, 0 for a line.</param>
    /// <returns>The pixels, from the bottom left.</returns>
    public static Color32[] Draw(int pixels, float size, float open)
    {
        Color32[] picture = new Color32[pixels * pixels];
        float middle = pixels * 0.5f;
        float border = Mathf.Max(0.8f, pixels * BorderWidth);
        float ring = Mathf.Max(1.3f, pixels * RingWidth);
        float radius = middle * size - border;
        float height = Mathf.Max(ring * 0.5f, radius * open);
        float thread = Mathf.Max(ThreadWidth, 0.7f / radius);
        for (int i = 0; i < picture.Length; i++)
        {
            // Several points in each pixel: the threads are thinner than it
            float light = 0f;
            float solid = 0f;
            for (int point = 0; point < Points * Points; point++)
            {
                Vector2 place = new Vector2(i % pixels + (point % Points + 0.5f) / Points - middle, i / pixels + (point / Points + 0.5f) / Points - middle);
                float distance = GetDistance(place, radius, height);
                if (distance > border) continue;

                solid++;
                if (distance > 0f) continue;
                light += distance > -ring ? 1f : GetThread(new Vector2(place.x / radius, place.y / height), thread);
            }
            float part = solid > 0f ? light / solid : 0f;
            picture[i] = new Color32((byte)(_violet.r * part), (byte)(_violet.g * part), (byte)(_violet.b * part), (byte)(255f * solid / (Points * Points)));
        }
        return picture;
    }

    /// <summary>
    /// The threads follow the hills of a noise, like in the shader of the hole.
    /// </summary>
    /// <param name="place">In the hole, 1 at its edge.</param>
    private static float GetThread(Vector2 place, float width)
    {
        float depth = Mathf.InverseLerp(ThreadEnd, 1f, place.magnitude);
        if (depth <= 0f) return 0f;

        Vector2 noise = place * NoiseScale + _noisePlace;
        float hill = 0.65f * Mathf.PerlinNoise(noise.x, noise.y) + 0.35f * Mathf.PerlinNoise(noise.x * 2.3f + 7f, noise.y * 2.3f + 3f);
        return depth * Mathf.Clamp01(2f - Mathf.Abs(hill - 0.5f) / (width * ThreadSlope));
    }

    /// <summary>
    /// Distance to an ellipse, below 0 inside. Good enough for a few pixels.
    /// </summary>
    private static float GetDistance(Vector2 place, float width, float height)
    {
        Vector2 scaled = new Vector2(place.x / width, place.y / height);
        Vector2 slope = new Vector2(scaled.x / width, scaled.y / height);
        float length = scaled.magnitude;
        return slope.magnitude < 0.00001f ? -height : length * (length - 1f) / slope.magnitude;
    }
}
