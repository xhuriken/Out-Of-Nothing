using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// The part of a page that scrolls: what the item is, how it works, then the machines that use it. The wheel, a drag, the rail and the keyboard all give it a place to go,
/// and it glides there with its weight. The part that the player reads is bright, and the window shows its scene once the page rests on it.
/// </summary>
public class JournalPage : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("Copied for each part.")]
    [SerializeField] private JournalSection _sectionPrefab;
    [SerializeField] private JournalRail _rail;

    // Room over the first part: the edge of the page is soft
    private const float Padding = 40f;
    private const float Gap = 44f;

    private const float WheelStep = 110f;
    private const float GlideDuration = 0.16f;

    // Seconds of its speed that the page still goes when the hand throws it, and how fast this speed follows the hand
    private const float Throw = 0.3f;
    private const float SpeedFollow = 20f;

    // Past its ends the page follows the hand less
    private const float EndGive = 0.35f;

    // A page at rest settles on a part this close, and its scene starts. A fast scroll starts none on its way
    private const float RestDelay = 0.2f;
    private const float SettleReach = 40f;

    // The parts spread a bit while the page goes fast, as if a spring held each one to the next
    private const float Stretch = 0.012f;
    private const float MaxStretch = 16f;

    // When an item comes, the parts rise to their places, and the lowest one comes from the farthest
    private const float UnfoldDuration = 0.5f;
    private const float UnfoldStart = 18f;
    private const float UnfoldStep = 26f;

    private const float LightFollow = 12f;
    private const float AccentLight = 0.4f;

    private readonly List<JournalSection> _sections = new List<JournalSection>();
    private readonly List<float> _lights = new List<float>();
    private ItemData _item;
    private float _width;
    private float _limit;
    private float _place;
    private float _goal;
    private float _speed;
    private float _unfold;
    private bool _isHeld;
    private float _grip; // From the hand to the place of the page
    private float _rest;
    private int _read;
    private bool _isStill; // Nothing to draw again

    /// <summary>
    /// The player reads another part. Called with its page, null for the first part.
    /// </summary>
    public event Action<DocPage> Reading;

    /// <summary>
    /// The player clicked on an item of the page.
    /// </summary>
    public event Action<ItemData> Clicked;

    /// <summary>
    /// The page of the doc that the window must show. Null for the item itself.
    /// </summary>
    public DocPage Read => _read < _sections.Count ? _sections[_read].Page : null;

    private void Awake()
    {
        _rail.Picked += GoTo;
        _rail.Stepped += Step;
    }

    /// <summary>
    /// A color that reads well in a text, even for a dark blue.
    /// </summary>
    public static Color GetReadable(Color accent) => Color.Lerp(accent, Color.white, AccentLight);

    /// <summary>
    /// Writes the page of an item. The same item again stays where the player was.
    /// </summary>
    /// <param name="words">What the first part says of an item that the player knows.</param>
    /// <param name="needs">The balls of its recipe, and how many of each.</param>
    /// <param name="uses">The machines it is used for.</param>
    public void Show(ItemData item, string words, Color accent, List<(ItemData item, int count)> needs, List<ItemData> uses)
    {
        foreach (JournalSection section in _sections) Destroy(section.gameObject);
        _sections.Clear();
        _lights.Clear();

        // A hint has no doc: only the words of Nothing, or what is missing
        bool isKnown = WishManager.GetKnowledge(item) == Knowledge.Known;
        Color titleColor = GetReadable(accent);
        JournalSection first = Add(string.Empty, isKnown ? words : WishManager.GetHint(item), null);
        foreach (var (ball, count) in needs) first.AddLink(ball, count, Click);
        if (isKnown)
        {
            foreach (DocPage page in item.pages) Add(Words.In(page.title), Words.In(page.text), page);
            if (uses.Count > 0)
            {
                JournalSection last = Add(Words.In("Used in"), string.Empty, null);
                foreach (ItemData machine in uses) last.AddLink(machine, 1, Click);
            }
        }

        LayOut();
        _rail.Show(_sections.Count, titleColor);
        if (item == _item)
        {
            _goal = Mathf.Min(_goal, _limit);
            _read = Mathf.Min(_read, _sections.Count - 1);
            Light(Mathf.Infinity); // At once: the player already reads it
            Draw();
            return;
        }

        _item = item;
        _place = _goal = _speed = 0f;
        _read = 0;
        _isHeld = false;
        DOTween.Kill(this);
        DOTween.To(() => _unfold, value => _unfold = value, 0f, UnfoldDuration).From(1f).SetEase(Ease.OutExpo).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        Draw();

        JournalSection Add(string title, string text, DocPage page)
        {
            JournalSection section = Instantiate(_sectionPrefab, transform);
            section.gameObject.SetActive(true);
            section.Write(title, text, titleColor, page);
            _sections.Add(section);
            _lights.Add(0f);
            return section;
        }
    }

    /// <summary>
    /// Turns the wheel over the journal.
    /// </summary>
    /// <param name="ticks">Up is positive. A trackpad gives parts of a tick.</param>
    public void Scroll(float ticks) => Go(_goal - ticks * WheelStep);

    /// <summary>
    /// Goes to a part of the page.
    /// </summary>
    public void GoTo(int section) => Go(_sections[Mathf.Clamp(section, 0, _sections.Count - 1)].Top);

    public void OnBeginDrag(PointerEventData click)
    {
        _isHeld = true;
        _goal = _place;
        _grip = _place - GetPointer(click);
    }

    public void OnDrag(PointerEventData click)
    {
        if (!_isHeld) return;

        float place = _grip + GetPointer(click);
        float inside = Mathf.Clamp(place, 0f, _limit);
        _goal = inside + (place - inside) * EndGive;
    }

    public void OnEndDrag(PointerEventData click)
    {
        if (!_isHeld) return;

        _isHeld = false;
        Go(_place + _speed * Throw);
    }

    private void Click(ItemData item) => Clicked?.Invoke(item);

    private void Step(int step) => GoTo(Mathf.RoundToInt(GetIndex(_goal)) + step);

    private void Go(float goal)
    {
        _goal = Mathf.Clamp(goal, 0f, _limit);
        _rest = 0f;
    }

    private float GetPointer(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, click.position, click.pressEventCamera, out Vector2 place);
        return place.y;
    }

    /// <summary>
    /// The part that is at a place: 1.5 is just between the second and the third ones.
    /// </summary>
    private float GetIndex(float place)
    {
        int last = _sections.Count - 1;
        for (int i = 0; i < last; i++)
        {
            float next = _sections[i + 1].Top;
            if (place < next) return i + Mathf.InverseLerp(_sections[i].Top, next, place);
        }
        return last;
    }

    /// <summary>
    /// Stacks the parts. The page goes on until the last one is at the top, so each part has its place to be read.
    /// </summary>
    private void LayOut()
    {
        _width = ((RectTransform)transform).rect.width;
        float top = 0f;
        foreach (JournalSection section in _sections)
        {
            section.Top = _limit = top;
            top += section.LayOut(_width) + Gap;
        }
        _isStill = false;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_sections.Count == 0 || ((RectTransform)transform).rect.width == _width) return;

        LayOut();
        _goal = Mathf.Min(_goal, _limit);
    }

    private void OnDisable()
    {
        _isHeld = false;
        _goal = Mathf.Clamp(_goal, 0f, _limit);
    }

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;
        if (_sections.Count == 0 || delta <= 0f) return;

        ReadKeys();
        bool isMoving = Move(delta);
        Watch(delta);
        if (_isStill && !isMoving) return;

        bool isLighting = Light(delta);
        _isStill = !isMoving && !isLighting;
        Draw();
    }

    private void ReadKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.pageDownKey.wasPressedThisFrame) Step(1);
        if (keyboard.pageUpKey.wasPressedThisFrame) Step(-1);
    }

    /// <returns>False once it is at rest.</returns>
    private bool Move(float delta)
    {
        if (_isHeld)
        {
            _speed = Mathf.Lerp(_speed, (_goal - _place) / delta, 1f - Mathf.Exp(-SpeedFollow * delta));
            _place = _goal;
            return true;
        }
        if (_place == _goal && _speed == 0f) return _unfold > 0f;

        _place = Mathf.SmoothDamp(_place, _goal, ref _speed, GlideDuration, Mathf.Infinity, delta);
        if (Mathf.Abs(_place - _goal) < 0.1f && Mathf.Abs(_speed) < 1f)
        {
            _place = _goal;
            _speed = 0f;
        }
        return true;
    }

    /// <summary>
    /// Once the player lets the page rest, it settles on the part that is there, and tells the window.
    /// </summary>
    private void Watch(float delta)
    {
        if (_isHeld || _rest >= RestDelay) return;

        _rest += delta;
        if (_rest < RestDelay) return;

        int section = Mathf.RoundToInt(GetIndex(_goal));
        if (Mathf.Abs(_sections[section].Top - _goal) < SettleReach) _goal = _sections[section].Top;

        // The links at the end have no scene: the last one goes on
        if (section == _read || section > 0 && _sections[section].Page == null) return;

        _read = section;
        Reading?.Invoke(_sections[section].Page);
    }

    /// <summary>
    /// Lights up the part that the player reads.
    /// </summary>
    /// <returns>False when nothing changes anymore.</returns>
    private bool Light(float delta)
    {
        int read = Mathf.RoundToInt(GetIndex(_place));
        bool changes = false;
        for (int i = 0; i < _lights.Count; i++)
        {
            float goal = i == read ? 1f : 0f;
            if (_lights[i] == goal) continue;

            _lights[i] = Mathf.Lerp(_lights[i], goal, 1f - Mathf.Exp(-LightFollow * delta));
            if (Mathf.Abs(_lights[i] - goal) < 0.005f) _lights[i] = goal;
            changes = true;
        }
        return changes;
    }

    private void Draw()
    {
        float height = ((RectTransform)transform).rect.height;
        float index = GetIndex(_place);
        float stretch = Mathf.Clamp(_speed * Stretch, -MaxStretch, MaxStretch);
        for (int i = 0; i < _sections.Count; i++)
        {
            float late = _unfold * (UnfoldStart + UnfoldStep * i) + stretch * (i - index);
            _sections[i].Place(Padding + _sections[i].Top - _place + late, height, _lights[i]);
        }
        _rail.Place = index;
    }
}
