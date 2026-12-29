using Shapes;
using UnityEngine;

/// <summary>
/// Controls the size and properties of the black hole's visual renders (Shapes Disc and Sprite Shaders) relative to the radius.
/// </summary>
public class BlackHoleVisuals : MonoBehaviour
{
    [Header("Visual References")]
    [Tooltip("The attraction zone: the hole pulls the ground and lights it, as far as it pulls the balls.")]
    public GroundWeight Ground;

    [Tooltip("The background Shapes Disc component.")]
    public Disc BackgroundDisc;

    [Tooltip("The shader visual sprite renderer.")]
    public SpriteRenderer ShaderRenderer;

    [Header("Visual Offsets")]
    [SerializeField]
    [Tooltip("Offset added to _gRadius for the Main Disc radius.")]
    private float _mainDiscOffset = -0.54f;

    [SerializeField]
    [Tooltip("Offset added to _gRadius for the Background Disc radius.")]
    private float _backgroundOffset = 0.09f;

    [SerializeField]
    [Tooltip("Offset added to _gRadius for the BlackHoleShader _BlackHoleRadius.")]
    private float _shaderOffset = -0.1f;

    [SerializeField]
    [Tooltip("Offset added to _gRadius for the radius of the ground.")]
    private float _attractShaderOffset = 2.5f;

    /// <summary>
    /// Gets the offset added to _gRadius for the Main Disc radius.
    /// </summary>
    public float MainDiscOffset => _mainDiscOffset;

    /// <summary>
    /// Gets the offset added to _gRadius for the radius of the ground.
    /// </summary>
    public float AttractShaderOffset => _attractShaderOffset;

    private BlackHole _blackHole;
    private Disc _renderer;
    private float _mainDiscThickness;
    private MaterialPropertyBlock _propBlock;

    /// <summary>
    /// How open the black disc is: 0 shows nothing, 1 its real size.
    /// </summary>
    public float Opening { get; private set; } = 1f;

    /// <summary>
    /// The same for what shows inside the black disc. It opens after it in the birth.
    /// </summary>
    public float Inside { get; private set; } = 1f;

    /// <summary>
    /// How far the ground feels the hole: 0 for not at all, 1 for its real distance. The ground feels it before it opens.
    /// </summary>
    public float GroundReach { get; private set; } = 1f;

    /// <summary>
    /// Initializes cached physical values and performs auto-find references.
    /// </summary>
    private void Awake()
    {
        _blackHole = GetComponent<BlackHole>();
        _propBlock = new MaterialPropertyBlock();
        
        AutoFindReferences();
    }

    /// <summary>
    /// Subscribes to the radius change event.
    /// </summary>
    private void OnEnable()
    {
        if (_blackHole != null)
        {
            _blackHole.OnRadiusChanged += UpdateVisuals;
            UpdateVisuals(_blackHole.GRadius);
        }
    }

    /// <summary>
    /// Unsubscribes from the radius change event.
    /// </summary>
    private void OnDisable()
    {
        if (_blackHole != null)
        {
            _blackHole.OnRadiusChanged -= UpdateVisuals;
        }
    }

    /// <summary>
    /// Opens or closes the hole, whatever its radius is.
    /// </summary>
    /// <param name="opening">See Opening.</param>
    /// <param name="inside">See Inside.</param>
    /// <param name="groundReach">See GroundReach.</param>
    public void Open(float opening, float inside, float groundReach)
    {
        Opening = opening;
        Inside = inside;
        GroundReach = groundReach;
        UpdateVisuals(_blackHole.GRadius);
    }

    /// <summary>
    /// Synchronizes the visual rendering using pure additive differences, then opens it as much as the hole is.
    /// Also works on a copy of the prefab that never woke up.
    /// </summary>
    public void UpdateVisuals(float currentGRadius)
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<Disc>();
            _mainDiscThickness = _renderer.Thickness;
        }

        if (_blackHole == null || !_blackHole.OverrideMainDisc)
        {
            _renderer.Radius = Mathf.Max(0.01f, currentGRadius + _mainDiscOffset) * Inside;
            _renderer.Thickness = _mainDiscThickness * Inside;
        }

        if (BackgroundDisc != null)
        {
            BackgroundDisc.Radius = Mathf.Max(0.01f, currentGRadius + _backgroundOffset) * Opening;
        }

        if (_blackHole == null || !_blackHole.OverrideAttractShader)
        {
            SetAttractShaderRadius((currentGRadius + _attractShaderOffset) * GroundReach);
        }

        if (ShaderRenderer != null)
        {
            if (_propBlock == null)
            {
                _propBlock = new MaterialPropertyBlock();
            }
            _propBlock.Clear();
            ShaderRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetFloat("_BlackHoleRadius", Mathf.Max(0.01f, currentGRadius + _shaderOffset) * Inside);
            ShaderRenderer.SetPropertyBlock(_propBlock);
        }
    }

    /// <summary>
    /// Explicitly sets how far the ground feels the hole.
    /// </summary>
    public void SetAttractShaderRadius(float radius)
    {
        if (Ground != null)
        {
            Ground.Radius = Mathf.Max(0f, radius);
        }
    }

    /// <summary>
    /// Synchronizes visuals in real-time in the editor during play mode.
    /// </summary>
    private void OnValidate()
    {
        if (Application.isPlaying && _blackHole != null)
        {
            UpdateVisuals(_blackHole.GRadius);
        }
    }

    /// <summary>
    /// Automatically finds child references when reset in the editor.
    /// </summary>
    private void Reset()
    {
        AutoFindReferences();
    }

    /// <summary>
    /// Searches child objects for the required visual components.
    /// </summary>
    public void AutoFindReferences()
    {
        if (Ground == null)
        {
            Ground = GetComponent<GroundWeight>();
        }

        if (ShaderRenderer == null)
        {
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.name.Contains("BlackHoleShader") || sr.name.Contains("Shader"))
                {
                    ShaderRenderer = sr;
                    break;
                }
            }
        }

        if (BackgroundDisc == null)
        {
            var parentDisc = GetComponent<Disc>();
            foreach (var disc in GetComponentsInChildren<Disc>(true))
            {
                if (disc != parentDisc)
                {
                    BackgroundDisc = disc;
                    break;
                }
            }
        }
    }
}
