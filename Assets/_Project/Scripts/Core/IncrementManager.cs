using TMPro;
using UnityEngine;
using Febucci.UI;
using Febucci.UI.Core;

/// <summary>
/// Manages global points/scoring system, updates UI text, and handles individual digit animations.
/// </summary>
/// <remarks>Runs before the TextAnimator's own Update, so a new digit is animated in the frame it appears.</remarks>
[DefaultExecutionOrder(-1)]
public class IncrementManager : MonoBehaviour
{
    public static IncrementManager Instance { get; private set; }

    /// <summary>
    /// The TextMeshPro text component displaying the score.
    /// Supports both 3D text and UI text.
    /// </summary>
    [SerializeField] private TMP_Text _textPoints;

    /// <summary>
    /// The TextAnimator component linked to the points text.
    /// </summary>
    [SerializeField] private TextAnimator_TMP _textAnimator;

    /// <summary>
    /// The TextAnimator Typewriter component linked to the score text.
    /// </summary>
    [SerializeField] private TypewriterCore _typewriter;

    [Header("Score Data")]
    [SerializeField]
    [Tooltip("The current points score.")]
    private double _points = 0;

    private static readonly char[] _digits = "0123456789".ToCharArray();

    // What the UI shows now. NaN differs from every value, so the first frame always draws the text.
    private double _shownPoints = double.NaN;
    private string _shownText;

    /// <summary>
    /// Gets the current points value.
    /// </summary>
    public double Points => _points;

    /// <summary>
    /// Add points in global points scoring
    /// </summary>
    /// <param name="points"></param>
    public void AddPoints(double points)
    {
        _points += points;
    }

    /// <summary>
    /// Remove points in global points scoring
    /// </summary>
    /// <param name="points"></param>
    public void RemovePoints(double points)
    {
        _points -= points;
    }

    /// <summary>
    /// Set the points scoring
    /// </summary>
    /// <param name="points"></param>
    public void SetPoints(double points)
    {
        _points = points;
    }

    /// <summary>
    /// Shows the points once per frame at most, however many balls were eaten since the last frame.
    /// </summary>
    private void Update()
    {
        if (_points == _shownPoints)
        {
            return;
        }

        _shownPoints = _points;
        string text = ShortNumber.Format(_points);
        if (text != _shownText)
        {
            _shownText = text;
            ShowText(text);
        }
    }

    /// <summary>
    /// Writes the score text and replays the appearance of its last digit.
    /// </summary>
    private void ShowText(string text)
    {
        if (_textAnimator != null)
        {
            _textAnimator.SetText(text, false);

            if (_typewriter != null)
            {
                // Hide only the last digit: the typewriter reveals what is hidden, with its animation
                _textAnimator.SetVisibilityChar(text.LastIndexOfAny(_digits), false, false);
                _typewriter.StartShowingText(false);
            }
        }
        else if (_textPoints != null)
        {
            _textPoints.text = text;
        }
    }

    /// <summary>
    /// Gets the singleton instance of the Increment Manager.
    /// </summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
}
