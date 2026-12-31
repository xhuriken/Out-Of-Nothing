using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A soft light inside the dust: around it, the smoke takes its color and shows its veins. It is as wide as its rectangle, goes under what it lights,
/// and only draws on the dust. It is drawn by UIPowderLight.shader. The color of the graphic is the color of the light.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PowderLight : Graphic
{
    [Tooltip("0 for no light.")]
    [SerializeField, Range(0f, 1f)] private float _strength;
    [Tooltip("The light goes down and up by itself, for what waits for the player.")]
    [SerializeField] private bool _isBreathing;

    /// <summary>
    /// How much the light shows, from 0 to 1.
    /// </summary>
    public float Strength
    {
        get => _strength;
        set
        {
            if (_strength == value) return;

            _strength = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Whether the light goes down and up by itself. Only for something new.
    /// </summary>
    public bool IsBreathing
    {
        get => _isBreathing;
        set
        {
            if (_isBreathing == value) return;

            _isBreathing = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Fades to another light, from what it shows now.
    /// </summary>
    public void Glow(Color light, float strength, float duration)
    {
        DOTween.Kill(this);

        // A light that was off has no color to leave
        if (_strength <= 0f) color = light;
        Color from = color;
        float start = _strength;
        DOVirtual.Float(0f, 1f, duration, progress =>
        {
            color = Color.Lerp(from, light, progress);
            Strength = Mathf.Lerp(start, strength, progress);
        }).SetEase(Ease.OutQuad).SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_strength <= 0f) return;

        Rect rect = GetPixelAdjustedRect();
        Vector2 half = rect.size * 0.5f;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        vertex.uv1 = new Vector4(_strength, _isBreathing ? 1f : 0f, 0f, 0f);
        OutlineGraphic.AddQuad(mesh, vertex, rect.center, -half, half, half);
    }
}
