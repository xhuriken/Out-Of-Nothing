using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

/// <summary>
/// Logitech G keyboards, through the library that G HUB installs. Its place is in the registry, where only an administrator can write.
/// G HUB takes the lights back when the game ends.
/// </summary>
public class LogitechLink : KeyboardLink
{
    private const int Maker = 0x046D;
    private const int Columns = 21;
    private const int PerKeyDevices = 4;
    private const string RegistryPath = @"SOFTWARE\Classes\CLSID\{a6519e67-7632-4375-afdf-caa889744403}\ServerBinary";

    // Only the ones with a color for each key. The receivers that mice share are not there
    private static readonly int[] _models = { 0xC32B, 0xC330, 0xC331, 0xC335, 0xC337, 0xC339, 0xC33C, 0xC33E, 0xC33F, 0xC342, 0xC343, 0xC355, 0xC358, 0xC359, 0xC363, 0xC541, 0xC545, 0xC232 };

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool Simple();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void Shutdown();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool SetTarget(int devices);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool SetBitmap(byte[] bitmap);

    private readonly byte[] _bitmap = new byte[KeyboardLayout.Rows * Columns * 4];
    private MakerLibrary _library;
    private SetBitmap _setBitmap;
    private bool _isOpen;

    public override string Name => "Logitech G HUB";
    public override float Period => 0.034f;

    public override bool Find(ISet<(int maker, int model)> devices)
    {
        if (!Has(devices, Maker, _models)) return false;

        _library ??= MakerLibrary.Load(ReadLibraryPath());
        if (_library == null) return false;

        _setBitmap = _library.Get<SetBitmap>("LogiLedSetLightingFromBitmap");
        Layout = KeyboardLayout.CreateGrid(Columns, 1);
        return true;
    }

    public override bool Open()
    {
        _isOpen = _library.Get<Simple>("LogiLedInit")();
        if (!_isOpen) return false;

        _library.Get<SetTarget>("LogiLedSetTargetDevice")(PerKeyDevices);
        _library.Get<Simple>("LogiLedSaveCurrentLighting")();
        return true;
    }

    public override void Show(Color32[] colors)
    {
        for (int i = 0; i < colors.Length; i++)
        {
            _bitmap[i * 4] = colors[i].b;
            _bitmap[i * 4 + 1] = colors[i].g;
            _bitmap[i * 4 + 2] = colors[i].r;
            _bitmap[i * 4 + 3] = 255;
        }
        _setBitmap(_bitmap);
    }

    public override void Close()
    {
        if (!_isOpen) return;

        _isOpen = false;
        _library.Get<Simple>("LogiLedRestoreLighting")();
        _library.Get<Shutdown>("LogiLedShutdown")();
    }

    private static string ReadLibraryPath()
    {
        StringBuilder path = new StringBuilder(520);
        int size = path.Capacity * 2;
        return RegGetValueW(_localMachine, RegistryPath, null, StringValue, IntPtr.Zero, path, ref size) == 0 ? path.ToString().Trim('"') : null;
    }

    private static readonly UIntPtr _localMachine = new UIntPtr(0x80000002u);
    private const int StringValue = 0x2 | 0x10000000; // Text that Windows does not have to expand

    [DllImport("advapi32", CharSet = CharSet.Unicode)]
    private static extern int RegGetValueW(UIntPtr root, string path, string name, int kinds, IntPtr kind, StringBuilder value, ref int size);
}
