using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// One part of the page of an item: a title, a few lines, and the items they are about. Only its title shows until the player reads it, and a click opens it.
/// Its bead is between the text and the window, and a line of dots goes to the bead of the next part.
/// </summary>
public class JournalSection : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("The title and the text.")]
    [SerializeField] private CanvasGroup _words;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _text;
    [Tooltip("How many times a recipe needs a ball. A copy goes in the corner of its link.")]
    [SerializeField] private TMP_Text _count;
    [SerializeField] private JournalSlot _linkPrefab;
    [SerializeField] private OutlineGraphic _bead;
    [Tooltip("Turned: its first dot is at the top.")]
    [SerializeField] private BeadRail _dots;

    private const float TitleGap = 8f;
    private const float LinksGap = 14f;
    private const float LinkSize = 84f;
    private const float LinkSpace = 8f;

    private const float RestLight = 0.3f;
    private const float RestBeadSize = 0.5f;

    // The text shows from this part of the opening
    private const float BodyStart = 0.45f;

    // Between two dots, and between a bead and its first dot
    private const float DotSpace = 18f;
    private const float DotStart = 24f;

    // A look does not fade, it shrinks: in a part that waits, it only gets a bit smaller
    private const float RestLinkSize = 0.8f;

    private readonly List<(RectTransform rect, CanvasGroup group)> _links = new List<(RectTransform, CanvasGroup)>();
    private float _titleHeight;
    private float _bodyHeight;

    /// <summary>
    /// The player clicked on it.
    /// </summary>
    public event Action<JournalSection> Clicked;

    /// <summary>
    /// The page of the doc it shows. Null for what every item has.
    /// </summary>
    public DocPage Page { get; private set; }

    /// <summary>
    /// Writes a part of the page.
    /// </summary>
    /// <param name="title">Can be empty.</param>
    /// <param name="text">Can be empty.</param>
    /// <param name="page">The page of the doc it comes from, if there is one.</param>
    public void Write(string title, string text, Color titleColor, DocPage page)
    {
        Page = page;
        _title.text = title;
        _title.color = titleColor;
        _text.text = text;
        _bead.color = _dots.color = titleColor;
    }

    public void OnPointerClick(PointerEventData click)
    {
        // The end of a drag is also a click
        if (!click.dragging) Clicked?.Invoke(this);
    }

    /// <summary>
    /// Adds an item under the text. A click goes to its page.
    /// </summary>
    /// <param name="count">Shown when there are several.</param>
    public void AddLink(ItemData item, int count, Action<ItemData> clicked)
    {
        JournalSlot link = Instantiate(_linkPrefab, transform);
        link.Show(item, clicked);
        RectTransform rect = (RectTransform)link.transform;
        rect.anchorMin = rect.anchorMax = Vector2.up;
        rect.sizeDelta = Vector2.one * LinkSize;
        _links.Add((rect, link.gameObject.AddComponent<CanvasGroup>()));
        if (count < 2) return;

        TMP_Text number = Instantiate(_count, rect);
        number.gameObject.SetActive(true);
        number.text = count.ToString();
    }

    /// <summary>
    /// Measures everything for a width.
    /// </summary>
    public void LayOut(float width)
    {
        _titleHeight = Measure(_title);
        float height = Measure(_text);
        _text.rectTransform.anchoredPosition = new Vector2(0f, -_titleHeight - (_titleHeight > 0f ? TitleGap : 0f));
        if (_links.Count > 0)
        {
            if (height > 0f) height += LinksGap;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((width + LinkSpace) / (LinkSize + LinkSpace)));
            for (int i = 0; i < _links.Count; i++)
            {
                Vector2 cell = new Vector2(i % perRow, -(i / perRow)) * (LinkSize + LinkSpace);
                _links[i].rect.anchoredPosition = cell + new Vector2(LinkSize * 0.5f, _text.rectTransform.anchoredPosition.y - LinkSize * 0.5f - height);
            }
            height += ((_links.Count - 1) / perRow + 1) * (LinkSize + LinkSpace) - LinkSpace;
        }
        _bodyHeight = height;

        float Measure(TMP_Text text)
        {
            bool isShown = !string.IsNullOrEmpty(text.text);
            text.gameObject.SetActive(isShown);
            if (!isShown) return 0f;

            float size = text.GetPreferredValues(text.text, width, Mathf.Infinity).y;
            text.rectTransform.sizeDelta = new Vector2(0f, size);
            return size;
        }
    }

    /// <summary>
    /// The height it takes when only a part of it is open. Without a title it is always open.
    /// </summary>
    /// <param name="open">0 when only its title shows, 1 when all of it does.</param>
    public float GetHeight(float open) => _titleHeight > 0f ? _titleHeight + (TitleGap + _bodyHeight) * open : _bodyHeight;

    /// <summary>
    /// Goes to a place of the page.
    /// </summary>
    /// <param name="depth">How far its top is under the top of the page.</param>
    /// <param name="open">0 while it waits, 1 while the player reads it.</param>
    /// <param name="next">How far the top of the next part is. 0 after the last one.</param>
    /// <param name="passed">How far the player is on the way to the next part, from 0 to 1.</param>
    public void Place(float depth, float open, float next, float passed)
    {
        ((RectTransform)transform).anchoredPosition = new Vector2(0f, -depth);
        _words.alpha = Mathf.Lerp(RestLight, 1f, open);
        _bead.transform.localScale = Vector3.one * Mathf.Lerp(RestBeadSize, 1f, open);

        // The body comes once there is room for it
        float body = _titleHeight > 0f ? Mathf.InverseLerp(BodyStart, 1f, open) : 1f;
        _text.alpha = body;
        foreach (var (_, group) in _links)
        {
            group.alpha = body * Mathf.Lerp(RestLinkSize, 1f, open);
            group.blocksRaycasts = body > 0.5f;
        }

        float length = next - DotStart * 2f;
        bool hasDots = length > 0f;
        if (_dots.gameObject.activeSelf != hasDots) _dots.gameObject.SetActive(hasDots);
        if (!hasDots) return;

        _dots.rectTransform.sizeDelta = new Vector2(length, _dots.rectTransform.sizeDelta.y);
        _dots.Count = Mathf.Max(2, Mathf.RoundToInt(length / DotSpace) + 1);
        _dots.Knob = passed;
    }
}
