using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// A flat mirror that bends the beams of the beacons and of the lasers, on both sides, like light. The beam keeps its length: it only goes on in another direction.
/// Needs no energy. For the balls it is a plain wall.
/// </summary>
public class MirrorMachine : MachineEntity
{
    [Header("Mirror")]
    [SerializeField]
    [Tooltip("Half of the length of the glass.")]
    private float _halfLength = 1.7f;
    [SerializeField]
    [Tooltip("The player turns it with small steps, in degrees: the beam turns twice as much. It also stops when a beam goes to a Clicker or to a mirror.")]
    private float _turnStep = 2.5f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The two faces of the glass. They take the color of the beam.")]
    private Line[] _faces;
    [SerializeField]
    [Tooltip("Small reflections that slide on the glass.")]
    private Transform _glints;

    private const float TurnDuration = 0.08f;
    private const float LightDuration = 0.25f;
    private const float GlintSpeed = 0.5f;
    private const float GlintRange = 1.1f;

    private static readonly List<MirrorMachine> _all = new List<MirrorMachine>();

    // Reused by the search of the angles where it stops
    private static readonly List<float> _stops = new List<float>();

    private Color _color;
    private Color _beamColor;
    private float _litTime = float.NegativeInfinity;
    private float _aim; // Angle asked by the player

    public override bool IsDemanding => false;

    /// <summary>
    /// Every mirror of the game.
    /// </summary>
    public static IReadOnlyList<MirrorMachine> All => _all;

    /// <summary>
    /// Direction out of the glass.
    /// </summary>
    public Vector2 Normal => transform.up;

    protected override void Awake()
    {
        base.Awake();
        _color = _faces[0].Color;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _all.Add(this);
    }

    protected override void OnDisable()
    {
        _all.Remove(this);
        base.OnDisable();
    }

    /// <summary>
    /// Finds the first mirror on the way of a beam.
    /// </summary>
    /// <param name="ignored">The mirror the beam comes from.</param>
    /// <param name="distance">Distance to the glass.</param>
    public static MirrorMachine FindFirst(Vector2 start, Vector2 direction, float maxDistance, MirrorMachine ignored, out float distance)
    {
        MirrorMachine first = null;
        distance = maxDistance;
        foreach (MirrorMachine mirror in _all)
        {
            if (mirror == ignored) continue;

            Vector2 normal = mirror.Normal;
            float approach = Vector2.Dot(direction, normal);
            if (Mathf.Abs(approach) < 0.001f) continue; // Along the glass

            Vector2 offset = (Vector2)mirror.transform.position - start;
            float way = Vector2.Dot(offset, normal) / approach;
            if (way <= 0f || way >= distance) continue;
            if (Mathf.Abs(Vector2.Dot(direction * way - offset, mirror.transform.right)) > mirror._halfLength) continue;

            first = mirror;
            distance = way;
        }
        return first;
    }

    /// <summary>
    /// The glass shines for a moment. Called at each frame by the beam on it.
    /// </summary>
    public void LightUp(Color color)
    {
        _beamColor = color;
        _litTime = Time.time;
    }

    public override bool OnDragStart()
    {
        _aim = transform.eulerAngles.z;
        return base.OnDragStart();
    }

    /// <summary>
    /// Goes to the next step, or to the angle that sends a beam to a Clicker or to another mirror if there is one before it.
    /// </summary>
    public override void OnDragRotate(float scrollDelta)
    {
        if (Mathf.Approximately(scrollDelta, 0f)) return;

        _stops.Clear();
        BeaconMachine.FindMirrorStops(this, _stops);
        LaserMachine.FindMirrorStops(this, _stops);

        // Both sides are the same: half a turn changes nothing
        _aim = AimSteps.GetNext(_aim, Mathf.Sign(scrollDelta), _turnStep, _stops, 180f);
        DOTween.Kill(transform);
        transform.DORotate(new Vector3(0f, 0f, _aim), TurnDuration).SetTarget(transform);
    }

    private void Update()
    {
        if (!IsOnScreen) return;

        float light = 1f - Mathf.Clamp01((Time.time - _litTime) / LightDuration);
        foreach (Line face in _faces) face.Color = Color.Lerp(_color, _beamColor, light);
        _glints.localPosition = new Vector3(Mathf.Sin(Time.time * GlintSpeed) * GlintRange, 0f, 0f);
    }
}
