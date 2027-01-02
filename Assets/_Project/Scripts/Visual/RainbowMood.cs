using UnityEngine;

/// <summary>
/// What the Rainbow Hole can show. She never speaks: only her color and her shape change.
/// </summary>
public enum Mood
{
    Calm,
    /// <summary>Petals that turn, in every color: somebody took one of her balls.</summary>
    Joy,
    /// <summary>Red spikes that shiver: somebody threw her to the black hole.</summary>
    Anger,
    /// <summary>Blue and low, she runs down like a drop: somebody threw one of her balls away.</summary>
    Sadness,
    /// <summary>Pink and small, she leans to the black hole: he is close.</summary>
    Shyness,
    /// <summary>She says no, from side to side: there are not enough points.</summary>
    Refusal
}

/// <summary>
/// Gives the Rainbow Hole her moods. Her real body hides while a deformed one shows over it, with the same threads, then it comes back. See RainbowBody.shader.
/// Costs nothing when she is calm.
/// </summary>
[RequireComponent(typeof(Shop))]
public class RainbowMood : MonoBehaviour
{
    private const string MaterialName = "RainbowBody";
    private const string Layer = "BlackHole";
    private const int Order = 2;
    private const float Room = 2f; // Side of the picture, in radii: the spikes stay inside
    private const float ShowTime = 0.12f;
    private const float FormTime = 0.14f;
    private const float GroundStrength = 1.1f;

    // How far from the circle of the black hole she gets shy, and how long before she does it again
    private const float ShyDistance = 0.2f;
    private const float ShyPause = 40f;
    private const float SadPause = 15f;

    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int ShapeId = Shader.PropertyToID("_Shape");
    private static readonly int LeanId = Shader.PropertyToID("_Lean");
    private static readonly int ShowId = Shader.PropertyToID("_Show");

    private struct Look
    {
        public Color Color;
        public float Rainbow;
        public int Waves;
        public float Height;
        public float Turn; // Turns in one second
        public float Spikes;
        public float Shiver;
        public float Drop;
        public float Flat;
        public float Size;
        public float Sway;
        public float Light;
        public float Duration;
    }

    private Shop _shop;
    private ShaderQuad _body;
    private BlackHole _hole;
    private BlackHolePhysics _pull;
    private Look _look;
    private Mood _mood;
    private float _start;
    private float _show;
    private float _phase;
    private float _form;
    private float _formSpeed;
    private Color _flash;
    private float _flashStart = Mathf.NegativeInfinity;
    private float _flashDuration = 1f;
    private float _nextSearch;
    private float _nextShy;
    private float _nextSad;
    private bool _wasClose;

    /// <summary>
    /// True while she touches the circle of the black hole.
    /// </summary>
    public bool IsNearHole => _wasClose;

    /// <summary>
    /// What she feels now.
    /// </summary>
    public Mood Current => _mood;

    private void Awake()
    {
        _shop = GetComponent<Shop>();
        _body = new ShaderQuad("Mood", Resources.Load<Material>(MaterialName), transform, Layer, Order) { IsShown = false };
        _wasClose = true; // Where she is at the start is not a visit
    }

    private void OnEnable() => Trash.Thrown += OnThrown;

    private void OnDisable()
    {
        Trash.Thrown -= OnThrown;
        Rest();
    }

    private void OnThrown(IDraggable thing)
    {
        if (!(thing is BallEntity) || Time.time < _nextSad) return;

        _nextSad = Time.time + SadPause;
        Feel(Mood.Sadness);
    }

    /// <summary>
    /// Shows a mood for a while. It takes the place of the one before.
    /// </summary>
    public void Feel(Mood mood)
    {
        if (mood == Mood.Calm)
        {
            _start = Mathf.NegativeInfinity;
            return;
        }
        _mood = mood;
        _look = GetLook(mood);
        _start = Time.time;
        if (_show == 0f) _form = _formSpeed = 0f;
    }

    /// <summary>
    /// Gives her a color for a moment, without a mood.
    /// </summary>
    public void Flash(Color color, float duration)
    {
        _flash = color;
        _flashStart = Time.time;
        _flashDuration = duration;
    }

    private static Look GetLook(Mood mood)
    {
        switch (mood)
        {
            case Mood.Joy:
                return new Look { Color = Color.white, Rainbow = 1f, Waves = 6, Height = 0.12f, Turn = 0.35f, Size = 1.1f, Light = 1f, Duration = 1.8f };
            case Mood.Anger:
                return new Look { Color = new Color(1f, 0.04f, 0.04f), Waves = 11, Height = 0.17f, Turn = -0.15f, Spikes = 1f, Shiver = 0.05f, Size = 1.08f, Light = 1f, Duration = 2.6f };
            case Mood.Sadness:
                return new Look { Color = new Color(0.12f, 0.3f, 0.85f), Waves = 3, Height = 0.02f, Turn = 0.05f, Drop = 0.7f, Flat = 0.09f, Size = 0.88f, Light = 0.55f, Duration = 4f };
            case Mood.Shyness:
                return new Look { Color = new Color(1f, 0.35f, 0.65f), Waves = 5, Height = 0.035f, Turn = 0.1f, Drop = 0.28f, Size = 0.84f, Light = 0.9f, Duration = 3.2f };
            default:
                return new Look { Color = new Color(1f, 0.45f, 0.05f), Waves = 2, Height = 0.05f, Size = 0.97f, Sway = 0.2f, Light = 0.9f, Duration = 0.7f };
        }
    }

    private void Update()
    {
        if (_hole == null)
        {
            if (Time.time < _nextSearch) return;

            _hole = FindAnyObjectByType<BlackHole>();
            _nextSearch = Time.time + 1f;
            if (_hole == null) return;
            _pull = _hole.GetComponent<BlackHolePhysics>();
        }

        // Once for each visit, and only if the player brought her
        float limit = _hole.GRadius + _pull.AttractRadiusOffset + _shop.GRadius + ShyDistance;
        bool isClose = Vector2.Distance(transform.position, _hole.transform.position) < limit;
        if (isClose && !_wasClose && _mood == Mood.Calm && Time.time >= _nextShy)
        {
            Feel(Mood.Shyness);
            _nextShy = Time.time + ShyPause;
        }
        _wasClose = isClose;
    }

    private void LateUpdate()
    {
        float flash = Mathf.Clamp01(1f - (Time.time - _flashStart) / _flashDuration);
        if (_mood == Mood.Calm)
        {
            _shop.Tint(_flash, flash);
            return;
        }

        float age = Time.time - _start;
        bool isOver = age >= _look.Duration;
        _form = Mathf.SmoothDamp(_form, isOver ? 0f : 1f, ref _formSpeed, FormTime);

        // The form goes first when she calms down: her real body is round
        bool isShown = !isOver || _form > 0.03f;
        _show = Mathf.MoveTowards(_show, isShown ? 1f : 0f, Time.deltaTime / ShowTime);
        if (_show == 0f && !isShown)
        {
            Rest();
            return;
        }

        _phase += (_look.Turn * _look.Waves + (_look.Shiver > 0f ? Random.Range(-1f, 1f) * _look.Shiver * 30f : 0f)) * 2f * Mathf.PI * Time.deltaTime;
        Draw(age);
    }

    private void Draw(float age)
    {
        float radius = _shop.ShownRadius * Mathf.LerpUnclamped(1f, _look.Size, _form);
        float beat = _mood == Mood.Joy ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(age * 9f)) * _form : 1f;
        Vector2 place = transform.position;
        place.x += Mathf.Sin(age * 27f) * _look.Sway * _form * Mathf.Clamp01(1f - age / _look.Duration);

        // She leans to him, and runs down when she is sad
        Vector2 way = _mood == Mood.Shyness && _hole != null ? ((Vector2)_hole.transform.position - place).normalized : Vector2.down;
        float dark = _mood == Mood.Sadness ? 0.85f + 0.15f * Mathf.Sin(age * 3f) : 1f;

        MaterialPropertyBlock values = _body.Properties;
        values.SetVector(CenterId, new Vector4(place.x, place.y, radius * beat, 0f));
        values.SetColor(ColorId, _look.Color);
        values.SetVector(ShapeId, new Vector4(_look.Waves, _look.Height * _form, _phase, _look.Spikes));
        values.SetVector(LeanId, new Vector4(way.x, way.y, _look.Drop * _form, _look.Flat * _form));
        values.SetVector(ShowId, new Vector4(_show, _look.Rainbow, _look.Light * dark, 0f));
        _body.Place(place, radius * Room);
        _body.Apply();
        _body.IsShown = true;
        _shop.IsBodyShown = _show < 1f;
        _shop.Tint(_look.Rainbow > 0f ? Color.HSVToRGB(Mathf.Repeat(age * 0.6f, 1f), 1f, 1f) : _look.Color, _show, GroundStrength);
    }

    private void Rest()
    {
        _mood = Mood.Calm;
        _show = _form = _formSpeed = 0f;
        _body.IsShown = false;
        _shop.IsBodyShown = true;
        _shop.Tint(Color.white, 0f);
    }
}
