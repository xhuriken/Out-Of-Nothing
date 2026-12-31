using UnityEngine;

/// <summary>
/// Shows on the screen what the taskbar would show: with the player, just after he leaves, and long after. Only for the test of the developers.
/// </summary>
public class TaskbarPreview : MonoBehaviour
{
    private const float Duration = 12f;
    private const int Pixels = 64;
    private const float Line = 76f;

    private readonly Texture2D[] _icons = new Texture2D[TaskbarFace.Eyes.Length];

    /// <summary>
    /// Shows the icons of the hole for a while.
    /// </summary>
    public void Show(BlackHole hole)
    {
        for (int i = 0; i < _icons.Length; i++)
        {
            _icons[i] = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false);
            _icons[i].SetPixels32(TaskbarFace.Draw(Pixels, TaskbarFace.GetSize(hole), TaskbarFace.Eyes[i]));
            _icons[i].Apply();
        }
        Destroy(this, Duration);
    }

    private void OnGUI()
    {
        Rect area = new Rect(24f, Screen.height - 24f - _icons.Length * Line, 360f, _icons.Length * Line);
        GUI.color = new Color(0.13f, 0.13f, 0.16f);
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
        for (int i = 0; i < _icons.Length; i++)
        {
            GUI.DrawTexture(new Rect(area.x + 6f, area.y + i * Line + 6f, Pixels, Pixels), _icons[i]);
            GUI.Label(new Rect(area.x + 84f, area.y + i * Line + 28f, 260f, 24f), TaskbarFace.GetTitle(i));
        }
    }

    private void OnDestroy()
    {
        foreach (Texture2D icon in _icons) Destroy(icon);
    }
}
