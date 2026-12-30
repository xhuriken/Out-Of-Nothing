using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The numbers of the rhythm game: the chain and the points. The words are for Nothing, see MonologueManager.Say.
/// Built by code for one game, and destroyed with it.
/// </summary>
public class RhythmText : MonoBehaviour
{
    // For a screen of 1920 x 1080
    private const float ChainSize = 84f;
    private const float ScoreSize = 40f;
    private const float ChainHeight = -250f;
    private const float ScoreHeight = -400f;
    private const int CanvasOrder = 490; // Under the title
    private const float JumpDuration = 0.08f;

    private TMP_Text _chain;
    private TMP_Text _score;
    private float _chainTime = float.NegativeInfinity;

    /// <summary>
    /// Creates the text under an object.
    /// </summary>
    public static RhythmText Create(Transform parent)
    {
        RhythmText text = new GameObject("Rhythm Text", typeof(Canvas), typeof(CanvasScaler)).AddComponent<RhythmText>();
        text.transform.SetParent(parent, false);
        text.Build();
        return text;
    }

    private void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasOrder;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        _chain = AddText("Chain", ChainSize, ChainHeight);
        _score = AddText("Score", ScoreSize, ScoreHeight);
    }

    private TMP_Text AddText(string label, float size, float height)
    {
        TextMeshProUGUI text = new GameObject(label, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(transform, false);
        text.rectTransform.sizeDelta = new Vector2(1400f, size * 2f);
        text.rectTransform.anchoredPosition = new Vector2(0f, height);
        text.font = TMP_Settings.defaultFontAsset;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    /// <summary>
    /// Shows the points of the game.
    /// </summary>
    public void ShowScore(string score)
    {
        _score.text = score;
    }

    /// <summary>
    /// Shows the good beats in a row, and makes them jump.
    /// </summary>
    public void ShowChain(int chain)
    {
        _chainTime = Time.time;
        _chain.text = chain > 1 ? "x" + chain : string.Empty;
    }

    private void Update()
    {
        _chain.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Exp(-(Time.time - _chainTime) / JumpDuration));
    }
}
