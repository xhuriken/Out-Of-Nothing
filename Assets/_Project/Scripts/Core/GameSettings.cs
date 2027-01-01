using System;
using System.Collections.Generic;
using UnityEngine;

public enum SettingId { Music, Sfx, ScreenMode, Resolution, FrameRate, Brightness, Glow, ScreenShake, ZoomSpeed, CursorSize, Autosave, KeyboardLights, Controls, Language }

/// <summary>
/// The settings of the player, kept from one game to the next. What needs a value reads it here, at the moment it uses it.
/// A setting is either a free value between two limits, with its default in the middle, or one option of a list.
/// </summary>
public static class GameSettings
{
    /// <summary>
    /// One choice of a setting, as the player reads it.
    /// </summary>
    public readonly struct Option
    {
        public readonly string Label;
        public readonly float Value;

        public Option(string label, float value)
        {
            Label = label;
            Value = value;
        }
    }

    private class Setting
    {
        public float Default = 1f;
        public float Min;
        public float Max = 2f;
        public Option[] Options;
        public float? Value;
    }

    // Frame rates that are not a number of images per second
    private const float ScreenRate = 0f;
    private const float NoLimit = -1f;

    /// <summary>
    /// The language of the game files. See Words.
    /// </summary>
    public const float English = 0f;
    public const float French = 1f;

    /// <summary>
    /// The left button takes, and the right one moves the view.
    /// </summary>
    public const float NewControls = 1f;

    /// <summary>
    /// The first controls of the game: the left button only clicks, and the right one takes.
    /// </summary>
    public const float ClassicControls = 0f;

    private const string KeyPrefix = "Settings.";

    private static readonly Dictionary<SettingId, Setting> _settings = new Dictionary<SettingId, Setting>
    {
        // A free value multiplies: 0 cuts, 1 changes nothing and 2 doubles. No sound in the game yet, so these two only keep their value
        [SettingId.Music] = new Setting(),
        [SettingId.Sfx] = new Setting(),

        [SettingId.ScreenMode] = new Setting
        {
            Options = new[]
            {
                new Option("Borderless", (float)FullScreenMode.FullScreenWindow),
                new Option("Fullscreen", (float)FullScreenMode.ExclusiveFullScreen),
                new Option("Window", (float)FullScreenMode.Windowed)
            }
        },
        [SettingId.Resolution] = new Setting(),
        [SettingId.FrameRate] = new Setting
        {
            Default = ScreenRate,
            Options = new[]
            {
                new Option("VSync", ScreenRate), new Option("30", 30f), new Option("60", 60f), new Option("120", 120f),
                new Option("144", 144f), new Option("240", 240f), new Option("No limit", NoLimit)
            }
        },
        [SettingId.Brightness] = new Setting(),
        [SettingId.Glow] = new Setting(),

        [SettingId.ScreenShake] = new Setting(),
        [SettingId.ZoomSpeed] = new Setting { Min = 0.25f, Max = 1.75f },
        [SettingId.CursorSize] = new Setting { Min = 0.5f, Max = 1.5f },
        [SettingId.Autosave] = new Setting
        {
            Default = 2f,
            Options = new[] { new Option("Off", 0f), new Option("1 min", 1f), new Option("2 min", 2f), new Option("5 min", 5f), new Option("10 min", 10f) }
        },
        [SettingId.KeyboardLights] = new Setting { Options = new[] { new Option("Off", 0f), new Option("On", 1f) } },
        [SettingId.Language] = new Setting
        {
            Default = Application.systemLanguage == SystemLanguage.French ? French : English,
            Options = new[] { new Option("English", English), new Option("Français", French) }
        },
        [SettingId.Controls] = new Setting { Options = new[] { new Option("New", NewControls), new Option("Classic", ClassicControls) } }
    };

    private static List<Vector2Int> _resolutions;

    /// <summary>
    /// Raised after a setting has changed, with its new value.
    /// </summary>
    public static event Action<SettingId, float> Changed;

    public static float GetMin(SettingId id) => _settings[id].Min;

    public static float GetMax(SettingId id) => _settings[id].Max;

    /// <summary>
    /// Gets the options of a setting, null for a free value.
    /// </summary>
    public static Option[] GetOptions(SettingId id)
    {
        if (id == SettingId.Resolution) _settings[id].Options ??= FindResolutions();
        return _settings[id].Options;
    }

    public static float Get(SettingId id)
    {
        // Unity already keeps these two, and the player can change them with the window
        if (id == SettingId.ScreenMode) return (float)Screen.fullScreenMode;
        if (id == SettingId.Resolution) return GetResolutionIndex();

        Setting setting = _settings[id];
        setting.Value ??= PlayerPrefs.GetFloat(KeyPrefix + id, setting.Default);
        return setting.Value.Value;
    }

    public static void Set(SettingId id, float value)
    {
        switch (id)
        {
            case SettingId.ScreenMode:
                Screen.fullScreenMode = (FullScreenMode)value;
                break;

            case SettingId.Resolution:
                Vector2Int size = _resolutions[(int)value];
                Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
                break;

            default:
                Setting setting = _settings[id];
                if (setting.Options == null) value = Mathf.Clamp(value, setting.Min, setting.Max);
                setting.Value = value;
                PlayerPrefs.SetFloat(KeyPrefix + id, value);
                if (id == SettingId.FrameRate) ApplyFrameRate();
                break;
        }
        Changed?.Invoke(id, value);
    }

    /// <summary>
    /// Uses a value until the game closes, without keeping it. For the tests.
    /// </summary>
    public static void Try(SettingId id, float value) => _settings[id].Value = value;

    /// <summary>
    /// Puts back every setting as in a new game, on the whole screen. Only the language stays.
    /// </summary>
    public static void ResetAll()
    {
        foreach (SettingId id in Enum.GetValues(typeof(SettingId)))
        {
            if (id is not (SettingId.ScreenMode or SettingId.Resolution or SettingId.Language)) Set(id, _settings[id].Default);
        }

        // Both at once: a mode only changes at the end of the frame
        int largest = GetOptions(SettingId.Resolution).Length - 1;
        Screen.SetResolution(_resolutions[largest].x, _resolutions[largest].y, FullScreenMode.FullScreenWindow);
        Changed?.Invoke(SettingId.ScreenMode, (float)FullScreenMode.FullScreenWindow);
        Changed?.Invoke(SettingId.Resolution, largest);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyFrameRate()
    {
        float rate = Get(SettingId.FrameRate);
        QualitySettings.vSyncCount = rate == ScreenRate ? 1 : 0;
        Application.targetFrameRate = rate > 0f ? (int)rate : -1;
    }

    /// <summary>
    /// Lists the sizes the screen can show, without their refresh rates.
    /// </summary>
    private static Option[] FindResolutions()
    {
        _resolutions = new List<Vector2Int>();
        foreach (Resolution resolution in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(resolution.width, resolution.height);
            if (!_resolutions.Contains(size)) _resolutions.Add(size);
        }
        if (_resolutions.Count == 0) _resolutions.Add(new Vector2Int(Screen.width, Screen.height));

        return Array.ConvertAll(_resolutions.ToArray(), size => new Option($"{size.x} x {size.y}", _resolutions.IndexOf(size)));
    }

    /// <summary>
    /// Finds the listed size that is the closest to the current one: a window can have any size.
    /// </summary>
    private static float GetResolutionIndex()
    {
        GetOptions(SettingId.Resolution);
        Vector2Int current = new Vector2Int(Screen.width, Screen.height);
        int closest = 0;
        for (int i = 1; i < _resolutions.Count; i++)
        {
            if ((_resolutions[i] - current).sqrMagnitude < (_resolutions[closest] - current).sqrMagnitude) closest = i;
        }
        return closest;
    }
}
