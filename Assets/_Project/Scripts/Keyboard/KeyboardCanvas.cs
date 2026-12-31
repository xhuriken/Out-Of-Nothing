using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What Nothing shows on a keyboard.
/// </summary>
public enum KeyboardAct
{
    /// <summary>Everything is off.</summary>
    Dark,

    /// <summary>Each ball it eats lights a key.</summary>
    Meal,

    /// <summary>A slow heart.</summary>
    Heart,

    /// <summary>The light of a Sun.</summary>
    Sun,

    /// <summary>The eye of the nightmare. It follows the mouse.</summary>
    Eye
}

/// <summary>
/// Draws on the lights of a keyboard. It knows nothing about the keyboard itself: see KeyboardLink.
/// Safe for the eyes: only single keys can blink fast. What covers the whole keyboard fades in and out, or crosses it as a thin wave less than two times per second.
/// </summary>
public class KeyboardCanvas
{
    private const float SleepDuration = 2.6f;
    private const float WakeDuration = 1.8f;
    private const float FadeSpeed = 1.4f; // From an act to another, per second
    private const float KeyEdge = 10f;
    private const float RestLight = 0.4f;

    // A meal
    private const float MealDuration = 0.75f;
    private const float MealPause = 0.03f; // At most 33 per second, each one on its own key
    private const float HeatPerMeal = 0.1f;
    private const float HeatLoss = 0.7f;
    private const int MostKeys = 3; // More, for a ball in a long series
    private const int MostMeals = 90;
    private const float LampReach = 0.55f; // Full light up to here, in keys, then it fades
    private const float LampFade = 0.45f;

    private const float WavePause = 0.65f;
    private const float WaveSpeed = 16f;
    private const float WaveWidth = 1.5f;
    private const float WaveLight = 0.8f;
    private const float WaveReach = 16f;

    private const float HeartRate = 0.85f;
    private const float EyeWidth = 8.2f;
    private const float EyeHeight = 2.5f;

    private static readonly Vector2 _center = new Vector2(10.5f, 2.5f);
    private static readonly Color _red = new Color(1f, 0.03f, 0.05f);
    private static readonly Color _blood = new Color(0.9f, 0f, 0.06f);
    private static readonly Color _gold = new Color(1f, 0.62f, 0.12f);
    private static readonly Color _rest = new Color(0.75f, 0.7f, 1f);

    private struct Meal
    {
        public Vector2 Place;
        public Color Color;
        public float Time;
    }

    private struct Wave
    {
        public Color Color;
        public float Time;
    }

    private readonly KeyboardLayout _layout;
    private readonly System.Random _random;
    private readonly float[] _order; // When each light goes off, from 0 to 1
    private readonly float[] _weights = new float[5];
    private readonly List<Meal> _meals = new List<Meal>();
    private readonly List<Wave> _waves = new List<Wave>();
    private KeyboardAct _act;
    private float _time;
    private float _nextMeal;
    private float _nextWave;
    private float _heat;
    private float _cover; // Part of the keyboard that has its resting light
    private float _coverTarget;

    /// <summary>
    /// Creates a dark canvas for a keyboard.
    /// </summary>
    public KeyboardCanvas(KeyboardLayout layout, int seed)
    {
        _layout = layout;
        _random = new System.Random(seed);
        _order = new float[layout.Lamps.Length];
        for (int i = 0; i < _order.Length; i++) _order[i] = (float)_random.NextDouble();
    }

    /// <summary>
    /// Where the eye looks, from -1 on the left to 1 on the right.
    /// </summary>
    public float Gaze { get; set; }

    /// <summary>
    /// True once every light is back.
    /// </summary>
    public bool IsAwake => _coverTarget == 1f && _cover == 1f;

    /// <summary>
    /// Goes to another act, with a fade.
    /// </summary>
    public void Begin(KeyboardAct act)
    {
        _act = act;
        _coverTarget = 0f;
    }

    /// <summary>
    /// Starts with all the lights on. They go off one by one.
    /// </summary>
    public void Sleep()
    {
        _cover = 1f;
        _coverTarget = 0f;
    }

    /// <summary>
    /// The lights come back one by one, before the player gets them back.
    /// </summary>
    public void Wake()
    {
        _act = KeyboardAct.Dark;
        _coverTarget = 1f;
    }

    /// <summary>
    /// Lights a key at random. In a long series, a ball lights more than one.
    /// </summary>
    public void Eat(Color color)
    {
        _heat = Mathf.Min(1f, _heat + HeatPerMeal);
        if (_time < _nextMeal) return;

        _nextMeal = _time + MealPause;
        int count = 1 + Mathf.FloorToInt(_heat * (MostKeys - 0.01f));
        for (int i = 0; i < count && _meals.Count < MostMeals; i++)
        {
            _meals.Add(new Meal { Place = _layout.Keys[_random.Next(_layout.Keys.Length)], Color = color, Time = _time });
        }
    }

    /// <summary>
    /// A thin wave leaves the middle: it ate a lot at once.
    /// </summary>
    public void Feast(Color color)
    {
        if (_time < _nextWave) return;

        _nextWave = _time + WavePause;
        _waves.Add(new Wave { Color = color, Time = _time });
    }

    /// <summary>
    /// Goes on by some time.
    /// </summary>
    public void Step(float deltaTime)
    {
        _time += deltaTime;
        _heat = Mathf.Max(0f, _heat - HeatLoss * deltaTime);
        _cover = Mathf.MoveTowards(_cover, _coverTarget, deltaTime / (_coverTarget > 0f ? WakeDuration : SleepDuration));
        for (int i = 0; i < _weights.Length; i++) _weights[i] = Mathf.MoveTowards(_weights[i], i == (int)_act ? 1f : 0f, FadeSpeed * deltaTime);
        _meals.RemoveAll(meal => _time - meal.Time > MealDuration);
        _waves.RemoveAll(wave => (_time - wave.Time) * WaveSpeed > WaveReach);
    }

    /// <summary>
    /// Writes the color of each light.
    /// </summary>
    public void Draw(Color32[] colors)
    {
        for (int i = 0; i < colors.Length; i++)
        {
            Vector2 place = _layout.Lamps[i];
            Color color = _rest * (RestLight * Mathf.Clamp01((_cover * (1f + 1f / KeyEdge) - _order[i]) * KeyEdge));
            if (_weights[(int)KeyboardAct.Meal] > 0f) color += GetMeals(place) * _weights[(int)KeyboardAct.Meal];
            if (_weights[(int)KeyboardAct.Heart] > 0f) color += GetHeart(place) * _weights[(int)KeyboardAct.Heart];
            if (_weights[(int)KeyboardAct.Sun] > 0f) color += GetSun(place) * _weights[(int)KeyboardAct.Sun];
            if (_weights[(int)KeyboardAct.Eye] > 0f) color += GetEye(place) * _weights[(int)KeyboardAct.Eye];
            colors[i] = new Color32(ToByte(color.r), ToByte(color.g), ToByte(color.b), 255);
        }
    }

    private static byte ToByte(float value) => (byte)(Mathf.Clamp01(value) * 255f + 0.5f);

    private Color GetMeals(Vector2 place)
    {
        Color sum = Color.clear;
        float strongest = 0f;
        foreach (Meal meal in _meals)
        {
            float near = 1f - Mathf.Clamp01((Vector2.Distance(place, meal.Place) - LampReach) / LampFade);
            if (near <= 0f) continue;

            // The last ball wins its key: two colors never mix
            float left = 1f - (_time - meal.Time) / MealDuration;
            float light = near * left * left;
            if (light < strongest) continue;

            strongest = light;
            sum = meal.Color * light;
        }

        foreach (Wave wave in _waves)
        {
            float radius = (_time - wave.Time) * WaveSpeed;
            float edge = 1f - Mathf.Abs(Vector2.Distance(place, _center) - radius) / WaveWidth;
            if (edge > 0f) sum += wave.Color * (edge * WaveLight * (1f - radius / WaveReach));
        }
        return sum;
    }

    /// <summary>
    /// Two soft beats, then a rest. The light starts in the middle and does not reach the sides.
    /// </summary>
    private Color GetHeart(Vector2 place)
    {
        float turn = Mathf.Repeat(_time * HeartRate, 1f);
        float beat = Bump(turn, 0.16f, 0.09f) + 0.55f * Bump(turn, 0.44f, 0.1f);
        float near = Mathf.Exp(-Vector2.Distance(place, _center) / (3f + 4f * beat));
        return _blood * ((0.12f + 0.88f * beat) * near);
    }

    private static float Bump(float value, float middle, float width)
    {
        float offset = (value - middle) / width;
        return Mathf.Exp(-offset * offset);
    }

    private Color GetSun(Vector2 place)
    {
        float distance = Vector2.Distance(place, _center);
        float glow = 0.82f + 0.18f * Mathf.Sin(_time * 2.2f - distance * 0.7f);
        return Color.Lerp(Color.white, _gold, Mathf.Clamp01(distance / 9f)) * (glow * (1f - 0.045f * distance));
    }

    /// <summary>
    /// A wide lid, a round iris, and a slit without light.
    /// </summary>
    private Color GetEye(Vector2 place)
    {
        Vector2 offset = place - _center;
        float lid = Mathf.Sqrt(offset.x * offset.x / (EyeWidth * EyeWidth) + offset.y * offset.y / (EyeHeight * EyeHeight));
        float breath = 0.85f + 0.15f * Mathf.Sin(_time * 2f);
        float edge = Mathf.Clamp01(1f - Mathf.Abs(lid - 1f) * 5f);
        float iris = Vector2.Distance(offset, new Vector2(Gaze * 4.5f, 0f));
        float inside = lid < 1f ? Mathf.Clamp01(1f - Mathf.Abs(iris - 1.7f)) : 0f;
        return _red * (Mathf.Max(edge * 0.8f, inside) * breath);
    }
}
