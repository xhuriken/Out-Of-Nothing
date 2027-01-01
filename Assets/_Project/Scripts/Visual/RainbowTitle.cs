using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The name of the Rainbow Hole, in two lines. The letters fall one by one, and all her colors flow from a letter to the next. At the end, she swallows it, last letter first.
/// Built by code when it shows, and gone after it.
/// </summary>
public class RainbowTitle : MonoBehaviour
{
    private static readonly string[] Lines = { "RAINBOW", "HOLE" };

    // For a screen of 1920 x 1080
    private const float LetterSize = 185f;
    private const float LetterDistance = 205f;
    private const float FirstLineHeight = 170f;
    private const float LineDistance = 330f;
    private const int CanvasOrder = 500;

    // Times in seconds
    private const float FirstImpact = 0.2f;
    private const float LetterInterval = 0.3f;
    private const float LineInterval = 0.22f;
    private const float FallDuration = 0.17f;
    private const float FallScale = 0.9f;
    private const float SwallowInterval = 0.09f;
    private const float SwallowDuration = 0.5f;

    private const float HuePerLetter = 0.085f;
    private const float HueSpeed = 0.16f;
    private const float LastForce = 1.8f;

    private struct Letter
    {
        public TMP_Text Text;
        public Vector2 Place;
        public float Hue;
        public float Impact;
        public bool IsGone;
    }

    private static RainbowTitle _instance;

    private Letter[] _letters;
    private RectTransform _canvas;
    private Transform _her;
    private Camera _camera;
    private float _swallowTime;
    private Action<int, float> _onLetter;
    private Action<int> _onGulp;
    private float _time;
    private int _landed;

    /// <summary>
    /// Shows her name.
    /// </summary>
    /// <param name="her">What swallows it.</param>
    /// <param name="swallowTime">When she begins to swallow it, in seconds.</param>
    /// <param name="onLetter">Called when a letter lands, with its index and its force: 1, and more for the last one.</param>
    /// <param name="onGulp">Called when she swallows a letter, with how many are left.</param>
    public static void Show(Transform her, float swallowTime, Action<int, float> onLetter, Action<int> onGulp)
    {
        if (_instance != null) Destroy(_instance.gameObject);

        _instance = new GameObject("Rainbow Title", typeof(Canvas), typeof(CanvasScaler)).AddComponent<RainbowTitle>();
        _instance._her = her;
        _instance._swallowTime = swallowTime;
        _instance._onLetter = onLetter;
        _instance._onGulp = onGulp;
        _instance.Build();
    }

    private void Build()
    {
        _camera = Camera.main;
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasOrder;
        _canvas = (RectTransform)transform;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;

        _letters = new Letter[Lines[0].Length + Lines[1].Length];
        int index = 0;
        for (int i = 0; i < Lines.Length; i++)
        {
            for (int j = 0; j < Lines[i].Length; j++)
            {
                float middle = j - (Lines[i].Length - 1) * 0.5f;
                _letters[index] = new Letter
                {
                    Text = AddLetter(Lines[i][j]),
                    Place = new Vector2(middle * LetterDistance, FirstLineHeight - i * LineDistance),
                    Hue = middle * HuePerLetter + i * 0.08f,
                    Impact = FirstImpact + index * LetterInterval + i * LineInterval
                };
                index++;
            }
        }
    }

    private TMP_Text AddLetter(char letter)
    {
        TextMeshProUGUI text = new GameObject("Letter " + letter, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(transform, false);
        text.rectTransform.sizeDelta = Vector2.one * LetterSize * 2f;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = LetterSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.enableVertexGradient = true;
        text.text = letter.ToString();
        text.alpha = 0f;
        return text;
    }

    private void Update()
    {
        _time += Time.deltaTime;
        while (_landed < _letters.Length && _time >= _letters[_landed].Impact)
        {
            _onLetter?.Invoke(_landed, _landed == _letters.Length - 1 ? LastForce : 1f);
            _landed++;
        }

        Vector2 mouth = GetMouth();
        for (int i = 0; i < _letters.Length; i++) ShowLetter(ref _letters[i], i, mouth);
        if (_letters[0].IsGone) Destroy(gameObject);
    }

    private void ShowLetter(ref Letter letter, int index, Vector2 mouth)
    {
        if (letter.IsGone) return;

        float age = _time - letter.Impact;
        float fall = Mathf.Clamp01(1f + age / FallDuration);
        float scale = 1f + FallScale * (1f - fall) * (1f - fall);
        if (age > 0f) scale += 0.07f * Mathf.Exp(-age * 9f) * Mathf.Cos(age * 26f);
        Vector2 place = letter.Place + Vector2.up * (Mathf.Sin(_time * 2.2f + index * 0.55f) * 6f);
        float turn = 0f;

        float eaten = Mathf.Clamp01((_time - _swallowTime - (_letters.Length - 1 - index) * SwallowInterval) / SwallowDuration);
        if (eaten >= 1f)
        {
            letter.IsGone = true;
            letter.Text.enabled = false;
            _onGulp?.Invoke(index);
            return;
        }
        if (eaten > 0f)
        {
            // It first leaves to the side, then falls into her
            float way = eaten * eaten * eaten;
            float side = letter.Place.y > 0f ? 1f : -1f;
            place = Vector2.Lerp(place, mouth, way) + Vector2.up * (side * Mathf.Sin(eaten * Mathf.PI) * 140f * (1f - way));
            scale *= 1f - 0.92f * way;
            turn = way * side * 115f;
        }

        // White when it lands, then all her colors
        float white = age > 0f ? Mathf.Exp(-age * 5f) : 0f;
        float hue = letter.Hue + _time * HueSpeed;
        Color left = Color.Lerp(GetColor(hue - 0.045f), Color.white, white);
        Color right = Color.Lerp(GetColor(hue + 0.045f), Color.white, white);
        Color middle = Color.Lerp(GetColor(hue), Color.white, white);
        TMP_Text text = letter.Text;
        text.colorGradient = new VertexGradient(left, middle, middle, right);
        text.alpha = Mathf.Clamp01(fall * 1.5f);
        text.rectTransform.anchoredPosition = place;
        text.rectTransform.localScale = new Vector3(scale, scale, 1f);
        text.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
    }

    private static Color GetColor(float hue) => Color.HSVToRGB(Mathf.Repeat(hue, 1f), 0.88f, 1f);

    /// <summary>
    /// Finds her on the canvas.
    /// </summary>
    private Vector2 GetMouth()
    {
        if (_her == null || _camera == null) return Vector2.zero;

        Vector2 view = _camera.WorldToViewportPoint(_her.position);
        return Vector2.Scale(view - Vector2.one * 0.5f, _canvas.rect.size);
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
