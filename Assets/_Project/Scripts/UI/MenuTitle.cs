using System.Linq;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// The name of the game at the top of the menu. Its letters come one by one. A letter shifts and turns a little when the mouse touches its place,
/// never onto another letter, and comes back as soon as the mouse leaves it.
/// </summary>
public class MenuTitle : MonoBehaviour
{
    private class Letter
    {
        public RectTransform Body;
        public Vector2 Home;
        public Vector2 Place; // Where it is, or where it goes
        public bool IsAway;
    }

    [Tooltip("In the order they come, with the ball. Their own rectangles are as large as what they draw.")]
    [SerializeField] private RectTransform[] _letters;
    [Tooltip("The one that never moves: the player can click on it.")]
    [SerializeField] private RectTransform _ball;

    private const float FirstLetter = 0.05f;
    private const float LetterStagger = 0.028f;
    private const float LetterDuration = 0.22f;
    private const float MinShift = 12f;
    private const float MaxShift = 30f;
    private const float MinTilt = 5f;
    private const float MaxTilt = 16f;
    private const float ShiftDuration = 0.14f;
    private const float ReturnDuration = 0.18f;
    private const int Tries = 120;

    private Letter[] _places;

    private void Awake()
    {
        _places = _letters.Select(letter => new Letter { Body = letter, Home = letter.localPosition, Place = letter.localPosition }).ToArray();
    }

    private void OnEnable()
    {
        for (int i = 0; i < _places.Length; i++)
        {
            Transform body = _places[i].Body;
            if (body == _ball) continue; // It has its own birth

            body.localScale = Vector3.zero;
            body.DOScale(1f, LetterDuration).SetEase(Ease.OutExpo).SetDelay(FirstLetter + i * LetterStagger).SetUpdate(true).SetLink(body.gameObject);
        }
    }

    private void OnDisable()
    {
        foreach (Letter letter in _places)
        {
            letter.Body.DOKill();
            letter.Place = letter.Home;
            letter.IsAway = false;
            letter.Body.localPosition = letter.Home;
            letter.Body.localRotation = Quaternion.identity;
        }
    }

    private void Update()
    {
        Vector2 mouse = transform.InverseTransformPoint(GameInputManager.Instance.GetCursorWorldPosition());
        foreach (Letter letter in _places)
        {
            if (letter.Body == _ball) continue;

            bool isTouched = GetArea(letter, letter.Home).Contains(mouse);
            if (isTouched == letter.IsAway) continue;

            letter.IsAway = isTouched;
            if (isTouched) Shift(letter);
            else Move(letter, letter.Home, 0f, ReturnDuration, Ease.OutBack);
        }
    }

    /// <summary>
    /// Sends a letter to a random free place just next to its own. Without any, it only turns.
    /// </summary>
    private void Shift(Letter letter)
    {
        float tilt = Random.Range(MinTilt, MaxTilt) * (Random.value < 0.5f ? -1f : 1f);
        Vector2 place = letter.Home;
        for (int i = 0; i < Tries; i++)
        {
            Vector2 tried = letter.Home + (Vector2)(Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector3.right) * Random.Range(MinShift, MaxShift);
            if (!IsFree(letter, tried)) continue;

            place = tried;
            break;
        }
        Move(letter, place, tilt, ShiftDuration, Ease.OutExpo);
    }

    /// <summary>
    /// The homes of the others are never free: their letters can come back at any moment.
    /// </summary>
    private bool IsFree(Letter letter, Vector2 place)
    {
        Rect area = GetArea(letter, place);
        return !_places.Any(other => other != letter && (area.Overlaps(GetArea(other, other.Home)) || area.Overlaps(GetArea(other, other.Place))));
    }

    private static Rect GetArea(Letter letter, Vector2 place) => new Rect(place - letter.Body.rect.size * 0.5f, letter.Body.rect.size);

    private static void Move(Letter letter, Vector2 place, float tilt, float duration, Ease ease)
    {
        letter.Place = place;
        letter.Body.DOKill();
        letter.Body.localScale = Vector3.one; // It may still be coming
        letter.Body.DOLocalMove(place, duration).SetEase(ease).SetUpdate(true).SetLink(letter.Body.gameObject);
        letter.Body.DOLocalRotate(new Vector3(0f, 0f, tilt), duration).SetEase(ease).SetUpdate(true).SetLink(letter.Body.gameObject);
    }
}
