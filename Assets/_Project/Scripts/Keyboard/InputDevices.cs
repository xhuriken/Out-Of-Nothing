using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Lists the maker and the model of the input devices of the computer. Nothing else is read.
/// </summary>
public static class InputDevices
{
    private const uint NameInfo = 0x20000007;
    private const uint Failed = uint.MaxValue;

    [StructLayout(LayoutKind.Sequential)]
    private struct Device
    {
        public IntPtr Handle;
        public uint Kind;
    }

    /// <summary>
    /// Gives the numbers of each device, from its name in Windows: "...VID_1532&amp;PID_0241...".
    /// </summary>
    public static ISet<(int maker, int model)> Find()
    {
        HashSet<(int, int)> found = new HashSet<(int, int)>();
        uint size = (uint)Marshal.SizeOf<Device>();
        uint count = 0;
        if (GetRawInputDeviceList(null, ref count, size) == Failed || count == 0) return found;

        Device[] devices = new Device[count + 8]; // One can be plugged in between
        count = (uint)devices.Length;
        uint read = GetRawInputDeviceList(devices, ref count, size);
        if (read == Failed) return found;

        for (int i = 0; i < read; i++)
        {
            StringBuilder name = new StringBuilder(512);
            uint length = (uint)name.Capacity;
            uint result = GetRawInputDeviceInfoW(devices[i].Handle, NameInfo, name, ref length);
            if (result != Failed && result > 0 && TryRead(name.ToString(), out (int, int) numbers)) found.Add(numbers);
        }
        return found;
    }

    /// <summary>
    /// Reads the two numbers in the name of a device. The ones with Bluetooth are written in another way.
    /// </summary>
    public static bool TryRead(string name, out (int maker, int model) numbers)
    {
        Match match = Regex.Match(name, "VID[_&](?:[0-9A-F]{4})?([0-9A-F]{4}).{0,3}PID[_&]([0-9A-F]{4})", RegexOptions.IgnoreCase);
        numbers = match.Success ? (Convert.ToInt32(match.Groups[1].Value, 16), Convert.ToInt32(match.Groups[2].Value, 16)) : default;
        return match.Success;
    }

    [DllImport("user32", SetLastError = true)]
    private static extern uint GetRawInputDeviceList([Out] Device[] devices, ref uint count, uint size);

    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetRawInputDeviceInfoW(IntPtr device, uint what, StringBuilder data, ref uint size);
}
