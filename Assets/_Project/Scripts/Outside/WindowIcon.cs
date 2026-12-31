using System;
using UnityEngine;

/// <summary>
/// Changes the icon and the name of the window of the game, on Windows and out of the editor. It does nothing anywhere else.
/// Every call can fail without any effect on the game.
/// </summary>
public class WindowIcon
{
    private const int BigPixels = 64;
    private const int SmallPixels = 32;

    /// <summary>
    /// Writes an icon in the format of Windows: a header, the pixels from the bottom, and a mask that is not used anymore.
    /// </summary>
    public static byte[] Write(Color32[] picture, int pixels)
    {
        const int Header = 40;
        int mask = (pixels + 31) / 32 * 4 * pixels;
        byte[] icon = new byte[Header + picture.Length * 4 + mask];
        BitConverter.GetBytes(Header).CopyTo(icon, 0);
        BitConverter.GetBytes(pixels).CopyTo(icon, 4);
        BitConverter.GetBytes(pixels * 2).CopyTo(icon, 8); // With the mask
        icon[12] = 1;
        icon[14] = 32;
        for (int i = 0; i < picture.Length; i++)
        {
            int place = Header + i * 4;
            icon[place] = picture[i].b;
            icon[place + 1] = picture[i].g;
            icon[place + 2] = picture[i].r;
            icon[place + 3] = picture[i].a;
        }
        return icon;
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private const uint SetIconMessage = 0x80;
    private const uint SetTextMessage = 0x0C;
    private const uint AbortIfHung = 2;
    private const uint Patience = 200; // Milliseconds
    private const uint IconVersion = 0x00030000;

    private IntPtr _window;
    private IntPtr[] _icons = Array.Empty<IntPtr>();

    /// <summary>
    /// Creates the icons of a size, one big and one small for each eye. Call it while the window of the game is in front.
    /// </summary>
    public void Prepare(float size, float[] eyes)
    {
        if (_window == IntPtr.Zero) _window = GetActiveWindow();
        IntPtr[] old = _icons;
        IntPtr[] icons = new IntPtr[eyes.Length * 2];
        for (int i = 0; i < eyes.Length; i++)
        {
            icons[i * 2] = Create(BigPixels, size, eyes[i]);
            icons[i * 2 + 1] = Create(SmallPixels, size, eyes[i]);
        }
        _icons = icons;
        Show(0, null);
        Destroy(old);
    }

    /// <summary>
    /// Shows one of the icons, and a name if there is one. Any thread can call it.
    /// </summary>
    public void Show(int eye, string title)
    {
        IntPtr[] icons = _icons;
        if (_window == IntPtr.Zero || eye * 2 + 1 >= icons.Length) return;

        if (icons[eye * 2] != IntPtr.Zero) SetIcon(1, icons[eye * 2]);
        if (icons[eye * 2 + 1] != IntPtr.Zero) SetIcon(0, icons[eye * 2 + 1]);
        if (title != null) SetTitle(title);
    }

    /// <summary>
    /// The window finds its own icon again.
    /// </summary>
    public void Restore(string title)
    {
        if (_window == IntPtr.Zero) return;

        SetIcon(1, IntPtr.Zero);
        SetIcon(0, IntPtr.Zero);
        SetTitle(title);
        Destroy(_icons);
        _icons = Array.Empty<IntPtr>();
    }

    private static IntPtr Create(int pixels, float size, float open)
    {
        byte[] icon = Write(TaskbarFace.Draw(pixels, size, open), pixels);
        return CreateIconFromResourceEx(icon, (uint)icon.Length, true, IconVersion, pixels, pixels, 0);
    }

    private void SetIcon(int kind, IntPtr icon) => SendMessageTimeoutW(_window, SetIconMessage, (IntPtr)kind, icon, AbortIfHung, Patience, out _);

    private void SetTitle(string title)
    {
        IntPtr text = System.Runtime.InteropServices.Marshal.StringToHGlobalUni(title);
        SendMessageTimeoutW(_window, SetTextMessage, IntPtr.Zero, text, AbortIfHung, Patience, out _);
        System.Runtime.InteropServices.Marshal.FreeHGlobal(text);
    }

    private static void Destroy(IntPtr[] icons)
    {
        foreach (IntPtr icon in icons)
        {
            if (icon != IntPtr.Zero) DestroyIcon(icon);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32")] private static extern IntPtr GetActiveWindow();
    [System.Runtime.InteropServices.DllImport("user32")] private static extern IntPtr CreateIconFromResourceEx(byte[] bits, uint size, bool isIcon, uint version, int width, int height, uint flags);
    [System.Runtime.InteropServices.DllImport("user32")] private static extern bool DestroyIcon(IntPtr icon);
    [System.Runtime.InteropServices.DllImport("user32")] private static extern IntPtr SendMessageTimeoutW(IntPtr window, uint message, IntPtr first, IntPtr second, uint flags, uint timeout, out IntPtr result);
#else
    public void Prepare(float size, float[] eyes) { }

    public void Show(int eye, string title) { }

    public void Restore(string title) { }
#endif
}
