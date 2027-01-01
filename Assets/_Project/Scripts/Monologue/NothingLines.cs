using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How a remark comes. It decides how long Nothing must have been quiet before it, and which one goes first.
/// </summary>
public enum RemarkKind
{
    /// <summary>A big event has just ended.</summary>
    Moment,

    /// <summary>The player is back.</summary>
    Return,

    /// <summary>An answer to what the player has just done.</summary>
    Answer,

    /// <summary>The first time the player makes or uses something. Late, it makes no sense.</summary>
    Craft,

    /// <summary>A round number.</summary>
    First,

    /// <summary>Something to say when nothing happens.</summary>
    Idle,

    /// <summary>A line of a game. Only NothingGames says it, as often as it needs.</summary>
    Game
}

/// <summary>
/// Something Nothing can say about the player. It is said once in a game, or once a year.
/// </summary>
[Serializable]
public class Remark
{
    public string id;
    public string kind;

    /// <summary>
    /// What it says once it can really talk.
    /// </summary>
    public string text;

    /// <summary>
    /// What it says when it still learns to talk. Empty for a remark that is too hard for it.
    /// </summary>
    public string young;

    public bool yearly;

    public RemarkKind Kind { get; set; }

    /// <summary>
    /// Place in the file. The first ones are the rarest.
    /// </summary>
    public int Rank { get; set; }
}

/// <summary>
/// One line of a story.
/// </summary>
[Serializable]
public class StoryStep
{
    public string id;
    public string text;

    /// <summary>
    /// The line for a player who did the other thing.
    /// </summary>
    public string other;

    /// <summary>
    /// Seconds of play before the line comes without its moment. 0 to wait for it as long as it takes.
    /// </summary>
    public float wait;

    /// <summary>
    /// Seconds of play since the line before. 0 for the usual time.
    /// </summary>
    public float gap;
}

/// <summary>
/// A few lines that follow each other during the game. What starts them is in NothingStories.
/// </summary>
[Serializable]
public class Story
{
    public string id;

    /// <summary>
    /// How well Nothing must talk. See NothingVoice.Age.
    /// </summary>
    public int age;

    public List<StoryStep> steps = new List<StoryStep>();
}

/// <summary>
/// Every personal line of Nothing, read from Resources/NothingLines.json. A line can change there without any code.
/// </summary>
[Serializable]
public class NothingLines
{
    public List<Remark> lines = new List<Remark>();
    public List<Story> stories = new List<Story>();

    private const string FileName = "NothingLines";

    /// <summary>
    /// Reads the file. Empty when it is missing.
    /// </summary>
    public static NothingLines Load()
    {
        TextAsset file = Resources.Load<TextAsset>(FileName);
        if (file == null)
        {
            Debug.LogError($"[NothingLines] Resources/{FileName}.json is missing: Nothing has nothing personal to say.");
            return new NothingLines();
        }

        NothingLines all = JsonUtility.FromJson<NothingLines>(file.text);
        for (int i = 0; i < all.lines.Count; i++)
        {
            all.lines[i].Kind = (RemarkKind)Enum.Parse(typeof(RemarkKind), all.lines[i].kind);
            all.lines[i].Rank = i;
        }
        return all;
    }
}
