using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A light edge around what the player would take now. HoverHalo.shader draws it. It comes and leaves softly, so several can be there at once.
/// </summary>
public class HoverHint
{
    // Room between the object and the edge, then around it for the light
    private const float Gap = 0.09f;
    private const float Margin = 0.35f;
    private const float MachineCorner = 0.3f;

    private const float ComeSpeed = 9f;
    private const float LeaveSpeed = 6f;
    private const float Whiteness = 0.4f;

    private const string MaterialName = "HoverHalo";
    private const string SortingLayer = "SomeParts";
    private const int SortingOrder = 49;

    private static readonly Color MachineColor = new Color(0.74f, 0.8f, 1f);
    private static readonly int HalfId = Shader.PropertyToID("_Half");
    private static readonly int CornerId = Shader.PropertyToID("_Corner");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int AmountId = Shader.PropertyToID("_Amount");

    private class Edge
    {
        public Transform Target;
        public MeshRenderer Renderer;
        public Rect Shape;
        public Vector2 Quad;
        public float Amount;
    }

    private readonly List<Edge> _edges = new List<Edge>();
    private readonly Stack<MeshRenderer> _free = new Stack<MeshRenderer>();
    private MaterialPropertyBlock _block;

    /// <summary>
    /// Lights up one object and lets the others go out. Call it at each frame.
    /// </summary>
    /// <param name="target">Null for nothing.</param>
    public void Show(IDraggable target)
    {
        Transform thing = target != null ? ((Component)target).transform : null;
        if (thing != null && !_edges.Exists(edge => edge.Target == thing)) Add(target, thing);

        for (int i = _edges.Count - 1; i >= 0; i--)
        {
            Edge edge = _edges[i];
            bool isGone = edge.Target == null || !edge.Target.gameObject.activeInHierarchy;
            bool isLit = !isGone && edge.Target == thing;
            edge.Amount = Mathf.MoveTowards(edge.Amount, isLit ? 1f : 0f, (isLit ? ComeSpeed : LeaveSpeed) * Time.unscaledDeltaTime);
            if (isGone || edge.Amount <= 0f && !isLit)
            {
                edge.Renderer.gameObject.SetActive(false);
                _free.Push(edge.Renderer);
                _edges.RemoveAt(i);
                continue;
            }
            Follow(edge);
        }
    }

    /// <summary>
    /// Puts everything out at once.
    /// </summary>
    public void Hide()
    {
        foreach (Edge edge in _edges)
        {
            if (edge.Renderer == null) continue;

            edge.Renderer.gameObject.SetActive(false);
            _free.Push(edge.Renderer);
        }
        _edges.Clear();
    }

    private void Add(IDraggable target, Transform thing)
    {
        Rect shape = ObjectShape.Find(thing, out bool isRound);
        Vector2 half = shape.size * 0.5f + Vector2.one * Gap;
        Edge edge = new Edge { Target = thing, Shape = shape, Quad = half + Vector2.one * Margin, Renderer = GetRenderer() };

        Color color = target is BallEntity ball && ball.Data != null ? Color.Lerp(ball.Data.color, Color.white, Whiteness) : MachineColor;
        color.a = 1f;
        _block ??= new MaterialPropertyBlock();
        _block.Clear();
        _block.SetVector(HalfId, new Vector4(half.x, half.y, edge.Quad.x, edge.Quad.y));
        _block.SetFloat(CornerId, isRound ? Mathf.Min(half.x, half.y) : MachineCorner);
        _block.SetColor(ColorId, color);
        edge.Renderer.SetPropertyBlock(_block);
        edge.Renderer.gameObject.SetActive(true);
        _edges.Add(edge);
    }

    private void Follow(Edge edge)
    {
        Transform halo = edge.Renderer.transform;
        halo.SetPositionAndRotation(edge.Target.TransformPoint(edge.Shape.center), edge.Target.rotation);
        Vector3 size = edge.Target.lossyScale;
        halo.localScale = new Vector3(edge.Quad.x * 2f * size.x, edge.Quad.y * 2f * size.y, 1f);

        edge.Renderer.GetPropertyBlock(_block);
        _block.SetFloat(AmountId, edge.Amount);
        edge.Renderer.SetPropertyBlock(_block);
    }

    private MeshRenderer GetRenderer()
    {
        while (_free.Count > 0)
        {
            MeshRenderer free = _free.Pop();
            if (free != null) return free;
        }

        GameObject halo = new GameObject("Hover", typeof(MeshFilter), typeof(MeshRenderer));
        halo.GetComponent<MeshFilter>().sharedMesh = SelectionHighlight.GetQuad();
        MeshRenderer renderer = halo.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Resources.Load<Material>(MaterialName);
        renderer.sortingLayerName = SortingLayer;
        renderer.sortingOrder = SortingOrder;
        return renderer;
    }
}
