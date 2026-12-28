using System;
using System.Globalization;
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
    /// The smaller text under the score, with the same value in its short form (1.25K).
    /// </summary>
    [SerializeField] private TMP_Text _textShortPoints;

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

#if UNITY_EDITOR
    [Header("Display Preview (Editor Only)")]
    [SerializeField]
    [Tooltip("In Play mode, shows a number that grows by itself instead of the points. The real points do not change.")]
    private bool _previewNumbers;

    [SerializeField]
    [Range(0, 308)]
    [Tooltip("Number of digits after the first one. It moves by itself, three steps lead to the next suffix.")]
    private int _previewPower;

    [SerializeField]
    [Min(0f)]
    [Tooltip("Seconds between two steps of the slider. 0 stops it, to move it by hand.")]
    private float _previewInterval = 0.5f;

    private float _nextPreviewStep;
#endif

    // What the UI shows now. NaN differs from every value, so the first frame always draws the text.
    private double _shownPoints = double.NaN;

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
        double points = _points;
#if UNITY_EDITOR
        if (_previewNumbers)
        {
            points = GetPreviewPoints();
        }
#endif

        if (points == _shownPoints)
        {
            return;
        }

        _shownPoints = points;
        string text = Math.Truncate(points).ToString("F0", CultureInfo.InvariantCulture);
        string shortText = ShortNumber.Format(points);

        ShowText(text);
        // Below 1000 both texts are the same, one is enough
        _textShortPoints.text = shortText == text ? string.Empty : shortText;
    }

#if UNITY_EDITOR
    /// <summary>
    /// Moves the preview slider at a regular interval and returns the number it stands for.
    /// </summary>
    private double GetPreviewPoints()
    {
        if (_previewInterval > 0f && Time.unscaledTime >= _nextPreviewStep)
        {
            _nextPreviewStep = Time.unscaledTime + _previewInterval;
            _previewPower = (_previewPower + 1) % 309;
        }

        return 1.23456789 * Math.Pow(10d, _previewPower);
    }
#endif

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
                _textAnimator.SetVisibilityChar(text.Length - 1, false, false);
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
