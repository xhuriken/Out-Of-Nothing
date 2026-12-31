using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The rail of a slider: a row of small balls. They light up behind the knob, and swell when it comes over them. The one in the middle can be larger, to show a default value.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class BeadRail : Graphic
{
    [SerializeField, Min(2)] private int _count = 15;
    [SerializeField, Min(0.5f)] private float _radius = 2.5f;
    [Tooltip("How many times larger the ball in the middle is.")]
    [SerializeField, Min(1f)] private float _middle = 1f;
    [Tooltip("Color of the balls in front of the knob. Behind it they have the color of the graphic.")]
    [SerializeField] private Color _restColor = new Color(0.2f, 0.22f, 0.36f);

    private const float Swell = 1.5f;

    // How far the knob is felt, as a part of the space between two balls
    private const float Feel = 1.6f;

    private float _knob;

    /// <summary>
    /// How many balls it has, at least two.
    /// </summary>
    public int Count
    {
        set
        {
            _count = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Place of the knob, from 0 to 1.
    /// </summary>
    public float Knob
    {
        set
        {
            _knob = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        mesh.Clear();
        for (int i = 0; i < _count; i++)
        {
            float part = i / (_count - 1f);
            float away = (part - _knob) * (_count - 1) / Feel;
            float radius = _radius * (i * 2 == _count - 1 ? _middle : 1f) * (1f + Swell * Mathf.Exp(-away * away));
            Color bead = part <= _knob ? color : _restColor;
            bead.a *= color.a;
            OutlineGraphic.AddShape(mesh, new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, part), rect.center.y), Vector2.one * radius, bead, new Vector4(radius, 0f, 1f, -1f));
        }
    }
}
