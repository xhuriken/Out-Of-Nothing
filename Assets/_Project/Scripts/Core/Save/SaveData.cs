using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole content of a save file. The field names are the file format: renaming one loses it in existing saves.
/// </summary>
[Serializable]
public class SaveData
{
    /// <summary>
    /// The version this game writes. Raise it when the meaning of the data changes.
    /// </summary>
    public const int CurrentVersion = 2;

    /// <summary>
    /// The version the file was written with. The first saves had none: they read as 0 and load like version 1.
    /// </summary>
    public int version;

    /// <summary>
    /// The score.
    /// </summary>
    public double points;

    /// <summary>
    /// The width of the zone, once its expansion has ended.
    /// </summary>
    public float zoneWidth;

    /// <summary>
    /// The height of the zone, once its expansion has ended.
    /// </summary>
    public float zoneHeight;

    /// <summary>
    /// The thickness of the zone border, once its expansion has ended.
    /// </summary>
    public float zoneThickness;

    /// <summary>
    /// Whether the Black Hole is in the world.
    /// </summary>
    public bool blackHoleExists;

    /// <summary>
    /// The position of the Black Hole.
    /// </summary>
    public Vector2 blackHolePosition;

    /// <summary>
    /// The event horizon radius of the Black Hole.
    /// </summary>
    public float blackHoleRadius;

    /// <summary>
    /// The pushes of the Black Hole, plus one. 0 in the old saves, where it grew much faster.
    /// </summary>
    public int blackHoleStage;

    /// <summary>
    /// How many times larger these pushes made the zone. 0 in the old saves.
    /// </summary>
    public float zonePushGrowth;

    /// <summary>
    /// Whether the Shop is in the world.
    /// </summary>
    public bool shopExists;

    /// <summary>
    /// The position of the Shop.
    /// </summary>
    public Vector2 shopPosition;

    /// <summary>
    /// Whether the player already reached the 20 points that bring the Shop.
    /// </summary>
    public bool hasTriggered20PointsEvent;

    /// <summary>
    /// The names of the monologue events already told.
    /// </summary>
    public List<string> triggeredMonologueEvents = new List<string>();

    /// <summary>
    /// The drawing in the blueprint machine.
    /// </summary>
    public Blueprint blueprint = new Blueprint();

    /// <summary>
    /// How many wishes of Nothing are done: all that they gave comes from this number. -1 in a save from before the wishes.
    /// </summary>
    public int wish = -1;

    /// <summary>
    /// Whether Nothing already said the wish that comes after these ones. A save from before this field mostly holds a wish in progress.
    /// </summary>
    public bool hasWishBegun = true;
    public int keptGifts; // Machines of the last wish that are still to come

    /// <summary>
    /// How far the current wish is.
    /// </summary>
    public int wishProgress;

    /// <summary>
    /// The balls that the player had and the machines that the player crafted or saw, by the name of their prefab.
    /// </summary>
    public List<string> knownItems = new List<string>();

    /// <summary>
    /// The pages of the journal that changed since the player last looked at them, by the same names.
    /// </summary>
    public List<string> newPages = new List<string>();

    /// <summary>
    /// The balls that the shop got and that the player did not point at yet, by the same names.
    /// </summary>
    public List<string> newSlots = new List<string>();

    /// <summary>
    /// Whether this game began before the wishes: its shop and its journal stay open.
    /// </summary>
    public bool knowsEverything;

    /// <summary>
    /// What Nothing remembers of the player. New in a save from before it.
    /// </summary>
    public VoiceMemory voice = new VoiceMemory();

    /// <summary>
    /// Whether the player already saw the title of the Sun.
    /// </summary>
    public bool hasSeenTheSun;

    /// <summary>
    /// Whether the player already saw the title of the quasar.
    /// </summary>
    public bool hasSeenTheQuasar;

    /// <summary>
    /// Whether the player already saw the title of the pulsar.
    /// </summary>
    public bool hasSeenThePulsar;

    /// <summary>
    /// How many worlds Nothing already ate, and how many times its points a ball gives. See Heritage.
    /// </summary>
    public int heritages;
    public int appetite = 1;

    /// <summary>
    /// Every ball of the world.
    /// </summary>
    public List<BallSaveData> balls = new List<BallSaveData>();

    /// <summary>
    /// Every machine of the world.
    /// </summary>
    public List<MachineSaveData> machines = new List<MachineSaveData>();
}
