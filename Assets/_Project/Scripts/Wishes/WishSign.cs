using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The only sign of the wish of Nothing on the screen: a small ball under the score, of the wanted color, with an outline that fills.
/// A dream is a grey dashed ring until the player finds the ball. A pace has one part for each measure, and a white dot that turns with the measure.
/// An order has no outline: the next ball is large, and the ones after it wait in a line. A feast is only its white outline.
/// Pointing at it makes Nothing repeat its wish. It is one small mesh, on its own canvas.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class WishSign : Graphic, IPointerEnterHandler
{
    [SerializeField] private WishManager _manager;

    [Header("Size, in pixels of the reference screen")]
    [SerializeField] private float _outlineRadius = 25f;
    [SerializeField] private float _outlineThickness = 4f;
    [SerializeField] private float _ballRadius = 11.5f;
    [SerializeField] private float _ballThickness = 5f;

    // Shapes
    private const float Smooth = 1f; // Soft edge
    private const float PartGap = 0.18f; // Between two parts of the outline, in radians
    private const float RadiansPerStep = 0.2f;
    private const int Dashes = 8;
    private const float DashPart = 0.58f;
    private const float InnerShade = 0.7f;
    private const float DreamScale = 1.35f;
    private static readonly Color Track = new Color(1f, 1f, 1f, 0.14f);
    private static readonly Color DreamColor = new Color(0.62f, 0.62f, 0.65f);

    // The line of an order
    private const float NextScale = 1.35f;
    private const float WaitingScale = 0.62f;
    private const float FirstGap = 31f;
    private const float Gap = 19f;
    private const int Waiting = 3;

    // Motion
    private const float FillSpeed = 14f;
    private const float QueueSpeed = 12f;
    private const float BirthDuration = 0.3f;
    private const float EndDelay = 0.9f;
    private const float PopDuration = 0.35f;
    private const float PopSize = 0.3f;
    private const float ShakeDuration = 0.45f;
    private const float ShakeReach = 6f;
    private const float ShakeSpeed = 55f;
    private const float Tremble = 0.9f;
    private const float RepeatPause = 4f;

    private WishSO _wish;
    private float _scale;
    private float _fill;
    private float _queue;
    private float _endTime;
    private float _nextRepeat;

    public void OnPointerEnter(PointerEventData pointer)
    {
        if (_manager.Current == null || Time.time < _nextRepeat) return;

        _nextRepeat = Time.time + RepeatPause;
        _manager.Repeat();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        WishSO current = _manager.Current;
        if (_scale <= 0f && _wish != current)
        {
            _wish = current;
            _fill = 0f;
            _queue = _manager.Progress;
        }
        if (_wish == null)
        {
            // A wish made up for the end of the game is destroyed once it is done
            _scale = 0f;
            canvasRenderer.Clear();
            return;
        }

        // A wish that is over stays a moment, full, then leaves
        bool isOver = _wish != current;
        if (!isOver) _endTime = Time.time + EndDelay;
        bool isLeaving = isOver && Time.time > _endTime;
        _scale = Mathf.MoveTowards(_scale, isLeaving ? 0f : 1f, Time.deltaTime / BirthDuration);
        _fill = Mathf.Lerp(_fill, isOver ? 1f : _manager.Fill, 1f - Mathf.Exp(-FillSpeed * Time.deltaTime));
        _queue = Mathf.Lerp(_queue, isOver ? _wish.count : _manager.Progress, 1f - Mathf.Exp(-QueueSpeed * Time.deltaTime));
        SetVerticesDirty();
    }

    #region Drawing

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_wish == null || _scale <= 0f) return;

        float since = Time.time - _manager.StepTime;
        float pop = 1f - Mathf.Clamp01(since / PopDuration);
        float scale = Mathf.SmoothStep(0f, 1f, _scale) * (1f + PopSize * pop * pop);
        float shake = 1f - Mathf.Clamp01((Time.time - _manager.RefusalTime) / ShakeDuration);
        Vector2 center = rectTransform.rect.center + Vector2.right * (ShakeReach * shake * Mathf.Sin(Time.time * ShakeSpeed));

        switch (_wish.kind)
        {
            case WishKind.Dream:
                DrawDream(mesh, center, scale);
                break;
            case WishKind.Order:
                DrawLine(mesh, center);
                break;
            case WishKind.Feast:
                DrawOutline(mesh, center, scale, Color.white, 1);
                DrawMeasure(mesh, center, scale * 0.5f);
                break;
            case WishKind.Pace:
                DrawOutline(mesh, center, scale, _wish.balls[0].color, _wish.count);
                DrawBalls(mesh, center, scale);
                DrawMeasure(mesh, center, scale);
                break;
            default:
                DrawOutline(mesh, center, scale, _wish.balls[0].color, 1);
                DrawBalls(mesh, center, scale);
                break;
        }
    }

    private void DrawDream(VertexHelper mesh, Vector2 center, float scale)
    {
        // Its color shows once there was one in the game
        if (WishManager.IsKnown(_wish.balls[0]))
        {
            DrawBall(mesh, center, scale * DreamScale, _wish.balls[0], 1f);
            return;
        }

        center += Tremble * new Vector2(Mathf.Sin(Time.time * 31f), Mathf.Cos(Time.time * 27f));
        float step = 2f * Mathf.PI / Dashes;
        for (int i = 0; i < Dashes; i++) DrawArc(mesh, center, _ballRadius * DreamScale * scale, _ballThickness * 0.7f * scale, DreamColor, DreamColor, i * step, (i + DashPart) * step, false);
    }

    /// <summary>
    /// The balls of the wish, side by side when there are several.
    /// </summary>
    private void DrawBalls(VertexHelper mesh, Vector2 center, float scale)
    {
        int count = _wish.balls.Count;
        float size = count > 1 ? scale * 0.62f : scale;
        for (int i = 0; i < count; i++)
        {
            float place = (i - (count - 1) * 0.5f) * 2f * (_ballRadius + _ballThickness * 0.5f + 1f) * size;
            DrawBall(mesh, center + Vector2.right * place, size, _wish.balls[i], 1f);
        }
    }

    private void DrawLine(VertexHelper mesh, Vector2 center)
    {
        float birth = Mathf.SmoothStep(0f, 1f, _scale);
        int first = Mathf.FloorToInt(_queue);
        for (int i = Mathf.Min(first + Waiting + 1, _wish.count - 1); i >= first; i--)
        {
            // 0 for the next ball, 1 for the one after it. The one that was just eaten goes under 0
            float place = i - _queue;
            float near = Mathf.Clamp01(place);
            float size = Mathf.Lerp(NextScale, WaitingScale, near) * birth;
            float left = near * FirstGap + Mathf.Max(0f, place - 1f) * Gap;
            float alpha = Mathf.Lerp(1f, 0.75f, near) * Mathf.Clamp01(Waiting + 1f - place);
            if (place < 0f)
            {
                alpha = (1f + place) * (1f + place);
                size *= 1f - place * 0.3f;
            }
            DrawBall(mesh, center + Vector2.left * left, size, _wish.balls[i % _wish.balls.Count], alpha);
        }
    }

    private void DrawBall(VertexHelper mesh, Vector2 center, float scale, BallDataSO ball, float alpha)
    {
        Color outer = ball.color;
        Color inner = outer * InnerShade;
        outer.a = inner.a = alpha;
        DrawArc(mesh, center, _ballRadius * scale, _ballThickness * scale, inner, outer, 0f, 2f * Mathf.PI, false);
    }

    /// <summary>
    /// The outline, in one or several parts. They fill one after the other, clockwise from the top.
    /// </summary>
    private void DrawOutline(VertexHelper mesh, Vector2 center, float scale, Color full, int parts)
    {
        float radius = _outlineRadius * scale;
        float thickness = _outlineThickness * scale;
        float part = 2f * Mathf.PI / parts;
        float gap = parts > 1 ? PartGap : 0f;
        for (int i = 0; i < parts; i++)
        {
            float start = i * part + gap * 0.5f;
            float end = (i + 1) * part - gap * 0.5f;
            DrawArc(mesh, center, radius, thickness, Track, Track, start, end, parts > 1);

            float filled = Mathf.Clamp01(_fill * parts - i);
            if (filled > 0.01f) DrawArc(mesh, center, radius, thickness, full, full, start, Mathf.Lerp(start, end, filled), true);
        }
    }

    /// <summary>
    /// The dot that turns once in each measure, like on the machines.
    /// </summary>
    private void DrawMeasure(VertexHelper mesh, Vector2 center, float scale)
    {
        float turn = WishManager.MeasureProgress * 2f * Mathf.PI;
        DrawDot(mesh, center + GetDirection(turn) * (_outlineRadius * scale), _outlineThickness, Color.white);
    }

    // 0 is the top, then clockwise
    private static Vector2 GetDirection(float angle) => new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));

    private static void DrawDot(VertexHelper mesh, Vector2 center, float radius, Color dot)
    {
        DrawArc(mesh, center, radius * 0.5f, radius, dot, dot, 0f, 2f * Mathf.PI, false);
    }

    /// <summary>
    /// Adds a part of a ring, with soft edges.
    /// </summary>
    private static void DrawArc(VertexHelper mesh, Vector2 center, float radius, float thickness, Color inner, Color outer, float from, float to, bool isRound)
    {
        float inside = Mathf.Max(0f, radius - thickness * 0.5f);
        float outside = radius + thickness * 0.5f;
        Color innerEdge = new Color(inner.r, inner.g, inner.b, 0f);
        Color outerEdge = new Color(outer.r, outer.g, outer.b, 0f);
        int steps = Mathf.Max(1, Mathf.CeilToInt((to - from) / RadiansPerStep));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 direction = GetDirection(Mathf.Lerp(from, to, (float)i / steps));
            int first = mesh.currentVertCount;
            mesh.AddVert(center + direction * Mathf.Max(0f, inside - Smooth), innerEdge, Vector4.zero);
            mesh.AddVert(center + direction * inside, inner, Vector4.zero);
            mesh.AddVert(center + direction * outside, outer, Vector4.zero);
            mesh.AddVert(center + direction * (outside + Smooth), outerEdge, Vector4.zero);
            if (i == 0) continue;

            for (int row = 0; row < 3; row++)
            {
                mesh.AddTriangle(first + row, first + row + 1, first + row - 4);
                mesh.AddTriangle(first + row - 4, first + row + 1, first + row - 3);
            }
        }
        if (!isRound) return;

        DrawDot(mesh, center + GetDirection(from) * radius, thickness * 0.5f, inner);
        DrawDot(mesh, center + GetDirection(to) * radius, thickness * 0.5f, outer);
    }

    #endregion
}
