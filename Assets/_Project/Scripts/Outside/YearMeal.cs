using System;
using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// The last night of the year. Just before midnight, small rings write the year over Nothing. At midnight it eats them, one number after the other.
/// It happens once a year, if the player is there.
/// </summary>
public class YearMeal
{
    private const double Early = 30d; // Seconds before midnight
    private const double Late = 120d; // It can still eat it a bit after
    private const float TestTime = 14f;
    private const float ShortTime = 6f;

    // The numbers are 3 rings wide and 5 rings high. The view gives their size
    private const int Columns = 3;
    private const int Rows = 5;
    private const float StepInView = 0.05f;
    private const float Gap = 1.4f; // Between the hole and the year, in steps
    private const float RingRadius = 0.34f;
    private const float RingThickness = 0.1f;

    private const float ComeDuration = 2.2f;
    private const float ComeStagger = 0.05f;
    private const float LookDelay = 3f;
    private const float FallDuration = 0.85f;
    private const float FallStagger = 0.035f;
    private const float NumberInterval = 1.15f;
    private const float SpiralTurns = 0.6f;
    private const float WordDelay = 1.4f;
    private const float WordPatience = 12f;
    private const int LastBeats = 10;
    private const string SortingLayerName = "SomeParts";
    private const int SortingOrder = 71;

    private static readonly string[] _numbers =
    {
        "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
        "111100111001111", "111100111101111", "111001010010010", "111101111101111", "111101111001111"
    };

    private struct Ring
    {
        public Disc Disc;
        public int Number;
        public int Order; // In its number
        public Vector2 Start;
        public Vector2 Place; // From the hole
        public float Delay;
    }

    private readonly NothingVoice _voice;
    private readonly List<Ring> _rings = new List<Ring>();
    private DateTime _midnight;
    private float _startTime;
    private float _fallTime;
    private float _step;
    private int _eatenYear;
    private int _eatenNumbers;
    private int _numberCount;
    private int _beat;
    private bool _isTest;
    private bool _hasCalled;
    private bool _isRunning;

    public YearMeal(NothingVoice voice)
    {
        _voice = voice;
    }

    /// <summary>
    /// Finds the year that ends now.
    /// </summary>
    /// <param name="midnight">When it ends, or ended.</param>
    /// <returns>0 far from midnight.</returns>
    public static int FindEndingYear(DateTime now, out DateTime midnight)
    {
        DateTime next = new DateTime(now.Year + 1, 1, 1);
        DateTime last = new DateTime(now.Year, 1, 1);
        bool isLate = (now - last).TotalSeconds <= Late;
        midnight = isLate ? last : next;
        return isLate || (next - now).TotalSeconds <= Early ? midnight.Year - 1 : 0;
    }

    /// <summary>
    /// Plays the night now, in a few seconds. The memory does not change.
    /// </summary>
    public void Test(BlackHole hole)
    {
        Clear();
        Begin(hole, DateTime.Now.Year, DateTime.Now.AddSeconds(TestTime), true);
    }

    /// <summary>
    /// Takes the rings away.
    /// </summary>
    public void Clear()
    {
        foreach (Ring ring in _rings)
        {
            if (ring.Disc != null) UnityEngine.Object.Destroy(ring.Disc.gameObject);
        }
        _rings.Clear();
        _isRunning = false;
    }

    /// <summary>
    /// Waits for the night, then plays it. Call it at each frame.
    /// </summary>
    public void Update(BlackHole hole, HolePose pose)
    {
        DateTime now = DateTime.Now;
        if (!_isRunning)
        {
            int year = FindEndingYear(now, out DateTime midnight);
            if (year == 0 || _voice.Memory.yearEaten >= year || !_voice.IsFree) return;

            // Who comes at the last second still sees the year
            DateTime soonest = now.AddSeconds(ShortTime);
            Begin(hole, year, midnight > soonest ? midnight : soonest, false);
        }

        float age = Time.time - _startTime;
        if (!_hasCalled && age >= LookDelay)
        {
            _hasCalled = true;
            _voice.SayNow("year.look", _isTest);
        }

        // The game sleeps behind another window: the fall starts when the player is back
        if (float.IsInfinity(_fallTime) && now >= _midnight) _fallTime = Time.time;
        if (float.IsInfinity(_fallTime)) Beat(pose, (_midnight - now).TotalSeconds);

        for (int i = _rings.Count - 1; i >= 0; i--) Move(i, hole, age);
        float fall = Time.time - _fallTime;
        while (_eatenNumbers < _numberCount && fall >= _eatenNumbers * NumberInterval + FallDuration)
        {
            _eatenNumbers++;
            hole.Flash();
            pose.Gulp();
            if (!_isTest) _voice.Memory.yearEaten = _eatenYear;
        }

        float end = (_numberCount - 1) * NumberInterval + FallDuration + Rows * Columns * FallStagger + WordDelay;
        if (fall < end) return;
        if (!_voice.SayNow("year.eaten", _isTest) && fall < end + WordPatience) return;

        // The line of the first of January says the same thing
        if (!_isTest) _voice.Skip("day.new");
        Clear();
    }

    private void Begin(BlackHole hole, int year, DateTime midnight, bool isTest)
    {
        _isRunning = true;
        _isTest = isTest;
        _midnight = midnight;
        _eatenYear = year;
        _startTime = Time.time;
        _fallTime = Mathf.Infinity;
        _eatenNumbers = 0;
        _hasCalled = false;
        _beat = LastBeats + 1;

        float view = CameraController.Instance != null ? CameraController.Instance.CurrentOrthoSize : 10f;
        _step = view * StepInView;
        string text = year.ToString();
        _numberCount = text.Length;
        float width = text.Length * (Columns + 1) - 2;
        int layer = SortingLayer.NameToID(SortingLayerName);
        for (int number = 0; number < text.Length; number++)
        {
            string shape = _numbers[text[number] - '0'];
            int order = 0;
            for (int dot = 0; dot < shape.Length; dot++)
            {
                if (shape[dot] == '0') continue;

                float x = number * (Columns + 1) + dot % Columns - width * 0.5f;
                float y = Rows - 1 - dot / Columns;
                Vector2 place = new Vector2(x * _step, hole.GRadius + (Gap + y) * _step);
                Disc disc = new GameObject("Year").AddComponent<Disc>();
                disc.Type = DiscType.Ring;
                disc.Radius = _step * RingRadius;
                disc.Thickness = _step * RingThickness;
                disc.Color = Color.clear;
                disc.SortingLayerID = layer;
                disc.SortingOrder = SortingOrder;
                _rings.Add(new Ring
                {
                    Disc = disc,
                    Number = number,
                    Order = order++,
                    Place = place,
                    Start = place.normalized * (view * 2.4f) + UnityEngine.Random.insideUnitCircle * view,
                    Delay = _rings.Count * ComeStagger * Mathf.Min(1f, (float)(midnight - DateTime.Now).TotalSeconds / TestTime)
                });
            }
        }
    }

    /// <summary>
    /// Its heart counts the last seconds.
    /// </summary>
    private void Beat(HolePose pose, double left)
    {
        int beat = Mathf.CeilToInt((float)left);
        if (beat >= _beat || beat > LastBeats) return;

        _beat = beat;
        pose.Gulp();
    }

    private void Move(int index, BlackHole hole, float age)
    {
        Ring ring = _rings[index];
        if (ring.Disc == null)
        {
            _rings.RemoveAt(index);
            return;
        }

        float come = Mathf.Clamp01((age - ring.Delay) / ComeDuration);
        come = 1f - Mathf.Pow(1f - come, 3f);
        Vector2 offset = Vector2.LerpUnclamped(ring.Start, ring.Place, come);
        offset.y += Mathf.Sin(Time.time * 1.6f + ring.Place.x * 0.8f / _step) * _step * 0.12f * come;

        float fall = Mathf.Clamp01((Time.time - _fallTime - ring.Number * NumberInterval - ring.Order * FallStagger) / FallDuration);
        fall *= fall;
        offset = Quaternion.Euler(0f, 0f, fall * SpiralTurns * 360f) * offset * (1f - fall);
        if (fall >= 1f)
        {
            UnityEngine.Object.Destroy(ring.Disc.gameObject);
            _rings.RemoveAt(index);
            return;
        }

        ring.Disc.transform.position = (Vector2)hole.transform.position + offset;
        ring.Disc.Radius = _step * RingRadius * (1f - 0.6f * fall);
        ring.Disc.Color = new Color(1f, 1f, 1f, come);
    }
}
