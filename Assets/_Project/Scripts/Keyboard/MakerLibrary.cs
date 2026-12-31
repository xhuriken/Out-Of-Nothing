using System;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>
/// A library of a maker, loaded only if it is on the computer. The game starts without it.
/// </summary>
public class MakerLibrary
{
    private readonly IntPtr _handle;

    private MakerLibrary(IntPtr handle)
    {
        _handle = handle;
    }

    /// <summary>
    /// Loads a library from its full path. Null when it is not there. It stays loaded until the game ends: a maker can still have threads in it.
    /// </summary>
    public static MakerLibrary Load(string path)
    {
        if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || !File.Exists(path)) return null;

        IntPtr handle = LoadLibraryW(path);
        return handle == IntPtr.Zero ? null : new MakerLibrary(handle);
    }

    /// <summary>
    /// Gets a function of the library. Throws when this version does not have it.
    /// </summary>
    public T Get<T>(string name) where T : Delegate
    {
        IntPtr address = GetProcAddress(_handle, name);
        if (address == IntPtr.Zero) throw new EntryPointNotFoundException(name);
        return Marshal.GetDelegateForFunctionPointer<T>(address);
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryW(string path);

    [DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr library, string name);
}
