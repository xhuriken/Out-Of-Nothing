using UnityEngine;
using UnityEngine.Serialization;
using DG.Tweening;

/// <summary>
/// Represents the border of the map. All object inside must bounce on collision.
/// </summary>
[RequireComponent(typeof(EdgeCollider2D))]
public class GameZone : MonoBehaviour
{
    // The global instance singleton
    public static GameZone Instance { get; private set; }

    [Header("Zone Settings")]
    [Tooltip("Height of the zone. Its width follows with the ratio.")]
    [FormerlySerializedAs("_height")]
    [SerializeField, Range(6f, 200f)] private float _size = 20f;
    [Tooltip("Width of the zone for a height of 1. It takes the shape of the screen by itself. A saved world keeps its own.")]
    [SerializeField] private float _ratio = 1.775f;
    [Tooltip("Draws the walls and what is outside of them.")]
    [SerializeField] private Renderer _outside;
    [SerializeField] private float _tickness = 0.1f;

    [Tooltip("How much the thickness increases relative to the scale expansion multiplier (0 = no growth, 1 = proportional growth).")]
    [SerializeField] private float _thicknessExpansionFactor = 1.0f;

    [Header("Debug")]
    [SerializeField] private bool _enableDebugLogs = false;

    // A thin wall pushes out a ball that is crushed past its line. This deep, it always pushes back inside.
    private const float WallDepth = 20f;

    private static readonly int ZoneHalfSizeId = Shader.PropertyToID("_ZoneHalfSize");
    private static readonly int WallThicknessId = Shader.PropertyToID("_WallThickness");

    private EdgeCollider2D _edgeCollider;
    private MaterialPropertyBlock _outsideProperties;

    // Height at the start of a new world
    private float _startHeight;
    private float _startThickness;

    // Size the zone is growing to: x = width, y = height, z = thickness.
    // Equal to the current size when no expansion is running.
    private Vector3 _targetSize;

    public float Width => _size * _ratio;
    public float Height => _size;
    public float Thickness => _tickness;

    /// <summary>
    /// Size the zone will have once the running expansion ends (x = width, y = height, z = thickness).
    /// This is the size to save: the current one can be halfway through an animation.
    /// </summary>
    public Vector3 TargetSize => _targetSize;

    /// <summary>
    /// Size of the zone in a new world (x = width, y = height, z = thickness). It keeps the shape of the current one.
    /// </summary>
    public Vector3 StartSize => new Vector3(_startHeight * _ratio, _startHeight, _startThickness);

    /// <summary>
    /// How many times higher the zone is than at the start of a new world, once the running expansion ends.
    /// </summary>
    public float Growth => _targetSize.y / _startHeight;

    /// <summary>
    /// The part of the growth that the black hole made with its pushes. The white balls made the rest.
    /// </summary>
    public float PushGrowth { get; set; } = 1f;

    /// <summary>
    /// Sets the zone size immediately and stops any running expansion.
    /// </summary>
    public void SetSize(float width, float height, float thickness)
    {
        DOTween.Kill(this);
        ZoneWave.Stop();
        _targetSize = new Vector3(width, height, thickness);
        ApplySize(_targetSize);
    }

    private void ApplySize(Vector3 size)
    {
        _size = size.y;
        _ratio = size.x / size.y;
        _tickness = size.z;
        UpdateBoundaries();
    }

    // Limits properties for easy access
    // Left = minX, Right = maxX, Top = maxY, Bottom = minY
    // We must substract the tickness of the _renderer for better alignement
    public float MinX => -Width / 2f + _tickness;
    public float MaxX => Width / 2f - _tickness;
    public float MinY => -Height / 2f + _tickness;
    public float MaxY => Height / 2f - _tickness;

    /// <summary>
    /// Brings a position back between the walls, at least this far from them.
    /// </summary>
    public Vector3 Clamp(Vector3 position, float margin)
    {
        position.x = Mathf.Clamp(position.x, MinX + margin, MaxX - margin);
        position.y = Mathf.Clamp(position.y, MinY + margin, MaxY - margin);
        return position;
    }

    private void Awake()
    {
        // Singleton pattern: if an instance already exists, destroy this one
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        // Set the instance to this object
        Instance = this;
        // not useful for now
        // DontDestroyOnLoad(gameObject);

        _edgeCollider = GetComponent<EdgeCollider2D>();
        if (Camera.main != null) _ratio = Camera.main.aspect;
        _startHeight = _size;
        _startThickness = _tickness;
        _targetSize = new Vector3(Width, Height, _tickness);
        UpdateBoundaries();
    }

    /// <summary>
    /// Unity Editor method called when a script is loaded or a value is changed in the Inspector.
    /// Ensures boundaries are updated immediately when tweaking size in the Editor.
    /// </summary>
    private void OnValidate()
    {
        if (_edgeCollider == null)
        {
            _edgeCollider = GetComponent<EdgeCollider2D>();
        }

#if UNITY_EDITOR
        if (!Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene))
        {
            Vector2 screen = UnityEditor.Handles.GetMainGameViewSize();
            _ratio = screen.x / screen.y;
        }
#endif
        _targetSize = new Vector3(Width, Height, _tickness);
        UpdateBoundaries();
    }

    /// <summary>
    /// Updates the EdgeCollider2D points to form a closed rectangle based on current dimensions.
    /// The line runs in the middle of the wall, outside of the zone, and its radius brings the surface of the wall to the border.
    /// </summary>
    public void UpdateBoundaries()
    {
        if (_edgeCollider == null)
        {
            return;
        }

        // Update the rendering to match with size
        _outsideProperties ??= new MaterialPropertyBlock();
        _outside.GetPropertyBlock(_outsideProperties);
        _outsideProperties.SetVector(ZoneHalfSizeId, new Vector2(Width, Height) / 2f);
        _outsideProperties.SetFloat(WallThicknessId, _tickness);
        _outside.SetPropertyBlock(_outsideProperties);

        // Define the 5 points to create a closed rectangular loop
        Vector2[] boundaryPoints = new Vector2[5];
        boundaryPoints[0] = new Vector2(MinX - WallDepth, MaxY + WallDepth); // Top Left
        boundaryPoints[1] = new Vector2(MaxX + WallDepth, MaxY + WallDepth); // Top Right
        boundaryPoints[2] = new Vector2(MaxX + WallDepth, MinY - WallDepth); // Bottom Right
        boundaryPoints[3] = new Vector2(MinX - WallDepth, MinY - WallDepth); // Bottom Left
        boundaryPoints[4] = boundaryPoints[0]; // Top Left (close loop)

        _edgeCollider.points = boundaryPoints;
        _edgeCollider.edgeRadius = WallDepth;
    }


    /// <summary>
    /// Finds the side of the zone that is the closest to a position.
    /// </summary>
    /// <param name="position">World position.</param>
    /// <param name="distance">Distance to that side. It is negative past the wall.</param>
    /// <returns>Direction of that side.</returns>
    public Vector3 GetNearestSide(Vector3 position, out float distance)
    {
        // Convert world position to local position to correctly compare with MinX/MaxX/etc.
        Vector3 localPos = transform.InverseTransformPoint(position);

        // Compute distances between each side and the local position
        float dLeft = localPos.x - MinX;
        float dRight = MaxX - localPos.x;
        float dBottom = localPos.y - MinY;
        float dTop = MaxY - localPos.y;

        // search the minimal value between those 4 distances
        float min = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBottom, dTop));
        distance = min;

        return min switch
        {
            _ when min == dLeft => new Vector3(-1f, 0f, 1f),
            _ when min == dRight => new Vector3(1f, 0f, 1f),
            _ when min == dBottom => new Vector3(0f, -1f, 1f),
            _ => new Vector3(0f, 1f, 1f) // Top
        };
    }

    /// <summary>
    /// Gets how far a position is from one side of the zone.
    /// </summary>
    /// <param name="side">Direction of that side, as GetNearestSide gives it.</param>
    public float GetDistance(Vector3 position, Vector2 side)
    {
        Vector2 corner = side.x + side.y > 0f ? new Vector2(MaxX, MaxY) : new Vector2(MinX, MinY);
        return Vector2.Dot(corner - (Vector2)transform.InverseTransformPoint(position), side);
    }

    /// <summary>
    /// Smoothly expands the scale of the playfield boundaries by a multiplier using DOTween.
    /// Expansions add up: a second call multiplies the size the first one was growing to.
    /// </summary>
    /// <param name="waveCenter">Where a wave starts and pushes the walls (see ZoneWave), none to only slide them.</param>
    /// <param name="isPush">True when the black hole does it.</param>
    public void ExpandScale(float multiplier, float duration = 1.5f, Vector2? waveCenter = null, bool isPush = false)
    {
        if (isPush) PushGrowth *= multiplier;
        Vector2 from = new Vector2(Width, Height) / 2f;
        float thicknessMultiplier = 1f + (multiplier - 1f) * _thicknessExpansionFactor;
        _targetSize = Vector3.Scale(_targetSize, new Vector3(multiplier, multiplier, thicknessMultiplier));

        if (waveCenter.HasValue) ZoneWave.Run(waveCenter.Value, from, (Vector2)_targetSize / 2f);
        else ZoneWave.Stop();

        DOTween.Kill(this);
        DOTween.To(() => new Vector3(Width, Height, _tickness), ApplySize, _targetSize, duration)
            .SetEase(waveCenter.HasValue ? Ease.InQuad : Ease.OutQuad) // The real walls start slowly, so they are not far ahead of the wave
            .SetTarget(this);
    }
}
