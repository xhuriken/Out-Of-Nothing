using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the shaders need to know about a heavy body. Same fields as GroundBody in ElasticGround.hlsl, which says what they hold.
/// </summary>
public struct GroundBody
{
    /// <summary>
    /// Bytes of one body.
    /// </summary>
    public const int Size = 4 * 4 * sizeof(float);

    public Vector4 Place;
    public Vector4 Shape;
    public Vector4 Light;
    public Vector4 Form;
}

/// <summary>
/// A body so heavy that it bends the ground: it pulls it to itself or pushes it away, drags it along when it moves, lights its hills and can darken the rest.
/// The ground comes back in place behind it. It follows the scale of the body. See ElasticGround, which draws it.
/// </summary>
public class GroundWeight : MonoBehaviour
{
    [Tooltip("Distance at which the ground stops to feel the body.")]
    [SerializeField] private float _radius = 1.4f;
    [Tooltip("How much the ground is pulled to the body, or pushed away below 0. Past these limits, it would fold on itself.")]
    [SerializeField, Range(-0.8f, 1.2f)] private float _pull = 1f;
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
    private bool _isNew;

    /// <summary>
    /// Every weight of the game that is active.
    /// </summary>
    public static readonly List<GroundWeight> All = new List<GroundWeight>();

    /// <summary>
    /// Distance at which the ground stops to feel the body.
    /// </summary>
    public float Radius { get => _radius; set => _radius = value; }

    /// <summary>
    /// How much the ground is pulled to the body. Below 0, it is pushed away.
    /// </summary>
    public float Pull { get => _pull; set => _pull = value; }

    /// <summary>
    /// Color of the light on the hills around the body.
    /// </summary>
    public Color Light { get => _light; set => _light = value; }

    /// <summary>
    /// How bright the hills get around the body.
    /// </summary>
    public float LightStrength { get => _lightStrength; set => _lightStrength = value; }

    /// <summary>
    /// A part of this light, for what dims a body whatever its light is. 1 for all of it.
    /// </summary>
    public float Glow { get; set; } = 1f;

    /// <summary>
    /// How a body that is not round goes back to a circle: what to add to each place around it, as a 2 x 2 matrix by rows. Zero for a round one.
    /// </summary>
    public Vector4 Form { get; set; }

    /// <summary>
    /// Distance over which the light fades, from the radius to the body.
    /// </summary>
    public float LightFade { get => _lightFade; set => _lightFade = value; }

    /// <summary>
    /// How dark the ground gets around the body, under its light.
    /// </summary>
    public float Shade { get => _shade; set => _shade = value; }

    private void OnEnable()
    {
        // Whoever creates the body can still put it in its place: the ground starts there, without a trail
        _isNew = true;
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    /// <summary>
    /// The ground follows the body for one frame. ElasticGround calls it for every body.
    /// </summary>
    /// <param name="body">What the shaders need.</param>
    /// <returns>False if nothing of it can be seen.</returns>
    public bool Follow(float deltaTime, out GroundBody body)
    {
        Vector2 position = transform.position;
        if (_isNew) _groundPosition = position;
        _isNew = false;

        Vector2 trail = (position - _groundPosition) * Mathf.Exp(-deltaTime / _returnTime);
        trail = Vector2.ClampMagnitude(trail, MaxTrail);
        _groundPosition = position - trail;

        float scale = Mathf.Abs(transform.lossyScale.x);
        Color color = _light.linear;
        body.Place = new Vector4(position.x, position.y, trail.x, trail.y);
        body.Shape = new Vector4(_radius * scale, _pull, _lightFade * scale, _shade);
        body.Light = new Vector4(color.r, color.g, color.b, _lightStrength * Glow);
        body.Form = Form;
        return body.Shape.x > 0f && CameraController.IsInView(position, body.Shape.x + MaxTrail);
    }
}
