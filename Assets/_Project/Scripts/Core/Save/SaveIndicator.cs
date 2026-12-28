using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// The small ring that breathes in the bottom right corner of the screen when the game saves by itself.
/// </summary>
public class SaveIndicator : MonoBehaviour
{
    private const float ExitDuration = 0.4f;

    /// <summary>
    /// Shows the ring on the given canvas for a duration in seconds, even when the game is paused.
    /// </summary>
    public static void Show(GameObject prefab, Transform canvas, float duration)
    {
        SaveIndicator indicator = Instantiate(prefab, canvas, false).AddComponent<SaveIndicator>();
        indicator.StartCoroutine(indicator.Co_Play(duration));
    }

    private IEnumerator Co_Play(float duration)
    {
        RectTransform rect = GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-40f, 40f);
        rect.localScale = Vector3.one * 0.8f;

        // Pop in, settle, then breathe until the exit
        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        sequence.Append(rect.DOScale(1.15f, 0.4f).SetEase(Ease.OutElastic));
        sequence.Append(rect.DOScale(1f, 0.15f).SetEase(Ease.InOutSine));
        sequence.Append(rect.DOScale(1.05f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine));

        yield return new WaitForSecondsRealtime(duration - ExitDuration);

        sequence.Kill();
        rect.DOScale(0.8f, 0.35f).SetEase(Ease.InBack).SetUpdate(true).SetLink(gameObject);

        yield return new WaitForSecondsRealtime(ExitDuration);

        Destroy(gameObject);
    }
}
