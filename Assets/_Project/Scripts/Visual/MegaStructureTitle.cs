using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the name of a mega structure in the middle of the screen, like the one of a boss. The letters fall one by one, slowly, and each one hits hard.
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
    private const float LastForce = 1.6f;

    private static MegaStructureTitle _instance;

    private TMP_Text[] _letters;
    private float[] _impacts;
    private Action<float> _onImpact;
    private float _time;
    private int _landed;
    private float _end;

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
        if (_instance != null) Destroy(_instance.gameObject);

        _instance = new GameObject("Mega Structure Title", typeof(Canvas), typeof(CanvasScaler)).AddComponent<MegaStructureTitle>();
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
            _letters[i] = AddLetter(title[i], (i - (title.Length - 1) * 0.5f) * LetterDistance);
        }
        _end = _impacts[title.Length - 1] + HoldDuration;
    }

    private TMP_Text AddLetter(char letter, float x)
    {
        TextMeshProUGUI text = new GameObject("Letter " + letter, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(transform, false);
        text.rectTransform.sizeDelta = Vector2.one * LetterSize * 2f;
        text.rectTransform.anchoredPosition = new Vector2(x, 0f);
        text.font = TMP_Settings.defaultFontAsset;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = LetterSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = letter.ToString();
        text.alpha = 0f;
        return text;
    }

    private void Update()
    {
        _time += Time.deltaTime;
        float fade = 1f - Mathf.Clamp01((_time - _end) / FadeDuration);
        for (int i = 0; i < _letters.Length; i++) ShowLetter(_letters[i], _time - _impacts[i], fade);

        while (_landed < _letters.Length && _time >= _impacts[_landed])
        {
            bool isLast = _landed == _letters.Length - 1;
            if (_letters[_landed].text != " ") _onImpact?.Invoke(isLast ? LastForce : 1f);
            _landed++;
        }
        if (_time >= _end + FadeDuration) Destroy(gameObject);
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
