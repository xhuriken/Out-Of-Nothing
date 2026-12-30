using UnityEngine;
using DG.Tweening;

/// <summary>
/// Handles a single jittery line segment between two selected things for the crafting system.
/// Features high-fidelity spawn and despawn animations where endpoints grow outward from/shrink back to the midpoint.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class CraftArc : MonoBehaviour
{
    private LineRenderer _lineRenderer;
    private Component _start;
    private Component _end;
    
    private int _segments;
    private float _jitterMagnitude;
    private float _updateFrequency;
    
    private float _nextUpdateTime;
    private Vector3[] _jitterOffsets;

    private float _animProgress = 0f;
    private float _initialWidthMultiplier;
    private bool _isDestroying = false;
    private bool _isAnchoredOnStart;

    private Vector3 _lastStartPos;
    private Vector3 _lastEndPos;
    private float _startRadius;
    private float _endRadius;

    /// <summary>
    /// Gets the ball or the machine this line segment starts from.
    /// </summary>
    public Component From => _start;

    /// <summary>
    /// Gets the ball or the machine this line segment ends on.
    /// </summary>
    public Component To => _end;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _initialWidthMultiplier = _lineRenderer.widthMultiplier;
        _lineRenderer.widthMultiplier = 0f; // Start completely thin
    }

    /// <summary>
    /// Sets up the line segment between two selected things and initiates its spawn animation.
    /// </summary>
    public void Setup(Component start, Component end, int segments, float jitter, float frequency)
    {
        _start = start;
        _end = end;
        _segments = segments;
        _jitterMagnitude = jitter;
        _updateFrequency = frequency;

        _isAnchoredOnStart = CraftingManager.Instance.DetermineAnchorOnStart(start, end);

        _startRadius = GetRadius(start);
        _endRadius = GetRadius(end);

        if (_lineRenderer.positionCount != segments)
        {
            _lineRenderer.positionCount = segments;
            _jitterOffsets = new Vector3[segments];
        }

        // snapy spawn animation: animate _animProgress from 0 to 1
        DOTween.Kill(this);
        _animProgress = 0f;
        DOTween.To(() => _animProgress, x => _animProgress = x, 1f, 0.25f)
            .SetEase(Ease.OutQuad)
            .SetTarget(this)
            .SetLink(gameObject);
    }

    /// <summary>
    /// Initiates the despawn animation (shrinking back to midpoint) and destroys the line object on complete.
    /// </summary>
    public void Despawn()
    {
        if (_isDestroying) return;
        _isDestroying = true;
        _isAnchoredOnStart = CraftingManager.Instance.DetermineAnchorOnStart(_start, _end);

        DOTween.Kill(this);
        DOTween.To(() => _animProgress, x => _animProgress = x, 0f, 0.2f)
            .SetEase(Ease.InQuad)
            .SetTarget(this)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                Destroy(gameObject);
            });
    }

    private void LateUpdate()
    {
        UpdateJitter();
        UpdateGeometry();
    }

    private void UpdateJitter()
    {
        if (Time.time < _nextUpdateTime) return;
        
        _nextUpdateTime = Time.time + _updateFrequency;
        
        for (int i = 1; i < _segments - 1; i++)
        {
            _jitterOffsets[i] = (Vector3)Random.insideUnitCircle * _jitterMagnitude;
        }
    }

    private void UpdateGeometry()
    {
        // An end that left the game stays where it was last seen
        if (IsInGame(_start)) _lastStartPos = _start.transform.position;
        if (IsInGame(_end)) _lastEndPos = _end.transform.position;

        Vector3 pos1 = _lastStartPos;
        Vector3 pos2 = _lastEndPos;

        // Hide if the two ends overlap too much (only if not already destroying)
        if (!_isDestroying && Vector2.Distance(pos1, pos2) < (_startRadius + _endRadius) * 0.8f)
        {
            _lineRenderer.enabled = false;
            return;
        }

        _lineRenderer.enabled = true;

        Vector3 dir = (pos2 - pos1);
        float distance = dir.magnitude;
        dir = distance > 0.001f ? dir.normalized : Vector3.right;

        Vector3 startPos = pos1 + dir * _startRadius;
        Vector3 endPos = pos2 - dir * _endRadius;

        Vector3 currentStart;
        Vector3 currentEnd;

        // The anchor is the end that the line grows from, and shrinks back to
        if (_isAnchoredOnStart)
        {
            // Start is the anchor. Grow/shrink from startPos to endPos.
            currentStart = startPos;
            currentEnd = Vector3.Lerp(startPos, endPos, _animProgress);
        }
        else
        {
            // End is the anchor. Grow/shrink from endPos to startPos.
            currentStart = Vector3.Lerp(endPos, startPos, _animProgress);
            currentEnd = endPos;
        }

        // Adjust line thickness
        _lineRenderer.widthMultiplier = _initialWidthMultiplier * _animProgress;

        for (int i = 0; i < _segments; i++)
        {
            float t = i / (float)(_segments - 1);
            Vector3 point = Vector3.Lerp(currentStart, currentEnd, t);

            if (i > 0 && i < _segments - 1)
            {
                point += _jitterOffsets[i] * _animProgress;
            }

            _lineRenderer.SetPosition(i, point);
        }
    }

    /// <summary>
    /// Tells if an end is still in the scene. A ball sent back to its pool still exists, but far away and disabled.
    /// </summary>
    private static bool IsInGame(Component end)
    {
        return end != null && end.gameObject.activeInHierarchy;
    }

    /// <summary>
    /// The line stops at the edge of what it links.
    /// </summary>
    private static float GetRadius(Component end)
    {
        return end is MachineEntity machine ? machine.PhysicalRadius : ((BallEntity)end).Data.radius;
    }
}
