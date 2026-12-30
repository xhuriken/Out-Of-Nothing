using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A straight part of a beam.
/// </summary>
public struct BeamSegment
{
    public Vector2 Start;
    public Vector2 End;

    /// <summary>
    /// Length of the beam before this part.
    /// </summary>
    public float Distance;

    /// <summary>
    /// Direction out of the mirror at each end, on the side of the beam. Zero without a mirror.
    /// </summary>
    public Vector2 StartNormal;
    public Vector2 EndNormal;
}

/// <summary>
/// A beam that is not drawn over the ground: the ground itself makes small waves in it and its hills catch the light.
/// See ElasticGround, which draws it.
/// </summary>
public class GroundBeam : MonoBehaviour
{
    [SerializeField] private Color _light = Color.white;
    [SerializeField, Range(0f, 1f)] private float _lightStrength = 0.3f;
    [Tooltip("Strength of the light while the player aims.")]
    [SerializeField, Range(0f, 1f)] private float _aimLightStrength = 0.8f;
    [Tooltip("Seconds between two waves of light.")]
    [SerializeField, Min(0.1f)] private float _period = 1.8f;
    [Tooltip("Seconds the beam needs to appear or go away.")]
    [SerializeField, Min(0.01f)] private float _fadeDuration = 0.4f;

    private readonly List<BeamSegment> _segments = new List<BeamSegment>();
    private float _width;
    private bool _isOn;
    private bool _isAiming;
    private float _strength;

    /// <summary>
    /// Every beam of the game that is active.
    /// </summary>
    public static readonly List<GroundBeam> All = new List<GroundBeam>();

    private void OnEnable()
    {
        _strength = 0f;
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Update()
    {
        _strength = Mathf.MoveTowards(_strength, _isOn ? 1f : 0f, Time.deltaTime / _fadeDuration);
    }

    /// <summary>
    /// Places the beam. Its waves run from the end to the start.
    /// </summary>
    public void Show(List<BeamSegment> segments, float width, bool isOn, bool isAiming)
    {
        _segments.Clear();
        _segments.AddRange(segments);
        _width = width;
        _isOn = isOn;
        _isAiming = isAiming;
    }

    /// <summary>
    /// Number of straight parts.
    /// </summary>
    public int SegmentCount => _segments.Count;

    /// <summary>
    /// Gives what the shaders need for one part, as ElasticGround.hlsl reads it.
    /// </summary>
    /// <returns>False if nothing of it can be seen.</returns>
    public bool Write(int index, out Vector4 place, out Vector4 shape, out Vector4 light, out Vector4 cuts)
    {
        BeamSegment segment = _segments[index];
        Color color = _light.linear;
        place = new Vector4(segment.Start.x, segment.Start.y, segment.End.x, segment.End.y);
        shape = new Vector4(_width * 0.5f, _strength, Mathf.Repeat(Time.time / _period, 1f), segment.Distance);
        light = new Vector4(color.r, color.g, color.b, _isAiming ? _aimLightStrength : _lightStrength);
        cuts = new Vector4(segment.StartNormal.x, segment.StartNormal.y, segment.EndNormal.x, segment.EndNormal.y);
        return _strength > 0f && CameraController.IsInView((segment.Start + segment.End) * 0.5f, Vector2.Distance(segment.Start, segment.End) * 0.5f + _width);
    }
}
