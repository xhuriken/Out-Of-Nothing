using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A ball can be thrown. Nothing asks for it again when it is older, for another reason.
/// </summary>
public class ThrowGame : NothingGame
{
    private const string RedBall = "RedBall";
    private const int FirstMeals = 12;
    private const float FirstTime = 75f; // The player first looks at what was just born

    // Time for a second throw after the first one
    private const float EncoreDuration = 12f;
    private const float MissSpeed = 6f;
    private const float MissTime = 2.2f;
    private const float MissAim = 0.75f;

    private float _thrownTime;
    private float _missTime;
    private int _misses;

    public override string Id => "throw";
    public override bool ShowsThing => false;

    public override string Question => Games.CountPlays(Id) == 0 ? "ask" : Games.Age >= 3 ? "ask.old" : "ask.again";

    public override bool IsReady()
    {
        // It feeds itself first
        if (Hole.IsAppearing || Games.Memory.counts.eaten < FirstMeals || Games.SinceFirstMeal < FirstTime) return false;

        Target = FindBall(ball => ball.Data != null && ball.Data.id == RedBall, HolePlace);
        return Target != null;
    }

    protected override void OnStart()
    {
        _thrownTime = Mathf.Infinity;
        _missTime = Mathf.Infinity;
        _misses = 0;
    }

    public override void Look()
    {
        if (Time.time > _missTime)
        {
            _missTime = Mathf.Infinity;
            Games.CountMiss();
            Say(_misses++ == 0 ? "miss" : "miss.again");
        }
        if (Time.time - _thrownTime > EncoreDuration) Finish(null);
    }

    public override void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        if (things.Count != 1 || !(things[0] is BallEntity ball) || speed < MissSpeed || _misses >= 2 || !float.IsInfinity(_thrownTime)) return;

        // It only counts if the ball was for Nothing
        Vector2 way = HolePlace - (Vector2)ball.transform.position;
        if (Vector2.Dot(way.normalized, ball.Rb.linearVelocity.normalized) > MissAim) _missTime = Time.time + MissTime;
    }

    public override void OnEaten(BallEntity ball, bool isThrown)
    {
        if (isThrown)
        {
            _missTime = Mathf.Infinity;
            if (!float.IsInfinity(_thrownTime)) Finish("twice");
            else
            {
                _thrownTime = Time.time;
                Say("win");
            }
        }
        else if (ball.IsFromHand && float.IsInfinity(_thrownTime) && _misses++ < 2) Say("cheat");
    }
}

/// <summary>
/// The blue ball never stops swinging. Nothing asks for the impossible.
/// </summary>
public class BlueGame : NothingGame
{
    private const float HoldDuration = 0.5f;
    private const float AnswerDelay = 1.3f;

    private float _answerTime;
    private float _holdTime;
    private BallEntity _ball;

    public override string Id => "blue";
    public override string Thing => "BlueBall";
    public override bool ShowsThing => false;

    public override bool IsReady()
    {
        Target = _ball = FindBall<BlueBallBehavior>(ViewCenter);
        return Target != null;
    }

    protected override void OnStart()
    {
        _answerTime = Mathf.Infinity;
        _holdTime = 0f;
    }

    public override void Look()
    {
        IDraggable held = GameInputManager.Instance != null ? GameInputManager.Instance.CurrentDraggedObject : null;
        _holdTime = held is BallEntity { Behavior: BlueBallBehavior _ } ? _holdTime + Time.deltaTime : _holdTime;
        if (Time.time > _answerTime) Finish("win", IsFree(_ball) ? _ball : null);
    }

    public override void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        // Held still, then let go: it swings again
        if (_holdTime > HoldDuration && things.Count == 1 && things[0] is BallEntity { Behavior: BlueBallBehavior _ } ball)
        {
            _ball = ball;
            _answerTime = Time.time + AnswerDelay;
        }
        _holdTime = 0f;
    }

    public override void OnClicked(BallEntity ball)
    {
        if (!(ball.Behavior is BlueBallBehavior) || !float.IsInfinity(_answerTime)) return;

        _ball = ball;
        _answerTime = Time.time + AnswerDelay;
    }

    public override void OnEaten(BallEntity ball, bool isThrown)
    {
        if (ball.Behavior is BlueBallBehavior) Finish("cheat");
    }
}

/// <summary>
/// The brown ball falls to the nearest wall and hits it hard: what the piston needs.
/// </summary>
public class BrownGame : NothingGame
{
    private const float HighPart = 0.4f; // Of the way from a wall to the middle of the zone
    private const float TouchDistance = 0.3f;
    private const float LongestFall = 4f;

    private BallEntity _falling;
    private float _releaseTime;

    public override string Id => "brown";
    public override string Thing => "BrownBall";
    public override bool ShowsThing => false;

    public override bool IsReady()
    {
        Target = FindBall<BrownBallBehavior>(ViewCenter);
        return Target != null && GameZone.Instance != null;
    }

    protected override void OnStart() => _falling = null;

    public override void OnReleased(IReadOnlyList<IDraggable> things, float speed)
    {
        if (things.Count != 1 || !(things[0] is BallEntity { Behavior: BrownBallBehavior _ } ball)) return;

        GameZone zone = GameZone.Instance;
        zone.GetNearestSide(ball.transform.position, out float distance);
        if (distance < HighPart * 0.5f * Mathf.Min(zone.Width, zone.Height)) Say("cheat");
        else
        {
            _falling = ball;
            _releaseTime = Time.time;
        }
    }

    public override void Look()
    {
        if (_falling == null) return;
        if (!IsFree(_falling))
        {
            _falling = null;
            return;
        }

        GameZone.Instance.GetNearestSide(_falling.transform.position, out float distance);
        if (distance < _falling.ColliderRadius + TouchDistance) Finish("win");
        else if (Time.time - _releaseTime > LongestFall) _falling = null;
    }
}

/// <summary>
/// The green ball turns where the player leaves it, and nothing out of the circle of Nothing is eaten.
/// </summary>
public class GreenGame : NothingGame
{
    private const float DanceDuration = 8f;
    private const float Reach = 4.5f; // Out of the circle
    private const float Pardon = 0.6f; // Time it can be out of reach

    private float _dance;
    private float _lastNear;

    public override string Id => "green";
    public override string Thing => "GreenBall";
    public override bool ShowsThing => false;

    public override bool IsReady()
    {
        Target = FindBall<GreenBallBehavior>(ViewCenter);
        return Target != null;
    }

    protected override void OnStart()
    {
        _dance = 0f;
        _lastNear = Mathf.NegativeInfinity;
    }

    public override void Look()
    {
        BallEntity near = FindBall<GreenBallBehavior>(HolePlace);
        if (near != null && Vector2.Distance(near.transform.position, HolePlace) < Hole.Room.Limit + Reach) _lastNear = Time.time;

        _dance = Time.time - _lastNear < Pardon ? _dance + Time.deltaTime : 0f;
        if (_dance > DanceDuration) Finish("win", near);
    }

    public override void OnEaten(BallEntity ball, bool isThrown)
    {
        if (ball.Behavior is GreenBallBehavior && ball.FreeTime < 30f) Finish("cheat");
    }
}

/// <summary>
/// The orange ball is a rocket that goes anywhere. A bumper can aim it.
/// </summary>
public class OrangeGame : NothingGame
{
    private const float FlightTime = 3.5f;
    private const int Tries = 3;

    private float _missTime;
    private int _tries;

    public override string Id => "orange";
    public override string Thing => "OrangeBall";
    public override bool ShowsThing => false;

    public override bool IsReady()
    {
        Target = FindBall<OrangeBallBehavior>(ViewCenter);
        return Target != null;
    }

    protected override void OnStart()
    {
        _tries = 0;
        _missTime = Mathf.Infinity;
    }

    public override void OnClicked(BallEntity ball)
    {
        if (!(ball.Behavior is OrangeBallBehavior)) return;

        _tries++;
        _missTime = Time.time + FlightTime;
    }

    public override void Look()
    {
        if (Time.time < _missTime) return;

        _missTime = Mathf.Infinity;
        if (_tries >= Tries) Finish("lost");
        else Say("miss");
    }

    public override void OnEaten(BallEntity ball, bool isThrown)
    {
        if (ball.Behavior is OrangeBallBehavior && !float.IsInfinity(_missTime)) Finish("win");
    }
}

/// <summary>
/// Hide and seek with the purple ball: each click sends it somewhere else.
/// </summary>
public class PurpleGame : NothingGame
{
    private const float SearchTime = 45f;
    private const int Finds = 3;

    private int _clicks;
    private float _lastClick;

    public override string Id => "purple";
    public override string Thing => "PurpleBall";
    public override bool ShowsThing => false;

    public override bool IsReady()
    {
        Target = FindBall<PurpleBallBehavior>(ViewCenter);
        return Target != null;
    }

    protected override void OnStart() => _clicks = 0;

    public override void OnClicked(BallEntity ball)
    {
        if (!(ball.Behavior is PurpleBallBehavior)) return;

        // The first click only hides it
        _lastClick = Time.time;
        int found = _clicks++;
        if (found == Finds)
        {
            Games.Memory.hasHiddenBall = false;
            Finish("win");
        }
        else if (found > 0) Say($"find.{found}");
    }

    public override void Look()
    {
        if (_clicks == 0 || Time.time - _lastClick < SearchTime) return;

        Games.Memory.hasHiddenBall = true;
        Finish("lost");
    }
}

/// <summary>
/// The black ball lives by itself and cleans the zone. It only needs to be left alone.
/// </summary>
public class BlackGame : NothingGame
{
    private const float WalkDuration = 60f;

    private BallEntity _ball;

    public override string Id => "black";
    public override string Thing => "BlackBall";

    public override bool IsReady()
    {
        Target = _ball = FindBall<BlackBallBehavior>(ViewCenter);
        return Target != null;
    }

    public override void Look()
    {
        if (Since > WalkDuration) Finish("win", FindBall<BlackBallBehavior>(ViewCenter));
    }

    public override void OnEaten(BallEntity ball, bool isThrown)
    {
        if (ball.Behavior is BlackBallBehavior) Finish("cheat");
    }
}
