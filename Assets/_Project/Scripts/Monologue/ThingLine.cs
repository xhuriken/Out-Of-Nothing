using System.Collections.Generic;
using Febucci.UI;
using Shapes;
using UnityEngine;

/// <summary>
/// The small line that Nothing writes next to the thing it talks about. There is only one at a time.
/// It looks for a free place: above the thing, then on a side or under it, then farther.
/// It stays on the screen whatever the view does, and only glides to another place when something hides it.
/// The player can take the thing and go away with it: the text does not move, and a thread shows what it is about.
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
    private const float ThreadFade = 0.15f; // In seconds
    private const float ThreadDistance = 0.5f; // The thing went this far from its text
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

    // Where the thing is, where it was when the text chose its side, and this side. In the world, except the size of the text
    private Vector2 _place;
    private Vector2 _base;
    private Vector2 _shift; // From the thing to the middle of its body
    private Vector2 _half;
    private Vector2 _textHalf;
    private Vector2 _side;
    private int _distance;
    private Vector2 _glide; // What is left of the way to its place
    private float _nextLook;
    private float _time;
    private float _typed;
    private float _threadLight;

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
    /// <returns>False if the player does not see the thing.</returns>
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
        _place = _base = body.center;
        _shift = _place - (Vector2)thing.transform.position;
        _half = body.extents;
        _threadLight = 0f;
        _hole = Object.FindAnyObjectByType<BlackHole>();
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
        if (_typed > _time)
        {
            Leave();
            return;
        }

        // Eaten or used in the meantime: the player still reads
        if (!IsThere(_thing)) _thing = null;
        if (_thing != null)
        {
            _place = (Vector2)_thing.transform.position + _shift;
            if (!IsHeld(_thing)) LookAgain();
        }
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
    /// Something can come over the text, or the view can push it over something: it glides to a better place.
    /// </summary>
    private void LookAgain()
    {
        if (Time.time < _nextLook) return;

        _nextLook = Time.time + LookPeriod;
        float trouble = GetTrouble(GetCenter(_side, _distance));
        if (trouble < TouchCost) return;

        Vector2 before = GetShown(_side, _distance);
        (Vector2 start, Vector2 side, int distance) = (_base, _side, _distance);
        _base = _place;
        if (Choose() > trouble - TouchCost * 0.5f) (_base, _side, _distance) = (start, side, distance);
        else _glide += before - GetShown(_side, _distance);
    }

    /// <summary>
    /// The place of the text, moved as little as possible to stay on the screen.
    /// </summary>
    private Vector2 GetShown(Vector2 side, int distance) => KeepOnScreen(GetCenter(side, distance));

    private Vector2 KeepOnScreen(Vector2 center)
    {
        Vector2 half = (_textHalf + Vector2.one * Padding) * Unit;
        Vector2 low = (Vector2)View.ViewportToWorldPoint(new Vector3(SideMargin, BottomMargin)) + half;
        Vector2 high = (Vector2)View.ViewportToWorldPoint(new Vector3(1f - SideMargin, 1f - TopMargin)) - half;
        return new Vector2(Mathf.Clamp(center.x, low.x, Mathf.Max(low.x, high.x)), Mathf.Clamp(center.y, low.y, Mathf.Max(low.y, high.y)));
    }

    private Vector2 GetCenter(Vector2 side, int distance)
    {
        float unit = Unit;
        Vector2 text = _textHalf * unit;
        float gap = (Gap + distance * FarStep * _textHalf.y * 2f) * unit;
        float x = side.y != 0f ? side.x * text.x : side.x * (text.x + _half.x + gap);
        return _base + new Vector2(x, side.y * (text.y + _half.y + gap));
    }

    /// <summary>
    /// Finds the cheapest place.
    /// </summary>
    /// <returns>What it costs.</returns>
    private float Choose()
    {
        _distance = 0;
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
    /// A thin line to the thing, when it is not right next to the text.
    /// </summary>
    private void ShowThread(Vector2 center)
    {
        bool isAway = _thing != null && (_distance > 0 || IsHeld(_thing) || Vector2.Distance(_place, _base) > ThreadDistance);
        _threadLight = Mathf.MoveTowards(_threadLight, isAway ? ThreadLight : 0f, Time.deltaTime * ThreadLight / ThreadFade);
        bool isShown = _threadLight > 0f;
        if (_thread == null)
        {
            if (!isShown) return;

            _thread = new GameObject("Thread").AddComponent<Line>();
            _thread.SortingLayerID = UnityEngine.SortingLayer.NameToID(SortingLayer);
            _thread.SortingOrder = SortingOrder;
        }
        if (_thread.gameObject.activeSelf != isShown) _thread.gameObject.SetActive(isShown);
        if (!isShown) return;

        Vector2 way = _place - center;
        Vector2 text = (_textHalf + Vector2.one * Padding) * Unit;
        _thread.Start = center + way * GetExit(way, text);
        _thread.End = _place - way * GetExit(way, _half);
        _thread.Thickness = ThreadWidth * Unit;
        _thread.Color = new Color(1f, 1f, 1f, _threadLight);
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

    private static bool IsThere(Component thing) => thing != null && thing.gameObject.activeInHierarchy;

    private static bool IsHeld(Component thing) => thing is BallEntity { IsBeingDragged: true } or MachineEntity { IsBeingDragged: true };
}
