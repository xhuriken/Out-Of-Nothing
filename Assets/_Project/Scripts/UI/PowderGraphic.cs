using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The black dust behind a part of the menu. It covers its rectangle, breaks into grains on the side it drifts to, and can keep a hole. It is drawn by UIPowder.shader.
/// The other sides must be out of the screen or under another dust. The texts of the menus only show where there is dust, so they come and leave with its grains.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PowderGraphic : Graphic
{
    [Tooltip("Where the grains leave, along one axis. The dust also comes in this direction.")]
    [SerializeField] private Vector2 _drift = Vector2.right;
    [Tooltip("Length of the fraying. The largest grains are half of it.")]
    [SerializeField, Min(1f)] private float _reach = 110f;

    // The smallest grains go this many times farther than the reach, when it rumbles
    private const float Margin = 3.4f;

    // Without tongues nor grains, the dust is solid from this part of the reach before its front
    private const float Solid = 0.6f;

    private static readonly Vector4 NoHole = new Vector4(0f, 0f, -10000f, -10000f);

    private float _openness = 1f;
    private float _rumble;
    private Vector4 _hole = NoHole;

    /// <summary>
    /// How far the front has come: 0 when it is hidden, 1 when it is in place. It can go a bit past it.
    /// </summary>
    public float Openness
    {
        get => _openness;
        set
        {
            _openness = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// How wide and ragged the front is, 0 at rest.
    /// </summary>
    public float Rumble
    {
        get => _rumble;
        set
        {
            _rumble = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Tells how much of the dust has come at a place: 0 when it is still clear, 1 when it is all dark. The hole does not count.
    /// </summary>
    /// <param name="place">World position.</param>
    public float GetCover(Vector3 place)
    {
        Rect rect = GetPixelAdjustedRect();
        float fromStart = Vector2.Dot((Vector2)rectTransform.InverseTransformPoint(place) - rect.center, _drift) + GetDepth(rect) * 0.5f;
        float front = GetDepth(rect) - (1f - _openness) * GetWay(rect);
        return Mathf.Clamp01((front - fromStart) / (_reach * Solid));
    }

    // From the edge of the screen to the front
    private float GetDepth(Rect rect) => Mathf.Abs(_drift.x) * rect.width + Mathf.Abs(_drift.y) * rect.height;

    // What the front goes through to hide or to come, with its grains
    private float GetWay(Rect rect) => GetDepth(rect) + _reach * Margin;

    /// <summary>
    /// Keeps a place clear, a rectangle with round corners. Its edge frays like the front.
    /// </summary>
    /// <param name="center">World position.</param>
    /// <param name="half">Half of its size, in the units of the dust.</param>
    /// <param name="openness">0 for no hole on this axis, 1 when it has all its size.</param>
    public void SetHole(Vector3 center, Vector2 half, Vector2 openness)
    {
        Vector4 hole = NoHole;
        if (openness.x > 0f && openness.y > 0f)
        {
            hole = (Vector2)rectTransform.InverseTransformPoint(center) - GetPixelAdjustedRect().center;
            hole.z = Mathf.Lerp(-_reach, half.x, openness.x);
            hole.w = Mathf.Lerp(-_reach, half.y, openness.y);
        }
        if (hole == _hole) return;

        _hole = hole;
        SetVerticesDirty();
    }

    /// <summary>
    /// Gives a bit of color to the smoke and to the front, for what the panel shows now.
    /// </summary>
    /// <param name="strength">0 for the black dust.</param>
    public void Tint(Color light, float strength, float duration) { }

    /// <summary>
    /// Sends a slow wave through the smoke, when what the panel shows changes.
    /// </summary>
    public void Stir() { }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        Vector2 half = rect.size * 0.5f;
        Vector2 from = -half;
        Vector2 to = half;
        from += Vector2.Min(_drift, Vector2.zero) * (_reach * Margin);
        to += Vector2.Max(_drift, Vector2.zero) * (_reach * Margin);

        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        vertex.uv1 = new Vector4(_openness, _reach, _rumble, Mathf.Repeat(transform.GetSiblingIndex() * 7.3f + rect.width * 0.013f, 50f));
        vertex.uv2 = new Vector4(_drift.x, _drift.y, GetWay(rect), 0f);
        vertex.uv3 = _hole;

        mesh.Clear();
        OutlineGraphic.AddQuad(mesh, vertex, rect.center, from, to, half);
    }
}
