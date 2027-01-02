using System.Collections.Generic;
using Febucci.UI;
using Shapes;
using TMPro;
using UnityEngine;

/// <summary>
/// The small line that Nothing writes next to the thing it talks about. There is only one at a time.
/// It looks for a free place: above the thing, then on a side or under it, then farther with a thread. A ball of the shop has its text outside of the circle, in line with the center.
/// It stays on the screen whatever the view does, and only glides to another place when something hides it.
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
    private const float RadialMargin = 0.03f; // Above and under the shop: its place is more important

    // What a place costs. The best one is the cheapest
    private const float SideCost = 0.5f;
    private const float FarCost = 1.6f;
    private const float TouchCost = 6f;
    private const float HoleCost = 40f;
    private const float ShiftCost = 0.03f; // For each unit it had to move to stay on the screen
    private const int Distances = 4;
    private const float FarStep = 1.2f; // For one line of text

    // It comes out of the thing, and glides the same way to another place
    private const float BirthPart = 0.45f;
    private const float GlideSpeed = 7f;
    private const float LookPeriod = 0.3f;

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
    private BlackHole _hole;

    // Where the thing was, and the side of the text. In the world, except the size of the text
    private Vector2 _place;
    private Vector2 _half;
    private Vector2 _textHalf;
    private Vector2 _side;
    private int _distance;
    private bool _isRadial; // The only side is away from the center of the shop
    private float _reach; // From the center of a ball of the shop to the end of its price
    private Vector2 _glide; // What is left of the way to its place
    private float _nextLook;
    private float _time;
    private float _typed;

    public bool IsShown => _text != null;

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
        // Its own words are always at the bottom
        if (View == null || thing is BlackHole || !IsThere(thing) || !IsSeen(thing.transform.position)) return false;

        Leave();
        _thing = thing;
        _topic = topic;
        _time = time;
        _typed = 0f;
        _text = VoiceText.Take(_model, _panel, Width);
        _text.Balance(text);
        _text.Write(text, Vector2.zero, Size, 1f, true);
        _textHalf = new Vector2(Mathf.Min(_text.Extent.x, Width), _text.Extent.y) * (Size * 0.5f);

        Bounds body = GetBody(thing);
        _place = body.center;
        _half = body.extents;
        _hole = Object.FindAnyObjectByType<BlackHole>();
        ReadShop();
        if (Choose() >= HoleCost)
        {
            _text.Drop();
            _text = null;
            return false;
        }
        _glide = (_place - GetShown(_side, _distance)) * BirthPart;
        _nextLook = Time.time + LookPeriod;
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

        LookAgain();
        _glide *= Mathf.Exp(-GlideSpeed * Time.deltaTime);
        Vector2 center = GetShown(_side, _distance) + _glide;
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

    /// <summary>
    /// A ball of the shop: the text goes on the other side of the ball than the center, after the price.
    /// </summary>
    private void ReadShop()
    {
        _isRadial = false;
        if (!(_thing is BallShop slot) || slot.ParentShop == null) return;

        Vector2 way = _place - (Vector2)slot.ParentShop.transform.position;
        if (way.sqrMagnitude < 0.01f) return;

        _isRadial = true;
        _side = way.normalized;
        _reach = Mathf.Max(_half.x, _half.y);
        TMP_Text price = slot.GetComponentInChildren<TMP_Text>();
        if (price == null) return;

        Bounds words = price.textBounds;
        Vector2 half = Vector2.Scale(words.extents, price.transform.lossyScale);
        _reach = Mathf.Max(_reach, Vector2.Dot((Vector2)price.transform.TransformPoint(words.center) - _place, _side) + Mathf.Abs(_side.x) * half.x + Mathf.Abs(_side.y) * half.y);
    }

    /// <summary>
    /// Something can come over the text, or the view can push it over something: it glides to a better place.
    /// </summary>
    private void LookAgain()
    {
        if (_isRadial || Time.time < _nextLook) return;

        _nextLook = Time.time + LookPeriod;
        float trouble = GetTrouble(GetCenter(_side, _distance));
        if (trouble < TouchCost) return;

        Vector2 before = GetShown(_side, _distance);
        (Vector2 side, int distance) = (_side, _distance);
        if (Choose() > trouble - TouchCost * 0.5f) (_side, _distance) = (side, distance);
        else _glide += before - GetShown(_side, _distance);
    }

    /// <summary>
    /// The place of the text, moved as little as possible to stay on the screen.
    /// </summary>
    private Vector2 GetShown(Vector2 side, int distance) => KeepOnScreen(GetCenter(side, distance));

    private Vector2 KeepOnScreen(Vector2 center)
    {
        Vector2 half = (_textHalf + Vector2.one * Padding) * Unit;
        Vector2 low = (Vector2)View.ViewportToWorldPoint(new Vector3(SideMargin, _isRadial ? RadialMargin : BottomMargin)) + half;
        Vector2 high = (Vector2)View.ViewportToWorldPoint(new Vector3(1f - SideMargin, 1f - (_isRadial ? RadialMargin : TopMargin))) - half;
        return new Vector2(Mathf.Clamp(center.x, low.x, Mathf.Max(low.x, high.x)), Mathf.Clamp(center.y, low.y, Mathf.Max(low.y, high.y)));
    }

    private Vector2 GetCenter(Vector2 side, int distance)
    {
        float unit = Unit;
        if (_isRadial)
        {
            // Where the line from the center of the shop goes into the box of the text
            Vector2 box = (_textHalf + Vector2.one * Gap) * unit;
            return _place + side * (_reach + Mathf.Min(box.x / Mathf.Max(Mathf.Abs(side.x), 0.001f), box.y / Mathf.Max(Mathf.Abs(side.y), 0.001f)));
        }

        Vector2 text = _textHalf * unit;
        float gap = (Gap + distance * FarStep * _textHalf.y * 2f) * unit;
        float x = side.y != 0f ? side.x * text.x : side.x * (text.x + _half.x + gap);
        return _place + new Vector2(x, side.y * (text.y + _half.y + gap));
    }

    /// <summary>
    /// Finds the cheapest place.
    /// </summary>
    /// <returns>What it costs.</returns>
    private float Choose()
    {
        _distance = 0;
        if (_isRadial) return 0f;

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
        return best;
    }

    /// <summary>
    /// How hard a text would be to read there: what it would cover, and how far the edge of the screen would push it.
    /// </summary>
    private float GetTrouble(Vector2 center)
    {
        Vector2 half = (_textHalf + Vector2.one * Padding) * Unit;
        Vector2 shown = KeepOnScreen(center);
        float trouble = ShiftCost * Vector2.Distance(shown, center) / Unit;
        center = shown;
        if (Mathf.Abs(center.x - _place.x) < half.x + _half.x && Mathf.Abs(center.y - _place.y) < half.y + _half.y) trouble += TouchCost;
        if (_hole != null)
        {
            Vector2 away = (Vector2)_hole.transform.position - center;
            Vector2 gap = Vector2.Max(new Vector2(Mathf.Abs(away.x), Mathf.Abs(away.y)) - half, Vector2.zero);
            if (gap.magnitude < _hole.GRadius) trouble += HoleCost;
        }

        Physics2D.OverlapBox(center, half * 2f, 0f, new ContactFilter2D { useTriggers = false }, _found);
        foreach (Collider2D part in _found)
        {
            if (!part.transform.IsChildOf(_thing.transform) && part.GetComponentInParent<BlackHole>() == null) trouble += TouchCost;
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
        Bounds body = new Bounds(thing.transform.TransformPoint(shape.center), 2f * new Vector3(half.x * cos + half.y * sin, half.x * sin + half.y * cos));

        // Nothing touches an antenna, but a text over it is hard to read
        foreach (Renderer part in thing.GetComponentsInChildren<Renderer>())
        {
            if (part.name.StartsWith("antenna", System.StringComparison.OrdinalIgnoreCase) && part.bounds.size.magnitude < body.size.magnitude) body.Encapsulate(part.bounds);
        }
        return body;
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
