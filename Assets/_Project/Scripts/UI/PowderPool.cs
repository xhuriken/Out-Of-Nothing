using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The black dust under the score. It joins a round box around each thing it holds: the number, the sign of the wish and the notice.
/// A box follows what it holds: the dust comes fast, and leaves slowly. It is one quad on its own canvas, drawn by UIPowderPool.shader.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PowderPool : Graphic
{
    [SerializeField] private TMP_Text _number;
    [SerializeField] private WishSign _sign;
    [SerializeField] private NewsNotice _notice;
    [Tooltip("Length of the fraying. The largest grains are half of it.")]
    [SerializeField, Min(1f)] private float _reach = 34f;
    [Tooltip("Dust between what it holds and the fraying.")]
    [SerializeField, Min(0f)] private float _room = 13f;

    // The smallest grains go this many times farther than the reach
    private const float Margin = 2.4f;

    // A line of text is higher than its capitals
    private const float CapitalPart = 0.62f;

    private const float ComeSpeed = 9f;
    private const float LeaveSpeed = 3f;
    private const float Still = 0.05f; // In pixels

    /// <summary>
    /// The dust around one thing. Its two corners cross each other when it is closed, so far that it has no grain left.
    /// </summary>
    private struct Box
    {
        public Vector2 From;
        public Vector2 To;
        public bool IsOpen;

        public readonly Vector4 Shape
        {
            get
            {
                Vector2 center = (From + To) * 0.5f;
                Vector2 half = (To - From) * 0.5f;
                return new Vector4(center.x, center.y, half.x, half.y);
            }
        }
    }

    private Box _numberBox;
    private Box _signBox;
    private Box _noticeBox;

    private float Closed => 2f * _reach;

    // After the texts and the sign of this frame
    private void LateUpdate()
    {
        // Behind an open tab the score is hidden
        if (!Application.isPlaying || canvasRenderer.GetInheritedAlpha() <= 0f) return;

        Bounds text = _number.textBounds;
        Vector2 size = new Vector2(text.size.x, text.size.y * CapitalPart);
        bool isMoving = Follow(ref _numberBox, _number.transform, new Rect((Vector2)text.center - size * 0.5f, size));
        isMoving |= Follow(ref _signBox, _sign.transform, _sign.Extent);
        isMoving |= Follow(ref _noticeBox, _notice.transform, _notice.Extent);
        if (isMoving) SetVerticesDirty();
    }

    /// <summary>
    /// Moves a box toward what it holds. Tells if it moved.
    /// </summary>
    /// <param name="extent">In the space of the holder. Empty when there is nothing: the box closes on itself.</param>
    private bool Follow(ref Box box, Transform holder, Rect extent)
    {
        bool isWanted = extent.width > 0f;
        if (!isWanted && !box.IsOpen) return false;

        Vector2 center = isWanted ? rectTransform.InverseTransformPoint(holder.TransformPoint(extent.center)) : (box.From + box.To) * 0.5f;
        Vector2 half = isWanted ? extent.size * 0.5f + Vector2.one * _room : Vector2.one * -Closed;
        if (!box.IsOpen)
        {
            box.From = center + Vector2.one * Closed;
            box.To = center - Vector2.one * Closed;
            box.IsOpen = true;
        }

        Vector2 from = center - half;
        Vector2 to = center + half;
        bool isMoving = Move(ref box.From.x, from.x, -1f) | Move(ref box.From.y, from.y, -1f) | Move(ref box.To.x, to.x, 1f) | Move(ref box.To.y, to.y, 1f);
        if (isMoving || isWanted) return isMoving;

        box.IsOpen = false;
        return true;
    }

    /// <summary>
    /// Moves one side of a box, unless it is there already.
    /// </summary>
    /// <param name="outside">The direction in which this side gains ground.</param>
    private static bool Move(ref float side, float target, float outside)
    {
        float left = target - side;
        if (Mathf.Abs(left) < Still) return false;

        side += left * (1f - Mathf.Exp(-(left * outside > 0f ? ComeSpeed : LeaveSpeed) * Time.deltaTime));
        return true;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!_numberBox.IsOpen && !_signBox.IsOpen && !_noticeBox.IsOpen) return;

        Vector2 from = Vector2.positiveInfinity;
        Vector2 to = Vector2.negativeInfinity;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        vertex.uv1 = Add(_numberBox);
        vertex.uv2 = Add(_signBox);
        vertex.uv3 = Add(_noticeBox);

        Vector2 margin = Vector2.one * (_reach * Margin);
        OutlineGraphic.AddQuad(mesh, vertex, Vector2.zero, from - margin, to + margin, new Vector2(_reach, 0f));

        Vector4 Add(Box box)
        {
            if (!box.IsOpen) return new Vector4(0f, 0f, -Closed, -Closed);

            from = Vector2.Min(from, Vector2.Min(box.From, box.To));
            to = Vector2.Max(to, Vector2.Max(box.From, box.To));
            return box.Shape;
        }
    }
}
