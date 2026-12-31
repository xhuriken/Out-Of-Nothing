using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shape that the mist takes behind a panel of the menu, as points around its rectangle. It draws nothing: PowderGraphic moves the only mist there is from shape to shape.
/// It stops the mouse wherever there is mist, so the game under it gets nothing.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PowderShape : Graphic
{
    [SerializeField] private PowderGraphic _mist;
    [Tooltip("The side of the screen where it hides.")]
    [SerializeField] private PowderBody _side;
    [Tooltip("Around the rectangle, from its lower left corner: 0 and 1 are its sides. Move them in the scene.")]
    [SerializeField] private Vector2[] _points = GetSquare();

    public PowderGraphic Mist => _mist;

    public PowderBody Side => _side;

    /// <summary>
    /// The points of a square, in the order of the ones of a contour.
    /// </summary>
    public static Vector2[] GetSquare()
    {
        Vector2[] corners = { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        Vector2[] points = new Vector2[PowderContour.Count];
        int perSide = PowderContour.Count / corners.Length;
        for (int i = 0; i < points.Length; i++) points[i] = Vector2.Lerp(corners[i / perSide], corners[(i / perSide + 1) % corners.Length], i % perSide / (float)perSide);
        return points;
    }

    /// <summary>
    /// Where the mist goes to fill the shape.
    /// </summary>
    public PowderContour GetContour()
    {
        Rect rect = rectTransform.rect;
        PowderContour contour = new PowderContour(0f);
        for (int i = 0; i < _points.Length; i++) contour.Points[i] = _mist.Overflow(_mist.GetPlace(transform.TransformPoint(rect.min + rect.size * _points[i])));
        return contour;
    }

    // A panel can have mist far out of its rectangle
    protected override void Awake()
    {
        base.Awake();
        raycastPadding = Vector4.one * -10000f;
    }

    public override bool Raycast(Vector2 place, Camera eventCamera)
    {
        return RectTransformUtility.ScreenPointToWorldPointInRectangle(rectTransform, place, eventCamera, out Vector3 world) && _mist.GetDepth(world) > 0f;
    }

    protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
}
