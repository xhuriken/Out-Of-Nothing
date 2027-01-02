using System;
using System.Collections.Generic;

/// <summary>
/// What Nothing counts since the start of the game. A story keeps a copy of it, to know what happened since its last line.
/// </summary>
[Serializable]
public class VoiceCounts
{
    public long eaten;
    public int handMeals;
    public int blackMeals;
    public int gifts;
    public int refusals; // Of the First Ball
    public int growths; // Of the zone
    public int suns;
    public int quasars;
    public int sessions;
    public int lines; // Said out of the wishes
    public int photos; // Of the screen

    public VoiceCounts Copy() => (VoiceCounts)MemberwiseClone();
}

/// <summary>
/// How far a story is.
/// </summary>
[Serializable]
public class StoryMemory
{
    public string id;

    /// <summary>
    /// The next line. It is over when there is none left.
    /// </summary>
    public int step;

    public bool isOver;

    /// <summary>
    /// When the last line was said, in seconds of play.
    /// </summary>
    public double time;

    /// <summary>
    /// The counts at that moment.
    /// </summary>
    public VoiceCounts counts = new VoiceCounts();

    /// <summary>
    /// What was really said, for the journal and to say the last line again.
    /// </summary>
    public List<string> lines = new List<string>();
}

/// <summary>
/// What is left of a game it played with the player. See NothingGames.
/// </summary>
[Serializable]
public class GameMemory
{
    public string id;

    /// <summary>
    /// How many times the player played it, and let it pass.
    /// </summary>
    public int plays;
    public int passes;

    /// <summary>
    /// When it ended, in seconds of play.
    /// </summary>
    public double time;
}

/// <summary>
/// What Nothing remembers of the player. It is a part of the save: the names of the fields are the file format.
/// </summary>
[Serializable]
public class VoiceMemory
{
    /// <summary>
    /// Seconds of play. Every time below is counted with it, except the dates.
    /// </summary>
    public double playTime;

    public VoiceCounts counts = new VoiceCounts();
    public double bestPoints;

    /// <summary>
    /// The balls it ate at least once, and the machines the player crafted with their number, by name.
    /// </summary>
    public List<string> tasted = new List<string>();
    public List<string> crafted = new List<string>();
    public List<int> craftedCounts = new List<int>();

    /// <summary>
    /// The remarks already said. A yearly one is there with its year.
    /// </summary>
    public List<string> said = new List<string>();
    public double lastLine;

    /// <summary>
    /// The story it is telling, or the last one.
    /// </summary>
    public string story = string.Empty;
    public List<StoryMemory> stories = new List<StoryMemory>();
    public double storyEnd;

    /// <summary>
    /// When it will talk again, and how many times it wanted to in the meantime.
    /// </summary>
    public double silenceEnd;
    public int kept;

    /// <summary>
    /// The type of the ball it did not eat. Empty without one.
    /// </summary>
    public string gift = string.Empty;

    /// <summary>
    /// Until when a ball given by hand is worth more.
    /// </summary>
    public double handsEnd;

    /// <summary>
    /// The player has already changed the filter of the Multi Selector, and was told about its magnet. See FilterLesson.
    /// </summary>
    public bool knowsFilter;
    public bool knowsMagnet;
    public bool knowsGroupSwitch;

    /// <summary>
    /// The games. In a save from before them, the player already knows what most of them teach.
    /// </summary>
    public bool hasGames;
    public List<GameMemory> games = new List<GameMemory>();

    /// <summary>
    /// The game in progress. Empty without one.
    /// </summary>
    public string game = string.Empty;

    /// <summary>
    /// How the balls come from the hand of the player, and the purple one he never found.
    /// </summary>
    public int throws;
    public int carries;
    public int misses;
    public bool hasHiddenBall;

    /// <summary>
    /// The last year it ate, when it last took the cursor, and the file of its drawing. Empty before it.
    /// </summary>
    public int yearEaten;
    public double lastTheft;
    public string drawing = string.Empty;
    public bool isDrawingSeen;

    /// <summary>
    /// The last stream where it said hello.
    /// </summary>
    public string lastStream = string.Empty;

    /// <summary>
    /// Dates, in ticks. The first one and the last save are in universal time, the day is the one of the player.
    /// </summary>
    public long firstSeen;
    public long lastSeen;
    public long lastDay;
    public int dayStreak;
    public double lastSession; // Seconds
    public List<int> hours = new List<int>(); // When the last sessions began

    public GameMemory FindGame(string id) => games.Find(game => game.id == id);

    public StoryMemory FindStory(string id) => stories.Find(story => story.id == id);
}
