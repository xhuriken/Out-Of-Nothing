using UnityEngine;

/// <summary>
/// Shows on the screen what the keyboard shows. Only for the test of the developers.
/// </summary>
public class KeyboardPreview : MonoBehaviour
{
    private const float KeySize = 26f;
    private const float KeyGap = 4f;
    private const float Margin = 24f;
    private static readonly Color _off = new Color(0.09f, 0.09f, 0.1f);

    private KeyboardLights _lights;

    /// <summary>
    /// What is written over the keyboard.
    /// </summary>
    public string Title { get; set; } = "Looking for a keyboard...";

    private void Awake()
    {
        _lights = GetComponent<KeyboardLights>();
    }

    private void OnGUI()
    {
        float step = KeySize + KeyGap;
        Rect board = new Rect(Margin, Screen.height - Margin - KeyboardLayout.Rows * step - 30f, KeyboardLayout.Columns * step + KeyGap, KeyboardLayout.Rows * step + 30f);
        Fill(board, Color.black);
        GUI.Label(new Rect(board.x + 8f, board.y + 4f, board.width, 24f), Title);
        if (!_lights.IsTaken) return;

        // The places of the keys, with the color of the nearest light
        foreach (Vector2 key in KeyboardLayout.CreateGrid(KeyboardLayout.Columns, 0).Keys)
        {
            Color32 color = FindColor(key);
            Fill(new Rect(board.x + KeyGap + key.x * step, board.y + 28f + key.y * step, KeySize, KeySize), Color.Lerp(_off, color, Mathf.Max(color.r, color.g, color.b) / 255f));
        }
        GUI.color = Color.white;
    }

    private Color32 FindColor(Vector2 key)
    {
        int nearest = 0;
        float distance = Mathf.Infinity;
        for (int i = 0; i < _lights.Colors.Length; i++)
        {
            float other = (_lights.Layout.Lamps[i] - key).sqrMagnitude;
            if (other >= distance) continue;

            distance = other;
            nearest = i;
        }
        return _lights.Colors[nearest];
    }

    private static void Fill(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
