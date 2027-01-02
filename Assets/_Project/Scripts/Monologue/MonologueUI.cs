using System.Collections.Generic;
using Febucci.UI;
using UnityEngine;

/// <summary>
/// The lines of Nothing, at the bottom of the screen. There is only one at a time: the next one waits until it left, then a moment more. Nothing speaks slowly.
/// Only a short word can come with a line, when the player needs an answer at once.
/// </summary>
public class MonologueUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject monologuePanel;
    [Tooltip("The text of the panel. Each line is a copy of it.")]
    [SerializeField] private TypewriterByCharacter typewriter;

    [Header("Mysterious Styling")]
    [SerializeField] private bool applyMysteriousTags = true;

    // The letters come up from under the line
    private const string Birth = "{fade d=0.5}{offset a=-2 d=2.5}";

    // The stack: the newest line is at the bottom
    private const int MaxLines = 2;
    private const float LineGap = 6f;
    private const float OldSize = 0.72f;
    private static readonly float[] _lights = { 1f, 0.5f };

    // Time to read a line once it is written, whatever its own time says
    private const float ReadingTime = 0.9f;
    private const float ReadingTimePerLetter = 0.03f;

    // Between two lines
    private const float Breath = 1.2f;

    // Only the last ones still make sense
    private const int MaxWaiting = 2;

    // Nothing says nothing during the nightmare and the heritage
    private const float SilenceDuration = 0.35f;

    /// <summary>
    /// A line that waits until the one before left.
    /// </summary>
    private struct Waiting
    {
        public string Text;
        public float Time;
        public object Topic;
    }

    /// <summary>
    /// A line on the screen.
    /// </summary>
    private class Line
    {
        public VoiceText Text;
        public float Time;
        public float Read; // Shortest time for the player to read it
        public float Typed; // Time since its last letter
        public object Topic;
        public bool IsWord;
    }

    private CanvasGroup _panel;
    private ThingLine _thingLine;
    private float _empty = Mathf.Infinity; // Seconds since the last line left
    private readonly List<Waiting> _waiting = new List<Waiting>();
    private readonly List<Line> _lines = new List<Line>(); // From the oldest to the newest

    /// <summary>
    /// Whether a line is being written, or waits to be.
    /// </summary>
    public bool IsSpeaking => _thingLine != null && _thingLine.IsTyping || _waiting.Count > 0 || _lines.Exists(line => !line.IsWord && line.Text.IsTyping);

    /// <summary>
    /// Whether the player can see a line, or is about to.
    /// </summary>
    public bool IsShowing => _waiting.Count > 0 || _thingLine != null && _thingLine.IsShown || _lines.Exists(line => !line.IsWord);

    private void Awake()
    {
        if (typewriter == null) return;

        typewriter.gameObject.SetActive(false);
        _thingLine = new ThingLine(typewriter, (RectTransform)monologuePanel.transform);
    }

    /// <summary>
    /// Writes a line once the one before left.
    /// </summary>
    /// <param name="exposureTime">Seconds on the screen once it is written. A long line stays longer.</param>
    /// <param name="topic">What the line is about. See Forget.</param>
    public void ShowLine(string text, float exposureTime, object topic = null)
    {
        if (typewriter == null)
        {
            Debug.LogWarning("MonologueUI: the text of the panel is missing!");
            return;
        }

        if (_waiting.Count == MaxWaiting) _waiting.RemoveAt(0);
        _waiting.Add(new Waiting { Text = text, Time = Mathf.Max(exposureTime, GetReadingTime(text)), Topic = topic });
    }

    /// <summary>
    /// Writes a small line next to a thing of the zone. See ThingLine.
    /// </summary>
    /// <returns>False if the player cannot see the thing: the line needs another place.</returns>
    public bool ShowOn(Component thing, string text, float exposureTime, object topic = null)
    {
        if (_thingLine == null || SaveManager.IsNightmare || HeritageSequence.IsRunning) return false;

        return _thingLine.Write(thing, AddMysteriousTags(text), Mathf.Max(exposureTime, GetReadingTime(text)), topic);
    }

    private static float GetReadingTime(string text) => ReadingTime + ReadingTimePerLetter * text.Length;

    /// <summary>
    /// Says a short word at once, without typing it. It takes the place of the word before, and cuts no line.
    /// </summary>
    /// <param name="exposureTime">Time before the word leaves, if no other one comes.</param>
    public void Say(string text, float exposureTime, object topic = null)
    {
        if (typewriter == null || SaveManager.IsNightmare || HeritageSequence.IsRunning) return;

        foreach (Line line in _lines.FindAll(line => line.IsWord)) Remove(line);
        Push(text, exposureTime, topic, true);
    }

    /// <summary>
    /// Drops every line about something that is over: those that wait are never written, those on the screen leave.
    /// </summary>
    public void Forget(object topic)
    {
        _waiting.RemoveAll(line => line.Topic == topic);
        _thingLine?.Forget(topic);
        foreach (Line line in _lines.FindAll(line => line.Topic == topic)) Remove(line);
    }

    private void Push(string text, float time, object topic, bool isWord)
    {
        VoiceText voice = VoiceText.Take(typewriter, monologuePanel.transform);
        voice.Write(AddMysteriousTags(text), Vector2.zero, 1f, 1f, !isWord);
        _lines.Add(new Line { Text = voice, Time = time, Read = GetReadingTime(text), Topic = topic, IsWord = isWord });
        if (_lines.Count > MaxLines) Remove(_lines[0]);
    }

    private void Remove(Line line)
    {
        line.Text.Leave();
        _lines.Remove(line);
    }

    /// <summary>
    /// Fades the whole panel out, with what Nothing wants, as long as the nightmare or the heritage lasts. New lines wait for its end.
    /// </summary>
    private bool KeepSilence()
    {
        if (monologuePanel == null) return false;

        bool isSilent = SaveManager.IsNightmare || HeritageSequence.IsRunning;
        if (_panel == null)
        {
            if (!isSilent) return false;
            if (!monologuePanel.TryGetComponent(out _panel)) _panel = monologuePanel.AddComponent<CanvasGroup>();
        }

        _panel.alpha = Mathf.MoveTowards(_panel.alpha, isSilent ? 0f : 1f, Time.unscaledDeltaTime / SilenceDuration);
        if (!isSilent) return false;

        _thingLine?.Leave();
        while (_panel.alpha == 0f && _lines.Count > 0) Remove(_lines[0]);
        return true;
    }

    private void Update()
    {
        if (KeepSilence()) return;

        _thingLine?.Follow();

        bool isEmpty = !_lines.Exists(line => !line.IsWord) && (_thingLine == null || !_thingLine.IsTyping);
        _empty = isEmpty ? _empty + Time.deltaTime : 0f;
        if (_waiting.Count > 0 && _empty > Breath)
        {
            Waiting next = _waiting[0];
            _waiting.RemoveAt(0);
            Push(next.Text, next.Time, next.Topic, false);
        }

        // From the newest to the oldest, one above the other
        float height = 0f;
        for (int i = _lines.Count - 1; i >= 0; i--)
        {
            Line line = _lines[i];
            if (!line.Text.IsTyping) line.Typed += Time.deltaTime;

            // It makes room for the next one as soon as the player has read it
            if (line.Typed > (_waiting.Count > 0 ? line.Read : line.Time))
            {
                Remove(line);
                continue;
            }

            int place = _lines.Count - 1 - i;
            float size = place == 0 ? 1f : OldSize;
            line.Text.Size = size;
            line.Text.Light = line.Text.IsTyping ? 1f : _lights[place];
            line.Text.Place = new Vector2(0f, height);
            height += line.Text.Extent.y * (place == 0 ? 0.5f + OldSize * 0.5f : OldSize) + LineGap;
        }
    }

    /// <summary>
    /// Gives a text the voice of Nothing, unless it already has its own effects.
    /// </summary>
    private string AddMysteriousTags(string text)
    {
        if (!applyMysteriousTags) return text;

        // Only wrap if it doesn't already contain formatting tags for movement/effects
        bool hasEffects = text.Contains("<wiggle") || text.Contains("<glitch") || text.Contains("<shake") || text.Contains("<wave") || text.Contains("<bounce") || text.Contains("<rain");
        return hasEffects ? text : $"{Birth}<wiggle a=0.08 b=12><i>{VoiceEffects.Paint(text)}</i></wiggle>";
    }
}
