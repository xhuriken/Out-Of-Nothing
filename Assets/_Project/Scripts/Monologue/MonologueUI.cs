using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;


using Febucci.UI;

/// <summary>
/// Shows the monologue lines one after the other in their panel.
/// </summary>
public class MonologueUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject monologuePanel;
    [SerializeField] private TextMeshProUGUI textMeshPro;

    [Header("Text Animator Reference (Optional)")]
    [SerializeField] private TypewriterByCharacter typewriter;

    [Header("Mysterious Styling")]
    [SerializeField] private TMP_FontAsset mysteriousFont;
    [SerializeField] private bool applyMysteriousTags = true;
    [SerializeField] [Range(0.01f, 3f)] private float typewriterSpeedMultiplier = 0.6f;

    private bool _isTypingFinished = false;

    /// <summary>
    /// A line waiting for its turn.
    /// </summary>
    private struct QueueItem
    {
        public string text;
        public float exposureTime;
    }

    private Queue<QueueItem> _dialogueQueue = new Queue<QueueItem>();
    private bool _isDisplaying = false;

    // The line on the screen, null when there is none
    private QueueItem? _current;

    private const float HideDuration = 0.4f;

    /// <summary>
    /// Drops the waiting lines: a disabled panel stops its coroutines.
    /// </summary>
    private void OnDisable()
    {
        if (_dialogueQueue != null)
        {
            _dialogueQueue.Clear();
        }
        _isDisplaying = false;
        _current = null;
    }

    /// <summary>
    /// Hides the panel and finds the text components that are not assigned.
    /// </summary>
    private void Start()
    {
        // Hide panel at start
        if (monologuePanel != null)
        {
            monologuePanel.SetActive(false);
        }

        // Auto-detect components if not assigned
        if (textMeshPro == null)
        {
            textMeshPro = GetComponentInChildren<TextMeshProUGUI>();
        }

        // Apply mysterious font if provided
        if (textMeshPro != null && mysteriousFont != null)
        {
            textMeshPro.font = mysteriousFont;
        }


        if (typewriter == null)
        {
            typewriter = GetComponentInChildren<TypewriterByCharacter>();
        }

        if (typewriter != null)
        {
            typewriter.onTextShowed.AddListener(OnTypingFinished);
        }
        
    }

    /// <summary>
    /// Stops listening to the typewriter.
    /// </summary>
    private void OnDestroy()
    {

        if (typewriter != null)
        {
            typewriter.onTextShowed.RemoveListener(OnTypingFinished);
        }
        
    }

    /// <summary>
    /// Enqueues a monologue line to be displayed in sequence.
    /// </summary>
    public void ShowLine(string text, float exposureTime)
    {
        if (monologuePanel == null)
        {
            Debug.LogWarning("MonologueUI: Monologue Panel reference is missing!");
            return;
        }

        _dialogueQueue.Enqueue(new QueueItem { text = text, exposureTime = exposureTime });

        if (!_isDisplaying)
        {
            StartCoroutine(Co_ProcessQueue());
        }
    }

    /// <summary>
    /// Says a short word at once, without typing it. It takes the place of what is on the screen.
    /// A line that it cuts is told again after it.
    /// </summary>
    /// <param name="exposureTime">Time before the word leaves, if no other one comes.</param>
    public void Say(string text, float exposureTime)
    {
        if (monologuePanel == null) return;

        StopAllCoroutines();
        if (_current.HasValue)
        {
            Queue<QueueItem> waiting = _dialogueQueue;
            _dialogueQueue = new Queue<QueueItem>();
            _dialogueQueue.Enqueue(_current.Value);
            foreach (QueueItem item in waiting) _dialogueQueue.Enqueue(item);
            _current = null;
        }
        _isDisplaying = true;
        StartCoroutine(Co_Say(text, exposureTime));
    }

    private IEnumerator Co_Say(string text, float exposureTime)
    {
        monologuePanel.SetActive(true);
        string formattedText = AddMysteriousTags(text);
        if (typewriter != null)
        {
            typewriter.StopDisappearingText();
            typewriter.ShowText(formattedText);
            typewriter.SkipTypewriter();
        }
        else if (textMeshPro != null)
        {
            textMeshPro.text = formattedText;
        }
        yield return new WaitForSeconds(exposureTime);

        if (typewriter != null)
        {
            typewriter.StartDisappearingText();
            yield return new WaitForSeconds(HideDuration);
        }
        monologuePanel.SetActive(false);
        StartCoroutine(Co_ProcessQueue());
    }

    /// <summary>
    /// Processes the monologue queue sequentially.
    /// </summary>
    private IEnumerator Co_ProcessQueue()
    {
        _isDisplaying = true;

        while (_dialogueQueue.Count > 0)
        {
            QueueItem nextItem = _dialogueQueue.Dequeue();
            _current = nextItem;
            yield return StartCoroutine(Co_ShowLine(nextItem.text, nextItem.exposureTime));
            _current = null;
        }

        _isDisplaying = false;
    }

    /// <summary>
    /// Types one line, keeps it on screen, then makes it disappear.
    /// </summary>
    private IEnumerator Co_ShowLine(string text, float exposureTime)
    {
        monologuePanel.SetActive(true);
        _isTypingFinished = false;

        string formattedText = AddMysteriousTags(text);

        if (typewriter != null)
        {
            // Use Text Animator typewriter
            typewriter.ShowText(formattedText);
            typewriter.SetTypewriterSpeed(typewriterSpeedMultiplier);

            // Wait until the typewriter finishes typing
            while (!_isTypingFinished)
            {
                yield return null;
            }
        }
        else
        {
            // Fallback: Show text immediately using standard TextMeshPro
            if (textMeshPro != null)
            {
                textMeshPro.text = formattedText;
            }
            _isTypingFinished = true;
        }

        // Wait for the exposure time after typing is complete
        yield return new WaitForSeconds(exposureTime);

        // Disappearance phase
        
        if (typewriter != null)
        {
            typewriter.StartDisappearingText();

            bool isDisappearingFinished = false;
            UnityEngine.Events.UnityAction onDisappearedAction = null;
            onDisappearedAction = () => { isDisappearingFinished = true; };
            
            typewriter.onTextDisappeared.AddListener(onDisappearedAction);

            while (!isDisappearingFinished)
            {
                yield return null;
            }

            typewriter.onTextDisappeared.RemoveListener(onDisappearedAction);
        }
        

        // Hide panel
        if (monologuePanel != null)
        {
            monologuePanel.SetActive(false);
        }
    }

    /// <summary>
    /// Gives a text the voice of Nothing, unless it already has its own effects.
    /// </summary>
    private string AddMysteriousTags(string text)
    {
        if (!applyMysteriousTags) return text;

        // Only wrap if it doesn't already contain formatting tags for movement/effects
        bool hasEffects = text.Contains("<wiggle") || text.Contains("<glitch") || text.Contains("<shake") || text.Contains("<wave") || text.Contains("<bounce") || text.Contains("<rain");
        return hasEffects ? text : $"<wiggle a=0.08 b=12><i>{text}</i></wiggle>";
    }

    /// <summary>
    /// Called by the typewriter when the whole line is visible.
    /// </summary>
    private void OnTypingFinished()
    {
        _isTypingFinished = true;
    }
}
