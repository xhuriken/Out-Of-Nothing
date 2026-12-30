using UnityEngine;

/// <summary>
/// Draws the fusion of two Suns and the pulsar over the whole view. The Pulsar gives it all the values, see Pulsar.shader.
/// The lengths are in units of the Suns.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class PulsarScreen : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)]
    [Tooltip("Strength of the white flash. Lower it for the players who do not stand it.")]
    private float _flash = 1f;

    /// <summary>
    /// The most rings that show at once.
    /// </summary>
    public const int MaxRings = 4;

    // The picture can shake: the quad is a bit larger than the view
    private const float ViewMargin = 1.2f;

    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int SunsId = Shader.PropertyToID("_Suns");
    private static readonly int BodyId = Shader.PropertyToID("_Body");
    private static readonly int DanceId = Shader.PropertyToID("_Dance");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int StarId = Shader.PropertyToID("_Star");
    private static readonly int BeatsId = Shader.PropertyToID("_Beats");
    private static readonly int RingsId = Shader.PropertyToID("_Rings");
    private static readonly int ForceId = Shader.PropertyToID("_Force");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _properties;
    private Camera _camera;

    /// <summary>
    /// Places of the two Suns.
    /// </summary>
    public Vector4 Suns { get; set; }

    /// <summary>
    /// Radius of the first Sun, of the second one, how much they melt together, heat.
    /// </summary>
    public Vector4 Body { get; set; }

    /// <summary>
    /// Length of the arms of fire, angle, strength of the waves, circles that fall.
    /// </summary>
    public Vector4 Dance { get; set; }

    /// <summary>
    /// Dark, time since the birth or -1, 1 while the bodies show, time since a shock or -1.
    /// </summary>
    public Vector4 Phase { get; set; } = new Vector4(0f, -1f, 1f, -1f);

    /// <summary>
    /// Force of the shock, from 0 to 1.
    /// </summary>
    public float Force { get; set; } = 1f;

    /// <summary>
    /// How dark the rest of the game is, from 0 to 1.
    /// </summary>
    public float Dimming { get; set; }

    /// <summary>
    /// Radius of the star, beat, missed beat, strength.
    /// </summary>
    public Vector4 Star { get; set; }

    /// <summary>
    /// Radius of the circles of the next two beats, then their strength.
    /// </summary>
    public Vector4 Beats { get; set; }

    /// <summary>
    /// The rings of the beats: radius, strength, 1 for a good one.
    /// </summary>
    public Vector4[] Rings { get; } = new Vector4[MaxRings];

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _properties = new MaterialPropertyBlock();
        _camera = Camera.main;
    }

    /// <summary>
    /// Draws the current values.
    /// </summary>
    /// <param name="unit">Size of a unit in the world.</param>
    public void Draw(Vector2 center, float unit)
    {
        if (_camera != null)
        {
            float height = _camera.orthographicSize * 2f * ViewMargin;
            transform.position = (Vector2)_camera.transform.position;
            transform.localScale = new Vector3(height * _camera.aspect, height, 1f);
        }
        _properties.SetVector(CenterId, new Vector4(center.x, center.y, unit, Dimming));
        _properties.SetVector(SunsId, Suns);
        _properties.SetVector(BodyId, Body);
        _properties.SetVector(DanceId, Dance);
        _properties.SetVector(PhaseId, Phase);
        _properties.SetVector(StarId, Star);
        _properties.SetVector(BeatsId, Beats);
        _properties.SetVectorArray(RingsId, Rings);
        _properties.SetFloat(ForceId, Force);
        _properties.SetFloat(FlashId, _flash);
        _renderer.SetPropertyBlock(_properties);
    }
}
