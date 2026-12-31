using System.Collections;
using UnityEngine;

/// <summary>
/// The story where Nothing finds the lights of the keyboard, and what it does with them afterwards.
/// Without a keyboard that works, none of this exists: it says nothing, and the settings show nothing.
/// </summary>
public class KeyboardStory
{
    public const string Id = "light";

    private const float EarlySearch = 3000f; // Seconds of play
    private const float SearchPeriod = 300f;
    private const float HoldTime = 65f;
    private const float RetryTime = 300f;

    private const float RestHeart = 32f;
    private const float StoryHeart = 10f;
    private const float SunDuration = 9f;
    private const float FeastDuration = 25f;
    private const float FeastRest = 900f;

    private readonly NothingVoice _voice;
    private readonly NothingSenses _senses;
    private float _nextSearch = 20f;
    private bool _wasSunny;

    /// <summary>
    /// Creates the story of a voice.
    /// </summary>
    public KeyboardStory(NothingVoice voice, NothingSenses senses)
    {
        _voice = voice;
        _senses = senses;
    }

    /// <summary>
    /// Whether it can start: the keyboard is there, and there is enough to eat for a show.
    /// </summary>
    public bool CanBegin => _voice.Memory.playTime > EarlySearch + 600f && KeyboardLights.Get().IsFound && _senses.IsWellFed;

    /// <summary>
    /// Whether it still can take the lights.
    /// </summary>
    public bool CanTake => KeyboardLights.Get().IsFound;

    /// <summary>
    /// Whether it had them for long enough. False if it lost them: then it says nothing.
    /// </summary>
    public bool CanEnd(StoryMemory told) => KeyboardLights.Get().IsTaken && _voice.Memory.playTime - told.time >= HoldTime;

    /// <summary>
    /// Takes the lights: they go off one by one, and wait for food.
    /// </summary>
    public void Take() => KeyboardLights.Get().Play(KeyboardAct.Meal, sleeps: true);

    /// <summary>
    /// Gives them back.
    /// </summary>
    public void GiveBack() => KeyboardLights.Get().GiveBack();

    /// <summary>
    /// Shows its heart, once it knows how to. For the end of a story, or when it rests.
    /// </summary>
    public void Beat(bool isResting)
    {
        if (NothingVoice.HasTold(Id) && !KeyboardLights.Get().IsTaken) KeyboardLights.Get().Play(KeyboardAct.Heart, isResting ? RestHeart : StoryHeart);
    }

    /// <summary>
    /// Looks for a keyboard before the story needs it, and plays with the big moments after it. Call it at each look.
    /// </summary>
    public void Look()
    {
        if (!KeyboardLights.IsAllowed || _voice.Memory.playTime < EarlySearch) return;

        KeyboardLights lights = KeyboardLights.Get();
        StoryMemory told = _voice.Memory.FindStory(Id);
        if (!lights.IsFound)
        {
            if (Time.timeSinceLevelLoad < _nextSearch) return;

            _nextSearch = Time.timeSinceLevelLoad + SearchPeriod;
            lights.Search();
            return;
        }

        // The player left in the middle: it takes them again another time
        if (told is { step: 2 } && !lights.IsTaken && _voice.Memory.playTime - told.time > RetryTime)
        {
            told.step = 1;
            told.time = _voice.Memory.playTime;
        }
        if (told is { isOver: true }) PlayWithMoments(lights);
    }

    private void PlayWithMoments(KeyboardLights lights)
    {
        bool isSunny = _senses.SunTime > 0f;
        bool isNewSun = isSunny && !_wasSunny && _senses.SessionTime > 10f;
        _wasSunny = isSunny;
        if (lights.IsTaken) return;

        if (SaveManager.IsNightmare) lights.Play(KeyboardAct.Eye);
        else if (isNewSun) lights.Play(KeyboardAct.Sun, SunDuration);
        else if (_senses.HasFeasted && Time.unscaledTime - lights.LastTime > FeastRest) lights.Play(KeyboardAct.Meal, FeastDuration);
    }

    #region Test

    /// <summary>
    /// Plays everything in less than a minute, with food made for it. For the developers: without a keyboard, only the preview on the screen shows it.
    /// </summary>
    public IEnumerator Test()
    {
        KeyboardLights lights = KeyboardLights.Get();
        KeyboardPreview preview = lights.gameObject.AddComponent<KeyboardPreview>();
        try
        {
            lights.Search();
            for (float end = Time.unscaledTime + 8f; lights.IsSearching && Time.unscaledTime < end;) yield return null;

            preview.Title = lights.IsFound ? $"{lights.LinkName} ({lights.Layout?.Lamps.Length ?? 0})" : "No keyboard found: Nothing would never talk about it";
            Debug.Log($"[KeyboardLights] Test: {preview.Title}\nComputer: {SystemInfo.deviceModel}. Devices: {DescribeDevices()}");
            MonologueManager.Instance.TriggerMonologueDirect("What is that light, under your hands?", 3f);
            yield return new WaitForSecondsRealtime(5f);

            MonologueManager.Instance.TriggerMonologueDirect("Mine now.", 3f);
            lights.Play(KeyboardAct.Meal, 200f, true, true);
            preview.Title = lights.IsFound ? $"{lights.LinkName}, {lights.Layout.Lamps.Length} lights" : preview.Title;
            yield return new WaitForSecondsRealtime(4f);

            yield return Feed(lights, 6f, 0.7f, 1d);
            yield return Feed(lights, 7f, 0.045f, 1d);
            yield return new WaitForSecondsRealtime(1.5f);

            foreach (KeyboardAct act in new[] { KeyboardAct.Heart, KeyboardAct.Sun, KeyboardAct.Eye })
            {
                lights.Play(act, 100f, false, true);
                yield return new WaitForSecondsRealtime(7f);
            }

            MonologueManager.Instance.TriggerMonologueDirect("You can have it back.", 3f);
            lights.GiveBack();
            while (lights.IsTaken) yield return null;
            yield return new WaitForSecondsRealtime(1f);
        }
        finally
        {
            StopTest();
        }
    }

    /// <summary>
    /// Ends the test: the lights go back, and the preview leaves.
    /// </summary>
    public static void StopTest()
    {
        KeyboardLights lights = KeyboardLights.Get();
        lights.GiveBack();
        if (lights.TryGetComponent(out KeyboardPreview preview)) Object.Destroy(preview);
    }

    /// <summary>
    /// The maker and the model of each device, to know why a keyboard was not found.
    /// </summary>
    private static string DescribeDevices()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string text = string.Empty;
        foreach (var (maker, model) in InputDevices.Find()) text += $"{maker:X4}:{model:X4} ";
        return text;
#else
        return "Windows only";
#endif
    }

    private static IEnumerator Feed(KeyboardLights lights, float duration, float pause, double points)
    {
        Color[] colors = { Color.red, new Color(0f, 0.47f, 1f), new Color(0.12f, 0.9f, 0.3f), new Color(1f, 0.55f, 0.05f), new Color(0.62f, 0.2f, 1f), new Color(1f, 1f, 0f) };
        float next = 0f;
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            for (; next <= time; next += pause) lights.Eat(colors[Random.Range(0, colors.Length)], points);
            yield return null;
        }
    }

    #endregion
}
