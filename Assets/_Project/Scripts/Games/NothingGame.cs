using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A small thing that Nothing asks the player to do with something new, to learn how it works. NothingGames starts it and says its lines.
/// Its lines are in NothingLines.json, as "game.(Id).(key)".
/// </summary>
public abstract class NothingGame
{
    /// <summary>
    /// Name of the game in the lines and in the save.
    /// </summary>
    public abstract string Id { get; }

    /// <summary>
    /// What the player learns: the id of a ball, or the name of the prefab of a machine. Empty for a gesture or a module.
    /// </summary>
    public virtual string Thing => string.Empty;

    /// <summary>
    /// How long it waits for the player, in seconds.
    /// </summary>
    public virtual float Patience => 120f;

    /// <summary>
    /// True if the view goes to the thing when the game starts.
    /// </summary>
    public virtual bool ShowsThing => true;

    /// <summary>
    /// The thing it talks about. IsReady finds it.
    /// </summary>
    public Component Target { get; protected set; }

    /// <summary>
    /// A ball that comes next to the target, to be put on it. Null without one.
    /// </summary>
    public BallEntity Guest { get; protected set; }

    /// <summary>
    /// True once the game is over.
    /// </summary>
    public bool IsOver { get; private set; }

    protected NothingGames Games { get; private set; }

    /// <summary>
    /// When the question was asked.
    /// </summary>
    protected float StartTime { get; private set; }

    protected float Since => Time.time - StartTime;

    protected BlackHole Hole => Games.Hole;

    protected Vector2 HolePlace => Hole.transform.position;

    public void Join(NothingGames games) => Games = games;

    /// <summary>
    /// Finds what the game needs in the zone.
    /// </summary>
    /// <returns>False if something is missing: the game waits.</returns>
    public abstract bool IsReady();

    /// <summary>
    /// Finds the thing alone, to show it before the game can start.
    /// </summary>
    /// <returns>False if the first words of the game make no sense without the rest.</returns>
    public virtual bool CanShow() => false;

    /// <summary>
    /// The key of the question. The same game can ask in another way when Nothing is older.
    /// </summary>
    public virtual string Question => "ask";

    /// <summary>
    /// Starts to look at the player.
    /// </summary>
    public void Start()
    {
        IsOver = false;
        StartTime = Time.time;
        OnStart();
    }

    protected virtual void OnStart() { }

    /// <summary>
    /// Called at each frame, until the game is over.
    /// </summary>
    public virtual void Look() { }

    /// <summary>
    /// The game stops, whatever the reason.
    /// </summary>
    public virtual void OnEnd() { }

    // What the player does. Only the game in progress hears it

    /// <param name="isThrown">True if the ball came by itself from the hand of the player, false if he carried it or if a machine sent it.</param>
    public virtual void OnEaten(BallEntity ball, bool isThrown) { }

    public virtual void OnClicked(BallEntity ball) { }

    /// <param name="speed">Speed of the fastest thing.</param>
    public virtual void OnReleased(IReadOnlyList<IDraggable> things, float speed) { }

    protected void Say(string key, Component thing = null, int number = 0) => Games.Say(this, key, thing, number);

    /// <summary>
    /// Ends the game with a last line.
    /// </summary>
    /// <param name="key">Null to end without a word.</param>
    protected void Finish(string key, Component thing = null, int number = 0)
    {
        if (IsOver) return;

        IsOver = true;
        if (key != null) Say(key, thing, number);
    }

    #region Helpers

    protected static bool IsFree(BallEntity ball)
    {
        return ball != null && ball.isActiveAndEnabled && !ball.IsProcessing && !ball.IsBeingDragged && !ball.IsAttracted && !ball.IsDuplicating && !ball.IsUnmovable && ball.Pinball == null;
    }

    /// <summary>
    /// Finds the free ball of a kind that is the nearest to a place.
    /// </summary>
    protected static BallEntity FindBall<T>(Vector2 place) where T : BallBehavior => FindBall(ball => ball.Behavior is T, place);

    protected static BallEntity FindBall(System.Predicate<BallEntity> isWanted, Vector2 place)
    {
        BallEntity nearest = null;
        float best = Mathf.Infinity;
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (!IsFree(ball) || !isWanted(ball)) continue;

            float distance = ((Vector2)ball.transform.position - place).sqrMagnitude;
            if (distance >= best) continue;

            best = distance;
            nearest = ball;
        }
        return nearest;
    }

    /// <summary>
    /// Middle of what the player sees.
    /// </summary>
    protected static Vector2 ViewCenter => CameraController.Instance != null ? (Vector2)CameraController.Instance.transform.position : Vector2.zero;

    protected static bool IsThere(MachineEntity machine) => machine != null && machine.isActiveAndEnabled && !machine.IsAttracted;

    #endregion
}
