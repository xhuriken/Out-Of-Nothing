using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tells the stories of Nothing, one at a time and in the order of the file. The lines of a story are close enough to be followed.
/// A story whose moment does not come leaves its place, and goes on when the moment is there.
/// </summary>
public class NothingStories
{
    // Seconds of play
    private const float StepGap = 480f;
    private const float StoryGap = 480f;
    private const float LineGap = 60f; // After a remark
    private const float StoryRest = 1200f; // Between two stories
    private const float Hold = 1500f; // It keeps its place for this long after a line

    private const float SilenceDuration = 1800f;
    private const float HandsDuration = 3600f;
    private const float StayDuration = 120f;

    private readonly NothingVoice _voice;
    private readonly NothingSenses _senses;
    private readonly KeyboardStory _keyboard;
    private readonly List<Story> _stories;
    private readonly Dictionary<string, Func<StoryMemory, bool>> _moments;
    private readonly Dictionary<string, Action> _effects;

    /// <summary>
    /// Creates the stories of a voice.
    /// </summary>
    public NothingStories(NothingVoice voice, NothingSenses senses, KeyboardStory keyboard, List<Story> stories)
    {
        _voice = voice;
        _senses = senses;
        _keyboard = keyboard;
        _stories = stories;

        // When a line can come. The ones that are not here only wait for their turn. "last" is how things were at the line before
        _moments = new Dictionary<string, Func<StoryMemory, bool>>
        {
            ["before.1"] = last => PastGame.Exists && Memory.playTime > 1200d,
            ["before.3"] = last => PastGame.FirstMachine.Length == 0 || Memory.crafted.Contains(PastGame.FirstMachine),
            ["before.5"] = last => Memory.bestPoints >= PastGame.Points,

            ["hunger.1"] = last => Counts.eaten >= 150,
            ["hunger.2"] = last => Counts.eaten >= last.counts.eaten + 150,
            ["hunger.3"] = last => _senses.HasFeasted,
            ["hunger.4"] = last => _senses.SinceMeal > 60f && _senses.IsPresent,

            ["her.1"] = last => Counts.eaten >= 250 && UnityEngine.Object.FindAnyObjectByType<Shop>() != null,
            ["her.2"] = last => Counts.eaten >= last.counts.eaten + 300,
            ["her.3"] = last => Counts.eaten >= last.counts.eaten + 600,

            ["first.1"] = last => Counts.refusals > 0,
            ["first.2"] = last => Counts.refusals > last.counts.refusals,
            ["first.5"] = last => _senses.IsFirstBallNear,

            ["wall.1"] = last => Counts.eaten >= 400,
            ["wall.2"] = last => Counts.growths > 0,
            ["wall.3"] = last => Counts.growths > last.counts.growths,
            ["wall.4"] = last => _senses.SeesWholeZone,

            ["gift.1"] = last => _senses.HasJustGotItsWish,
            ["gift.3"] = last => Counts.gifts > last.counts.gifts,

            ["light.1"] = last => _keyboard.CanBegin,
            ["light.2"] = last => _keyboard.CanTake,
            ["light.3"] = _keyboard.CanEnd,

            ["hands.1"] = last => _senses.IsFedByMachines,
            ["hands.4"] = last => Counts.handMeals > last.counts.handMeals,

            ["glass.1"] = last => _senses.IsFaceToFace,
            ["glass.3"] = last => _senses.HasJustOpenedMenu,
            ["glass.4"] = IsBack,

            ["lie.1"] = last => Memory.playTime > 3600d && Counts.lines >= 4,
            ["lie.2"] = last => IsBack(last) || Memory.playTime - last.time >= StayDuration,

            ["name.1"] = last => Memory.playTime > 5400d,

            ["black.1"] = last => _senses.HasBlackBall,
            ["black.2"] = last => _senses.IsBlackBallNear,
            ["black.3"] = last => Counts.blackMeals > last.counts.blackMeals,

            ["silence.1"] = last => Counts.lines >= 10,
            ["silence.2"] = last => Memory.playTime >= Memory.silenceEnd,

            ["inside.1"] = last => Counts.eaten >= 3000,
            ["inside.2"] = last => _senses.SinceMeal > 30f,
            ["inside.4"] = IsBack,

            ["dream.1"] = last => _senses.HoursAway >= 6d,
            ["dream.2"] = last => IsNight,
            ["dream.3"] = last => IsNight,
            ["dream.4"] = last => IsNight,

            ["sun.1"] = last => _senses.SunTime > 60f,
            ["sun.3"] = last => Counts.quasars > last.counts.quasars,
            ["sun.4"] = last => _senses.SunTime > 20f,

            ["end.1"] = last => WishManager.Instance != null && WishManager.Instance.IsSated,
            ["end.3"] = last => _senses.HasJustOpenedMenu
        };

        // What a line does in the game
        _effects = new Dictionary<string, Action>
        {
            ["hunger.4"] = () =>
            {
                _voice.Rest();
                _keyboard.Beat(true);
            },
            ["light.2"] = _keyboard.Take,
            ["light.3"] = _keyboard.GiveBack,
            ["silence.1"] = () => _voice.KeepSilence(SilenceDuration),
            ["hands.4"] = () => Memory.handsEnd = Memory.playTime + HandsDuration
        };
    }

    private VoiceMemory Memory => _voice.Memory;
    private VoiceCounts Counts => _voice.Memory.counts;
    private static bool IsNight => DateTime.Now.Hour is >= 21 or < 6;

    /// <summary>
    /// True while a story has the floor. The small remarks wait.
    /// </summary>
    public bool IsBusy => Memory.FindStory(Memory.story) is { isOver: false } told && Memory.playTime - told.time < Hold;

    /// <summary>
    /// Tells the next line of a story, if its time has come.
    /// </summary>
    /// <param name="sinceLine">Seconds of play since Nothing last said something about the player.</param>
    /// <param name="isCalm">False just after a wish: only an answer can come then.</param>
    /// <returns>True if it said something.</returns>
    public bool TryTell(double sinceLine, bool isCalm)
    {
        bool isBusy = IsBusy;
        foreach (Story story in _stories)
        {
            if (isBusy && story.id != Memory.story) continue;

            StoryMemory told = Memory.FindStory(story.id);
            if (told is { isOver: true } || NothingVoice.IsSilent && story.id != "silence") continue;

            bool isReady = told == null ? isCalm && CanBegin(story, sinceLine) : CanGoOn(story, told, sinceLine, isCalm);
            if (!isReady) continue;

            Tell(story, told);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Tells the next line now, whatever its moment. For the developers.
    /// </summary>
    public void Force()
    {
        Story story = _stories.Find(other => other.id == Memory.story && Memory.FindStory(other.id) is { isOver: false });
        story ??= _stories.Find(other => !(Memory.FindStory(other.id) is { isOver: true }));
        if (story == null) return;

        Memory.silenceEnd = 0d;
        Tell(story, Memory.FindStory(story.id));
    }

    private bool CanBegin(Story story, double sinceLine)
    {
        bool isRested = Memory.storyEnd == 0d || Memory.playTime - Memory.storyEnd >= StoryRest;
        return isRested && sinceLine >= StoryGap && !NothingVoice.IsSilent && _voice.Age >= story.age && IsMoment(story.steps[0].id, null);
    }

    private bool CanGoOn(Story story, StoryMemory told, double sinceLine, bool isCalm)
    {
        StoryStep step = story.steps[told.step];
        double since = Memory.playTime - told.time;
        bool isAnswer = step.gap > 0f;
        if (since < (isAnswer ? step.gap : StepGap)) return false;
        if (!isAnswer && (!isCalm || sinceLine < LineGap)) return false;
        return IsMoment(step.id, told) || step.wait > 0f && since >= step.wait;
    }

    private bool IsMoment(string id, StoryMemory told) => !_moments.TryGetValue(id, out Func<StoryMemory, bool> moment) || moment(told);

    private bool IsBack(StoryMemory last) => Counts.sessions > last.counts.sessions;

    private void Tell(Story story, StoryMemory told)
    {
        if (told == null)
        {
            told = new StoryMemory { id = story.id };
            Memory.stories.Add(told);
        }

        StoryStep step = story.steps[told.step];

        // The second line of the lie depends on what the player did
        bool isOther = !string.IsNullOrEmpty(step.other) && IsBack(told);
        string line = _voice.Complete(Words.In(isOther ? step.other : step.text), number: Mathf.Max(3, Memory.kept));
        _voice.Tell(line, step.id);

        told.lines.Add(line);
        told.step++;
        told.isOver = told.step >= story.steps.Count;
        told.time = Memory.playTime;
        told.counts = Counts.Copy();
        Memory.story = story.id;
        if (_effects.TryGetValue(step.id, out Action effect)) effect();
        if (!told.isOver) return;

        Memory.storyEnd = Memory.playTime;
        _keyboard.Beat(false);
    }
}
