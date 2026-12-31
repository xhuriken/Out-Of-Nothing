using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

/// <summary>
/// Any keyboard that works with the Dynamic Lighting of Windows, whatever its maker. Windows gives the lights to the game in front, and takes them back when it leaves or closes.
/// Unity has no access to these functions of Windows, so they are called by their place in their tables. The places come from the public definitions of Windows.Devices.Lights.
/// </summary>
public class WindowsLink : KeyboardLink
{
    private const string LampArrayName = "Windows.Devices.Lights.LampArray";
    private const string DevicesName = "Windows.Devices.Enumeration.DeviceInformation";
    private const int KeyboardKind = 1;
    private const int FewestLights = 40;
    private const int MostLights = 1024;
    private const int AnswerTime = 2500;
    private const int IsDone = 1;

    private static readonly Guid _lampArrayStatics = new Guid("7bb8c98d-5fc1-452d-bb1f-4ad410d398ff");
    private static readonly Guid _lampArray2 = new Guid("050c181f-60a8-4711-a1af-1b1b4c658ea2");
    private static readonly Guid _devicesStatics = new Guid("c17f100e-3a46-4a78-8013-769dc9b97390");
    private static readonly Guid _asyncInfo = new Guid("00000036-0000-0000-c000-000000000046");

    // Places in the tables. The first six are the same in all of them
    private const int QueryInterface = 0;
    private const int ReleaseObject = 2;
    private const int GetDeviceSelector = 6;
    private const int FromIdAsync = 7;
    private const int FindAllAsyncFilter = 10;
    private const int GetId = 6;
    private const int GetStatus = 7;
    private const int GetResults = 8;
    private const int GetAt = 6;
    private const int GetSize = 7;
    private const int GetKind = 10;
    private const int GetLampCount = 11;
    private const int GetMinUpdateInterval = 12;
    private const int GetIsEnabled = 14;
    private const int GetLampInfo = 20;
    private const int SetColorsForIndices = 26;
    private const int GetIsAvailable = 6;
    private const int GetPosition = 8;
    private const int GetRedLevels = 9;

    [StructLayout(LayoutKind.Sequential)]
    private struct Place
    {
        public float X;
        public float Y;
        public float Z;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Query(IntPtr self, ref Guid kind, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint Free(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadPointer(IntPtr self, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadPointerWith(IntPtr self, IntPtr argument, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadPointerAt(IntPtr self, uint index, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadInt(IntPtr self, out int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadLong(IntPtr self, out long value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadByte(IntPtr self, out byte value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadPlace(IntPtr self, out Place value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int WriteColors(IntPtr self, uint count, byte[] colors, uint indexCount, int[] indices);

    private string _id;
    private int[] _indices;
    private byte[] _colors;
    private IntPtr _lamps;
    private WriteColors _writeColors;
    private float _period = 0.05f;
    private bool _isReady;

    public override string Name => "Windows Dynamic Lighting";
    public override float Period => _period;

    public override bool Find(ISet<(int maker, int model)> devices)
    {
        Prepare();
        IntPtr statics = GetFactory(LampArrayName, _lampArrayStatics);
        IntPtr finder = IntPtr.Zero;
        IntPtr list = IntPtr.Zero;
        IntPtr filter = IntPtr.Zero;
        try
        {
            finder = GetFactory(DevicesName, _devicesStatics);
            Check(Get<ReadPointer>(statics, GetDeviceSelector)(statics, out filter));
            Check(Get<ReadPointerWith>(finder, FindAllAsyncFilter)(finder, filter, out IntPtr search));
            list = Wait(search);
            Check(Get<ReadInt>(list, GetSize)(list, out int count));
            for (uint i = 0; i < count; i++)
            {
                Check(Get<ReadPointerAt>(list, GetAt)(list, i, out IntPtr device));
                string id;
                try
                {
                    Check(Get<ReadPointer>(device, GetId)(device, out IntPtr text));
                    id = ReadText(text);
                }
                finally
                {
                    Release(ref device);
                }
                if (Read(statics, id)) return true;
            }
            return false;
        }
        finally
        {
            if (filter != IntPtr.Zero) WindowsDeleteString(filter);
            Release(ref list);
            Release(ref finder);
            Release(ref statics);
        }
    }

    public override bool Open()
    {
        Prepare();
        IntPtr statics = GetFactory(LampArrayName, _lampArrayStatics);
        try
        {
            _lamps = OpenLamps(statics, _id);
        }
        finally
        {
            Release(ref statics);
        }
        if (_lamps == IntPtr.Zero) return false;

        _writeColors = Get<WriteColors>(_lamps, SetColorsForIndices);
        return true;
    }

    public override void Show(Color32[] colors)
    {
        for (int i = 0; i < colors.Length; i++)
        {
            _colors[i * 4] = 255;
            _colors[i * 4 + 1] = colors[i].r;
            _colors[i * 4 + 2] = colors[i].g;
            _colors[i * 4 + 3] = colors[i].b;
        }
        Check(_writeColors(_lamps, (uint)colors.Length, _colors, (uint)_indices.Length, _indices));
    }

    public override void Close()
    {
        _writeColors = null;
        Release(ref _lamps);
    }

    /// <summary>
    /// Reads what a device is. Only a keyboard with colors, that the player lets the games use, is good.
    /// </summary>
    private bool Read(IntPtr statics, string id)
    {
        IntPtr lamps = OpenLamps(statics, id);
        if (lamps == IntPtr.Zero) return false;

        try
        {
            Check(Get<ReadInt>(lamps, GetKind)(lamps, out int kind));
            Check(Get<ReadInt>(lamps, GetLampCount)(lamps, out int count));
            Check(Get<ReadByte>(lamps, GetIsEnabled)(lamps, out byte isEnabled));
            if (kind != KeyboardKind || count < FewestLights || count > MostLights || isEnabled == 0 || !IsAvailable(lamps)) return false;

            Check(Get<ReadLong>(lamps, GetMinUpdateInterval)(lamps, out long ticks));
            Vector2[] places = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Check(Get<ReadPointerAt>(lamps, GetLampInfo)(lamps, (uint)i, out IntPtr lamp));
                try
                {
                    Check(Get<ReadPlace>(lamp, GetPosition)(lamp, out Place place));
                    Check(Get<ReadInt>(lamp, GetRedLevels)(lamp, out int reds));
                    if (reds < 2) return false; // One color only

                    places[i] = new Vector2(place.X, place.Y);
                }
                finally
                {
                    Release(ref lamp);
                }
            }

            _id = id;
            _period = Mathf.Clamp((float)TimeSpan.FromTicks(ticks).TotalSeconds, 0.034f, 0.2f);
            _colors = new byte[count * 4];
            _indices = new int[count];
            for (int i = 0; i < count; i++) _indices[i] = i;
            Layout = KeyboardLayout.Fit(places);
            return true;
        }
        finally
        {
            Release(ref lamps);
        }
    }

    /// <summary>
    /// Windows 11 can keep the lights for itself or for another program.
    /// </summary>
    private static bool IsAvailable(IntPtr lamps)
    {
        Guid kind = _lampArray2;
        if (Get<Query>(lamps, QueryInterface)(lamps, ref kind, out IntPtr newer) != 0) return true;

        try
        {
            Check(Get<ReadByte>(newer, GetIsAvailable)(newer, out byte isAvailable));
            return isAvailable != 0;
        }
        finally
        {
            Release(ref newer);
        }
    }

    private static IntPtr OpenLamps(IntPtr statics, string id)
    {
        IntPtr text = CreateText(id);
        try
        {
            Check(Get<ReadPointerWith>(statics, FromIdAsync)(statics, text, out IntPtr search));
            return Wait(search);
        }
        finally
        {
            WindowsDeleteString(text);
        }
    }

    #region Windows objects

    private void Prepare()
    {
        if (_isReady) return;

        // Already done in another way on this thread is fine too
        int result = RoInitialize(1);
        if (result < 0 && result != unchecked((int)0x80010106)) Marshal.ThrowExceptionForHR(result);
        _isReady = true;
    }

    private static IntPtr GetFactory(string name, Guid kind)
    {
        IntPtr text = CreateText(name);
        try
        {
            Check(RoGetActivationFactory(text, ref kind, out IntPtr factory));
            return factory;
        }
        finally
        {
            WindowsDeleteString(text);
        }
    }

    /// <summary>
    /// Waits for the end of an operation, gives its result and forgets it.
    /// </summary>
    private static IntPtr Wait(IntPtr operation)
    {
        IntPtr info = IntPtr.Zero;
        try
        {
            Guid kind = _asyncInfo;
            Check(Get<Query>(operation, QueryInterface)(operation, ref kind, out info));
            ReadInt readStatus = Get<ReadInt>(info, GetStatus);
            for (int time = 0; time < AnswerTime; time += 10)
            {
                Check(readStatus(info, out int status));
                if (status == IsDone)
                {
                    Check(Get<ReadPointer>(operation, GetResults)(operation, out IntPtr result));
                    return result;
                }
                if (status > IsDone) break; // Stopped, or failed
                Thread.Sleep(10);
            }
            throw new TimeoutException("Windows did not answer");
        }
        finally
        {
            Release(ref info);
            Release(ref operation);
        }
    }

    private static T Get<T>(IntPtr thing, int place) where T : Delegate
    {
        if (thing == IntPtr.Zero) throw new InvalidOperationException("Windows gave nothing");

        IntPtr table = Marshal.ReadIntPtr(thing);
        return Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(table, place * IntPtr.Size));
    }

    private static void Release(ref IntPtr thing)
    {
        if (thing == IntPtr.Zero) return;

        IntPtr old = thing;
        thing = IntPtr.Zero;
        Get<Free>(old, ReleaseObject)(old);
    }

    private static void Check(int result)
    {
        if (result < 0) Marshal.ThrowExceptionForHR(result);
    }

    private static IntPtr CreateText(string text)
    {
        Check(WindowsCreateString(text, text.Length, out IntPtr handle));
        return handle;
    }

    /// <summary>
    /// Reads a text of Windows, and frees it.
    /// </summary>
    private static string ReadText(IntPtr handle)
    {
        IntPtr letters = WindowsGetStringRawBuffer(handle, out int length);
        string text = Marshal.PtrToStringUni(letters, length);
        WindowsDeleteString(handle);
        return text;
    }

    [DllImport("combase")] private static extern int RoInitialize(int kind);
    [DllImport("combase")] private static extern int RoGetActivationFactory(IntPtr name, ref Guid kind, out IntPtr factory);
    [DllImport("combase", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string text, int length, out IntPtr handle);
    [DllImport("combase")] private static extern int WindowsDeleteString(IntPtr handle);
    [DllImport("combase")] private static extern IntPtr WindowsGetStringRawBuffer(IntPtr handle, out int length);

    #endregion
}
