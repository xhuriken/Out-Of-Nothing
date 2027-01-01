using UnityEngine;

/// <summary>
/// Shows that an object is selected: arcs that turn around its real shape. SelectionHalo.shader draws them, so it costs nothing once it is there.
/// </summary>
public class SelectionHighlight : MonoBehaviour
{
    // Room between the object and the arcs, then around them for the light
    private const float Gap = 0.15f;
    private const float Margin = 0.45f;
    private const float MachineCorner = 0.3f;

    private const string SortingLayer = "SomeParts";
    private const int SortingOrder = 50;

    private static readonly int HalfId = Shader.PropertyToID("_Half");
    private static readonly int CornerId = Shader.PropertyToID("_Corner");
    private static readonly int BirthId = Shader.PropertyToID("_Birth");
    private static readonly Vector2[] BoxCorners = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };

    private static Mesh _quad;

    private GameObject _halo;

    /// <summary>
    /// Draws the arcs around the object.
    /// </summary>
    public void Setup(Material material)
    {
        Rect shape = ObjectShape.Find(transform, out bool isRound);
        Vector2 half = shape.size * 0.5f + Vector2.one * Gap;
        Vector2 quad = half + Vector2.one * Margin;

        _halo = new GameObject("Selection", typeof(MeshFilter), typeof(MeshRenderer));
        _halo.transform.SetParent(transform, false);
        _halo.transform.localPosition = shape.center;
        _halo.transform.localScale = new Vector3(quad.x * 2f, quad.y * 2f, 1f);
        _halo.GetComponent<MeshFilter>().sharedMesh = GetQuad();

        MeshRenderer renderer = _halo.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerName = SortingLayer;
        renderer.sortingOrder = SortingOrder;

        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        properties.SetVector(HalfId, new Vector4(half.x, half.y, quad.x, quad.y));
        properties.SetFloat(CornerId, isRound ? Mathf.Min(half.x, half.y) : MachineCorner);
        properties.SetFloat(BirthId, Time.timeSinceLevelLoad);
        renderer.SetPropertyBlock(properties);
    }

    private void OnDestroy()
    {
        if (_halo != null) Destroy(_halo);
    }

    /// <summary>
    /// Gets a square of one unit, centered, for what a shader draws around an object.
    /// </summary>
    public static Mesh GetQuad()
    {
        if (_quad != null) return _quad;

        _quad = new Mesh
        {
            vertices = System.Array.ConvertAll(BoxCorners, corner => (Vector3)corner),
            uv = System.Array.ConvertAll(BoxCorners, corner => corner + Vector2.one * 0.5f),
            triangles = new[] { 0, 2, 1, 0, 3, 2 }
        };
        return _quad;
    }
}
