using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// A part of the menu. It comes as a cloud of dust, and its elements slide in one after the other. They only draw on the dust: it uncovers them, and eats them when it leaves.
/// It can turn back at any moment of its way, so the player never waits for it.
/// </summary>
public class MenuPanel : MonoBehaviour
{
    [SerializeField] private PowderGraphic _powder;
    [Tooltip("Its children are the elements.")]
    [SerializeField] private CanvasGroup _content;
    [Tooltip("Where the elements come from, measured from their place.")]
    [SerializeField] private Vector2 _entry = new Vector2(-70f, 0f);
    [Tooltip("Seconds between two elements that come.")]
    [SerializeField] private float _stagger = 0.014f;

    private const float OpenDuration = 0.7f;
    private const float RumbleDuration = 0.95f;
    private const float CloseDuration = 0.34f;
    private const float ElementDuration = 0.26f;

    private readonly List<(RectTransform rect, Vector2 home)> _elements = new List<(RectTransform, Vector2)>();
    private Sequence _motion;

    public bool IsOpen { get; private set; }

    public PowderGraphic Dust => _powder;

    private void Awake()
    {
        foreach (RectTransform element in _content.transform)
        {
            // The letters of the title come one by one
            if (!element.TryGetComponent(out MenuTitle _)) _elements.Add((element, element.anchoredPosition));
        }

        _powder.Openness = 0f;
        Rest();
    }

    /// <summary>
    /// Moves down what is under an element that was hidden, by its height. Call it before the panel opens.
    /// </summary>
    public void MakeRoom(RectTransform row)
    {
        float top = _elements.Find(element => element.rect == row).home.y;
        for (int i = 0; i < _elements.Count; i++)
        {
            var (rect, home) = _elements[i];
            if (home.y < top) _elements[i] = (rect, home + Vector2.down * row.sizeDelta.y);
        }
    }

    /// <summary>
    /// Opens or closes the panel, from where it is now.
    /// </summary>
    public void SetOpen(bool isOpen)
    {
        if (IsOpen == isOpen) return;

        IsOpen = isOpen;
        _content.blocksRaycasts = isOpen;
        _motion?.Kill();
        _motion = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        if (isOpen) Open();
        else Close();
    }

    /// <summary>
    /// Makes the front of the dust wide and ragged while it gains or loses ground. It settles after a while.
    /// </summary>
    public void Rumble(float force)
    {
        DOTween.Kill(_powder);
        DOTween.To(() => _powder.Rumble, value => _powder.Rumble = value, 0f, RumbleDuration).From(force).SetEase(Ease.InQuad)
            .SetUpdate(true).SetTarget(_powder).SetLink(gameObject);
    }

    private void Open()
    {
        _powder.enabled = true;
        _content.gameObject.SetActive(true);
        _motion.Join(DOTween.To(() => _powder.Openness, value => _powder.Openness = value, 1f, OpenDuration).SetEase(Ease.OutCubic));
        Rumble(1f);

        for (int i = 0; i < _elements.Count; i++)
        {
            _motion.Insert(i * _stagger, _elements[i].rect.DOAnchorPos(_elements[i].home, ElementDuration).SetEase(Ease.OutExpo));
        }
    }

    private void Close()
    {
        _motion.Join(DOTween.To(() => _powder.Openness, value => _powder.Openness = value, 0f, CloseDuration).SetEase(Ease.InQuad));
        Rumble(0.6f);
        _motion.OnComplete(Rest);
    }

    /// <summary>
    /// A hidden panel costs nothing. Its elements wait for the next time.
    /// </summary>
    private void Rest()
    {
        foreach (var (rect, home) in _elements) rect.anchoredPosition = home + _entry;
        _powder.enabled = false;
        _content.gameObject.SetActive(false);
    }
}
