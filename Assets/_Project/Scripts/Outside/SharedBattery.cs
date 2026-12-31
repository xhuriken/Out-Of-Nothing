using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Nothing lives on the battery of the player: it gets dimmer when the computer is not plugged in, and a spark goes through it when the power is back.
/// Nothing changes on a computer without a battery.
/// </summary>
public class SharedBattery
{
    private const float LookPeriod = 0.25f;
    private const float FadeTime = 1.2f;
    private const float SparkRest = 8f; // A plug that does not hold is not a storm
    private const float WordPatience = 20f;
    private const float WordDelay = 1f;
    private const float TestLevel = 0.5f;
    private static readonly Vector2 _glow = new Vector2(0.2f, 0.45f); // Empty and full, without a plug

    private readonly NothingVoice _voice;
    private float _nextLook;
    private float _lastSpark = Mathf.NegativeInfinity;
    private float _level = 1f;
    private float _shown = 1f;
    private bool _isKnown;
    private bool _wasUnplugged; // The last thing the computer said
    private bool _isUnplugged; // What Nothing feels: the test changes only this one
    private bool _isWaiting; // Something bigger happened when it changed
    private bool _isTest;
    private string _word;
    private float _wordStart;

    public SharedBattery(NothingVoice voice)
    {
        _voice = voice;
    }

    /// <summary>
    /// Unplugs the computer, or plugs it in again, for Nothing only. The real plug takes over as soon as it moves.
    /// </summary>
    public void Test()
    {
        _isTest = true;
        _level = TestLevel;
        _lastSpark = Mathf.NegativeInfinity;
        Change(!_isUnplugged);
    }

    /// <summary>
    /// Follows the battery. Call it at each frame.
    /// </summary>
    public void Update(BlackHole hole, HolePose pose)
    {
        if (Time.unscaledTime >= _nextLook) Look();
        if (_isWaiting && _voice.IsFree)
        {
            _isWaiting = false;
            if (!_isUnplugged) Spark(hole, pose);
            _word = _isUnplugged ? "power.off" : "power.on";
            _wordStart = Time.time + WordDelay;
        }
        Talk();

        float target = _isUnplugged ? Mathf.Lerp(_glow.x, _glow.y, _level) : 1f;
        if (Mathf.Approximately(_shown, target)) return;

        _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime / FadeTime);
        hole.Glow = _shown;
    }

    private void Look()
    {
        _nextLook = Time.unscaledTime + LookPeriod;
        if (!TryRead(out bool isUnplugged, out float level)) return;

        bool hasChanged = _isKnown && isUnplugged != _wasUnplugged;

        // How the session starts is not an event
        if (!_isKnown && !_isTest) _isUnplugged = isUnplugged;
        _isKnown = true;
        _wasUnplugged = isUnplugged;
        if (hasChanged) _isTest = false;
        if (!_isTest) _level = level;
        if (!hasChanged) return;

        if (Debug.isDebugBuild) Debug.Log($"[SharedBattery] {(isUnplugged ? "Unplugged" : "Plugged in")}, {level:P0}");
        Change(isUnplugged);
    }

    private void Change(bool isUnplugged)
    {
        _isWaiting = _isUnplugged != isUnplugged;
        _isUnplugged = isUnplugged;
    }

    /// <summary>
    /// If it is already talking, it says it just after.
    /// </summary>
    private void Talk()
    {
        if (_word == null || Time.time < _wordStart) return;
        if (_voice.SayNow(_word, _isTest) || Time.time > _wordStart + WordPatience) _word = null;
    }

    private void Spark(BlackHole hole, HolePose pose)
    {
        if (Time.time - _lastSpark < SparkRest) return;

        _lastSpark = Time.time;
        _shown = 1f;
        hole.Glow = 1f;
        hole.Flash();
        pose.Gulp();
        ElectricBursts.Emit(hole.transform.position, hole.GRadius, 1f);
        CameraShake.Shake(0.4f * CameraController.Proximity, 0.35f);
    }

    #region Computer

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const byte NoBattery = 128;
    private const byte Unknown = 255;

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte Plug; // 0 without, 1 with
        public byte Battery;
        public byte Percent;
        public byte Saver;
        public int Seconds;
        public int FullSeconds;
    }

    /// <summary>
    /// Asks Windows, which knows about the plug at once. Unity only tells how the battery feels.
    /// </summary>
    /// <returns>False without a battery.</returns>
    private static bool TryRead(out bool isUnplugged, out float level)
    {
        isUnplugged = false;
        level = 1f;
        if (!GetSystemPowerStatus(out PowerStatus status) || status.Plug > 1 || status.Battery == Unknown || (status.Battery & NoBattery) != 0) return false;

        isUnplugged = status.Plug == 0;
        level = status.Percent == Unknown ? TestLevel : status.Percent / 100f;
        return true;
    }

    [DllImport("kernel32")] private static extern bool GetSystemPowerStatus(out PowerStatus status);
#else
    private static bool TryRead(out bool isUnplugged, out float level)
    {
        isUnplugged = SystemInfo.batteryStatus == BatteryStatus.Discharging;
        level = SystemInfo.batteryLevel < 0f ? TestLevel : SystemInfo.batteryLevel;
        return SystemInfo.batteryStatus != BatteryStatus.Unknown;
    }
#endif

    #endregion
}
