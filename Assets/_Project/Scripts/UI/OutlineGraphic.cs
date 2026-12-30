using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A round shape of the menus. With a large radius it is a ring or a dot, very thin it is a line. It is drawn by UIOutline.shader.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class OutlineGraphic : Graphic
{
    [SerializeField, Min(0f)] private float _radius = 16f;
    [SerializeField, Min(0f)] private float _thickness = 2.5f;
    [Tooltip("Opacity of the inside.")]
    [SerializeField, Range(0f, 1f)] private float _fill;
    [Tooltip("0 for a ball, 1 for a machine, and all that is between. -1 for a plain shape.")]
    [SerializeField, Range(-1f, 1f)] private float _change = -1f;

    // Room for the smooth edge
    private const float Margin = 2f;

    /// <summary>
    /// Opacity of the inside, from 0 to 1.
    /// </summary>
    public float Fill
    {
        get => _fill;
        set
        {
            _fill = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// How much of the ball has become a machine: 0 for a ball, 1 for a machine.
    /// </summary>
    public float Change
    {
        get => _change;
        set
        {
            _change = Mathf.Clamp01(value);
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        mesh.Clear();
        AddShape(mesh, rect.center, rect.size * 0.5f, color, new Vector4(_radius, _thickness, _fill, _change));
    }

    /// <summary>
    /// Adds a round shape to a mesh.
    /// </summary>
    /// <param name="look">Radius of the corners, thickness, opacity of the inside, and how much it is a machine, -1 for a plain shape.</param>
    public static void AddShape(VertexHelper mesh, Vector2 center, Vector2 half, Color32 color, Vector4 look)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        vertex.uv1 = look;
        Vector2 outer = half + Vector2.one * Margin;
        AddQuad(mesh, vertex, center, -outer, outer, half);
    }

    /// <summary>
    /// Adds a rectangle that knows, at each point, the place from the center and half the size of its shape: the shaders of the menus draw from these two.
    /// </summary>
    public static void AddQuad(VertexHelper mesh, UIVertex vertex, Vector2 center, Vector2 from, Vector2 to, Vector2 half)
    {
        int first = mesh.currentVertCount;
        AddCorner(from.x, from.y);
        AddCorner(from.x, to.y);
        AddCorner(to.x, to.y);
        AddCorner(to.x, from.y);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);

        void AddCorner(float x, float y)
        {
            vertex.position = center + new Vector2(x, y);
            vertex.uv0 = new Vector4(x, y, half.x, half.y);
            mesh.AddVert(vertex);
        }
    }
}
