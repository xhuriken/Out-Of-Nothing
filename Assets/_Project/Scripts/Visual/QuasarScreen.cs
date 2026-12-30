using UnityEngine;

/// <summary>
/// Draws the meal of the black hole and the quasar over the whole view. The Quasar gives it all the values, see Quasar.shader.
/// The lengths are in units of the hole.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class QuasarScreen : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)]
    [Tooltip("Strength of the white flash. Lower it for the players who do not stand it.")]
    private float _flash = 1f;

    // The picture can shake: the quad is a bit larger than the view
    private const float ViewMargin = 1.2f;

    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int HoleId = Shader.PropertyToID("_Hole");
    private static readonly int SunId = Shader.PropertyToID("_Sun");
    private static readonly int MealId = Shader.PropertyToID("_Meal");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int JetId = Shader.PropertyToID("_Jet");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _properties;
    private Camera _camera;

    // The Sun: distance, angle, radius, heat
    public Vector4 Sun;

    // The meal: strength of the fire, length of the fire, eaten part, pulled like a drop
    public Vector4 Meal;

    // The hole: radius, heat
    public Vector4 Hole;

    // Dark, time since the birth or -1, strength of the quasar, 1 if the Sun is drawn here
    public Vector4 Phase = new Vector4(0f, -1f, 0f, 0f);

    // The ray: angle, length, half of its width, warning
    public Vector4 Jet;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _properties = new MaterialPropertyBlock();
        _camera = Camera.main;
    }

    /// <summary>
    /// Draws the current values.
    /// </summary>
    /// <param name="unit">Size of a unit of the hole in the world.</param>
    public void Draw(Vector2 center, float unit)
    {
        if (_camera != null)
        {
            float height = _camera.orthographicSize * 2f * ViewMargin;
            transform.position = (Vector2)_camera.transform.position;
            transform.localScale = new Vector3(height * _camera.aspect, height, 1f);
        }
        _properties.SetVector(CenterId, new Vector4(center.x, center.y, unit, 0f));
        _properties.SetVector(HoleId, Hole);
        _properties.SetVector(SunId, Sun);
        _properties.SetVector(MealId, Meal);
        _properties.SetVector(PhaseId, Phase);
        _properties.SetVector(JetId, Jet);
        _properties.SetFloat(FlashId, _flash);
        _renderer.SetPropertyBlock(_properties);
    }
}
