using System.Collections.Generic;
using Febucci.UI;
using Shapes;
using UnityEngine;

/// <summary>
/// The small line that Nothing writes next to the thing it talks about. There is only one at a time.
/// It looks once for a free place: above the thing, then on a side or under it, then farther with a thread. After that it never moves.
/// It leaves as soon as the player takes the thing.
/// </summary>
public class ThingLine
{
    private const float Size = 0.62f;
    private const float Width = 620f; // Of the longest lines, at a size of 1

    // In the units of the panel: room around the text, and between it and the thing
    private const float Gap = 14f;
    private const float Padding = 6f;

    // Parts of the screen where it never writes: the score and the wish are at the top, the other lines at the bottom
    private const float SideMargin = 0.015f;
    private const float TopMargin = 0.1f;
    private const float BottomMargin = 0.2f;

    // What a place costs. The best one is the cheapest
    private const float SideCost = 0.5f;
    private const float FarCost = 1.6f;
    private const float TouchCost = 6f;
    private const float OutCost = 60f;
    private const int Distances = 4;
    private const float FarStep = 1.2f; // For one line of text

    private const float ThreadWidth = 2f;
    private const float ThreadLight = 0.45f;
    private const string SortingLayer = "SomeParts";
    private const int SortingOrder = 60;

    private static readonly Vector2[] _sides = { new Vector2(0f, 1f), new Vector2(-0.55f, 1f), new Vector2(0.55f, 1f), new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, -1f) };
    private static readonly List<Collider2D> _found = new List<Collider2D>();

    private readonly TypewriterByCharacter _model;
    private readonly RectTransform _panel;
    private readonly Canvas _canvas;
    private VoiceText _text;
    private Component _thing;
    private object _topic;
    private Line _thread;

    // Where the thing was, and the side of the text. In the world, except the size of the text
    private Vector2 _place;
    private Vector2 _half;
    private Vector2 _textHalf;
    private Vector2 _side;
    private int _distance;
    private float _time;
    private float _typed;

    public bool IsTyping => _text != null && _text.IsTyping;

    /// <summary>
    /// Creates a line that writes with the text of a panel.
    /// </summary>
    public ThingLine(TypewriterByCharacter model, RectTransform panel)
    {
        _model = model;
        _panel = panel;
        _canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
    }

    private Camera View => _canvas.worldCamera != null ? _canvas.worldCamera : Camera.main;

    /// <summary>
    /// Size in the world of one unit of the panel.
    /// </summary>
    private float Unit => View.orthographicSize * 2f / ((RectTransform)_canvas.transform).rect.height;

    /// <summary>
    /// Writes a line next to a thing, in place of the last one.
    /// </summary>
    /// <param name="time">Seconds on the screen once it is written.</param>
    /// <returns>False if the player does not see the thing, or holds it.</returns>
    public bool Write(Component thing, string text, float time, object topic)
    {
        if (View == null || !IsThere(thing) || !IsSeen(thing.transform.position)) return false;

        Leave();
        _thing = thing;
        _topic = topic;
        _time = time;
        _typed = 0f;
        _text = VoiceText.Take(_model, _panel, Width);
        _text.Write(text, Vector2.zero, Size, 1f, true);
        _textHalf = new Vector2(Mathf.Min(_text.Extent.x, Width), _text.Extent.y) * (Size * 0.5f);

        Bounds body = GetBody(thing);
        _place = body.center;
        _half = body.extents;
        Choose();
        Follow();
        return true;
    }

    /// <summary>
    /// Keeps the text at its place of the world, whatever the view does. Call it at each frame.
    /// </summary>
    public void Follow()
    {
        if (_text == null) return;

        if (!_text.IsTyping) _typed += Time.deltaTime;
        if (_typed > _time || !IsThere(_thing))
        {
            Leave();
            return;
        }

        Vector2 center = GetCenter(_side, _distance);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_panel, View.WorldToScreenPoint(center), _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : View, out Vector2 place);
        _text.Pin(place);
        ShowThread(center);
    }

    /// <summary>
    /// Takes the line away if it is about something that is over.
    /// </summary>
    public void Forget(object topic)
    {
        if (_topic == topic) Leave();
    }

    public void Leave()
    {
        if (_text == null) return;

        _text.Leave();
        _text = null;
        _thing = null;
        _topic = null;
        if (_thread != null) _thread.gameObject.SetActive(false);
    }

    #region Place

    private Vector2 GetCenter(Vector2 side, int distance)
    {
        float unit = Unit;
        Vector2 text = _textHalf * unit;
        float gap = (Gap + distance * FarStep * _textHalf.y * 2f) * unit;
        float x = side.y != 0f ? side.x * text.x : side.x * (text.x + _half.x + gap);
        return _place + new Vector2(x, side.y * (text.y + _half.y + gap));
    }

    private void Choose()
    {
        float best = Mathf.Infinity;
        for (int distance = 0; distance < Distances; distance++)
        {
            for (int i = 0; i < _sides.Length; i++)
            {
                float cost = i * SideCost + distance * FarCost;
                if (cost >= best) continue;

                cost += GetTrouble(GetCenter(_sides[i], distance));
                if (cost >= best) continue;

                best = cost;
                _side = _sides[i];
                _distance = distance;
            }
        }
    }

    /// <summary>
    /// How hard a text would be to read there: what it would cover, and how far it would leave the screen.
    /// </summary>
    private float GetTrouble(Vector2 center)
    {
        Vector2 half = (_textHalf + Vector2.one * Padding) * Unit;
        Vector2 low = View.WorldToViewportPoint(center - half);
        Vector2 high = View.WorldToViewportPoint(center + half);
        float trouble = OutCost * Mathf.Max(0f, SideMargin - low.x, high.x - 1f + SideMargin, BottomMargin - low.y, high.y - 1f + TopMargin);

        Physics2D.OverlapBox(center, half * 2f, 0f, new ContactFilter2D { useTriggers = false }, _found);
        foreach (Collider2D part in _found)
        {
            if (!part.transform.IsChildOf(_thing.transform)) trouble += TouchCost;
        }
        return trouble;
    }

    /// <summary>
    /// A thin line to the thing, only when the text had to go away from it.
    /// </summary>
    private void ShowThread(Vector2 center)
    {
        bool isShown = _distance > 0;
        if (_thread == null)
        {
            if (!isShown) return;

            _thread = new GameObject("Thread").AddComponent<Line>();
            _thread.SortingLayerID = UnityEngine.SortingLayer.NameToID(SortingLayer);
            _thread.SortingOrder = SortingOrder;
            _thread.Color = new Color(1f, 1f, 1f, ThreadLight);
        }
        if (_thread.gameObject.activeSelf != isShown) _thread.gameObject.SetActive(isShown);
        if (!isShown) return;

        Vector2 way = _place - center;
        Vector2 text = (_textHalf + Vector2.one * Padding) * Unit;
        _thread.Start = center + way * GetExit(way, text);
        _thread.End = _place - way * GetExit(way, _half);
        _thread.Thickness = ThreadWidth * Unit;
    }

    // Part of a way that is still inside of a box around its start
    private static float GetExit(Vector2 way, Vector2 half) => Mathf.Min(half.x / Mathf.Max(Mathf.Abs(way.x), 0.001f), half.y / Mathf.Max(Mathf.Abs(way.y), 0.001f), 0.5f);

    private static Bounds GetBody(Component thing)
    {
        Rect shape = ObjectShape.Find(thing.transform, out _);
        Vector3 size = thing.transform.lossyScale;
        float angle = thing.transform.eulerAngles.z * Mathf.Deg2Rad;
        Vector2 half = Vector2.Scale(shape.size * 0.5f, new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y)));
        float cos = Mathf.Abs(Mathf.Cos(angle));
        float sin = Mathf.Abs(Mathf.Sin(angle));
        return new Bounds(thing.transform.TransformPoint(shape.center), 2f * new Vector3(half.x * cos + half.y * sin, half.x * sin + half.y * cos));
    }

    #endregion

    private bool IsSeen(Vector2 place)
    {
        Vector2 view = View.WorldToViewportPoint(place);
        return view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
    }

    private static bool IsThere(Component thing)
    {
        if (thing == null || !thing.gameObject.activeInHierarchy) return false;
        return !(thing is BallEntity { IsBeingDragged: true }) && !(thing is MachineEntity { IsBeingDragged: true }) && !(thing is Shop { IsBeingDragged: true });
    }
}
