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
    private const float DreamThickness = 0.52f;
    private const float InnerShade = 0.7f;
    private const float DreamScale = 1.35f;
    private const float PairScale = 0.62f;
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
    private const float BirthDuration = 0.35f;
    private const float LeaveDuration = 0.18f;
    private const float EndDelay = 0.9f;
    private const float FoundDuration = 0.6f;
    private const float NextDelay = 0.25f; // Between two balls of a line that is born, as a part of the birth
    private const float SwellRise = 0.07f;
    private const float SwellFall = 0.35f;
    private const float SwellSize = 0.2f;
    private const float ShakeDuration = 0.45f;
    private const float ShakeReach = 6f;
    private const float ShakeSpeed = 55f;
    private const float Tremble = 0.9f;
    private const float RepeatPause = 4f;

    private WishSO _wish;
    private bool _isLeaving;
    private float _scale;
    private float _found; // How much of the dream shows its ball
    private float _fill;
    private float _queue;
    private float _endTime;
    private float _nextRepeat;

    // Half of the ball, with its ring
    private float BallReach => _ballRadius + _ballThickness * 0.5f;

    // Balls that wait behind the next one, at most as many as the line shows
    private float InLine => Mathf.Clamp(_wish.count - 1f - _queue, 0f, Waiting);

    /// <summary>
    /// Whether there is a wish on the screen, or one that comes now.
    /// </summary>
    public bool IsShown => _wish != null || _manager.Current != null;

    /// <summary>
    /// Whether it shows a wish that is over, for a moment.
    /// </summary>
    public bool IsLeaving => _wish != null && _wish != _manager.Current;

    /// <summary>
    /// What it covers now, in its own space, for the dust under it. Empty when there is nothing to show.
    /// </summary>
    public Rect Extent
    {
        get
        {
            // The last ball of an order leaves nothing behind it
            if (_wish == null || _isLeaving || (_wish.kind == WishKind.Order && _queue > _wish.count - 0.5f)) return Rect.zero;

            float reach = _wish.kind switch
            {
                WishKind.Order => BallReach * NextScale,
                WishKind.Dream => BallReach * DreamScale,
                _ => _outlineRadius + _outlineThickness * 0.5f
            };
            float left = _wish.kind == WishKind.Order ? Mathf.Max(reach, GetPlaceInLine(InLine) + BallReach * WaitingScale) : reach;
            Vector2 center = rectTransform.rect.center;
            return Rect.MinMaxRect(center.x - left, center.y - reach, center.x + reach, center.y + reach);
        }
    }

    public void OnPointerEnter(PointerEventData pointer)
    {
        if (_manager.Current == null || Time.time < _nextRepeat) return;

        _nextRepeat = Time.time + RepeatPause;
        _manager.Repeat();
    }

    private void Update()
    {
        // Behind an open tab the score is hidden, and the sign waits
        if (!Application.isPlaying || canvasRenderer.GetInheritedAlpha() <= 0f) return;

        WishSO current = _manager.Current;
        if (_scale <= 0f && _wish != current)
        {
            _wish = current;
            _isLeaving = false;
            _fill = 0f;
            _queue = _manager.Progress;
            _found = IsFound ? 1f : 0f;
        }
        if (_wish == null) return;

        // A wish that is over stays a moment, full, then leaves
        bool isOver = _wish != current;
        if (!isOver) _endTime = Time.time + EndDelay;
        _isLeaving = isOver && Time.time > _endTime;
        _scale = Mathf.MoveTowards(_scale, _isLeaving ? 0f : 1f, Time.deltaTime / (_isLeaving ? LeaveDuration : BirthDuration));
        _found = Mathf.MoveTowards(_found, IsFound ? 1f : 0f, Time.deltaTime / FoundDuration);
        _fill = Mathf.Lerp(_fill, isOver ? 1f : _manager.Fill, 1f - Mathf.Exp(-FillSpeed * Time.deltaTime));
        _queue = Mathf.Lerp(_queue, isOver ? _wish.count : _manager.Progress, 1f - Mathf.Exp(-QueueSpeed * Time.deltaTime));
        SetVerticesDirty();
    }

    // The ball of a dream shows its color once there was one in the game
    private bool IsFound => _wish != null && _wish.kind == WishKind.Dream && WishManager.IsKnown(_wish.balls[0]);

    /// <summary>
    /// Swells for a moment when the wish moves forward.
    /// </summary>
    private float GetSwell()
    {
        float since = Time.time - _manager.StepTime;
        float swell = since < SwellRise ? Mathf.Clamp01(since / SwellRise) : 1f - Mathf.Clamp01((since - SwellRise) / SwellFall);
        return 1f + SwellSize * Mathf.SmoothStep(0f, 1f, swell);
    }

    #region Drawing

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_wish == null || _scale <= 0f) return;

        float birth = Mathf.SmoothStep(0f, 1f, _scale);
        float scale = birth * GetSwell();
        float sinceRefusal = Time.time - _manager.RefusalTime;
        float shake = 1f - Mathf.Clamp01(sinceRefusal / ShakeDuration);
        Vector2 center = rectTransform.rect.center;
        if (shake > 0f) center.x += ShakeReach * shake * Mathf.Sin(sinceRefusal * ShakeSpeed);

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
                DrawMeasure(mesh, center, scale * 0.5f, birth);
                break;
            case WishKind.Pace:
                DrawOutline(mesh, center, scale, _wish.balls[0].color, _wish.count);
                DrawBalls(mesh, center, scale);
                DrawMeasure(mesh, center, scale, birth);
                break;
            default:
                DrawOutline(mesh, center, scale, _wish.balls[0].color, 1);
                DrawBall(mesh, center, scale, _wish.balls[0], 1f);
                break;
        }
    }

    /// <summary>
    /// The dashes tremble. Once the ball is there, they join and take its color.
    /// </summary>
    private void DrawDream(VertexHelper mesh, Vector2 center, float scale)
    {
        float found = Mathf.SmoothStep(0f, 1f, _found);
        Color outer = Color.Lerp(DreamColor, _wish.balls[0].color, found);
        Color inner = Color.Lerp(DreamColor, _wish.balls[0].color * InnerShade, found);
        outer.a = inner.a = 1f;
        float thickness = _ballThickness * Mathf.Lerp(DreamThickness, 1f, found);
        float dash = Mathf.Lerp(DashPart, 1f, found);

        center += Tremble * (1f - found) * new Vector2(Mathf.Sin(Time.time * 31f), Mathf.Cos(Time.time * 27f));
        float step = 2f * Mathf.PI / Dashes;
        for (int i = 0; i < Dashes; i++) DrawArc(mesh, center, _ballRadius * DreamScale * scale, thickness * DreamScale * scale, inner, outer, i * step, (i + dash) * step, false);
    }

    /// <summary>
    /// The balls of a pace, side by side when there are several.
    /// </summary>
    private void DrawBalls(VertexHelper mesh, Vector2 center, float scale)
    {
        int count = _wish.balls.Count;
        float size = count > 1 ? scale * PairScale : scale;
        for (int i = 0; i < count; i++)
        {
            float place = (i - (count - 1) * 0.5f) * 2f * (_ballRadius + _ballThickness * 0.5f + 1f) * size;
            DrawBall(mesh, center + Vector2.right * place, size, _wish.balls[i], 1f);
        }
    }

    private void DrawLine(VertexHelper mesh, Vector2 center)
    {
        int first = Mathf.FloorToInt(_queue);
        for (int i = Mathf.Min(first + Waiting + 1, _wish.count - 1); i >= first; i--)
        {
            // 0 for the next ball, 1 for the one after it. The one that was just eaten goes under 0
            float place = i - _queue;
            float near = Mathf.Clamp01(place);
            float birth = Mathf.SmoothStep(0f, 1f, _scale * (1f + NextDelay * Waiting) - NextDelay * Mathf.Clamp(place, 0f, Waiting));
            float size = Mathf.Lerp(NextScale, WaitingScale, near) * birth;
            float alpha = Mathf.Lerp(1f, 0.75f, near) * Mathf.Clamp01(Waiting + 1f - place);
            if (place < 0f)
            {
                alpha = (1f + place) * (1f + place);
                size *= 1f - place * 0.3f;
            }
            DrawBall(mesh, center + Vector2.left * GetPlaceInLine(place), size, _wish.GetBall(i), alpha);
        }
    }

    /// <summary>
    /// How far a ball is from the next one.
    /// </summary>
    /// <param name="place">1 for the first that waits.</param>
    private static float GetPlaceInLine(float place) => Mathf.Clamp01(place) * FirstGap + Mathf.Max(0f, place - 1f) * Gap;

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
    private void DrawMeasure(VertexHelper mesh, Vector2 center, float scale, float birth)
    {
        float turn = WishManager.MeasureProgress * 2f * Mathf.PI;
        DrawDot(mesh, center + GetDirection(turn) * (_outlineRadius * scale), _outlineThickness * birth, Color.white);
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
