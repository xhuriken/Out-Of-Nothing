using UnityEngine;

/// <summary>
/// Handles the visual representation of an electric arc between two energy nodes.
/// Implements jitter for electricity effect and distance-based alpha fading.
/// It has no update of its own: the EnergyManager draws all the arcs in one loop.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class ElectricArc : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int _segmentCount = 12;
    [SerializeField] private float _jitterMagnitude = 0.15f;
    [SerializeField] private float _updateFrequency = 0.04f;

    [Header("Colors")]
    [SerializeField] private Color _activeColor = new Color(1f, 0.9f, 0f, 1f); // Golden Yellow
    [SerializeField] private Color _waitingColor = new Color(0.5f, 0.5f, 0.5f, 0.6f); // Neutral Gray

    private LineRenderer _lineRenderer;
    private Vector3[] _points;
    private Vector2 _start;
    private Vector2 _end;
    private Color _color;
    private bool _isActive;

    /// <summary>
    /// Time in seconds between two shapes of an active arc.
    /// </summary>
    public float RefreshPeriod => _updateFrequency;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.positionCount = _segmentCount;
        _points = new Vector3[_segmentCount];
    }

    /// <summary>
    /// Prepares a new arc. All the arcs share one material, so they are drawn together: the color is in the line.
    /// </summary>
    public void Initialize(Material sharedMaterial)
    {
        _lineRenderer.sharedMaterial = sharedMaterial;
    }

    /// <summary>
    /// Draws the arc between two nodes.
    /// </summary>
    /// <param name="from">First node.</param>
    /// <param name="to">Second node.</param>
    /// <param name="isActive">True if energy flows: the arc is golden and trembles. Else it is gray and straight.</param>
    /// <param name="refresh">True to give a new shape to the arc even if nothing changed.</param>
    public void Draw(in EnergyTopology.Node from, in EnergyTopology.Node to, bool isActive, bool refresh)
    {
        // A straight arc follows its nodes on every frame. An active one only moves with its trembling.
        bool hasMoved = !isActive && (from.Position != _start || to.Position != _end);
        if (_lineRenderer.enabled && isActive == _isActive && !refresh && !hasMoved) return;

        _lineRenderer.enabled = true;
        _isActive = isActive;
        _start = from.Position;
        _end = to.Position;

        UpdateFade(from.LinkRadius + to.LinkRadius);
        UpdateArcGeometry(from.BodyRadius, to.BodyRadius);
    }

    /// <summary>
    /// Hides the arc until the next Draw().
    /// </summary>
    public void Hide()
    {
        _lineRenderer.enabled = false;
    }

    /// <summary>
    /// The arc becomes transparent, then thin, as the nodes move away from each other.
    /// </summary>
    private void UpdateFade(float maxRange)
    {
        float strength = Mathf.Clamp01(1f - Vector2.Distance(_start, _end) / maxRange);

        Color color = _isActive ? _activeColor : _waitingColor;
        color.a *= strength * strength;
        if (color == _color) return;

        _color = color;
        _lineRenderer.startColor = color;
        _lineRenderer.endColor = color;
        _lineRenderer.widthMultiplier = Mathf.Clamp01(strength / 0.2f) * 0.1f;
    }

    /// <summary>
    /// Calculates the positions of the LineRenderer points between the edges of the two nodes.
    /// </summary>
    private void UpdateArcGeometry(float startRadius, float endRadius)
    {
        Vector2 direction = (_end - _start).normalized;
        Vector2 arcStart = _start + direction * startRadius;
        Vector2 arcEnd = _end - direction * endRadius;

        int last = _segmentCount - 1;
        for (int i = 0; i <= last; i++)
        {
            Vector2 point = Vector2.Lerp(arcStart, arcEnd, i / (float)last);

            // Keep endpoints locked to the hulls, jitter the middle only if the arc is active (carrying energy)
            if (_isActive && i > 0 && i < last) point += Random.insideUnitCircle * _jitterMagnitude;

            _points[i] = point;
        }
        _lineRenderer.SetPositions(_points);
    }
}
