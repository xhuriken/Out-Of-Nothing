using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The personal side of Nothing: what it says about the player, out of its wishes.
/// NothingSenses finds what there is to say, NothingStories tells the stories, and this class decides when: Nothing must stay rare.
/// One remark at a time, a long quiet after each, and nothing small while a story is being told, so the player can follow it.
/// MonologueManager creates it.
/// </summary>
public class NothingVoice : MonoBehaviour
{
    /// <summary>
    /// The voice of the current scene. Null in a scene without a story.
    /// </summary>
    public static NothingVoice Instance { get; private set; }

    // Seconds of play it must have been quiet for, for each kind of remark
    private const float MomentGap = 60f;
    private const float ReturnGap = 6f;
    private const float AnswerGap = 240f;
    private const float CraftGap = 45f;
    private const float FirstGap = 600f;
    private const float IdleGap = 1200f;

    // It lets the player read its wish first
    private const float WishGap = 60f;
    private const float ShortWishGap = 15f;

    // And it was quiet for a while, whoever spoke
    private const float Silence = 15f;
    private const float ShortSilence = 4f;

    private const float LoadPause = 5f;
    private const float LookPeriod = 0.5f;
    private const float LineDuration = 4f;

    // A state is seen again at each look: it has nothing to say anymore as soon as it is over
    private const float Blink = 1.5f;

    // It learns to talk with what it eats, and with its wishes
    private static readonly int[] _eatenForAge = { 100, 800, 5000 };
    private static readonly int[] _wishesForAge = { 3, 9, 15 };
    private const int TalkingAge = 2;

    private const float RestDuration = 30f;
    private const float RestFade = 2f;
    private const double HandBonus = 2d;
    private const float GoodbyeDuration = 2.6f;
    private const float GoodbyePlayTime = 3600f;

    private struct Offer
    {
        public Remark Remark;
        public float Start;
        public float End;
        public string Word;
        public int Number;
        public Func<Component> Where;
    }

    private readonly Dictionary<string, Offer> _offers = new Dictionary<string, Offer>();
    private readonly List<string> _expired = new List<string>();
    private readonly HashSet<string> _kept = new HashSet<string>();
    private readonly Dictionary<string, Remark> _remarks = new Dictionary<string, Remark>();
    private NothingSenses _senses;
    private NothingStories _stories;
    private NothingAboutHer _aboutHer;
    private KeyboardStory _keyboard;
    private FilterLesson _filterLesson;
    private Coroutine _keyboardTest;
    private float _nextLook;
    private bool _hasBegun;

    /// <summary>
    /// It has just said a remark, with its id.
    /// </summary>
    public event Action<string> Said;

    /// <summary>
    /// What it remembers of the player.
    /// </summary>
    public VoiceMemory Memory { get; private set; } = new VoiceMemory();

    /// <summary>
    /// How well it talks: 0 with words, 1 with small sentences, 2 like someone curious, 3 like someone.
    /// </summary>
    public int Age
    {
        get
        {
            int wishes = WishManager.Instance != null ? WishManager.Instance.DoneCount : 0;
            int age = 0;
            while (age < _eatenForAge.Length && (Memory.counts.eaten >= _eatenForAge[age] || wishes >= _wishesForAge[age])) age++;
            return age;
        }
    }

    /// <summary>
    /// True once it talks well. Before that, it does not know that there is something out of the game.
    /// </summary>
    public bool TalksWell => Age >= TalkingAge;

    /// <summary>
    /// True while it chose not to talk. Its wishes are only words then.
    /// </summary>
    public static bool IsSilent => Instance != null && Instance.Memory.silenceEnd > Instance.Memory.playTime;

    private double SinceLine => Memory.playTime - Memory.lastLine;

    private void Awake()
    {
        Instance = this;
        NothingLines all = NothingLines.Load();
        foreach (Remark remark in all.lines) _remarks[remark.id] = remark;
        _senses = new NothingSenses(this);
        _aboutHer = new NothingAboutHer(this, _senses);
        _keyboard = new KeyboardStory(this, _senses);
        _filterLesson = new FilterLesson(this);
        _stories = new NothingStories(this, _senses, _keyboard, all.stories);
        gameObject.AddComponent<InnerBounce>().Listen(_senses);
        gameObject.AddComponent<NothingOutside>().Begin(this, _senses);
        gameObject.AddComponent<NothingGames>().Begin(this, _senses);
    }

    private void OnEnable()
    {
        _senses.Listen();
        _aboutHer.Listen();
        _filterLesson.Listen();
    }

    private void OnDisable()
    {
        _senses.StopListening();
        _aboutHer.StopListening();
        _filterLesson.StopListening();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        // A loaded game has already begun its session
        if (!_hasBegun) BeginSession();
    }

    private void Update()
    {
        if (NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning) return;

        Memory.playTime += Time.deltaTime;
        _senses.Feel();
        if (Debug.isDebugBuild) ReadTestKeys();

        if (Time.time < _nextLook) return;

        _nextLook = Time.time + LookPeriod;
        _senses.Look();
        _aboutHer.Look();
        _keyboard.Look();
        _filterLesson.Look();
        if (CanSpeak() && !NothingGames.IsPlaying) Speak();
    }

    /// <summary>
    /// For the developers: Shift and V for the next line of a story, Shift and L for the lights of the keyboard, twice to stop them.
    /// </summary>
    private void ReadTestKeys()
    {
        if (Keyboard.current == null || !Keyboard.current.shiftKey.isPressed) return;

        if (Keyboard.current.vKey.wasPressedThisFrame) _stories.Force();
        if (!Keyboard.current.lKey.wasPressedThisFrame) return;

        if (_keyboardTest == null)
        {
            _keyboardTest = StartCoroutine(TestKeyboard());
            return;
        }
        StopCoroutine(_keyboardTest);
        _keyboardTest = null;
        KeyboardStory.StopTest();
    }

    private IEnumerator TestKeyboard()
    {
        yield return _keyboard.Test();
        _keyboardTest = null;
    }

    #region Session

    /// <summary>
    /// Takes its memory back from a save, and sees how long the player was away.
    /// </summary>
    public void Restore(VoiceMemory memory)
    {
        Memory = memory;
        _offers.Clear();
        BeginSession();
        NothingGames.Instance.Restore();
    }

    /// <summary>
    /// Its memory, for a save.
    /// </summary>
    public VoiceMemory Capture()
    {
        Memory.lastSeen = DateTime.UtcNow.Ticks;
        Memory.lastSession = _senses.SessionTime;
        return Memory;
    }

    private void BeginSession()
    {
        _hasBegun = true;
        _senses.BeginSession();
    }

    #endregion

    #region Choice

    /// <summary>
    /// Gives Nothing something to say. It says it if it was quiet for long enough and has nothing better, or forgets it.
    /// </summary>
    /// <param name="patience">How long the remark still makes sense, in seconds.</param>
    /// <param name="word">What {ball} or {lang} means in the line.</param>
    /// <param name="number">What {n} means in the line.</param>
    /// <param name="delay">Seconds before it can say it.</param>
    /// <param name="where">Finds the thing the line is about, when it says it. Null for a line about nothing in the zone.</param>
    public void Suggest(string id, float patience = Blink, string word = "", int number = 0, float delay = 0f, Func<Component> where = null)
    {
        if (!_remarks.TryGetValue(id, out Remark remark) || Memory.said.Contains(GetKey(remark)) || GetText(remark).Length == 0) return;

        if (IsSilent)
        {
            if (_kept.Add(id)) Memory.kept++;
            return;
        }

        _offers[id] = new Offer { Remark = remark, Start = Time.time + delay, End = Time.time + delay + patience, Word = word, Number = number, Where = where };
    }

    /// <summary>
    /// Says a line at once, for an answer that cannot wait. It still says it once.
    /// </summary>
    /// <param name="isAgain">For the developers: even if it already said it, and it does not count.</param>
    /// <returns>True if it said it.</returns>
    public bool SayNow(string id, bool isAgain = false)
    {
        if (!_remarks.TryGetValue(id, out Remark remark) || GetText(remark).Length == 0 || !CanSpeak()) return false;
        if (isAgain)
        {
            MonologueManager.Instance.TriggerMonologueDirect(GetText(remark), LineDuration);
            return true;
        }
        if (IsSilent || Memory.said.Contains(GetKey(remark))) return false;

        Say(new Offer { Remark = remark });
        return true;
    }

    /// <summary>
    /// Says a line that helps the player. It can come back, and it lets the player read a wish first.
    /// </summary>
    /// <returns>True if it said it.</returns>
    public bool Teach(string id)
    {
        if (!_remarks.TryGetValue(id, out Remark remark) || IsSilent || !CanSpeak() || !HasReadWish(ShortWishGap) || MonologueManager.Instance.QuietTime < ShortSilence) return false;

        MonologueManager.Instance.TriggerMonologueDirect(GetText(remark), LineDuration);
        MarkLine();
        return true;
    }

    /// <summary>
    /// A line of the file, for a scene that says it itself.
    /// </summary>
    public string GetLine(string id) => _remarks.TryGetValue(id, out Remark remark) ? Words.In(remark.text) : string.Empty;

    /// <summary>
    /// Says a line of a game, on the thing it is about.
    /// </summary>
    /// <param name="thing">Null for a line about nothing in the zone.</param>
    public void SayInGame(string id, Component thing, int number = 0)
    {
        if (!_remarks.TryGetValue(id, out Remark remark) || MonologueManager.Instance == null)
        {
            Debug.LogWarning($"[NothingVoice] The line '{id}' is missing.");
            return;
        }

        string text = GetText(remark).Length > 0 ? GetText(remark) : Words.In(remark.text);
        MonologueManager.Instance.SayOn(thing, Complete(text, number: number), LineDuration);
        Memory.lastLine = Memory.playTime;
    }

    /// <summary>
    /// It will not say this line: something else already told it.
    /// </summary>
    public void Skip(string id)
    {
        if (!_remarks.TryGetValue(id, out Remark remark)) return;

        _offers.Remove(id);
        if (!Memory.said.Contains(GetKey(remark))) Memory.said.Add(GetKey(remark));
    }

    /// <summary>
    /// True while nothing bigger happens to the hole or to the screen.
    /// </summary>
    public bool IsFree
    {
        get
        {
            if (Quasar.Current != null || Pulsar.Current != null || SaveManager.IsNightmare || HeritageSequence.IsRunning || HeritageSequence.IsExplaining || RainbowBirth.Current != null || MegaStructureTitle.IsShown || Time.timeSinceLevelLoad < LoadPause) return false;
            if (MenuController.Instance != null && MenuController.Instance.IsTabOpen) return false;

            BlackHole hole = _senses.Hole;
            return hole != null && hole.isActiveAndEnabled && !hole.IsAppearing && !hole.IsImploding;
        }
    }

    /// <summary>
    /// Tells if the player can read a line now.
    /// </summary>
    public bool CanSpeak() => MonologueManager.Instance != null && !MonologueManager.Instance.IsSpeaking && IsFree;

    private static bool HasReadWish(float gap)
    {
        WishManager wishes = WishManager.Instance;
        return wishes == null || Time.time - Mathf.Max(wishes.SaidTime, wishes.StepTime) >= gap;
    }

    private void Speak()
    {
        if (!HasReadWish(ShortWishGap) || MonologueManager.Instance.QuietTime < ShortSilence) return;

        bool isCalm = HasReadWish(WishGap);
        Offer? best = FindBest(isCalm);
        bool isMoment = best.HasValue && best.Value.Remark.Kind == RemarkKind.Moment;
        if (!isMoment && _stories.TryTell(SinceLine, isCalm)) return;
        if (best.HasValue && (isMoment || MonologueManager.Instance.QuietTime >= Silence)) Say(best.Value);
    }

    private Offer? FindBest(bool isCalm)
    {
        Offer? best = null;
        _expired.Clear();
        foreach (KeyValuePair<string, Offer> pair in _offers)
        {
            Offer offer = pair.Value;
            if (Time.time > offer.End) _expired.Add(pair.Key);
            if (Time.time > offer.End || Time.time < offer.Start || SinceLine < GetGap(offer.Remark.Kind)) continue;

            // The small things wait for the end of a story
            bool isSmall = offer.Remark.Kind >= RemarkKind.First;
            if (isSmall && (_stories.IsBusy || !isCalm)) continue;
            if (best.HasValue && !IsBefore(offer.Remark, best.Value.Remark)) continue;

            // A line about a thing makes no sense when the player looks somewhere else
            if (offer.Where != null && offer.Where() == null) continue;

            best = offer;
        }
        foreach (string id in _expired) _offers.Remove(id);
        return best;
    }

    private static bool IsBefore(Remark a, Remark b) => a.Kind != b.Kind ? a.Kind < b.Kind : a.Rank < b.Rank;

    private static float GetGap(RemarkKind kind)
    {
        return kind switch
        {
            RemarkKind.Moment => MomentGap,
            RemarkKind.Return => ReturnGap,
            RemarkKind.Answer => AnswerGap,
            RemarkKind.Craft => CraftGap,
            RemarkKind.First => FirstGap,
            _ => IdleGap
        };
    }

    #endregion

    #region Words

    private void Say(Offer offer)
    {
        Remark remark = offer.Remark;
        _offers.Remove(remark.id);
        Memory.said.Add(GetKey(remark));
        MonologueManager.Instance.SayOn(offer.Where?.Invoke(), Complete(GetText(remark), offer.Word, offer.Number), LineDuration);
        MarkLine();
        Said?.Invoke(remark.id);
        if (remark.Kind != RemarkKind.Return) return;

        // One is enough to say hello
        foreach (Remark other in _remarks.Values)
        {
            if (other.Kind == RemarkKind.Return) _offers.Remove(other.id);
        }
        if (remark.id == "back.year") Suggest("back.year.after", 120f);
    }

    /// <summary>
    /// Writes a line of a story.
    /// </summary>
    public void Tell(string line, string id)
    {
        MonologueManager.Instance.TriggerMonologueDirect(line, LineDuration);
        MarkLine();
        Said?.Invoke(id);
    }

    private void MarkLine()
    {
        Memory.lastLine = Memory.playTime;
        Memory.counts.lines++;
    }

    /// <summary>
    /// Its last words before the player leaves, once in a game. The game must wait for them.
    /// </summary>
    /// <returns>Seconds to wait. 0 when it says nothing.</returns>
    public float SayGoodbye()
    {
        Remark remark = _remarks.TryGetValue("quit", out Remark found) ? found : null;
        if (remark == null || Memory.playTime < GoodbyePlayTime || Memory.said.Contains(remark.id) || IsSilent || !CanSpeak()) return 0f;

        Say(new Offer { Remark = remark });
        return GoodbyeDuration;
    }

    private static string GetKey(Remark remark) => remark.yearly ? $"{remark.id}@{DateTime.Now.Year}" : remark.id;

    private string GetText(Remark remark) => Words.In(Age < TalkingAge ? remark.young : remark.text);

    /// <summary>
    /// Fills the blanks of a line.
    /// </summary>
    public string Complete(string text, string word = "", int number = 0)
    {
        word ??= string.Empty;
        DateTime now = DateTime.Now;
        bool isNight = now.Hour >= 18 || now.Hour < 5;
        return text.Replace("{n}", number.ToString())
            .Replace("{Ball}", word).Replace("{ball}", word.ToLowerInvariant()).Replace("{lang}", word)
            .Replace("{H}", now.Hour.ToString())
            .Replace("{h}", (now.Hour % 12 == 0 ? 12 : now.Hour % 12).ToString())
            .Replace("{today}", Words.In(isNight ? "tonight" : "today"));
    }

    #endregion

    #region Effects of the stories

    /// <summary>
    /// Tells if a story is over. Some change the game a little.
    /// </summary>
    public static bool HasTold(string story) => Instance != null && Instance.Memory.FindStory(story) is { isOver: true };

    /// <summary>
    /// How many times its points a ball gives. A ball from the hand of the player is worth more for a while.
    /// </summary>
    public static double GetBonus(BallEntity ball)
    {
        bool isGenerous = Instance != null && Instance.Memory.handsEnd > Instance.Memory.playTime;
        return isGenerous && ball.IsFromHand ? HandBonus : 1d;
    }

    /// <summary>
    /// Tells if Nothing keeps this ball instead of eating it: the first one it did not ask for, once it wants a gift.
    /// </summary>
    public static bool TakesAsGift(BallEntity ball)
    {
        if (Instance == null || !ball.IsFromHand || !(Instance.Memory.FindStory("gift") is { step: 2 })) return false;

        WishSO wish = WishManager.Instance != null ? WishManager.Instance.Current : null;
        if (wish != null && wish.balls.Contains(ball.Data)) return false;
        if (Instance.Memory.gift.Length > 0) return false;

        Instance.Memory.gift = ball.Data.id;
        Instance.Memory.counts.gifts++;
        return true;
    }

    /// <summary>
    /// Tells if Nothing kept a ball of this type.
    /// </summary>
    public static bool IsGift(BallDataSO type) => Instance != null && Instance.Memory.gift == type.id;

    /// <summary>
    /// Tells if the player knows that the game plays with the keyboard: only then the settings can talk about it.
    /// </summary>
    public static bool KnowsKeyboard => !KeyboardLights.IsAllowed || Instance != null && Instance.Memory.FindStory(KeyboardStory.Id) != null;

    /// <summary>
    /// The last lines of its story, for the journal. Empty before the first one.
    /// </summary>
    public static IReadOnlyList<string> CurrentLines => Instance != null && Instance.Memory.FindStory(Instance.Memory.story) is { } told ? told.lines : Array.Empty<string>();

    /// <summary>
    /// It stops for a while: it attracts and eats nothing.
    /// </summary>
    public void Rest() => StartCoroutine(RestForAWhile());

    private IEnumerator RestForAWhile()
    {
        // Not in the middle of a wish that needs it to eat now
        while (Quasar.Current != null || Pulsar.Current != null || SaveManager.IsNightmare
            || WishManager.Instance != null && WishManager.Instance.Current != null && WishManager.Instance.Current.kind is WishKind.Pace or WishKind.Feast) yield return null;

        BlackHolePhysics physics = _senses.Hole != null ? _senses.Hole.GetComponent<BlackHolePhysics>() : null;
        for (float time = 0f; time < RestDuration + 2f * RestFade; time += Time.deltaTime)
        {
            if (physics == null) yield break;

            physics.Reach = 1f - Mathf.Clamp01(Mathf.Min(time, RestDuration + 2f * RestFade - time) / RestFade);
            yield return null;
        }
        if (physics != null) physics.Reach = 1f;
    }

    /// <summary>
    /// It says nothing about the player for a while, and counts what it keeps for itself.
    /// </summary>
    public void KeepSilence(float duration)
    {
        Memory.silenceEnd = Memory.playTime + duration;
        Memory.kept = 0;
        _kept.Clear();
        _offers.Clear();
    }

    #endregion
}
