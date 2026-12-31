using Shapes;
using UnityEngine;

/// <summary>
/// The eye that asks if the player really wants to delete the save. The black hole turns into it.
/// Its ring has one part per click: each click makes one stand up like a lash, opens the eye and takes colors away from the world. Fully open, it ends the world.
/// When the clicks stop, the lashes lie down one by one. Once the ring is whole again, the black hole comes back.
/// </summary>
public class NightmareBall : BallBehavior
{
    private enum State { Rising, Awake, Leaving, Ending }

    [Header("Look")]
    [SerializeField] private Material _eyeMaterial;
    [SerializeField]
    [Tooltip("Takes the colors of the world away.")]
    private Material _greyMaterial;
    [SerializeField]
    [Tooltip("Lids that shut on the whole screen at the end.")]
    private Material _screenMaterial;
    [SerializeField]
    [Tooltip("Threads of the things it swallows.")]
    private Material _threadMaterial;

    [SerializeField]
    [Tooltip("The prefab of the black hole. The ball keeps its filaments and its pull on the ground.")]
    private BlackHoleVisuals _blackHole;

    [Header("Size")]
    [SerializeField]
    [Tooltip("Its radius, as a part of half the height of the view.")]
    private float _viewPart = 0.125f;

    /// <summary>
    /// Clicks to end the world. The shader draws one lash for each.
    /// </summary>
    public const int LashCount = 20;

    private const string SortingLayer = "BlackHole";
    private const int GreyOrder = 10;
    private const int BodyOrder = 20;
    private const int GlowOrder = 21;
    private const int LaceOrder = 22;
    private const int EyeOrder = 23;

    private const float RiseDuration = 2.1f;
    private const float LeaveDuration = 1.7f;

    // The clicks stopped: the lashes lie down after a moment, then it falls asleep. Nobody clicked at all: it waits longer
    private const float LashDelay = 2.2f;
    private const float LashPeriod = 0.38f;
    private const float SleepDelay = 1.2f;
    private const float UntouchedDelay = 8f;

    private const float Reach = 2f;

    // The inside of the hole: a light, and a dark shader that eats it and only leaves filaments.
    // It fills the hole, then the inside of the ring. It follows the dark that flows out of it
    private const float HoleLaceGap = 0.19f;
    private const float LaceRadius = 0.945f;
    private const float OpenLaceRadius = 0.965f;
    private const float GlowMargin = 0.06f; // The light goes a bit past the dark, which draws a thin edge
    private const float HoleGlowThickness = 1f;
    private const float RiseEnd = 0.75f; // Part of the birth after which the ring is whole
    private const float EndSpin = 5f;    // Time is stopped at the end, so the filaments turn, in degrees per second
    private const float MaxGroundScale = 3f;
    private const float GroundReach = 2.5f;

    // In a wide view it looks a bit smaller, but never lost
    private const float ViewPower = 0.75f;

    // At the end, all that it swallows makes it stronger
    private const float PowerGrowth = 1.1f;
    private const float PowerSpeed = 3f; // How much faster its lashes and its smoke move
    private const float PowerTremble = 0.035f;
    private const float PowerGroundReach = 1.3f; // Part of the view
    private const float PowerShade = 0.55f;
    private const float PowerPull = 1.2f;
    private const float PowerLight = 1.4f;
    private const float GreyStrength = 0.92f;
    private const float Growth = 0.3f; // At 20 clicks
    private const float RageStart = 0.55f;

    // A lash is a spring
    private const float LashStiffness = 260f;
    private const float LashDamping = 17f;
    private const float MaxSpringStep = 1f / 120f;

    private static readonly Color RageGlow = new Color(0.8f, 0.1f, 0.2f);

    private static readonly int FrontId = Shader.PropertyToID("_Front");
    private static readonly int LaceRadiusId = Shader.PropertyToID("_BlackHoleRadius");
    private static readonly int ReachId = Shader.PropertyToID("_Reach");
    private static readonly int BirthId = Shader.PropertyToID("_Birth");
    private static readonly int HoleSizeId = Shader.PropertyToID("_HoleSize");
    private static readonly int OpenId = Shader.PropertyToID("_Open");
    private static readonly int LookId = Shader.PropertyToID("_Look");
    private static readonly int PulseId = Shader.PropertyToID("_Pulse");
    private static readonly int DilateId = Shader.PropertyToID("_Dilate");
    private static readonly int RageId = Shader.PropertyToID("_Rage");
    private static readonly int PowerId = Shader.PropertyToID("_Power");
    private static readonly int ClockId = Shader.PropertyToID("_Clock");
    private static readonly int LashesId = Shader.PropertyToID("_Lashes");
    private static readonly int StrengthId = Shader.PropertyToID("_Strength");

    private readonly float[] _lashes = new float[LashCount];
    private readonly float[] _lashSpeeds = new float[LashCount];
    private BallEntity _ball;
    private ShaderQuad _body;
    private ShaderQuad _eye;
    private Disc _glow;
    private Color _glowColor;
    private SpriteRenderer _lace;
    private GroundWeight _ground;
    private MaterialPropertyBlock _laceProperties;
    private ShaderQuad _grey;
    private State _state = State.Rising;
    private float _time; // In this state
    private float _clock;
    private float _holeRadius;
    private float _groundRadius;
    private float _viewSize;
    private float _power;
    private float _meal;
    private Vector2 _tremble;
    private float _idle;
    private float _sinceClick = 10f;
    private float _opening;
    private Vector2 _look;
    private bool _wasTouched;

    /// <summary>
    /// Lashes that stand up.
    /// </summary>
    public int Clicks { get; private set; }

    /// <summary>
    /// Radius of the ball without its lashes, in the world.
    /// </summary>
    public float Size { get; private set; }

    /// <summary>
    /// The same with all that it swallowed.
    /// </summary>
    public float ShownSize { get; private set; }

    public Material ScreenMaterial => _screenMaterial;
    public Material ThreadMaterial => _threadMaterial;

    private float Part => Clicks / (float)LashCount;

    public override void Initialize(BallEntity ball)
    {
        _ball = ball;
        ball.IsProcessing = false; // A held ball gets no click

        // Nothing pushes it
        ball.Rb.bodyType = RigidbodyType2D.Kinematic;
        ball.Rb.linearVelocity = Vector2.zero;
        ball.Rb.angularVelocity = 0f;

        // Its shader draws all of it
        ball.Renderer.gameObject.SetActive(false);
        if (_eye != null) return;

        Camera view = Camera.main;
        _viewSize = view == null ? 10f : view.orthographicSize;
        Size = _viewPart * _viewSize;
        _holeRadius = Size;
        _groundRadius = Size + GroundReach;
        _grey = new ShaderQuad("Grey", _greyMaterial, transform, SortingLayer, GreyOrder) { IsShown = false };
        _body = new ShaderQuad("Body", _eyeMaterial, transform, SortingLayer, BodyOrder);
        _eye = new ShaderQuad("Eye", _eyeMaterial, transform, SortingLayer, EyeOrder);
        ball.Collider.radius = Size;
        TakeLookOfHole();
        Draw();
    }

    /// <summary>
    /// Copies the inside of the black hole, and its weight on the ground.
    /// </summary>
    private void TakeLookOfHole()
    {
        Disc light = _blackHole.GetComponent<Disc>();
        _glowColor = light.ColorOuter;
        _glow = new GameObject("Glow").AddComponent<Disc>();
        _glow.transform.SetParent(transform, false);
        _glow.Type = DiscType.Ring;
        _glow.ColorMode = Disc.DiscColorMode.Radial;
        _glow.ColorInner = light.ColorInner;
        _glow.SortingLayerID = UnityEngine.SortingLayer.NameToID(SortingLayer);
        _glow.SortingOrder = GlowOrder;

        _lace = Instantiate(_blackHole.ShaderRenderer, transform);
        _lace.transform.localPosition = Vector3.zero;
        _lace.sortingLayerName = SortingLayer;
        _lace.sortingOrder = LaceOrder;
        _laceProperties = new MaterialPropertyBlock();

        _ground = gameObject.AddComponent<GroundWeight>();
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(_blackHole.Ground), _ground);
    }

    /// <summary>
    /// Starts from the black hole.
    /// </summary>
    /// <param name="holeRadius">Radius of its black disc.</param>
    /// <param name="groundRadius">Distance at which the ground feels the hole.</param>
    /// <param name="viewSize">Orthographic size of the view it will be in.</param>
    public void Rise(float holeRadius, float groundRadius, float viewSize)
    {
        _holeRadius = holeRadius;
        _groundRadius = groundRadius;
        _viewSize = viewSize;
        Size = _viewPart * viewSize;
        _ball.Collider.radius = Size;
        Draw();
    }

    public override void OnClick(BallEntity ball)
    {
        if (_state != State.Awake || Clicks >= LashCount) return;

        Clicks++;
        _wasTouched = true;
        _idle = 0f;
        _sinceClick = 0f;
        CameraShake.Shake(0.1f * Clicks, 0.2f);
        if (Clicks < LashCount) return;

        SetState(State.Ending);
        if (SaveManager.Instance != null) SaveManager.Instance.StartNightmareDeleteSequence(this);
    }

    public override void OnDuplicate(BallEntity ball)
    {
        // There is only one nightmare
    }

    private void SetState(State state)
    {
        _state = state;
        _time = 0f;
    }

    private void Update()
    {
        // The end of the world drives it
        if (_eye == null || _state == State.Ending) return;

        // It does not follow the time of the game
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        _time += deltaTime;
        switch (_state)
        {
            case State.Rising:
                if (_time >= RiseDuration) SetState(State.Awake);
                break;
            case State.Awake:
                LieDown(deltaTime);
                break;
            case State.Leaving:
                if (_time < LeaveDuration) break;

                if (SaveManager.Instance != null) SaveManager.Instance.RestoreBlackHole();
                Destroy(gameObject);
                return;
        }

        FollowMouse();
        Move(deltaTime, _state == State.Awake && Clicks > 0 ? 0.2f + 0.8f * Mathf.Pow(Part, 0.8f) : 0f);
        Draw();
    }

    /// <summary>
    /// Counts the time without a click. The lashes show how much is left.
    /// </summary>
    private void LieDown(float deltaTime)
    {
        // The menu is over it
        if (MenuController.Instance != null && MenuController.Instance.IsOpen) return;

        _idle += deltaTime;
        if (Clicks > 0 && _idle > LashDelay + LashPeriod)
        {
            Clicks--;
            _idle = LashDelay;
            if (Clicks == 0) _idle = 0f;
        }
        else if (Clicks == 0 && _idle > (_wasTouched ? SleepDelay : UntouchedDelay)) SetState(State.Leaving);
    }

    private void FollowMouse()
    {
        if (GameInputManager.Instance == null) return;

        Vector2 toMouse = GameInputManager.Instance.GetCursorWorldPosition() - (Vector2)transform.position;
        Vector2 target = Vector2.ClampMagnitude(toMouse / (Size * 4f), 1f);
        _look = Vector2.Lerp(_look, target, 1f - Mathf.Exp(-12f * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
    }

    /// <summary>
    /// Moves the lashes and the lids.
    /// </summary>
    private void Move(float deltaTime, float opening)
    {
        _clock += deltaTime;
        _sinceClick += deltaTime;
        _opening = Mathf.Lerp(_opening, opening, 1f - Mathf.Exp(-14f * deltaTime));

        int steps = Mathf.CeilToInt(deltaTime / MaxSpringStep);
        float step = steps == 0 ? 0f : deltaTime / steps;
        for (int i = 0; i < LashCount; i++)
        {
            float target = i < Clicks ? 1f : 0f;
            for (int j = 0; j < steps; j++)
            {
                _lashSpeeds[i] += ((target - _lashes[i]) * LashStiffness - _lashSpeeds[i] * LashDamping) * step;
                _lashes[i] += _lashSpeeds[i] * step;
            }
        }
    }

    /// <summary>
    /// Shows it at the end of the world.
    /// </summary>
    /// <param name="look">Where it looks, 1 for the side of the eye.</param>
    /// <param name="power">Power it took from the world, from 0 to 1.</param>
    /// <param name="hunger">How hard it just swallowed something.</param>
    /// <param name="zoom">How many times larger it is, once it comes close.</param>
    /// <param name="dilation">How far its iris is open.</param>
    /// <param name="grey">Part of the colors that is still away.</param>
    /// <param name="viewSize">Orthographic size of the view: it grows when the view gets wider.</param>
    public void ShowEnd(float deltaTime, Vector2 look, float power, float hunger, float zoom, float dilation, float grey, float viewSize)
    {
        _lace.transform.Rotate(0f, 0f, EndSpin * deltaTime);
        _look = Vector2.Lerp(_look, look, 1f - Mathf.Exp(-12f * deltaTime));
        _power = power;
        _meal = hunger;
        _tremble = Random.insideUnitCircle * (PowerTremble * power * (0.4f + hunger));
        Move(deltaTime * (1f + PowerSpeed * power), 1f);
        float size = (1f + PowerGrowth * power) * (1f + 0.14f * hunger) * zoom * Mathf.Pow(viewSize / _viewSize, ViewPower);
        Draw(size, _opening * (1f + 0.12f * hunger), dilation, grey * GreyStrength, 1f);
    }

    private void Draw()
    {
        float stood = 0f;
        foreach (float lash in _lashes) stood += Mathf.Clamp01(lash) / LashCount;

        // It blinks, but never when it was just touched
        bool isBlinking = Clicks > 0 && Mathf.Repeat(_clock, 3.7f) < 0.13f && _sinceClick > 0.4f;
        Draw(1f, isBlinking ? 0.03f : _opening, 0f, stood * GreyStrength, stood);
    }

    /// <param name="stood">Part of the lashes that stand up.</param>
    private void Draw(float size, float opening, float dilation, float grey, float stood)
    {
        float birth = _state == State.Rising ? _time / RiseDuration : _state == State.Leaving ? 1f - _time / LeaveDuration : 1f;
        birth = Mathf.Clamp01(birth);
        float punch = Mathf.Clamp01(1f - _sinceClick / 0.22f);
        if (birth >= 1f) size *= (1f + Growth * Part) * (1f + 0.05f * Mathf.Sin(_clock * (2.4f + 6f * Part))) * (1f + 0.16f * punch * punch);

        ShownSize = Size * size;
        float holeSize = _holeRadius / Size;
        float reach = birth < 1f ? Mathf.Max(Reach, holeSize * 1.5f) : Reach;
        DrawPart(_body, 0f, size, reach, birth, holeSize);
        _body.Apply();
        DrawPart(_eye, 1f, size, reach, birth, holeSize);
        _eye.Properties.SetFloat(OpenId, opening);
        _eye.Properties.SetVector(LookId, _look);
        _eye.Properties.SetFloat(PulseId, Mathf.Max(_meal, Mathf.Clamp01(1f - _sinceClick / 0.3f)));
        _eye.Properties.SetFloat(DilateId, dilation);
        float rage = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RageStart, 1f, Part));
        _eye.Properties.SetFloat(RageId, rage);
        _eye.Apply();

        // From the edge of the hole to the inside of the ring
        float risen = Mathf.SmoothStep(0f, 1f, birth / RiseEnd);
        float lace = Mathf.Lerp(LaceRadius, OpenLaceRadius, stood) * Size * size;
        lace = Mathf.Max(0.01f, Mathf.Lerp(_holeRadius - HoleLaceGap, lace, risen));
        _lace.GetPropertyBlock(_laceProperties);
        _laceProperties.SetFloat(LaceRadiusId, lace);
        _lace.SetPropertyBlock(_laceProperties);
        float edge = lace + GlowMargin;
        float thickness = Mathf.Lerp(Mathf.Min(HoleGlowThickness, edge), edge, risen);
        _glow.Radius = edge - thickness * 0.5f;
        _glow.Thickness = thickness;
        _glow.ColorOuter = Color.Lerp(_glowColor, RageGlow, rage);
        _ground.Radius = _groundRadius * Mathf.Min(size, MaxGroundScale);
        if (_state == State.Ending) PullGround();

        // Reading the screen has a cost: only when it shows
        Camera view = Camera.main;
        _grey.IsShown = grey > 0.005f && view != null;
        if (grey <= 0.005f || view == null) return;

        _grey.Cover(view);
        _grey.Properties.SetFloat(StrengthId, grey);
        _grey.Apply();
    }

    /// <summary>
    /// The whole ground runs to it, dark and red.
    /// </summary>
    private void PullGround()
    {
        GroundWeight hole = _blackHole.Ground;
        float view = Camera.main == null ? _viewSize : Camera.main.orthographicSize;
        _ground.Radius += view * PowerGroundReach * _power;
        _ground.Pull = Mathf.Lerp(hole.Pull, PowerPull, _power);
        _ground.Shade = PowerShade * _power;
        _ground.Light = Color.Lerp(hole.Light, RageGlow, Mathf.Clamp01(_power * 2f));
        _ground.LightStrength = Mathf.Lerp(hole.LightStrength, PowerLight, _power);
        _ground.LightFade = hole.LightFade + view * 0.5f * _power;
    }

    /// <summary>
    /// Gives a part of the look what both parts need.
    /// </summary>
    private void DrawPart(ShaderQuad part, float front, float size, float reach, float birth, float holeSize)
    {
        part.Place((Vector2)transform.position + _tremble * (Size * size), Size * size * reach);
        part.Properties.SetFloat(PowerId, _power);
        part.Properties.SetFloat(FrontId, front);
        part.Properties.SetFloat(ReachId, reach);
        part.Properties.SetFloat(BirthId, birth);
        part.Properties.SetFloat(HoleSizeId, holeSize);
        part.Properties.SetFloat(ClockId, _clock);
        part.Properties.SetFloatArray(LashesId, _lashes);
    }

    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        if (ball.Rb.bodyType != RigidbodyType2D.Kinematic) ball.Rb.bodyType = RigidbodyType2D.Kinematic;
        ball.Rb.linearVelocity = Vector2.zero;
        ball.Rb.angularVelocity = 0f;
    }
}
