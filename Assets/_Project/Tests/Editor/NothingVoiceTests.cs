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
    public IEnumerator Story_GoesOn_AndShowsTheLineBefore()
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
        Assert.AreEqual(2, Object.FindObjectsByType<VoiceText>(FindObjectsSortMode.None).Count(text => text.transform.parent.name == "PanelMonologue"), "the line before is back");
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
