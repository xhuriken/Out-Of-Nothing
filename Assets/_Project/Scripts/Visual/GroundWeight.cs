using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A body so heavy that it bends the ground: it pulls it to itself, drags it along when it moves, lights its hills and can darken the rest.
/// The ground comes back in place behind it. It follows the scale of the body. See ElasticGround, which draws it.
/// </summary>
public class GroundWeight : MonoBehaviour
{
    [Tooltip("Distance at which the ground stops to feel the body.")]
    [SerializeField] private float _radius = 1.4f;
    [Tooltip("How much the ground is pulled to the body. Above 1.2, it would fold on itself.")]
    [SerializeField, Range(0f, 1.2f)] private float _pull = 1f;
    [Tooltip("Seconds the ground needs to come back once the body is gone.")]
    [SerializeField, Min(0.01f)] private float _returnTime = 0.15f;

    [Header("Light")]
    [SerializeField] private Color _light = Color.white;
    [SerializeField] private float _lightStrength = 1f;
    [Tooltip("Distance over which the light fades, from the radius to the body.")]
    [SerializeField] private float _lightFade = 1.4f;
    [Tooltip("How dark the ground gets around the body, under its light. At 1, only the lit hills show on black.")]
    [SerializeField, Range(0f, 1f)] private float _shade;

    // The ground cannot follow a faster body than that
    private const float MaxTrail = 3f;

    private Vector2 _groundPosition;

    /// <summary>
    /// Every weight of the game that is active.
    /// </summary>
    public static readonly List<GroundWeight> All = new List<GroundWeight>();

    /// <summary>
    /// Distance at which the ground stops to feel the body.
    /// </summary>
    public float Radius { get => _radius; set => _radius = value; }

    /// <summary>
    /// Color of its light.
    /// </summary>
    public Color Light { get => _light; set => _light = value; }

    /// <summary>
    /// Strength of its light, 0 for none.
    /// </summary>
    public float LightStrength { get => _lightStrength; set => _lightStrength = value; }

    /// <summary>
    /// Distance over which the light fades, from the radius to the body.
    /// </summary>
    public float LightFade { get => _lightFade; set => _lightFade = value; }

    private void OnEnable()
    {
        _groundPosition = transform.position;
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 trail = position - Vector2.Lerp(_groundPosition, position, 1f - Mathf.Exp(-Time.deltaTime / _returnTime));
        _groundPosition = position - Vector2.ClampMagnitude(trail, MaxTrail);
    }

    /// <summary>
    /// Gives what the shaders need, as ElasticGround.hlsl reads it.
    /// </summary>
    /// <returns>False if nothing of it can be seen.</returns>
    public bool Write(out Vector4 place, out Vector4 shape, out Vector4 light)
    {
        Vector2 position = transform.position;
        Vector2 trail = position - _groundPosition;
        float scale = Mathf.Abs(transform.lossyScale.x);
        Color color = _light.linear;
        place = new Vector4(position.x, position.y, trail.x, trail.y);
        shape = new Vector4(_radius * scale, _pull, _lightFade * scale, _shade);
        light = new Vector4(color.r, color.g, color.b, _lightStrength);
        return shape.x > 0f && CameraController.IsInView(position, shape.x + MaxTrail);
    }
}
