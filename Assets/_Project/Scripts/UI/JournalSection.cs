using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// One part of the page of an item: a title, a few lines, and the items they are about. It is bright while the player reads it.
/// </summary>
public class JournalSection : MonoBehaviour
{
    [Tooltip("The title and the text.")]
    [SerializeField] private CanvasGroup _words;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _text;
    [Tooltip("How many times a recipe needs a ball. A copy goes in the corner of its link.")]
    [SerializeField] private TMP_Text _count;
    [SerializeField] private JournalSlot _linkPrefab;

    private const float TitleGap = 8f;
    private const float LinksGap = 14f;
    private const float LinkSize = 84f;
    private const float LinkSpace = 8f;

    private const float RestLight = 0.3f;

    // A look does not fade, it shrinks: in a part that waits, it only gets a bit smaller
    private const float RestLinkSize = 0.8f;

    // No mask cuts the looks. They are gone when they reach the edge of the page
    private const float LinkReach = 24f;
    private const float LinkFade = 40f;

    private readonly List<(RectTransform rect, CanvasGroup group)> _links = new List<(RectTransform, CanvasGroup)>();

    /// <summary>
    /// The page of the doc it shows. Null for what every item has.
    /// </summary>
    public DocPage Page { get; private set; }

    /// <summary>
    /// How far its top is from the top of the first part.
    /// </summary>
    public float Top { get; set; }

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
    /// Puts everything in its place.
    /// </summary>
    /// <returns>The height it takes.</returns>
    public float LayOut(float width)
    {
        float height = 0f;
        Stack(_title, TitleGap);
        Stack(_text, 0f);
        if (_links.Count == 0) return height;

        if (height > 0f) height += LinksGap;
        int perRow = Mathf.Max(1, Mathf.FloorToInt((width + LinkSpace) / (LinkSize + LinkSpace)));
        for (int i = 0; i < _links.Count; i++)
        {
            Vector2 cell = new Vector2(i % perRow, -(i / perRow)) * (LinkSize + LinkSpace);
            _links[i].rect.anchoredPosition = cell + new Vector2(LinkSize * 0.5f, -LinkSize * 0.5f - height);
        }
        return height + ((_links.Count - 1) / perRow + 1) * (LinkSize + LinkSpace) - LinkSpace;

        void Stack(TMP_Text text, float gap)
        {
            bool isShown = !string.IsNullOrEmpty(text.text);
            text.gameObject.SetActive(isShown);
            if (!isShown) return;

            float size = text.GetPreferredValues(text.text, width, Mathf.Infinity).y;
            text.rectTransform.anchoredPosition = new Vector2(0f, -height);
            text.rectTransform.sizeDelta = new Vector2(0f, size);
            height += size + gap;
        }
    }

    /// <summary>
    /// Goes to a place of the page.
    /// </summary>
    /// <param name="depth">How far its top is under the top of the page.</param>
    /// <param name="pageHeight">Height that shows.</param>
    /// <param name="light">0 while it waits, 1 while the player reads it.</param>
    public void Place(float depth, float pageHeight, float light)
    {
        ((RectTransform)transform).anchoredPosition = new Vector2(0f, -depth);
        _words.alpha = Mathf.Lerp(RestLight, 1f, light);
        foreach (var (rect, group) in _links)
        {
            float place = depth - rect.anchoredPosition.y;
            float room = Mathf.Min(place, pageHeight - place) - LinkReach;
            group.alpha = Mathf.Clamp01(room / LinkFade) * Mathf.Lerp(RestLinkSize, 1f, light);
        }
    }
}
