using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where the lights of a keyboard are, in keys: x from the left (0 to 21), y from the top row (0 to 5).
/// </summary>
public class KeyboardLayout
{
    public const int Rows = 6;
    public const int Columns = 22;

    // Keys of a full keyboard on the grid of the makers. The long ones only have their middle
    private static readonly int[][] _keys =
    {
        new[] { 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17 },
        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21 },
        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21 },
        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 18, 19, 20 },
        new[] { 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16, 18, 19, 20, 21 },
        new[] { 1, 2, 3, 7, 11, 12, 13, 14, 15, 16, 17, 19, 20 }
    };

    /// <summary>
    /// Place of each light.
    /// </summary>
    public Vector2[] Lamps { get; }

    /// <summary>
    /// Places where there is a key for sure. A meal lights one of them.
    /// </summary>
    public Vector2[] Keys { get; }

    /// <summary>
    /// Creates a layout from places that are already in keys.
    /// </summary>
    public KeyboardLayout(Vector2[] lamps, Vector2[] keys)
    {
        Lamps = lamps;
        Keys = keys;
    }

    /// <summary>
    /// The grid that most makers use: every row has the same number of cells, and some have no key.
    /// </summary>
    /// <param name="firstColumn">Column of the first cell: 0 when the grid has a free column on the left.</param>
    public static KeyboardLayout CreateGrid(int columns, int firstColumn)
    {
        Vector2[] lamps = new Vector2[Rows * columns];
        for (int i = 0; i < lamps.Length; i++) lamps[i] = new Vector2(i % columns + firstColumn, i / columns);

        List<Vector2> keys = new List<Vector2>();
        for (int row = 0; row < Rows; row++)
        {
            foreach (int column in _keys[row]) keys.Add(new Vector2(column, row));
        }
        return new KeyboardLayout(lamps, keys.ToArray());
    }

    /// <summary>
    /// Brings real places, in any unit, to the size of a keyboard in keys.
    /// </summary>
    public static KeyboardLayout Fit(Vector2[] places)
    {
        Vector2 min = places[0];
        Vector2 max = places[0];
        foreach (Vector2 place in places)
        {
            min = Vector2.Min(min, place);
            max = Vector2.Max(max, place);
        }

        Vector2 size = Vector2.Max(max - min, Vector2.one * 0.0001f);
        Vector2[] lamps = new Vector2[places.Length];
        for (int i = 0; i < places.Length; i++)
        {
            lamps[i] = new Vector2((places[i].x - min.x) / size.x * (Columns - 1), (places[i].y - min.y) / size.y * (Rows - 1));
        }
        return new KeyboardLayout(lamps, lamps);
    }
}
