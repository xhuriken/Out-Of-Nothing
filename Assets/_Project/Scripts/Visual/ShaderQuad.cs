using UnityEngine;

/// <summary>
/// A square of the world drawn by one material, with its own values.
/// </summary>
public sealed class ShaderQuad
{
    // The picture can shake: what covers the view is a bit larger
    private const float ViewMargin = 1.2f;

    private static readonly int HalfId = Shader.PropertyToID("_Half");
    private static readonly int AspectId = Shader.PropertyToID("_Aspect");
    private static readonly Vector3[] Corners = { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
    private static Mesh _mesh;

    private readonly MeshRenderer _renderer;

    /// <summary>
    /// Values for its shader. They show after Apply().
    /// </summary>
    public MaterialPropertyBlock Properties { get; } = new MaterialPropertyBlock();

    public bool IsShown { set => _renderer.enabled = value; }

    public ShaderQuad(string name, Material material, Transform parent, string sortingLayer, int order)
    {
        if (_mesh == null)
        {
            _mesh = new Mesh
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                vertices = Corners,
                uv = System.Array.ConvertAll(Corners, corner => (Vector2)corner + Vector2.one * 0.5f),
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
        }

        GameObject quad = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        quad.transform.SetParent(parent, false);
        quad.GetComponent<MeshFilter>().sharedMesh = _mesh;
        _renderer = quad.GetComponent<MeshRenderer>();
        _renderer.sharedMaterial = material;
        Sort(sortingLayer, order);
    }

    public void Sort(string sortingLayer, int order)
    {
        _renderer.sortingLayerName = sortingLayer;
        _renderer.sortingOrder = order;
    }

    /// <summary>
    /// Puts it in the world.
    /// </summary>
    /// <param name="half">Half of its side.</param>
    public void Place(Vector2 center, float half)
    {
        _renderer.transform.position = center;
        _renderer.transform.localScale = Vector3.one * (half * 2f);
    }

    /// <summary>
    /// Covers the view of a camera. Its shader then counts from half of the height of the view.
    /// </summary>
    public void Cover(Camera view)
    {
        Vector2 half = new Vector2(view.aspect, 1f) * ViewMargin;
        _renderer.transform.position = (Vector2)view.transform.position;
        _renderer.transform.localScale = half * (view.orthographicSize * 2f);
        Properties.SetVector(HalfId, half);
        Properties.SetFloat(AspectId, view.aspect);
    }

    public void Apply() => _renderer.SetPropertyBlock(Properties);
}
