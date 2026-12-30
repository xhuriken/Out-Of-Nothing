using UnityEngine;

/// <summary>
/// Draws the fire of a fire ball, with FireBall.shader on a quad: the ring of a ball, made of flames that stay behind when it moves.
/// The Sun also puts it on a ball that is about to catch fire.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class FireLook : MonoBehaviour
{
    [SerializeField]
    [Tooltip("At this speed, the flames are at their longest.")]
    private float _fullSpeed = 14f;

    // How fast the flames follow a change of speed, per second
    private const float WindSpeed = 9f;
    private const float MaxWind = 0.9f;

    // A larger step in one frame is a jump, not a move
    private const float MaxStep = 2f;
    private const float LookRadius = 1f;
    private const float SeedRange = 40f;

    private static readonly int WindId = Shader.PropertyToID("_Wind");
    private static readonly int StrengthId = Shader.PropertyToID("_Strength");
    private static readonly int HotId = Shader.PropertyToID("_Hot");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _properties;
    private Vector2 _lastPlace;
    private Vector2 _wind;
    private float _seed;

    /// <summary>
    /// Part of the ring that burns, from 0 to 1.
    /// </summary>
    public float Strength { get; set; } = 1f;

    /// <summary>
    /// Extra heat, from 0 to 1: the fire turns white.
    /// </summary>
    public float Hot { get; set; }

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _properties = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        _lastPlace = transform.position;
        _wind = Vector2.zero;
        _seed = Random.Range(0f, SeedRange);
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        Vector2 step = (Vector2)transform.position - _lastPlace;
        _lastPlace = transform.position;
        if (step.magnitude > MaxStep) step = Vector2.zero;
        Vector2 target = Vector2.ClampMagnitude(step / (deltaTime * -_fullSpeed), 1f) * MaxWind;
        _wind = Vector2.Lerp(_wind, target, 1f - Mathf.Exp(-WindSpeed * deltaTime));
        if (!CameraController.IsInView(transform.position, LookRadius)) return;

        _properties.SetVector(WindId, (Vector2)transform.InverseTransformDirection(_wind));
        _properties.SetFloat(StrengthId, Strength);
        _properties.SetFloat(HotId, Hot);
        _properties.SetFloat(SeedId, _seed);
        _renderer.SetPropertyBlock(_properties);
    }
}
