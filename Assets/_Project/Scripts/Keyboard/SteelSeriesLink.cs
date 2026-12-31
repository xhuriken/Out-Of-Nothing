using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// SteelSeries keyboards, and the ones they make for MSI laptops, through the local server of SteelSeries GG.
/// Without news for 2 seconds, it takes the lights back.
/// </summary>
public class SteelSeriesLink : KeyboardLink
{
    private const int Maker = 0x1038;
    private const string Game = "OUT_OF_NOTHING";
    private const string Event = "LIGHTS";

    // Only the ones with a color for each key
    private static readonly int[] _models = { 0x161C, 0x1612, 0x1618, 0x0616, 0x1600, 0x1610, 0x1614, 0x1628, 0x1630, 0x1632, 0x1640, 0x1642, 0x1644, 0x1646, 0x2036, 0x113A, 0x1122 };

    private readonly string _addressFile;
    private readonly StringBuilder _text = new StringBuilder();
    private string _server;
    private bool _isOpen;

    /// <summary>
    /// Creates a link that reads the address of the server in the file of SteelSeries GG, or in another one for the tests.
    /// </summary>
    public SteelSeriesLink(string addressFile = null)
    {
        _addressFile = addressFile ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SteelSeries", "SteelSeries Engine 3", "coreProps.json");
    }

    public override string Name => "SteelSeries GG";

    public override bool Find(ISet<(int maker, int model)> devices)
    {
        if (!Has(devices, Maker, _models) || !File.Exists(_addressFile)) return false;

        Match address = Regex.Match(File.ReadAllText(_addressFile), "\"address\"\\s*:\\s*\"([^\"]+)\"");
        if (!address.Success) return false;

        // The file stays when the software closes: this also tells if someone answers. Nothing shows yet
        _server = "http://" + address.Groups[1].Value;
        Post("game_metadata", $"{{\"game\":\"{Game}\",\"game_display_name\":\"Out Of Nothing\",\"developer\":\"From Something Theory\",\"deinitialize_timer_length_ms\":2000}}");
        Layout = KeyboardLayout.CreateGrid(KeyboardLayout.Columns, 0);
        return true;
    }

    public override bool Open()
    {
        _isOpen = true;
        Post("bind_game_event", $"{{\"game\":\"{Game}\",\"event\":\"{Event}\",\"value_optional\":true,\"handlers\":[{{\"device-type\":\"rgb-per-key-zones\",\"mode\":\"bitmap\"}}]}}");
        return true;
    }

    public override void Show(Color32[] colors)
    {
        _text.Clear().Append($"{{\"game\":\"{Game}\",\"event\":\"{Event}\",\"data\":{{\"frame\":{{\"bitmap\":[");
        for (int i = 0; i < colors.Length; i++)
        {
            if (i > 0) _text.Append(',');
            _text.Append('[').Append(colors[i].r).Append(',').Append(colors[i].g).Append(',').Append(colors[i].b).Append(']');
        }
        Post("game_event", _text.Append("]}}}").ToString());
    }

    public override void KeepAlive() => Post("game_heartbeat", $"{{\"game\":\"{Game}\"}}");

    public override void Close()
    {
        if (!_isOpen) return;

        _isOpen = false;
        Post("stop_game", $"{{\"game\":\"{Game}\"}}");
    }

    private void Post(string path, string body) => LocalHttp.Send("POST", $"{_server}/{path}", body);
}
