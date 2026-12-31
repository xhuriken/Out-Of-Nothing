using UnityEngine;

/// <summary>
/// When the player streams with OBS, Nothing ends up seeing that there is someone behind him, and says hello to the chat. Once for each stream.
/// </summary>
public class StreamGreeting
{
    private const float LookPeriod = 20f;
    private const float Delay = 600f; // Seconds of play during the stream
    private const float HelloDelay = 7f;
    private const int Waves = 6;
    private const float WaveDuration = 0.3f;
    private const float WaveTilt = 17f;

    // The first stream has its own lines. Then one for each stream, and the first of them again when there is none left
    private const string SeeLine = "live.see";
    private const string HelloLine = "live.hello";
    private static readonly string[] _nextLines = { "live.again", "live.miss", "live.feed" };

    private readonly NothingVoice _voice;
    private readonly StreamWatch _watch = new StreamWatch();
    private string _stream = string.Empty;
    private float _time;
    private float _nextLook;
    private float _helloTime = Mathf.Infinity;
    private float _waveTime = Mathf.NegativeInfinity;
    private int _wave = Waves;
    private int _testCount;
    private bool _isTest;

    public StreamGreeting(NothingVoice voice)
    {
        _voice = voice;
    }

    /// <summary>
    /// As if a stream was running for long enough: the first one, then the others.
    /// </summary>
    public void Test()
    {
        _isTest = true;
        _helloTime = Mathf.Infinity;
        _testCount++;
    }

    /// <summary>
    /// Waits for its time. Call it at each frame.
    /// </summary>
    public void Update(HolePose pose)
    {
        Wave(pose);
        if (!_isTest) Watch();
        if (!float.IsInfinity(_helloTime))
        {
            if (Time.time >= _helloTime && _voice.SayNow(HelloLine, _isTest)) Finish();
            return;
        }

        VoiceMemory memory = _voice.Memory;
        if (!_isTest && (_stream.Length == 0 || _stream == memory.lastStream || _time < Delay)) return;

        bool isFirst = _isTest ? _testCount == 1 : !memory.said.Contains(HelloLine);
        if (isFirst)
        {
            // The game can have stopped between the two lines
            if (memory.said.Contains(SeeLine) && !_isTest || _voice.SayNow(SeeLine, _isTest)) _helloTime = Time.time + HelloDelay;
        }
        else if (SayNext(memory))
        {
            Finish();
        }
    }

    private void Watch()
    {
        if (Time.unscaledTime >= _nextLook)
        {
            _nextLook = Time.unscaledTime + LookPeriod;
            _watch.Look();
        }
        if (_watch.Current != _stream)
        {
            _stream = _watch.Current;
            _time = 0f;
            _helloTime = Mathf.Infinity;
            if (Debug.isDebugBuild) Debug.Log($"[StreamGreeting] {(_stream.Length > 0 ? "OBS streams" : "The stream is over")}");
        }
        if (_stream.Length > 0) _time += Time.deltaTime;
    }

    private bool SayNext(VoiceMemory memory)
    {
        if (_isTest) return _voice.SayNow(_nextLines[(_testCount - 2) % _nextLines.Length], true);

        foreach (string line in _nextLines)
        {
            if (!memory.said.Contains(line)) return _voice.SayNow(line);
        }
        return !NothingVoice.IsSilent && _voice.SayNow(_nextLines[0], true);
    }

    private void Finish()
    {
        _helloTime = Mathf.Infinity;
        _wave = 0;
        if (!_isTest) _voice.Memory.lastStream = _stream;
        _isTest = false;
    }

    /// <summary>
    /// It has no hand: it leans to one side, then to the other.
    /// </summary>
    private void Wave(HolePose pose)
    {
        if (_wave >= Waves || Time.time - _waveTime < WaveDuration) return;

        _waveTime = Time.time;
        pose.Take(1.12f, 0.8f, _wave % 2 == 0 ? WaveTilt : -WaveTilt, WaveDuration * 1.5f);
        _wave++;
    }
}
