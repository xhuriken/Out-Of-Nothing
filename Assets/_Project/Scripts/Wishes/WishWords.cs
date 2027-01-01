using System.Collections.Generic;
using System.Linq;
using Febucci.UI;
using UnityEngine;

/// <summary>
/// What Nothing wants now, written under its lines each time it says it, a moment after the line that explains it. The words leave after a while and come back with the next reminder:
/// in between, only the sign under the score stays. While they are there they follow the wish at each frame, so they are never late.
/// A wish that counts balls is made of their names: the first one is the next ball. Eaten, its word leaves and the others move up.
/// A missed measure brings a word back. A dream and a feast keep their sentence, and a feast lights its letters one by one.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class WishWords : MonoBehaviour
{
    [SerializeField] private WishManager _manager;
    [Tooltip("The text of the panel. Each word is a copy of it.")]
    [SerializeField] private TypewriterByCharacter _model;

    // The words that are ready. There can be more balls to give: the last words are darker
    private const int MaxWords = 5;
    private const float WordPause = 0.07f;
    private const float Gap = 16f;
    private const float NextSize = 1.1f;
    private const float OtherSize = 0.86f;
    private const float FirstLight = 0.62f;
    private const float LastLight = 0.2f;
    private const float FedLight = 0.4f; // The ball of this measure is there, the next one can wait
    private const float SentenceSize = 0.86f;
    private const float SentenceLight = 0.75f;

    // The player first has the time to think of the sentence
    private const float WordsDelay = 5f;
    private const float ShowDuration = 9f;
    private const float FadeDuration = 0.25f;
    private const float FillSpeed = 10f;
    private const float ShakeDuration = 0.45f;

    // A word grows out of nothing, a sentence comes up letter by letter
    private const string Birth = "<wiggle a=0.08 b=12><i>{size d=0.6}{fade d=0.4}{#fade d=0.6}";
    private const string SentenceBirth = "<wiggle a=0.08 b=12><i>{fade d=0.5}{offset a=-2 d=2.5}{#fade d=0.6}";
    private const string Shake = "<shake a=1.2>";

    private readonly List<VoiceText> _words = new List<VoiceText>();
    private CanvasGroup _group;
    private WishSO _wish; // Null when there is nothing on the screen
    private string _sentence;
    private float _saidTime = Mathf.NegativeInfinity;
    private float _quiet; // Seconds since Nothing said its sentence
    private float _left; // Seconds before the words leave
    private int _first; // The step of the wish of the first word
    private float _nextWord;
    private VoiceText _shaken;
    private string _shakenText;
    private float _fill;
    private int _lit;

    /// <summary>
    /// The names on the screen, for the tests.
    /// </summary>
    public int Count => _words.Count;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
    }

    private void Update()
    {
        // A big event has the screen for itself, and the menu covers the words
        bool isHidden = Quasar.IsRunning || Pulsar.IsRunning || HeritageSequence.IsRunning || RainbowBirth.IsRunning || (MenuController.Instance != null && MenuController.Instance.IsOpen);
        _group.alpha = Mathf.MoveTowards(_group.alpha, isHidden ? 0f : 1f, Time.deltaTime / FadeDuration);

        if (_wish != null && (_wish != _manager.Current || _left <= 0f)) Clear();
        if (_wish == null)
        {
            if (_manager.Current == null || _saidTime == _manager.SaidTime || MonologueManager.Instance == null) return;

            // Nothing first ends what it was saying
            _quiet = MonologueManager.Instance.IsSpeaking ? 0f : _quiet + Time.deltaTime;
            if (MonologueManager.Instance.IsSpeaking || (_manager.IsExplained && _quiet < WordsDelay)) return;

            _wish = _manager.Current;
            _sentence = _manager.Sentence;
            _first = _manager.Progress;
            _fill = 0f;
            _lit = -1;
        }

        // Said again while the words are still there: they only stay longer
        if (_saidTime != _manager.SaidTime)
        {
            _saidTime = _manager.SaidTime;
            _left = ShowDuration;
        }
        if (!isHidden) _left -= Time.deltaTime;

        if (_wish.HasWords) ShowWords();
        else ShowSentence();
    }

    private void Clear()
    {
        foreach (VoiceText word in _words) word.Leave();
        _words.Clear();
        _shaken = null;
        _wish = null;
    }

    #region Words

    private void ShowWords()
    {
        // Eaten
        while (_first < _manager.Progress)
        {
            if (_words.Count > 0)
            {
                _words[0].Leave();
                _words.RemoveAt(0);
            }
            _first++;
        }

        // Lost
        while (_first > _manager.Progress)
        {
            _first--;
            _words.Insert(0, Add(_first, _words.Count > 0 ? _words[0].Place : Vector2.zero));
        }

        // Next
        int most = _wish.kind == WishKind.Pace ? MaxWords / _wish.balls.Count : MaxWords;
        if (Time.time >= _nextWord && _words.Count < Mathf.Min(most, _wish.count - _first))
        {
            _nextWord = Time.time + WordPause;
            _words.Add(Add(_first + _words.Count, _words.Count > 0 ? _words[_words.Count - 1].Place + Vector2.right * (_words[_words.Count - 1].Extent.x * OtherSize) : Vector2.zero));
        }
        while (_words.Count > most)
        {
            _words[most].Leave();
            _words.RemoveAt(most);
        }

        Arrange();
        Refuse();
    }

    private VoiceText Add(int step, Vector2 place)
    {
        VoiceText word = VoiceText.Take(_model, transform);
        word.Write(GetWord(step, string.Empty), place, OtherSize, 0f, false);
        return word;
    }

    /// <summary>
    /// The name of a ball, or of all the balls of a measure.
    /// </summary>
    private string GetWord(int step, string effect)
    {
        string names = _wish.kind == WishKind.Pace ? string.Join(" ", _wish.balls.Select(GetName)) : GetName(_wish.GetBall(step));
        return Birth + effect + names;
    }

    private static string GetName(BallDataSO ball) => $"<color=#{ColorUtility.ToHtmlStringRGB(ball.color)}>{WishManager.GetName(ball)}.</color>";

    private void Arrange()
    {
        float width = Gap * (_words.Count - 1);
        for (int i = 0; i < _words.Count; i++) width += _words[i].Extent.x * GetSize(i);

        float left = -width * 0.5f;
        for (int i = 0; i < _words.Count; i++)
        {
            VoiceText word = _words[i];
            float extent = word.Extent.x * GetSize(i);
            word.Size = GetSize(i);
            word.Light = i == 0 ? (_manager.IsFed ? FedLight : 1f) : Mathf.Lerp(FirstLight, LastLight, (i - 1f) / (MaxWords - 2f));
            word.Place = new Vector2(left + extent * 0.5f, 0f);
            left += extent + Gap;
        }
    }

    private static float GetSize(int place) => place == 0 ? NextSize : OtherSize;

    /// <summary>
    /// The word that was right shakes for a moment.
    /// </summary>
    private void Refuse()
    {
        bool isRefused = Time.time - _manager.RefusalTime < ShakeDuration;
        VoiceText right = isRefused && _words.Count > 0 ? _words[0] : null;
        if (right == _shaken) return;

        if (_shaken != null && _words.Contains(_shaken)) _shaken.Change(_shakenText);
        _shaken = right;
        if (right == null) return;

        _shakenText = GetWord(_first, string.Empty);
        right.Change(GetWord(_first, Shake));
    }

    #endregion

    #region Sentence

    private void ShowSentence()
    {
        if (_words.Count == 0)
        {
            VoiceText sentence = VoiceText.Take(_model, transform);
            sentence.Write(GetSentence(0), Vector2.zero, SentenceSize, SentenceLight, true);
            _words.Add(sentence);
        }
        if (_wish.kind != WishKind.Feast) return;

        _words[0].Light = 1f;
        _fill = Mathf.Lerp(_fill, _manager.Fill, 1f - Mathf.Exp(-FillSpeed * Time.deltaTime));
        int lit = Mathf.RoundToInt(_fill * _sentence.Length);
        if (lit == _lit || _words[0].IsTyping) return;

        _lit = lit;
        _words[0].Change(GetSentence(lit));
    }

    /// <summary>
    /// The letters that the feast has not reached yet are grey.
    /// </summary>
    private string GetSentence(int lit)
    {
        string text = _wish.kind == WishKind.Feast ? $"{_sentence.Substring(0, lit)}<color=#8A8A90>{_sentence.Substring(lit)}</color>" : _sentence;
        return SentenceBirth + text;
    }

    #endregion
}
