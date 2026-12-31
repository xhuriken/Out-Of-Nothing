using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Razer keyboards, through the local server of the Chroma SDK, which comes with Synapse.
/// Without news for 15 seconds, the server takes the lights back.
/// </summary>
public class RazerLink : KeyboardLink
{
    private const int Maker = 0x1532;
    private const string DefaultServer = "http://localhost:54235/razer/chromasdk";
    private const string Presentation = "{\"title\":\"Out Of Nothing\",\"description\":\"Nothing plays with your lights\",\"author\":{\"name\":\"From Something Theory\",\"contact\":\"none\"},\"device_supported\":[\"keyboard\"],\"category\":\"game\"}";

    // Every keyboard has a number that starts with 02. These have no color for each key, or are not keyboards
    private const int KeyboardFamily = 0x02;
    private static readonly HashSet<int> _others = new HashSet<int>
    {
        0x0201, 0x0202, 0x0207, 0x0208, 0x0214, 0x0217, 0x021F, 0x022B, 0x0235, 0x0237, 0x023B, 0x023F, 0x0244, 0x0246, 0x0255, 0x026F, 0x027A, 0x0294, 0x02A1
    };

    private readonly string _server;
    private readonly StringBuilder _text = new StringBuilder();
    private string _session;

    /// <summary>
    /// Creates a link to the server of the SDK, or to another one for the tests.
    /// </summary>
    public RazerLink(string server = DefaultServer)
    {
        _server = server;
    }

    public override string Name => "Razer Chroma";

    public override bool Find(ISet<(int maker, int model)> devices)
    {
        bool hasKeyboard = false;
        foreach (var (maker, model) in devices) hasKeyboard |= maker == Maker && (model >> 8 == KeyboardFamily && !_others.Contains(model) || model == 0x0A24);
        if (!hasKeyboard || !LocalHttp.Send("GET", _server, null).Contains("version")) return false;

        Layout = KeyboardLayout.CreateGrid(KeyboardLayout.Columns, 0);
        return true;
    }

    public override bool Open()
    {
        Match answer = Regex.Match(LocalHttp.Send("POST", _server, Presentation, 2000), "\"uri\"\\s*:\\s*\"([^\"]+)\"");
        if (!answer.Success) return false;

        _session = answer.Groups[1].Value.Replace("\\/", "/");
        return new Uri(_session).IsLoopback;
    }

    public override void Show(Color32[] colors)
    {
        _text.Clear().Append("{\"effect\":\"CHROMA_CUSTOM\",\"param\":[");
        for (int row = 0; row < KeyboardLayout.Rows; row++)
        {
            _text.Append(row == 0 ? "[" : ",[");
            for (int column = 0; column < KeyboardLayout.Columns; column++)
            {
                Color32 color = colors[row * KeyboardLayout.Columns + column];
                if (column > 0) _text.Append(',');
                _text.Append(color.r | color.g << 8 | color.b << 16);
            }
            _text.Append(']');
        }
        LocalHttp.Send("PUT", _session + "/keyboard", _text.Append("]}").ToString());
    }

    public override void KeepAlive() => LocalHttp.Send("PUT", _session + "/heartbeat", null);

    public override void Close()
    {
        if (_session == null) return;

        string session = _session;
        _session = null;
        LocalHttp.Send("DELETE", session, null);
    }
}
