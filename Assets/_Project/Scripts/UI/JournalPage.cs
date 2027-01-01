using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// The text of a page: what the item is, how it works, then the machines that use it. All its parts are always there, in the middle of the height, and only the one that the player reads is open.
/// The wheel, a drag, a click and the keyboard go from part to part by notches: one folds, the next one unfolds, and the window changes with them.
/// </summary>
public class JournalPage : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("Copied for each part.")]
    [SerializeField] private JournalSection _sectionPrefab;

    private const float Gap = 40f;

    // The hand goes this far for one notch
    private const float DragStep = 90f;

    // A spring goes from part to part, and passes its goal a bit
    private const float Stiffness = 340f;
    private const float Damping = 25f;

    // Before the notch, the page already gives a bit under a trackpad or a hand. It forgets a move that stops halfway
    private const float Give = 0.22f;
    private const float HoldDuration = 0.25f;

    // Speed that a notch gives to the whole page, and the one against its ends, in units per second
    private const float NotchPush = 260f;
    private const float EndPush = 620f;

    // The spring is only stable with short steps
    private const float MaxDelta = 1f / 30f;

    // When an item comes, the parts rise to their places, and the lowest one comes from the farthest
    private const float UnfoldDuration = 0.5f;
    private const float UnfoldStart = 18f;
    private const float UnfoldStep = 26f;

    private const float AccentLight = 0.4f;

    private readonly List<JournalSection> _sections = new List<JournalSection>();
    private ItemData _item;
    private float _width;
    private int _read;
    private float _place; // Follows the part that is read: 1.5 is between the second and the third ones
    private float _speed;
    private float _shift; // Of the whole page, up
    private float _shiftSpeed;
    private float _wound; // Part of a notch that is already turned
    private float _lastTurn;
    private float _unfold;
    private float _hand;
    private bool _isHeld;
    private bool _isStill; // Nothing to draw again

    /// <summary>
    /// The player reads another part. Called with its page, null for the first part, and the way it goes: 1 for down, -1 for up.
    /// </summary>
    public event Action<DocPage, int> Reading;

    /// <summary>
    /// The player clicked on an item of the page.
    /// </summary>
    public event Action<ItemData> Clicked;

    /// <summary>
    /// The page of the doc that the window must show. Null for the item itself.
    /// </summary>
    public DocPage Read => GetScene(_read);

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

        if (item != _item)
        {
            _item = item;
            _read = 0;
            _place = _speed = _shift = _shiftSpeed = _wound = 0f;
            _isHeld = false;
            DOTween.Kill(this);
            DOTween.To(() => _unfold, value => _unfold = value, 0f, UnfoldDuration).From(1f).SetEase(Ease.OutExpo).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        }
        _read = Mathf.Min(_read, _sections.Count - 1);
        LayOut();
        Draw();

        JournalSection Add(string title, string text, DocPage page)
        {
            JournalSection section = Instantiate(_sectionPrefab, transform);
            section.gameObject.SetActive(true);
            section.Write(title, text, titleColor, page);
            section.Clicked += part => GoTo(_sections.IndexOf(part));
            _sections.Add(section);
            return section;
        }
    }

    /// <summary>
    /// Turns the wheel over the journal. Each whole tick goes to another part.
    /// </summary>
    /// <param name="ticks">Up is positive. A trackpad gives parts of a tick.</param>
    public void Scroll(float ticks)
    {
        // The other way starts from nothing
        if (_wound * ticks > 0f) _wound = 0f;
        _wound -= ticks;
        _lastTurn = Time.unscaledTime;
        int steps = (int)_wound;
        _wound -= steps;
        if (steps != 0) GoTo(_read + steps);
    }

    /// <summary>
    /// Opens a part of the page.
    /// </summary>
    public void GoTo(int section)
    {
        if (_sections.Count == 0) return;

        int before = _read;
        _isStill = false;
        _read = Mathf.Clamp(section, 0, _sections.Count - 1);
        if (_read != section) _wound = 0f;
        int step = Math.Sign(_read - before);
        if (step == 0)
        {
            _shiftSpeed += EndPush * Math.Sign(section - before);
            return;
        }

        _shiftSpeed += NotchPush * step;
        if (GetScene(_read) != GetScene(before)) Reading?.Invoke(Read, step);
    }

    public void OnBeginDrag(PointerEventData click)
    {
        _isHeld = true;
        _hand = GetPointer(click);
    }

    public void OnDrag(PointerEventData click)
    {
        if (!_isHeld) return;

        float hand = GetPointer(click);
        Scroll((_hand - hand) / DragStep);
        _hand = hand;
    }

    public void OnEndDrag(PointerEventData click) => _isHeld = false;

    private void Click(ItemData item) => Clicked?.Invoke(item);

    // The links at the end have no scene: the last one goes on
    private DocPage GetScene(int section)
    {
        while (section > 0 && _sections[section].Page == null) section--;
        return section < _sections.Count ? _sections[section].Page : null;
    }

    private float GetPointer(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, click.position, click.pressEventCamera, out Vector2 place);
        return place.y;
    }

    private void LayOut()
    {
        _width = ((RectTransform)transform).rect.width;
        foreach (JournalSection section in _sections) section.LayOut(_width);
        _isStill = false;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_sections.Count > 0 && ((RectTransform)transform).rect.width != _width) LayOut();
    }

    private void OnDisable()
    {
        _isHeld = false;
        _wound = 0f;
    }

    private void Update()
    {
        if (_sections.Count == 0 || Time.unscaledDeltaTime <= 0f) return;

        ReadKeys();
        if (!_isHeld && Time.unscaledTime - _lastTurn > HoldDuration) _wound = 0f;
        float goal = Mathf.Clamp(_read + _wound * Give, 0f, _sections.Count - 1f);
        if (_isStill && _place == goal && _unfold == 0f) return;

        float delta = Mathf.Min(Time.unscaledDeltaTime, MaxDelta);
        bool isStill = Spring(ref _place, ref _speed, goal, delta, 0.001f);
        _isStill = Spring(ref _shift, ref _shiftSpeed, 0f, delta, 0.1f) && isStill && _unfold == 0f;
        Draw();
    }

    private void ReadKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.pageDownKey.wasPressedThisFrame) GoTo(_read + 1);
        if (keyboard.pageUpKey.wasPressedThisFrame) GoTo(_read - 1);
    }

    /// <returns>True once it is at rest.</returns>
    private static bool Spring(ref float place, ref float speed, float goal, float delta, float precision)
    {
        speed += ((goal - place) * Stiffness - speed * Damping) * delta;
        place += speed * delta;
        if (Mathf.Abs(goal - place) > precision || Mathf.Abs(speed) > precision * 10f) return false;

        place = goal;
        speed = 0f;
        return true;
    }

    /// <summary>
    /// Stacks the parts in the middle of the height. What one loses while it folds goes to the next one.
    /// </summary>
    private void Draw()
    {
        float height = -Gap;
        for (int i = 0; i < _sections.Count; i++) height += _sections[i].GetHeight(GetOpening(i)) + Gap;

        float depth = Mathf.Max(0f, (((RectTransform)transform).rect.height - height) * 0.5f) - _shift;
        for (int i = 0; i < _sections.Count; i++)
        {
            float next = i < _sections.Count - 1 ? _sections[i].GetHeight(GetOpening(i)) + Gap : 0f;
            _sections[i].Place(depth + _unfold * (UnfoldStart + UnfoldStep * i), GetOpening(i), next, _place - i);
            depth += next;
        }
    }

    private float GetOpening(int section) => Mathf.Clamp01(1f - Mathf.Abs(section - _place));
}
