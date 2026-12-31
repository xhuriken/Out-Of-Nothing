using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The title of the heritage. EVERYTHING falls letter by letter, like the names of the mega structures. The hole eats EVERY: each letter turns around it,
/// longer and thinner, until it is a thread. THING stays, an N falls before it, and the O is the First Ball itself, that the shader draws.
/// </summary>
public class HeritageTitle : MonoBehaviour
{
    private const int CanvasOrder = 500;
    private const int GhostCount = 3; // Trail of an eaten letter
    private const float FallDuration = 0.16f;
    private const float FallScale = 1.5f;
    private const string LastWord = "NOTHING";

    private TMP_Text[] _letters;
    private TMP_Text[,] _ghosts;
    private TMP_Text _letterN;

    public static HeritageTitle Create()
    {
        HeritageTitle title = new GameObject("Heritage Title", typeof(Canvas), typeof(CanvasScaler)).AddComponent<HeritageTitle>();
        title.Build();
        return title;
    }

    private void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasOrder;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(HeritageTimeline.ScreenWidth, 1080f);
        scaler.matchWidthOrHeight = 0f;

        string word = HeritageTimeline.Title;
        _ghosts = new TMP_Text[HeritageTimeline.GulpCount, GhostCount];
        for (int i = 0; i < HeritageTimeline.GulpCount; i++)
        {
            for (int j = 0; j < GhostCount; j++) _ghosts[i, j] = AddLetter(word[i]);
        }
        _letters = new TMP_Text[word.Length];
        for (int i = 0; i < word.Length; i++) _letters[i] = AddLetter(word[i]);
        _letterN = AddLetter(LastWord[0]);
    }

    private TMP_Text AddLetter(char letter)
    {
        TextMeshProUGUI text = new GameObject("Letter " + letter, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(transform, false);
        text.rectTransform.sizeDelta = Vector2.one * HeritageTimeline.LetterSize * 2f;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = HeritageTimeline.LetterSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = letter.ToString();
        text.alpha = 0f;
        return text;
    }

    /// <summary>
    /// Shows the title at a time of the scene.
    /// </summary>
    /// <param name="holeRadius">Radius of the hole, in units of the screen.</param>
    public void Show(float time, in HeritagePicture picture, float holeRadius, float aspect)
    {
        // The view goes to the First Ball: the other letters leave the screen around it
        float zoom = HeritageTimeline.GetCloseUp(time);
        float leave = HeritageTimeline.Smooth((time - HeritageTimeline.Approach - 0.15f) / 1.1f);
        int count = _letters.Length;
        for (int i = 0; i < count; i++)
        {
            float age = time - HeritageTimeline.FirstLetter - i * HeritageTimeline.LetterInterval;
            float place = HeritageTimeline.GetPlace(i, count, HeritageTimeline.WideDistance);
            GetLanding(age, out float scale, out float alpha);
            if (i < HeritageTimeline.GulpCount)
            {
                float eaten = (time - HeritageTimeline.FirstGulp - i * HeritageTimeline.GulpInterval) / HeritageTimeline.GulpDuration;
                if (eaten > 0f)
                {
                    ShowEaten(i, place, eaten, holeRadius);
                    continue;
                }
            }
            else
            {
                // THING slides to its place in the other word
                float slide = HeritageTimeline.Smooth((time - 11.6f) / 2.2f);
                place = Mathf.Lerp(place, HeritageTimeline.GetPlace(i - count + LastWord.Length, LastWord.Length, HeritageTimeline.Distance), slide);
                place = Follow(place, zoom);
                scale *= zoom * (1f - 0.12f * Mathf.Sin(slide * Mathf.PI));
                alpha *= 1f - leave;
            }
            Put(_letters[i], new Vector2(place, age > 0f ? GetShiver(place, i, picture, aspect) : 0f), 0f, Vector2.one * scale, alpha);
        }

        GetLanding(time - HeritageTimeline.LetterN, out float landing, out float light);
        float first = HeritageTimeline.GetPlace(0, LastWord.Length, HeritageTimeline.Distance);
        Put(_letterN, new Vector2(Follow(first, zoom), 0f), 0f, Vector2.one * (landing * zoom), light * (1f - leave));
    }

    /// <summary>
    /// Keeps a letter at its place next to the First Ball, which comes to the middle and gets larger.
    /// </summary>
    private static float Follow(float place, float zoom)
    {
        float ball = HeritageTimeline.LetterOPlace;
        float center = HeritageTimeline.GetCloseUpCenter(zoom) * ball;
        return center + (place - ball) * zoom;
    }

    /// <summary>
    /// Each blow also shakes the letters that are already there.
    /// </summary>
    private static float GetShiver(float place, int index, in HeritagePicture picture, float aspect)
    {
        Vector4 blow = picture.Blow;
        if (blow.w == 0f) return 0f;

        float distance = place * 2f / HeritageTimeline.ScreenWidth * aspect * picture.View - blow.x;
        float front = (Mathf.Abs(distance) - blow.z * 24f) / 2.2f;
        return Mathf.Sin(distance * 3f + index) * Mathf.Exp(-front * front - blow.z * 3f) * HeritageTimeline.LetterSize * 0.1f;
    }

    private void ShowEaten(int index, float place, float part, float holeRadius)
    {
        if (part >= 1f)
        {
            _letters[index].alpha = 0f;
            for (int i = 0; i < GhostCount; i++) _ghosts[index, i].alpha = 0f;
            return;
        }

        // A letter over the hole goes to its edge first
        float side = place < 0f ? -1f : 1f;
        float fall = part * part * (1.6f * part + 0.4f) * 0.5f;
        float distance = Mathf.Abs(place);
        if (distance < holeRadius) distance = Mathf.Lerp(distance, holeRadius * 1.02f, HeritageTimeline.Smooth(part * 2.2f));
        distance = Mathf.Lerp(distance, holeRadius * 0.9f, fall);
        float square = part * part;
        float alpha = 1f - Mathf.Pow(part, 5f);
        Vector2 scale = new Vector2(1f + 1.6f * square, Mathf.Max(0.03f, 1f - 0.96f * square)) * (1f - 0.35f * part);
        for (int i = 0; i <= GhostCount; i++)
        {
            float angle = (side < 0f ? Mathf.PI : 0f) + 3.4f * Mathf.Pow(part, 1.7f) - i * 0.32f * square;
            Vector2 spot = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle)) * distance;
            float turn = -(angle + (side < 0f ? Mathf.PI : 0f) + square * Mathf.PI * 0.5f) * Mathf.Rad2Deg;
            if (i == 0)
            {
                Put(_letters[index], spot, turn, scale, alpha);
                continue;
            }
            TMP_Text ghost = _ghosts[index, i - 1];
            ghost.color = Color.HSVToRGB(Mathf.Repeat(angle / (2f * Mathf.PI) + part, 1f), 0.75f, 1f);
            Put(ghost, spot, turn, scale, alpha * 0.3f * part * (1f - i / (GhostCount + 1f)));
        }
    }

    /// <summary>
    /// Large and pale, it falls to its place, then shivers a little.
    /// </summary>
    private static void GetLanding(float age, out float scale, out float alpha)
    {
        float fall = Mathf.Clamp01(1f + age / FallDuration);
        scale = age < 0f ? 1f + FallScale * (1f - fall * fall * fall) : 1f + 0.07f * Mathf.Exp(-age * 9f) * Mathf.Cos(age * 26f);
        alpha = fall * fall;
    }

    private static void Put(TMP_Text letter, Vector2 place, float turn, Vector2 scale, float alpha)
    {
        letter.rectTransform.anchoredPosition = place;
        letter.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
        letter.rectTransform.localScale = new Vector3(scale.x, scale.y, 1f);
        letter.alpha = alpha;
    }
}
