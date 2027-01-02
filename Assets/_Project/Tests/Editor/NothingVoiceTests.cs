using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The personal side of Nothing: it stays rare, says a thing once, and its stories can be followed.
/// </summary>
public class NothingVoiceTests : BallPlayModeTests
{
    private NothingVoice _voice;
    private BlackHole _hole;

    [Test]
    public void File_IsComplete()
    {
        NothingLines all = NothingLines.Load();
        Assert.IsNotEmpty(all.lines);
        CollectionAssert.AllItemsAreUnique(all.lines.Select(line => line.id));
        Assert.IsTrue(all.lines.All(line => !string.IsNullOrEmpty(line.text)));
        CollectionAssert.AllItemsAreUnique(all.stories.Select(story => story.id));
        foreach (Story story in all.stories)
        {
            Assert.Greater(story.steps.Count, 1, story.id);
            for (int i = 0; i < story.steps.Count; i++) Assert.AreEqual($"{story.id}.{i + 1}", story.steps[i].id);
        }
    }

    [Test]
    public void Memory_SurvivesASave()
    {
        SaveData data = new SaveData();
        data.voice.playTime = 1234.5d;
        data.voice.said.Add("poke");
        data.voice.stories.Add(new StoryMemory { id = "hunger", step = 2, lines = new List<string> { "I am hungry." } });
        VoiceMemory loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data)).voice;
        Assert.AreEqual(1234.5d, loaded.playTime);
        CollectionAssert.AreEqual(data.voice.said, loaded.said);
        Assert.AreEqual(2, loaded.FindStory("hunger").step);
        Assert.IsNotNull(JsonUtility.FromJson<SaveData>("{}").voice, "a save from before");
    }

    [UnityTest]
    public IEnumerator Remark_WaitsForTheQuiet_AndComesOnce()
    {
        yield return StartVoice();
        VoiceMemory memory = _voice.Memory;
        memory.playTime = 1000d;
        memory.lastLine = 990d;
        _voice.Suggest("poke", 5f);
        yield return Play(2f);
        CollectionAssert.DoesNotContain(memory.said, "poke", "it has just talked");

        memory.lastLine = 0d;
        yield return Play(2f);
        CollectionAssert.Contains(memory.said, "poke");
        int lines = memory.counts.lines;
        memory.lastLine = 0d;
        _voice.Suggest("poke", 3f);
        yield return Play(3f);
        Assert.AreEqual(1, memory.said.Count(id => id == "poke"));
        Assert.GreaterOrEqual(memory.counts.lines, lines);
    }

    [UnityTest]
    public IEnumerator Answer_ComesAtOnce_AndOnce()
    {
        yield return StartVoice();
        Assert.IsTrue(_voice.SayNow("mouse.first"));
        yield return Play(8f);
        Assert.IsFalse(_voice.SayNow("mouse.first"));
        Assert.IsTrue(_voice.SayNow("mouse.first", true), "for the developers");
    }

    [UnityTest]
    public IEnumerator Story_GoesOn()
    {
        yield return StartVoice();
        VoiceMemory memory = _voice.Memory;
        memory.playTime = 1100d; // Before the stories of a long game
        memory.counts.eaten = 200;
        yield return Play(2f);
        Assert.AreEqual("hunger", memory.story);
        Assert.AreEqual(1, memory.FindStory("hunger").step);

        yield return Play(8f);
        memory.counts.eaten += 160;
        yield return Play(1f);
        Assert.AreEqual(1, memory.FindStory("hunger").step, "too soon");

        memory.playTime += 500d;
        yield return Play(1.5f);
        Assert.AreEqual(2, memory.FindStory("hunger").step);
    }

    [UnityTest]
    public IEnumerator Hand_IsWorthTwice_AfterItsStory()
    {
        LogAssert.ignoreFailingMessages = true; // The score has no text here
        yield return StartVoice();
        double normal = _hole.ConsumeEntity(Spawn("GreenBallSO", new Vector2(-50f, 0f)).gameObject);
        _voice.Memory.handsEnd = _voice.Memory.playTime + 100d;
        Assert.AreEqual(normal, _hole.ConsumeEntity(Spawn("GreenBallSO", new Vector2(-50f, 0f)).gameObject), "from a machine");
        BallEntity given = Spawn("GreenBallSO", new Vector2(-50f, 0f));
        given.OnDragStart();
        given.OnDragEnd();
        Assert.AreEqual(2d * normal, _hole.ConsumeEntity(given.gameObject));
    }

    [UnityTest]
    public IEnumerator Gift_IsKept_AndGivesNothing()
    {
        yield return StartVoice();
        _voice.Memory.stories.Add(new StoryMemory { id = "gift", step = 2 });
        Assert.Greater(_hole.ConsumeEntity(Spawn("GreenBallSO", new Vector2(-50f, 0f)).gameObject), 0d, "not from the hand");
        BallEntity gift = Spawn("GreenBallSO", new Vector2(-50f, 0f));
        gift.OnDragStart();
        gift.OnDragEnd();
        Assert.AreEqual(0d, _hole.ConsumeEntity(gift.gameObject));
        Assert.AreEqual(1, _voice.Memory.counts.gifts);
        Assert.IsTrue(NothingVoice.IsGift(Spawn("GreenBallSO", new Vector2(-50f, 0f)).Data));
    }

    [UnityTest]
    public IEnumerator Critic_JudgesHerBall_AndSheAnswersWithoutAWord()
    {
        LogAssert.ignoreFailingMessages = true; // The score has no text here
        yield return StartVoice();
        Camera.main.gameObject.AddComponent<CameraController>();
        Shop shop = Create("Machines/Shop", new Vector2(60f, 0f)).GetComponentInChildren<Shop>();
        RainbowMood mood = shop.GetComponent<RainbowMood>();
        foreach (Remark other in NothingLines.Load().lines.Where(line => !line.id.StartsWith("her."))) _voice.Skip(other.id); // The date of the day, for one
        _voice.Memory.playTime = 1000d;
        _voice.Memory.lastLine = 0d;
        for (float end = Time.time + 40f; Time.time < end && MonologueManager.Instance.QuietTime < 16f;) yield return null;
        _voice.Memory.lastLine = 0d;
        _hole.ConsumeEntity(Spawn("BlueBallSO", new Vector2(-50f, 0f)).gameObject);

        bool isAngry = false;
        bool hasReplied = false;
        bool hasLooked = false;
        Renderer peek = mood.transform.Find("Peek").GetComponent<Renderer>();
        string reply = "I said it.";
        for (float end = Time.time + 40f; Time.time < end && !(isAngry && hasReplied);)
        {
            yield return null;
            isAngry |= mood.Current == Mood.Anger;
            hasLooked |= peek.enabled;
            foreach (VoiceText text in Object.FindObjectsByType<VoiceText>(FindObjectsSortMode.None)) hasReplied |= text.GetComponent<TMPro.TMP_Text>().text.Contains(reply);
        }
        CollectionAssert.Contains(_voice.Memory.said, "her.blue", $"quiet {MonologueManager.Instance.QuietTime}, speaks {MonologueManager.Instance.IsSpeaking}, free {_voice.IsFree}, game {NothingGames.IsPlaying}, play {_voice.Memory.playTime}, line {_voice.Memory.lastLine}, story {_voice.Memory.story}, now {Time.time}, wish said {WishManager.Instance?.SaidTime}, step {WishManager.Instance?.StepTime}, shop {Object.FindAnyObjectByType<Shop>()}");
        Assert.IsTrue(isAngry, "she does not care");
        Assert.IsTrue(hasLooked, "the player cannot see her: she looks in from the edge");
        Assert.IsTrue(hasReplied, "he does not answer her");
    }

    /// <summary>
    /// The case of the play test: Nothing explained something while the player looked somewhere else.
    /// </summary>
    [UnityTest]
    public IEnumerator Game_OnlySpeaksAboutWhatThePlayerSees([Values(true, false)] bool isSeen)
    {
        yield return StartVoice();
        foreach (Remark remark in NothingLines.Load().lines) _voice.Skip(remark.id);
        Camera.main.gameObject.AddComponent<CameraController>();
        yield return Play(0.5f);
        Spawn("BlueBallSO", isSeen ? Vector2.zero : new Vector2(500f, 0f));
        yield return Play(2.5f);
        Assert.IsNull(_voice.Memory.FindGame("blue"), "the player just got it");
        yield return Play(3f);
        Assert.AreEqual(isSeen, _voice.Memory.FindGame("blue") != null);
    }

    /// <summary>
    /// Nothing waits until the player leaves the first ball of a kind alone, or for the next one. Then the text stays, and its thread follows the ball.
    /// </summary>
    [UnityTest]
    public IEnumerator Line_StaysWhileThePlayerMovesTheThing()
    {
        yield return StartVoice();
        foreach (Remark remark in NothingLines.Load().lines) _voice.Skip(remark.id);
        Camera.main.gameObject.AddComponent<CameraController>();
        yield return Play(0.5f);
        BallEntity ball = Spawn("BlueBallSO", Vector2.zero);
        yield return Play(1f);
        BallPoolManager.Instance.ReleaseBall(ball);
        yield return Play(3.5f);
        ball = Spawn("BlueBallSO", Vector2.zero);
        ball.OnDragStart();
        yield return Play(5f);
        Assert.IsNull(_voice.Memory.FindGame("blue"), "the first one is gone, and the player holds this one");
        ball.OnDragEnd();
        yield return Play(1.5f);
        Assert.IsNotNull(_voice.Memory.FindGame("blue"));
        Assert.IsTrue(MonologueManager.Instance.IsShowing);
        ball.OnDragStart();

        Shapes.Line thread = null;
        for (int i = 0; i < 60; i++)
        {
            ball.transform.position = ball.Rb.position = new Vector2(2f + i * 0.02f, -1f);
            yield return null;
        }
        foreach (Shapes.Line line in Object.FindObjectsByType<Shapes.Line>(FindObjectsSortMode.None))
        {
            if (line.name == "Thread") thread = line;
        }
        Assert.IsTrue(MonologueManager.Instance.IsShowing, "the line stays");
        Assert.IsNotNull(thread);
        Assert.Less(Vector2.Distance(thread.End, ball.transform.position), 1.2f, "it points at the ball");

        BallPoolManager.Instance.ReleaseBall(ball);
        yield return Play(0.5f);
        Assert.IsTrue(MonologueManager.Instance.IsShowing, "the player still reads");
        Assert.IsFalse(thread.gameObject.activeSelf);
        yield return Play(5f);
        Assert.IsFalse(MonologueManager.Instance.IsShowing);
    }

    /// <summary>
    /// The player who already played with a ball for a while hears nothing about it.
    /// </summary>
    [UnityTest]
    public IEnumerator Game_IsSkipped_WhenThePlayerKnowsTheBall()
    {
        yield return StartVoice();
        foreach (Remark remark in NothingLines.Load().lines) _voice.Skip(remark.id);
        BallEntity ball = Spawn("BrownBallSO");
        yield return Play(0.5f);
        for (int i = 0; i < 10; i++)
        {
            ball.ReceiveClick();
        }
        yield return null;
        Assert.AreEqual(1, _voice.Memory.FindGame("brown")?.plays);
    }

    /// <summary>
    /// The hole is open and the scene is not new anymore: Nothing can talk.
    /// </summary>
    private IEnumerator StartVoice()
    {
        CreateCanvasWithVoice();
        _hole = Create("Machines/BlackHole", new Vector2(50f, 50f)).GetComponent<BlackHole>();
        _hole.FinishAppearing();
        yield return Play(7f);
        _voice = NothingVoice.Instance;
        Assert.IsNotNull(_voice);
    }
}
