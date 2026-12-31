using TMPro;
using UnityEngine;

/// <summary>
/// Shows how many times each ball counts, next to the score. Nothing shows in the first world.
/// The score writes on the right of the screen, so it stays on its left side.
/// </summary>
public class HeritageSign : MonoBehaviour
{
    private const float Size = 0.62f; // Part of the size of the score
    private const float Gap = 26f;
    private const float FallDuration = 0.16f;
    private const float FollowSpeed = 14f;
    private static readonly Color _color = new Color(1f, 0.25f, 0.2f, 0.9f);

    private TMP_Text _score;
    private TextMeshProUGUI _text;
    private int _shown = 1;
    private float _birth;
    private float _place;

    /// <summary>
    /// Adds the sign to a score.
    /// </summary>
    public static void Create(TMP_Text score)
    {
        HeritageSign sign = new GameObject("Appetite", typeof(RectTransform)).AddComponent<HeritageSign>();
        sign.transform.SetParent(score.transform, false);
        sign._score = score;
        sign._text = sign.gameObject.AddComponent<TextMeshProUGUI>();
        sign._text.font = score.font;
        sign._text.color = _color;
        sign._text.alignment = TextAlignmentOptions.Right;
        sign._text.textWrappingMode = TextWrappingModes.NoWrap;
        sign._text.raycastTarget = false;
        RectTransform rect = sign._text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(300f, 80f);
    }

    private void LateUpdate()
    {
        if (!HeritageSequence.IsAppetiteSecret && _shown != Heritage.Appetite)
        {
            _shown = Heritage.Appetite;
            _birth = Time.unscaledTime;
            _text.text = $"x{_shown}";
            _place = GetPlace();
        }
        _text.enabled = _shown > 1 && !HeritageSequence.IsAppetiteSecret;
        if (!_text.enabled) return;

        // It lands like a letter of a title, then follows the score
        float age = Time.unscaledTime - _birth - FallDuration;
        float fall = Mathf.Clamp01(1f + age / FallDuration);
        float scale = age < 0f ? 1f + 1.5f * (1f - fall * fall * fall) : 1f + 0.12f * Mathf.Exp(-age * 7f) * Mathf.Cos(age * 22f);
        _place = Mathf.Lerp(_place, GetPlace(), 1f - Mathf.Exp(-Time.unscaledDeltaTime * FollowSpeed));
        _text.fontSize = _score.fontSize * Size;
        _text.alpha = _color.a * fall * fall;
        _text.rectTransform.anchoredPosition = new Vector2(_place, 0f);
        _text.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    private float GetPlace() => -(_score.preferredWidth + Gap);
}
