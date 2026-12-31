using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the name of a mega structure in the middle of the screen, like the one of a boss. The letters fall one by one, slowly, and each one hits hard.
/// The one of the nightmare is there at once.
/// Built by code when a title shows, and gone after it.
/// </summary>
public class MegaStructureTitle : MonoBehaviour
{
    // For a screen of 1920 x 1080
    private const float LetterSize = 130f;
    private const float LetterDistance = 215f;
    private const int CanvasOrder = 500;

    // Times in seconds
    private const float FirstImpact = 0.3f;
    private const float LetterInterval = 0.65f;
    private const float SpaceInterval = 0.5f;
    private const float FallDuration = 0.16f;
    private const float HoldDuration = 2.2f;
    private const float FadeDuration = 1.1f;

    private const float FallScale = 1.5f;

    // The blow: each picture stays about three frames. Only two are white, so it is not a strobe
    private const float StrikeLetterSize = 158f;
    private const float StrikeLetterDistance = 180f;
    private const float PictureDuration = 0.05f;
    private const float StrikeShake = 34f;
    private const float StrikeDrift = 0.07f; // The letters come slowly closer until they are gone
    private static readonly Color Blood = new Color(1f, 0.05f, 0.1f);
    private static readonly (Color back, Color letters, float scale)[] Pictures =
    {
        (Color.white, Color.black, 1.7f),
        (Color.black, Blood, 1.42f),
        (Color.white, Color.black, 1.24f),
        (Blood, Color.black, 1.12f)
    };
    private const float LastForce = 1.6f;

    private static MegaStructureTitle _instance;

    private TMP_Text[] _letters;
    private float[] _impacts;
    private Action<float> _onImpact;
    private float _time;
    private int _landed;
    private float _end;
    private float _fadeDuration = FadeDuration;
    private float _size;
    private float _distance;
    private bool _isStrike;
    private Image _back;

    /// <summary>
    /// True while a title is on the screen: what is bright behind it gets dimmer.
    /// </summary>
    public static bool IsShown => _instance != null;

    /// <summary>
    /// Shows a title in place of the current one.
    /// </summary>
    /// <param name="onImpact">Called when a letter lands, with its force: 1, and more for the last one.</param>
    public static void Show(string title, Action<float> onImpact)
    {
        Create(title, onImpact, LetterSize, LetterDistance);
    }

    /// <summary>
    /// Shows a title with all its letters at once, like a blow: a few frames of white, black and red, then the letters shiver and stay.
    /// They leave in a long fade.
    /// </summary>
    public static void Strike(string title, float holdDuration, float fadeDuration)
    {
        Create(title, null, StrikeLetterSize, StrikeLetterDistance);
        _instance._isStrike = true;
        _instance._end = holdDuration;
        _instance._fadeDuration = fadeDuration;
        _instance._back = _instance.AddBack();
        _instance.Update();
    }

    private static void Create(string title, Action<float> onImpact, float size, float distance)
    {
        if (_instance != null) Destroy(_instance.gameObject);

        _instance = new GameObject("Mega Structure Title", typeof(Canvas), typeof(CanvasScaler)).AddComponent<MegaStructureTitle>();
        _instance._size = size;
        _instance._distance = distance;
        _instance.Build(title, onImpact);
    }

    private void Build(string title, Action<float> onImpact)
    {
        _onImpact = onImpact;
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasOrder;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;

        _letters = new TMP_Text[title.Length];
        _impacts = new float[title.Length];
        float impact = FirstImpact;
        for (int i = 0; i < title.Length; i++)
        {
            _impacts[i] = impact;
            impact += title[i] == ' ' ? SpaceInterval : LetterInterval;
            _letters[i] = AddLetter(title[i], (i - (title.Length - 1) * 0.5f) * _distance);
        }
        _end = _impacts[title.Length - 1] + HoldDuration;
    }

    private TMP_Text AddLetter(char letter, float x)
    {
        TextMeshProUGUI text = new GameObject("Letter " + letter, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(transform, false);
        text.rectTransform.sizeDelta = Vector2.one * _size * 2f;
        text.rectTransform.anchoredPosition = new Vector2(x, 0f);
        text.font = TMP_Settings.defaultFontAsset;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = _size;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = letter.ToString();
        text.alpha = 0f;
        return text;
    }

    private void Update()
    {
        _time += Time.deltaTime;
        float fade = 1f - Mathf.Clamp01((_time - _end) / _fadeDuration);
        if (_isStrike)
        {
            ShowStrike(fade * fade);
            if (_time >= _end + _fadeDuration) Destroy(gameObject);
            return;
        }

        for (int i = 0; i < _letters.Length; i++) ShowLetter(_letters[i], _time - _impacts[i], fade);

        while (_landed < _letters.Length && _time >= _impacts[_landed])
        {
            bool isLast = _landed == _letters.Length - 1;
            if (_letters[_landed].text != " ") _onImpact?.Invoke(isLast ? LastForce : 1f);
            _landed++;
        }
        if (_time >= _end + _fadeDuration) Destroy(gameObject);
    }

    private Image AddBack()
    {
        Image back = new GameObject("Back", typeof(RectTransform)).AddComponent<Image>();
        back.rectTransform.SetParent(transform, false);
        back.rectTransform.SetAsFirstSibling();
        back.rectTransform.anchorMin = Vector2.zero;
        back.rectTransform.anchorMax = Vector2.one;
        back.rectTransform.sizeDelta = Vector2.zero;
        back.raycastTarget = false;
        return back;
    }

    private void ShowStrike(float fade)
    {
        int picture = Mathf.FloorToInt(_time / PictureDuration);
        bool isBlow = picture < Pictures.Length;
        _back.enabled = isBlow;
        float after = Mathf.Max(0f, _time - Pictures.Length * PictureDuration);
        float scale = 1f + 0.16f * Mathf.Exp(-after * 8f) * Mathf.Cos(after * 34f) + StrikeDrift * after / (_end + _fadeDuration);
        Color color = Color.white;
        if (isBlow)
        {
            _back.color = Pictures[picture].back;
            color = Pictures[picture].letters;
            scale = Pictures[picture].scale;
        }
        color.a = fade;

        // The whole word jumps, and each letter a bit on its own
        float force = isBlow ? 1f : Mathf.Exp(-after * 5f);
        Vector2 jump = UnityEngine.Random.insideUnitCircle * (StrikeShake * force);
        for (int i = 0; i < _letters.Length; i++)
        {
            float place = (i - (_letters.Length - 1) * 0.5f) * _distance;
            _letters[i].rectTransform.anchoredPosition = new Vector2(place * scale, 0f) + jump + UnityEngine.Random.insideUnitCircle * (StrikeShake * 0.4f * force);
            _letters[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
            _letters[i].color = color;
        }
    }

    /// <summary>
    /// Large and pale, it falls to its place, then shivers a little.
    /// </summary>
    /// <param name="age">Time since it landed.</param>
    private static void ShowLetter(TMP_Text letter, float age, float fade)
    {
        float fall = Mathf.Clamp01(1f + age / FallDuration);
        float scale = age < 0f ? 1f + FallScale * (1f - fall * fall * fall) : 1f + 0.07f * Mathf.Exp(-age * 9f) * Mathf.Cos(age * 26f);
        letter.rectTransform.localScale = new Vector3(scale, scale, 1f);
        letter.alpha = fall * fall * fade;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
