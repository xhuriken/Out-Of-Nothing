using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Tells under the score what the player just got: the real looks come one after the other, with a name and the place to find it, and leave by themselves.
/// What comes together makes one notice. It waits for the end of a big event, for the sign of a wish that is over and for the menu.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class NewsNotice : MonoBehaviour
{
    [SerializeField] private WishSign _sign;
    [Tooltip("The light under a look. Each look gets a copy of it.")]
    [SerializeField] private PowderLight _model;
    [SerializeField] private TMP_Text _words;

    // Shapes, in pixels of the reference screen
    private const float Size = 44f;
    private const float NextLook = 56f;
    private const float Gap = 14f; // Between the looks and the words
    private const float UnderSign = 62f;
    private const int MaxLooks = 5; // The others make the next notice
    private const int Order = 1; // Just over the dust and the texts of the score
    private const float NameSoftness = 0.2f;
    private const float LightStrength = 0.75f;
    private static readonly Color HintColor = new Color(0.62f, 0.62f, 0.65f);

    // Motion
    private const float Pause = 0.8f; // After what gave the news: one thing moves at a time
    private const float Stay = 5f;
    private const float BirthDuration = 0.45f;
    private const float BirthDelay = 0.2f; // The dust comes first
    private const float NextDelay = 0.12f;
    private const float WordsDuration = 0.5f;
    private const float LeaveDuration = 0.22f;
    private const float SlideSpeed = 8f;

    private readonly List<News> _waiting = new List<News>();
    private readonly List<PowderLight> _lights = new List<PowderLight>(); // One for each look that shows
    private RectTransform _transform;
    private CanvasRenderer _renderer;
    private float _home;
    private float _wordsAlpha;
    private float _time; // Seconds before it can come, then before it leaves

    /// <summary>
    /// What it covers now, in its own space, for the dust under it. Empty when there is nothing to tell.
    /// </summary>
    public Rect Extent { get; private set; }

    // Under the sign, or in its place
    private float Place => _home - (_sign.IsShown ? UnderSign : 0f);

    private static bool IsBusy => Quasar.IsRunning || Pulsar.IsRunning || HeritageSequence.IsRunning || RainbowBirth.IsRunning || (MenuController.Instance != null && MenuController.Instance.IsOpen);

    private void Awake()
    {
        _transform = (RectTransform)transform;
        _renderer = GetComponent<CanvasRenderer>();
        _home = _transform.anchoredPosition.y;
        SetWordsAlpha(0f);
    }

    private void OnEnable()
    {
        WishManager.Learned += Add;
        WishManager.Seen += Forget;
    }

    private void OnDisable()
    {
        WishManager.Learned -= Add;
        WishManager.Seen -= Forget;
    }

    /// <summary>
    /// The notice waits as long as the menu is open: the player can read the page before it comes.
    /// </summary>
    private void Forget(ItemData item) => _waiting.RemoveAll(news => news.Item == item && !news.IsInShop);

    /// <summary>
    /// Adds something to the next notice.
    /// </summary>
    public void Add(News news)
    {
        if (news.IsSilent) return;

        // What was a hint can be known before the notice comes
        _waiting.RemoveAll(other => other.Item == news.Item);
        _waiting.Add(news);
        if (_lights.Count == 0) _time = Pause;
    }

    private void Update()
    {
        if (_lights.Count == 0 && _waiting.Count == 0) return;

        _time -= Time.deltaTime;
        if (_lights.Count == 0)
        {
            if (_time <= 0f && !IsBusy && !_sign.IsLeaving) Show();
            return;
        }

        // No group fades the looks, which are made of meshes
        _transform.localScale = Vector3.one * _renderer.GetInheritedAlpha();
        MoveTo(Mathf.Lerp(_transform.anchoredPosition.y, Place, 1f - Mathf.Exp(-SlideSpeed * Time.deltaTime)));
        if (_time <= 0f || IsBusy) Leave();
    }

    /// <summary>
    /// The fade of the text itself forgets the letters with an accent: they come from another font, in a mesh of their own.
    /// </summary>
    private void FadeWords(float alpha, float duration)
    {
        DOTween.Kill(_words);
        float start = _wordsAlpha;
        DOVirtual.Float(0f, 1f, duration, part => SetWordsAlpha(Mathf.Lerp(start, alpha, part))).SetEase(Ease.Linear).SetUpdate(true).SetTarget(_words).SetLink(gameObject);
    }

    private void SetWordsAlpha(float alpha)
    {
        _wordsAlpha = alpha;
        foreach (CanvasRenderer part in _words.GetComponentsInChildren<CanvasRenderer>(true)) part.SetAlpha(alpha);
    }

    private void MoveTo(float height) => _transform.anchoredPosition = new Vector2(_transform.anchoredPosition.x, height);

    private void Show()
    {
        _time = Stay;
        _transform.localScale = Vector3.one;
        MoveTo(Place);

        // From the edge of the screen to the words
        List<News> news = _waiting.GetRange(0, Mathf.Min(_waiting.Count, MaxLooks));
        _waiting.RemoveRange(0, news.Count);
        foreach (News one in news) AddLook(one);

        float right = -(news.Count - 1) * NextLook - Size * 0.5f - Gap;
        _words.text = GetWords(news, _lights[0].color);
        _words.rectTransform.anchoredPosition = new Vector2(right, 0f);
        _words.ForceMeshUpdate(); // The letters of the other font need their own mesh before the fade
        FadeWords(1f, WordsDuration);
        Extent = Rect.MinMaxRect(right - _words.preferredWidth, -Size * 0.5f, Size * 0.5f, Size * 0.5f);
    }

    private void AddLook(News news)
    {
        PowderLight light = Instantiate(_model, transform);
        light.rectTransform.anchoredPosition = Vector2.left * (NextLook * _lights.Count);
        light.transform.SetAsFirstSibling();
        light.gameObject.SetActive(true);

        bool isHint = news.Knowledge == Knowledge.Hinted;
        EntityLook look = EntityLook.Create(news.Item.previewPrefab, light.transform);
        look.Fit(Size, _words.canvas.sortingLayerID, Order);
        if (isHint) look.TurnIntoGhost();
        light.Surround(look);

        float delay = BirthDelay + NextDelay * _lights.Count;
        look.Appear(BirthDuration, delay);
        light.Glow(isHint ? HintColor : look.Accent, LightStrength, delay + BirthDuration);
        _lights.Add(light);
    }

    /// <summary>
    /// A name and its place. Several looks speak for themselves: they only have the place.
    /// </summary>
    private static string GetWords(List<News> news, Color light)
    {
        bool isInShop = news.Exists(one => one.IsInShop);
        bool isInJournal = news.Exists(one => !one.IsInShop);
        string place = $"<size=70%><alpha=#90>{Words.In(isInShop && isInJournal ? "Rainbow Hole and Journal" : isInShop ? "Rainbow Hole" : "Journal")}";
        if (news.Count > 1) return place;

        return $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(light, Color.white, NameSoftness))}>{WishManager.GetTitle(news[0].Item)}</color>\n{place}";
    }

    private void Leave()
    {
        Extent = Rect.zero;
        _time = Pause;
        FadeWords(0f, LeaveDuration);
        foreach (PowderLight light in _lights)
        {
            light.transform.DOScale(0f, LeaveDuration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(light.gameObject).OnComplete(() => Destroy(light.gameObject));
        }
        _lights.Clear();
    }
}
