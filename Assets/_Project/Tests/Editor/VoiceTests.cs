using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The voice of Nothing in the real canvas: its lines pile up and are written once, and the words of its wish follow the game.
/// </summary>
public class VoiceTests : BallPlayModeTests
{
    private const int Reds = 0;
    private const int Blues = 1;
    private const int RedPace = 3;
    private const int RedBlue = 4;
    private const int Feast = 6;

    private MonologueUI _voice;
    private WishManager _wishes;
    private WishWords _words;
    private BlackHole _hole;

    /// <summary>
    /// A ball that is eaten takes its word away. The other words are the same ones as before: nothing is written again.
    /// </summary>
    [UnityTest]
    public IEnumerator Words_LeaveOneByOne_WithTheBalls()
    {
        yield return StartWish(Reds);
        Assert.AreEqual(5, _words.Count);

        VoiceText[] before = Shown(_words);
        Feed("RedBallSO");
        yield return Play(0.8f);
        VoiceText[] after = Shown(_words);
        Assert.AreEqual(5, after.Length);
        CollectionAssert.AreEqual(before.Skip(1), after.Take(4));

        // The last ones: as many words as balls to give
        for (int i = 0; i < 26; i++) Feed("RedBallSO");
        yield return Play(1f);
        Assert.AreEqual(3, _words.Count);
    }

    [UnityTest]
    public IEnumerator Words_ComeBack_WhenAMeasureIsMissed()
    {
        yield return StartWish(RedPace, 6);
        Assert.AreEqual(2, _words.Count);
        float end = Time.time + 8f;
        while (_wishes.Progress == 6 && Time.time < end) yield return null;
        yield return null;
        Assert.AreEqual(3, _words.Count);
    }

    /// <summary>
    /// The case of the bug: the names came with the end of the sentence that explains them. A wish that is only names has nothing to wait for.
    /// </summary>
    [UnityTest]
    public IEnumerator Words_WaitAfterTheSentence([Values(Reds, Blues)] int wish)
    {
        yield return StartWorld(wish);
        while (_wishes.Current == null) yield return null;
        Assert.AreEqual(wish == Blues, _wishes.IsExplained);
        do yield return null;
        while (MonologueManager.Instance.IsSpeaking);
        yield return Play(4f);
        Assert.AreEqual(wish == Blues, _words.Count == 0);
        yield return Play(1.5f);
        Assert.Greater(_words.Count, 0);
    }

    /// <summary>
    /// The case of the bug: a refusal in the middle of a line. The line goes on, and does not come back once it is over.
    /// </summary>
    [UnityTest]
    public IEnumerator Word_NeverCutsALine_NorMakesItComeBack()
    {
        yield return StartVoice();
        _voice.ShowLine("Red, then blue, then red. I like when it alternates.", 1f);
        yield return Play(0.4f);
        VoiceText line = Shown(_voice).Single();
        Assert.IsTrue(line.IsTyping);
        _voice.Say("No.", 0.5f);
        yield return Play(0.1f);
        Assert.IsTrue(line.IsTyping);
        Assert.AreEqual(2, Shown(_voice).Length);

        float end = Time.time + 10f;
        while (line.gameObject.activeSelf && Time.time < end) yield return null;
        yield return Play(1f);
        Assert.IsEmpty(Shown(_voice));
        Assert.IsFalse(_voice.IsSpeaking);
    }

    [UnityTest]
    public IEnumerator Lines_AboutSomethingOver_AreNeverWritten()
    {
        yield return StartVoice();
        object topic = new object();
        _voice.ShowLine("A line about something else, long enough to make the others wait.", 1f);
        yield return Play(0.2f);
        _voice.ShowLine("Late.", 1f, topic);
        _voice.Forget(topic);
        yield return Play(4f);
        Assert.IsFalse(Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(text => text.text != null && text.text.Contains("Late")));
    }

    /// <summary>
    /// The case of the bug: the sign lost its material before its first wish, and never showed.
    /// </summary>
    [UnityTest]
    public IEnumerator Sign_IsDrawn([Values(Reds, RedPace, RedBlue, Feast)] int wish)
    {
        yield return StartWish(wish);
        CanvasRenderer sign = Object.FindAnyObjectByType<WishSign>().canvasRenderer;
        Assert.Greater(sign.materialCount, 0);
        Assert.IsNotNull(sign.GetMesh());
        Assert.Greater(sign.GetMesh().vertexCount, 0);
    }

    [UnityTest]
    public IEnumerator Points_AreShort()
    {
        yield return StartVoice();
        IncrementManager.Instance.SetPoints(1250d);
        yield return null;
        yield return null;
        Assert.AreEqual("1.25K", IncrementManager.Instance.GetComponent<TMP_Text>().text);
    }

    private IEnumerator StartVoice()
    {
        GameObject canvas = CreateCanvasWithVoice();
        _voice = Object.FindAnyObjectByType<MonologueUI>();
        _wishes = canvas.GetComponentInChildren<WishManager>();
        _words = canvas.GetComponentInChildren<WishWords>();
        yield return null;
    }

    private IEnumerator StartWorld(int wish, int progress = 0)
    {
        Create("Managers/Energy&Tick");
        Create("Managers/CraftingManager");
        yield return StartVoice();
        _hole = Create("Machines/BlackHole", new Vector2(50f, 50f)).GetComponent<BlackHole>();
        Create("Machines/Shop", new Vector2(-50f, 50f));
        _wishes.Restore(new SaveData { wish = wish, wishProgress = progress });
    }

    /// <summary>
    /// Starts one wish, and asks for its words.
    /// </summary>
    private IEnumerator StartWish(int wish, int progress = 0)
    {
        yield return StartWorld(wish, progress);
        while (_wishes.Current == null) yield return null;
        _wishes.Repeat();
        float end = Time.time + 15f;
        while (_words.Count == 0 && Time.time < end) yield return null;
        yield return Play(0.5f);
    }

    /// <summary>
    /// The texts that are on the screen, or on their way out.
    /// </summary>
    private static VoiceText[] Shown(MonologueUI voice) => Object.FindObjectsByType<VoiceText>(FindObjectsSortMode.None).Where(text => text.transform.parent.name == "PanelMonologue").ToArray();

    private static VoiceText[] Shown(WishWords words) => words.GetComponentsInChildren<VoiceText>().Where(text => text.Light > 0f).OrderBy(text => text.Place.x).ToArray();

    private void Feed(string ball) => _hole.ConsumeEntity(Spawn(ball, new Vector2(-50f, 0f)).gameObject);
}
