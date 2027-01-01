using System;
using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The room of the black hole: a circle on the ground. The hole grows in it with each meal, and nothing out of it ever moves.
/// Once its pull touches the circle, it needs more room: it pushes the circle, the walls and the machines that are in the way, then fills the room it has just made.
/// The walls go back more than the circle, so the player never has less room than before. BlackHole adds it.
/// </summary>
[DefaultExecutionOrder(50)] // After the pull of the hole: a machine that it pushes is not pulled back
public class BlackHolePush : MonoBehaviour
{
    // The circle gets this much larger at each push, and each wall goes back that much
    private const float CircleStep = 1f;
    private const float WallStep = 1.5f;
    private const float MaxShift = 1.6f;

    private const float WallDuration = 1.5f;
    private const float SlideDuration = 0.7f;
    private const float WaveTime = 1f; // See ZoneWave: time to the farthest corner
    private const float CircleDuration = 0.55f;
    private const float ShakeForce = 0.5f;
    private const float ShakeDuration = 0.5f;

    // The circle is discreet. It lights up when the next push is close, and the hole trembles
    private const float CloseStart = 0.8f;
    private const float RestLight = 0.3f;
    private const float FullLight = 0.95f;
    private const string MaterialName = "HoleRoom";
    private const float Margin = 1.3f; // Its light goes a bit out of the circle
    private const float FadeSpeed = 1.5f;
    private const float Tremble = 0.02f;
    private const float TrembleSpeed = 46f;
    private const float Swell = 0.14f;
    private const float SwellDuration = 0.5f;
    private const float FullBreath = 0.16f;
    private static readonly Color CircleColor = new Color(0.62f, 0.52f, 1f);
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int LightId = Shader.PropertyToID("_Light");
    private static readonly int CloseId = Shader.PropertyToID("_Close");

    /// <summary>
    /// Something on its way to its new place.
    /// </summary>
    private class Slide
    {
        public Rigidbody2D Body;
        public BallEntity Ball; // Null for a machine and for the shop
        public Vector2 Start;
        public Vector2 End;
        public float Time;
    }

    private static BlackHolePush _instance;

    private readonly List<Slide> _slides = new List<Slide>();
    private readonly List<(Component, Component)> _links = new List<(Component, Component)>();
    private BlackHole _hole;
    private BlackHolePhysics _physics;
    private BlackHoleVisuals _visuals;
    private ShaderQuad _circle;
    private float _shownLimit;
    private float _light;
    private float _pushTime = Mathf.NegativeInfinity;
    private bool _isShaped;

    /// <summary>
    /// The hole has just pushed everything.
    /// </summary>
    public static event Action Pushed;

    /// <summary>
    /// How full of air it is, from 0 to 1: it swells. Only its picture does. See NothingGames.
    /// </summary>
    public float Breath { private get; set; }

    /// <summary>
    /// How many times it already pushed.
    /// </summary>
    public int Stage { get; private set; }

    /// <summary>
    /// Radius of its circle. Out of it, nothing is pulled before the next push.
    /// </summary>
    public float Limit => NextRadius + _physics.AttractRadiusOffset;

    private float NextRadius => _hole.StartRadius + (Stage + 1) * CircleStep;

    /// <summary>
    /// Part of the room that is already full, from 0 to 1.
    /// </summary>
    private float Progress
    {
        get
        {
            float last = NextRadius - CircleStep;
            return Mathf.Clamp01((_hole.GRadius * _hole.GRadius - last * last) / (NextRadius * NextRadius - last * last));
        }
    }

    /// <summary>
    /// False while something bigger happens to the hole. It waits for the end.
    /// </summary>
    private bool CanPush => !_hole.IsImploding && !_hole.IsAppearing && Quasar.Current == null && Pulsar.Current == null
        && !HeritageSequence.IsRunning && !RainbowBirth.IsRunning && !NightmareTransitionHelper.IsRunning && !SaveManager.IsNightmare;

    private void Awake()
    {
        _instance = this;
        _hole = GetComponent<BlackHole>();
        _physics = GetComponent<BlackHolePhysics>();
        _visuals = GetComponent<BlackHoleVisuals>();

        Disc body = GetComponent<Disc>();
        _circle = new ShaderQuad("Room", Resources.Load<Material>(MaterialName), transform, SortingLayer.IDToName(body.SortingLayerID), body.SortingOrder - 2) { IsShown = false };
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    /// <summary>
    /// Puts the hole back at a stage, for a saved world.
    /// </summary>
    public void Restore(int stage)
    {
        Stage = Mathf.Max(0, stage);
        _slides.Clear();
        _shownLimit = Limit;
    }

    /// <summary>
    /// Stage of a hole of this size.
    /// </summary>
    public int GetStage(float radius) => Mathf.Max(0, Mathf.FloorToInt((radius - _hole.StartRadius) / CircleStep + 0.0001f));

    /// <summary>
    /// Where a thing is, or where it will be once the hole stops to push it. The place to save.
    /// </summary>
    public static Vector3 GetPlace(Transform thing)
    {
        Slide slide = _instance == null ? null : _instance._slides.Find(other => other.Body != null && other.Body.transform == thing);
        return slide == null ? thing.position : new Vector3(slide.End.x, slide.End.y, thing.position.z);
    }

    private void Update()
    {
        if (CanPush)
        {
            int stage = GetStage(_hole.GRadius);
            if (stage > Stage) Push(stage - Stage);
            else if (stage < Stage && _hole.GRadius < NextRadius - CircleStep - 0.01f) Stage = stage; // The creative mode can make it smaller
        }
        ShowCircle();
    }

    /// <param name="steps">More than one when it eats a lot at once.</param>
    private void Push(int steps)
    {
        Stage += steps;
        _pushTime = Time.time;
        _hole.Flash();
        CameraShake.Shake(ShakeForce, ShakeDuration);
        Shockwaves.Emit(transform.position, 2f, CircleColor);

        float cornerDistance = 20f;
        GameZone zone = GameZone.Instance;
        if (zone != null)
        {
            zone.ExpandScale(1f + 2f * WallStep * steps / zone.TargetSize.y, WallDuration, transform.position, isPush: true);
            cornerDistance = ((Vector2)zone.TargetSize * 0.5f).magnitude;
        }

        SlideMachines(MaxShift * steps, cornerDistance / WaveTime);
        Pushed?.Invoke();
    }

    #region Machines

    private void SlideMachines(float maxShift, float waveSpeed)
    {
        // What still moves starts again from its next place
        foreach (Slide slide in _slides)
        {
            if (slide.Body != null && slide.Ball == null) slide.Body.transform.position = slide.End;
        }
        _slides.Clear();
        Physics2D.SyncTransforms();

        PushPlan plan = new PushPlan();
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            // A target follows its core
            bool isFree = !machine.IsBeingDragged && !(machine is ShieldMachine) && !(machine is PinballTarget { Core: not null });
            if (isFree && machine.TryGetComponent(out Rigidbody2D body)) plan.Add(new PushPlan.Thing { Target = machine, Body = body, Machine = machine, Place = machine.transform.position });
        }

        Shop shop = FindAnyObjectByType<Shop>();
        if (shop != null && !shop.IsBeingDragged) plan.Add(new PushPlan.Thing { Target = shop, Body = shop.GetComponent<Rigidbody2D>(), Radius = shop.GRadius, Place = shop.transform.position });

        FindCables(plan);
        plan.Solve(_links, transform.position, Limit, maxShift);

        foreach (PushPlan.Thing thing in plan.Things)
        {
            if (thing.Shift == Vector2.zero) continue;

            // It starts when the wave is there
            float delay = Vector2.Distance(thing.Place, transform.position) / waveSpeed;
            thing.Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _slides.Add(new Slide { Body = thing.Body, Ball = thing.Target as BallEntity, Start = thing.Place, End = thing.Place + thing.Shift, Time = Time.time + delay });
        }
    }

    /// <summary>
    /// Reads the electricity. The yellow balls that link the machines move with them.
    /// </summary>
    private void FindCables(PushPlan plan)
    {
        _links.Clear();
        if (EnergyManager.Instance == null) return;

        var cables = new HashSet<Component>();
        EnergyManager.Instance.ForEachLink((first, second) => _links.Add((GetThing(first), GetThing(second))));

        Component GetThing(IEnergyNode node)
        {
            if (!(node is YellowBallBehavior cable) || !cable.TryGetComponent(out BallEntity ball)) return (Component)node;
            if (!ball.IsProcessing && !ball.IsBeingDragged && cables.Add(ball)) plan.Add(new PushPlan.Thing { Target = ball, Body = ball.Rb, Radius = ball.ColliderRadius, Place = ball.transform.position });
            return ball;
        }
    }

    private void FixedUpdate()
    {
        for (int i = _slides.Count - 1; i >= 0; i--)
        {
            if (!MoveOn(_slides[i])) _slides.RemoveAt(i);
        }
    }

    /// <returns>False once it is there, or if the player took it.</returns>
    private static bool MoveOn(Slide slide)
    {
        if (slide.Body == null || !slide.Body.gameObject.activeInHierarchy) return false;

        bool isTaken = slide.Ball != null ? slide.Ball.IsBeingDragged || slide.Ball.IsProcessing : slide.Body.bodyType != RigidbodyType2D.Kinematic;
        if (isTaken) return false;

        float progress = Mathf.Clamp01((Time.time - slide.Time) / SlideDuration);
        Vector2 place = Vector2.LerpUnclamped(slide.Start, slide.End, DOVirtual.EasedValue(0f, 1f, progress, Ease.OutBack, 1.1f));
        if (slide.Ball != null)
        {
            // Its body belongs to physics: it gets the speed that brings it there
            Vector2 speed = progress < 1f ? (place - slide.Body.position) / Time.fixedDeltaTime : Vector2.zero;
            slide.Ball.Passport.RequestVelocity(speed, PhysicsPriority.Machine, VelocityMode.Override);
            return progress < 1f;
        }

        slide.Body.MovePosition(place);
        if (progress < 1f) return true;

        slide.Body.interpolation = RigidbodyInterpolation2D.None;
        return false;
    }

    #endregion

    #region Look

    private void ShowCircle()
    {
        bool isShown = !_hole.IsAppearing && !_hole.IsImploding && Quasar.Current == null && !HeritageSequence.IsRunning && !NightmareTransitionHelper.IsRunning && !SaveManager.IsNightmare;
        float close = Mathf.InverseLerp(CloseStart, 1f, Progress);
        float since = Time.time - _pushTime;

        // On each beat, it beats stronger and stronger
        float beat = PowerTickManager.Instance == null ? 0f : 1f - (float)(PowerTickManager.Instance.BeatTime % 1d);
        float light = Mathf.Lerp(RestLight, FullLight, close * (0.55f + 0.45f * beat * beat));
        light = Mathf.Lerp(FullLight, light, Mathf.Clamp01(since / 1.5f));
        _light = Mathf.MoveTowards(_light, isShown ? light : 0f, Time.deltaTime * FadeSpeed * (since < 1f ? 10f : 1f));

        float limit = Limit;
        if (_shownLimit == 0f) _shownLimit = limit;
        _shownLimit = since < CircleDuration ? Mathf.LerpUnclamped(limit - CircleStep, limit, DOVirtual.EasedValue(0f, 1f, since / CircleDuration, Ease.OutBack)) : limit;

        bool isVisible = _light > 0.001f;
        _circle.IsShown = isVisible;
        if (!isVisible) return;

        // From far, such a soft light would disappear
        float scale = Mathf.Max(1f, CameraController.ViewScale);
        float half = _shownLimit + Margin * scale;
        _circle.Place(transform.position, half);
        _circle.Properties.SetColor(ColorId, CircleColor);
        _circle.Properties.SetVector(SizeId, new Vector4(_shownLimit, half, scale));
        _circle.Properties.SetFloat(LightId, _light);
        _circle.Properties.SetFloat(CloseId, close);
        _circle.Apply();
    }

    /// <summary>
    /// The hole trembles when it lacks room, and swells when it pushes. Only its picture does.
    /// </summary>
    private void LateUpdate()
    {
        float shape = 0f;
        float since = Time.time - _pushTime;
        if (since < SwellDuration) shape = Swell * Mathf.Sin(since / SwellDuration * Mathf.PI);
        else if (CanPush && CameraController.ShowsMotion) shape = Tremble * Mathf.InverseLerp(CloseStart, 1f, Progress) * Mathf.Sin(Time.time * TrembleSpeed);

        shape += Breath * FullBreath;

        if (shape == 0f && !_isShaped) return;

        _isShaped = shape != 0f;
        _visuals.UpdateVisuals(_hole.GRadius * (1f + shape));
    }

    #endregion
}
