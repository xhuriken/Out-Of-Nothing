using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The end of a world: the Nightmare Ball swallows the screen, darkness flows in, and the scene starts again.
/// Its object survives the reload of the scene, to fade the darkness out.
/// </summary>
public class NightmareTransitionHelper : MonoBehaviour
{
    /// <summary>
    /// Plays the sequence with the given ball, reloads the scene, then destroys this object.
    /// </summary>
    public IEnumerator Run(BallEntity ball, Vector3 originalScale, string activeSceneName)
    {
        // 1. Violent camera shake
        if (Camera.main != null)
        {
            Camera.main.transform.DOKill();
            Camera.main.transform.DOShakePosition(3.2f, 1.8f, 40).SetUpdate(true);
        }

        // 2. Swell up ball to consume the viewport
        if (ball != null)
        {
            ball.IsProcessing = true; // freeze standard physics
            if (ball.Rb != null)
            {
                ball.Rb.bodyType = RigidbodyType2D.Kinematic;
                ball.Rb.linearVelocity = Vector2.zero;
                ball.Rb.angularVelocity = 0f;
            }
            // Animate moving to center of screen while expanding
            if (Camera.main != null)
            {
                Vector3 centerTarget = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 10f));
                centerTarget.z = 0f;
                ball.transform.DOMove(centerTarget, 2f).SetEase(Ease.OutCubic).SetUpdate(true);
            }
            ball.transform.DOScale(originalScale * 25f, 2.5f)
                .SetEase(Ease.InExpo)
                .SetUpdate(true);
        }

        // 3. Spooky Flowing Darkness (Ténèbres coulantes) UI
        GameObject overlay = gameObject; // The canvas container

        Canvas canvas = overlay.GetComponent<Canvas>();
        if (canvas == null) canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99999;

        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = overlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        // Container panel for the blobs
        GameObject panelObj = new GameObject("DarknessPanel");
        panelObj.transform.SetParent(overlay.transform, false);
        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        Sprite knobSprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd");

        int blobCount = 16;
        List<RectTransform> blobs = new List<RectTransform>();

        for (int i = 0; i < blobCount; i++)
        {
            GameObject blob = new GameObject($"InkBlob_{i}");
            blob.transform.SetParent(panelObj.transform, false);

            Image img = blob.AddComponent<Image>();
            img.sprite = knobSprite;
            img.color = new Color(0.02f, 0.02f, 0.02f, 1f); // Dark black ink

            RectTransform rect = blob.GetComponent<RectTransform>();
            blobs.Add(rect);

            rect.anchorMin = new Vector2(Random.Range(-0.1f, 1.1f), Random.Range(-0.1f, 1.1f));
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(250f, 250f);
            rect.localScale = Vector3.zero;

            float delay = Random.Range(0f, 0.8f);
            float duration = Random.Range(1.0f, 1.8f);
            float targetScale = Random.Range(5f, 8f);

            rect.DOScale(targetScale, duration)
                .SetDelay(delay)
                .SetEase(Ease.InQuad)
                .SetUpdate(true);
        }

        GameObject bgObj = new GameObject("DarknessBG");
        bgObj.transform.SetParent(panelObj.transform, false);
        bgObj.transform.SetAsFirstSibling();

        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = Color.clear;
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        bgImg.DOColor(new Color(0.02f, 0.02f, 0.02f, 1f), 2.2f)
            .SetEase(Ease.InCubic)
            .SetUpdate(true);

        yield return new WaitForSecondsRealtime(2.8f);

        var loadOp = SceneManager.LoadSceneAsync(activeSceneName);
        while (!loadOp.isDone)
        {
            yield return null;
        }

        bgImg.color = new Color(0.02f, 0.02f, 0.02f, 1f);

        foreach (var rect in blobs)
        {
            if (rect != null) rect.gameObject.SetActive(false);
        }

        yield return new WaitForSecondsRealtime(0.5f);

        bgImg.DOColor(Color.clear, 1.5f)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);

        yield return new WaitForSecondsRealtime(1.5f);

        Destroy(overlay);
    }
}
