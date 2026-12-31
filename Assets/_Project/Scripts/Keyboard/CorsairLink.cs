using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// Corsair keyboards, through the iCUE SDK 4. Corsair does not install its library with iCUE: iCUESDK.x64_2019.dll must be in the plugins of the game, or this link does nothing.
/// iCUE takes the lights back when the game ends.
/// </summary>
public class CorsairLink : KeyboardLink
{
    private const string LibraryName = "iCUESDK.x64_2019.dll";
    private const int KeyboardKind = 1;
    private const int MostDevices = 64;
    private const int MostLights = 512;
    private const int FewestLights = 40;
    private const int NameSize = 128;
    private const int ExclusiveLights = 1;
    private const int ConnectTime = 2500;

    // Layout of the structures of the SDK: kind, three names, two counts. Then id and place of a light
    private const int DeviceSize = 4 + 3 * NameSize + 8;
    private const int LightSize = 24;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void StateChanged(IntPtr context, IntPtr state);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Connect(StateChanged onChanged, IntPtr context);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Disconnect();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetDevices(ref int kinds, int most, byte[] devices, out int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetLights(byte[] device, int most, byte[] lights, out int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SetColors(byte[] device, int count, byte[] colors);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int RequestControl(byte[] device, int level);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ReleaseControl(byte[] device);

    // iCUE calls it from its own thread, so it must live as long as the connection
    private static readonly StateChanged _onChanged = OnStateChanged;

    private readonly string[] _folders;
    private MakerLibrary _library;
    private SetColors _setColors;
    private byte[] _device;
    private byte[] _colors;
    private bool _isConnected;
    private bool _isOpen;

    /// <summary>
    /// Creates a link that looks for the library in these folders.
    /// </summary>
    public CorsairLink(params string[] folders)
    {
        _folders = folders;
    }

    public override string Name => "Corsair iCUE";
    public override float Period => 0.034f;

    public override bool Find(ISet<(int maker, int model)> devices)
    {
        foreach (string folder in _folders) _library ??= MakerLibrary.Load(Path.Combine(folder, LibraryName));
        if (_library == null || !Join()) return false;
        if (FindKeyboard()) return true;

        Leave();
        return false;
    }

    public override bool Open()
    {
        if (!_isConnected && !Join()) return false;

        _isOpen = true;
        return _library.Get<RequestControl>("CorsairRequestControl")(_device, ExclusiveLights) == 0;
    }

    public override void Show(Color32[] colors)
    {
        for (int i = 0; i < colors.Length; i++)
        {
            _colors[i * 8 + 4] = colors[i].r;
            _colors[i * 8 + 5] = colors[i].g;
            _colors[i * 8 + 6] = colors[i].b;
            _colors[i * 8 + 7] = 255;
        }
        _setColors(_device, colors.Length, _colors);
    }

    public override void Close()
    {
        if (_isOpen)
        {
            _isOpen = false;
            _library.Get<ReleaseControl>("CorsairReleaseControl")(_device);
        }
        Leave();
    }

    /// <summary>
    /// Connects to iCUE, which answers a bit later.
    /// </summary>
    private bool Join()
    {
        if (_library.Get<Connect>("CorsairConnect")(_onChanged, IntPtr.Zero) != 0) return false;

        _isConnected = true;
        GetDevices getDevices = _library.Get<GetDevices>("CorsairGetDevices");
        for (int time = 0; time < ConnectTime; time += 50)
        {
            int kinds = KeyboardKind;
            if (getDevices(ref kinds, MostDevices, new byte[MostDevices * DeviceSize], out int _) == 0) return true;
            Thread.Sleep(50);
        }
        Leave();
        return false;
    }

    private void Leave()
    {
        if (!_isConnected) return;

        _isConnected = false;
        _library.Get<Disconnect>("CorsairDisconnect")();
    }

    private bool FindKeyboard()
    {
        int kinds = KeyboardKind;
        byte[] devices = new byte[MostDevices * DeviceSize];
        if (_library.Get<GetDevices>("CorsairGetDevices")(ref kinds, MostDevices, devices, out int count) != 0) return false;

        for (int i = 0; i < count; i++)
        {
            byte[] device = new byte[NameSize];
            Array.Copy(devices, i * DeviceSize + 4, device, 0, NameSize);
            byte[] lights = new byte[MostLights * LightSize];
            if (_library.Get<GetLights>("CorsairGetLedPositions")(device, MostLights, lights, out int lightCount) != 0 || lightCount < FewestLights) continue;

            _device = device;
            _colors = new byte[lightCount * 8];
            Vector2[] places = new Vector2[lightCount];
            for (int light = 0; light < lightCount; light++)
            {
                Array.Copy(lights, light * LightSize, _colors, light * 8, 4);
                places[light] = new Vector2((float)BitConverter.ToDouble(lights, light * LightSize + 8), (float)BitConverter.ToDouble(lights, light * LightSize + 16));
            }
            _setColors = _library.Get<SetColors>("CorsairSetLedColors");
            Layout = KeyboardLayout.Fit(places);
            return true;
        }
        return false;
    }

    [AOT.MonoPInvokeCallback(typeof(StateChanged))]
    private static void OnStateChanged(IntPtr context, IntPtr state) { }
}
