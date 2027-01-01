using System;
using System.Collections.Generic;
using UnityEngine;

public enum DrawnKind { Ball, Box, Triangle, Sun }

/// <summary>
/// One thing of the factory, as Nothing saw it.
/// </summary>
public readonly struct DrawnThing
{
    public readonly DrawnKind Kind;
    public readonly Vector2 Place;
    public readonly float Size;
    public readonly Color32 Color;

    public DrawnThing(DrawnKind kind, Vector2 place, float size, Color32 color)
    {
        Kind = kind;
        Place = place;
        Size = size;
        Color = color;
    }
}

/// <summary>
/// Draws like a child, with a chalk on black: lines that shake and do not meet, and itself much too big.
/// It uses nothing of the scene, so it can work on any thread.
/// </summary>
public class ChildDrawing
{
    public const int Width = 1000;
    public const int Height = 700;

    private const float Margin = 70f;
    private const float MaxZoom = 34f; // Pixels for one unit
    private const float Chalk = 2.6f;
    private const float LetterSize = 15f;
    private static readonly Color32 _white = new Color32(245, 243, 250, 255);

    // The lines of each letter, on a square from 0 to 2
    private static readonly Dictionary<char, Vector2[][]> _letters = new Dictionary<char, Vector2[][]>
    {
        ['M'] = new[] { new[] { new Vector2(0f, 0f), new Vector2(0.1f, 2f), new Vector2(1f, 0.7f), new Vector2(1.9f, 2f), new Vector2(2f, 0f) } },
        ['E'] = new[] { new[] { new Vector2(1.6f, 2f), new Vector2(0f, 1.9f), new Vector2(0.1f, 0f), new Vector2(1.7f, 0.1f) }, new[] { new Vector2(0f, 1f), new Vector2(1.3f, 1.05f) } },
        ['Y'] = new[] { new[] { new Vector2(0f, 2f), new Vector2(0.9f, 1f), new Vector2(1.9f, 2.1f) }, new[] { new Vector2(0.9f, 1f), new Vector2(0.8f, -0.1f) } },
        ['O'] = new[] { new[] { new Vector2(1f, 2f), new Vector2(0.1f, 1.5f), new Vector2(0.1f, 0.4f), new Vector2(1f, 0f), new Vector2(1.9f, 0.5f), new Vector2(1.8f, 1.6f), new Vector2(0.8f, 2.05f) } },
        ['T'] = new[] { new[] { new Vector2(0f, 1.9f), new Vector2(1.9f, 2f) }, new[] { new Vector2(1f, 2f), new Vector2(0.9f, 0f) } },
        ['I'] = new[] { new[] { new Vector2(0.9f, 2f), new Vector2(1f, 0f) } },
        ['U'] = new[] { new[] { new Vector2(0f, 2f), new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0f), new Vector2(1.8f, 0.4f), new Vector2(1.9f, 2f) } }
    };

    private readonly System.Random _random;
    private readonly Color32[] _pixels = new Color32[Width * Height];

    public ChildDrawing(int seed)
    {
        _random = new System.Random(seed);
    }

    /// <summary>
    /// Draws a factory, Nothing in it and the player next to it.
    /// </summary>
    /// <param name="hand">Where the player points.</param>
    /// <returns>The pixels, from the bottom left.</returns>
    public Color32[] Draw(List<DrawnThing> things, Vector2 hole, float holeRadius, Vector2 hand)
    {
        for (int i = 0; i < _pixels.Length; i++) _pixels[i] = new Color32(8, 7, 11, 255);

        Vector2 min = hole;
        Vector2 max = hole;
        foreach (DrawnThing thing in things)
        {
            min = Vector2.Min(min, thing.Place);
            max = Vector2.Max(max, thing.Place);
        }
        Vector2 size = Vector2.Max(max - min, Vector2.one);
        Vector2 paper = new Vector2(Width, Height) - Vector2.one * (2f * Margin);
        float zoom = Mathf.Min(MaxZoom, paper.x / size.x, paper.y / size.y);
        Vector2 middle = (min + max) * 0.5f;
        Vector2 ToPaper(Vector2 place) => new Vector2(Width, Height) * 0.5f + (place - middle) * zoom;

        Vector2 me = ToPaper(hole);
        float myRadius = Mathf.Clamp(holeRadius * zoom * 1.3f, 62f, 150f);
        me = new Vector2(Mathf.Clamp(me.x, myRadius + 20f, Width - myRadius - 20f), Mathf.Clamp(me.y, myRadius + 60f, Height - myRadius - 20f));
        foreach (DrawnThing thing in things)
        {
            // It does not draw what it hides
            Vector2 place = ToPaper(thing.Place) + Shake(7f);
            if (Vector2.Distance(place, me) > myRadius + 12f) DrawThing(thing, place, zoom);
        }

        for (int turn = 0; turn < 4; turn++) DrawRing(me + Shake(4f), myRadius + Range(-6f, 6f), _white, Chalk);
        DrawEyes(me, myRadius);
        WriteUnder(Words.In("ME"), me + Vector2.down * (myRadius + 44f));

        Vector2 way = ToPaper(hand) - me;
        way = way.sqrMagnitude < 1f ? Vector2.right : way.normalized;
        Vector2 you = FindPlaceNextTo(me, way, myRadius + 95f);
        DrawPlayer(you);
        WriteUnder(Words.In("YOU"), you + Vector2.down * 62f);
        return _pixels;
    }

    private static Vector2 FindPlaceNextTo(Vector2 center, Vector2 way, float distance)
    {
        // Turns around it until there is enough paper
        float start = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
        for (int i = 0; i < 12; i++)
        {
            Vector2 place = center + Turn(start + i * 30f) * distance;
            if (place.x > 60f && place.x < Width - 60f && place.y > 85f && place.y < Height - 45f) return place;
        }
        return new Vector2(Width - 80f, 100f);
    }

    private void DrawThing(DrawnThing thing, Vector2 place, float zoom)
    {
        float size = Mathf.Max(thing.Size * zoom, thing.Kind == DrawnKind.Ball ? 6f : 15f);
        switch (thing.Kind)
        {
            case DrawnKind.Ball:
                DrawRing(place, Mathf.Min(size, 26f), thing.Color, Chalk);
                break;

            case DrawnKind.Sun:
                Color32 yellow = new Color32(255, 214, 40, 255);
                DrawRing(place, size, yellow, Chalk + 1f);
                for (int i = 0; i < 9; i++)
                {
                    Vector2 ray = Turn(i * 40f + Range(-8f, 8f));
                    DrawLine(place + ray * size * 1.2f, place + ray * size * Range(1.5f, 1.9f), yellow, Chalk);
                }
                break;

            default:
                DrawCorners(place, size, thing.Kind == DrawnKind.Triangle ? 3 : 4, thing.Color);
                DrawEyes(place, size * 0.8f);
                break;
        }
    }

    private void DrawCorners(Vector2 place, float size, int count, Color32 color)
    {
        float turn = (count == 3 ? 90f : 45f) + Range(-9f, 9f);
        Vector2 first = place + Turn(turn) * size + Shake(3f);
        Vector2 last = first;
        for (int i = 1; i <= count; i++)
        {
            // The last line misses the first one
            Vector2 next = place + Turn(turn + i * 360f / count) * size + Shake(size * 0.14f);
            DrawLine(last, next, color, Chalk);
            last = next;
        }
    }

    private void DrawEyes(Vector2 place, float size)
    {
        // Two dots and a smile: for Nothing, everything has a face
        foreach (float side in new[] { -1f, 1f }) Stamp(place + new Vector2(side * size * 0.3f, size * 0.18f), Mathf.Max(1.8f, size * 0.07f), _white);
        Vector2 last = place + new Vector2(-size * 0.34f, -size * 0.14f);
        for (int i = 1; i <= 6; i++)
        {
            float part = i / 6f;
            Vector2 next = place + new Vector2(Mathf.Lerp(-0.34f, 0.34f, part) * size, (-0.14f - 0.22f * Mathf.Sin(part * Mathf.PI)) * size) + Shake(size * 0.02f);
            DrawLine(last, next, _white, Mathf.Min(Chalk, 1.4f + size * 0.02f));
            last = next;
        }
    }

    /// <summary>
    /// All it knows of the player is a mouse cursor.
    /// </summary>
    private void DrawPlayer(Vector2 place)
    {
        Vector2[] arrow = { new Vector2(-14f, 24f), new Vector2(-14f, -18f), new Vector2(-4f, -8f), new Vector2(4f, -26f), new Vector2(11f, -22f), new Vector2(4f, -5f), new Vector2(17f, -4f), new Vector2(-13f, 26f) };
        for (int turn = 0; turn < 2; turn++)
        {
            for (int i = 1; i < arrow.Length; i++) DrawLine(place + arrow[i - 1] + Shake(1.6f), place + arrow[i] + Shake(1.6f), new Color32(255, 120, 150, 255), Chalk);
        }
    }

    /// <summary>
    /// Writes a name under something, about in the middle: it is a child.
    /// </summary>
    private void WriteUnder(string word, Vector2 place) => Write(word, place + Vector2.left * (LetterSize * (0.4f + 0.6f * word.Length)), _white);

    private void Write(string word, Vector2 place, Color32 color)
    {
        foreach (char letter in word)
        {
            float size = LetterSize * Range(0.85f, 1.2f);
            Vector2 start = place + Shake(3f);
            foreach (Vector2[] line in _letters[letter])
            {
                for (int i = 1; i < line.Length; i++) DrawLine(start + line[i - 1] * size, start + line[i] * size, color, Chalk);
            }
            place.x += LetterSize * 2.7f;
        }
    }

    private void DrawRing(Vector2 center, float radius, Color32 color, float width)
    {
        float start = Range(0f, 360f);
        float phase = Range(0f, 6f);
        float turn = Range(345f, 385f); // Never exactly closed
        int count = Mathf.Max(10, (int)(radius * 0.9f));
        Vector2 last = Vector2.zero;
        for (int i = 0; i <= count; i++)
        {
            float angle = start + turn * i / count;
            float wobble = 1f + 0.07f * Mathf.Sin(angle * Mathf.Deg2Rad * 2f + phase) + 0.03f * Mathf.Sin(angle * Mathf.Deg2Rad * 5f + phase * 2f);
            Vector2 next = center + Turn(angle) * radius * wobble;
            if (i > 0) DrawLine(last, next, color, width);
            last = next;
        }
    }

    private void DrawLine(Vector2 start, Vector2 end, Color32 color, float width)
    {
        float length = Vector2.Distance(start, end);
        int count = Mathf.Max(1, Mathf.CeilToInt(length));
        Vector2 side = Vector2.Perpendicular(end - start).normalized * Mathf.Min(3f, length * 0.05f) * Range(-1f, 1f);
        for (int i = 0; i <= count; i++)
        {
            float part = i / (float)count;
            Stamp(Vector2.Lerp(start, end, part) + side * Mathf.Sin(part * Mathf.PI), width * Range(0.75f, 1.1f), color);
        }
    }

    private void Stamp(Vector2 place, float radius, Color32 color)
    {
        for (int y = Mathf.Max(0, (int)(place.y - radius - 1f)); y <= Mathf.Min(Height - 1, (int)(place.y + radius + 1f)); y++)
        {
            for (int x = Mathf.Max(0, (int)(place.x - radius - 1f)); x <= Mathf.Min(Width - 1, (int)(place.x + radius + 1f)); x++)
            {
                float distance = Mathf.Sqrt((x - place.x) * (x - place.x) + (y - place.y) * (y - place.y));

                // The grain of the chalk
                float strength = Mathf.Clamp01(radius + 0.5f - distance) * Range(0.35f, 1f);
                if (strength <= 0f) continue;

                int pixel = y * Width + x;
                Color32 old = _pixels[pixel];
                _pixels[pixel] = new Color32(Mix(old.r, color.r, strength), Mix(old.g, color.g, strength), Mix(old.b, color.b, strength), 255);
            }
        }
    }

    private static byte Mix(byte from, byte to, float part) => (byte)Math.Max(from, from + (to - from) * part);

    private static Vector2 Turn(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

    private Vector2 Shake(float size) => new Vector2(Range(-size, size), Range(-size, size));

    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
}
