using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The way of the balls that a machine throws, until another machine takes them, the black hole eats them or they stop on the ground.
/// It follows the same rules as a real ball: its brake, the bumpers, the walls, the solid machines and the black hole.
/// It knows nothing of the other balls, so a real one can still go somewhere else. GhostPlan puts the trips of a factory together.
/// </summary>
public class GhostTrip
{
    private const float StepDuration = 0.04f;
    private const int MaxSteps = 420;
    private const float Radius = 0.36f;
    private const float Skin = 0.02f;

    // Everything but the balls
    private const int BallLayer = 8;

    // The ball crosses the walls of the machine that throws it, for this long. A machine needs this one to take a ball
    private const float LeaveDuration = 0.65f;
    private const float CaptureDuration = 0.4f;

    private const float BumperCooldown = 0.2f;
    private const float Bounciness = 0.6f;
    private const float BrownFall = 42f;
    private const string BrownId = "BrownBall";

    // A new point for each turn, and often enough to show the brake
    private const float MaxPointGap = 0.45f;
    private const float TurnCosine = 0.996f;
    public const float DefaultBeat = 0.6667f;

    /// <summary>
    /// A turn of the way.
    /// </summary>
    public readonly struct Point
    {
        public readonly Vector2 Place;
        public readonly float Time; // In seconds from the start

        public Point(Vector2 place, float time)
        {
            Place = place;
            Time = time;
        }
    }

    private static readonly RaycastHit2D[] _hits = new RaycastHit2D[16];
    private static readonly ContactFilter2D _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = ~(1 << BallLayer) };

    private readonly List<Point> _points = new List<Point>();

    public IReadOnlyList<Point> Points => _points;

    /// <summary>
    /// The machine that throws the balls.
    /// </summary>
    public MachineEntity Source { get; private set; }

    public BallDataSO Ball { get; private set; }

    /// <summary>
    /// The machine that the balls touch at the end. Null if they are eaten or stop on the ground.
    /// </summary>
    public MachineEntity Taker { get; private set; }

    /// <summary>
    /// From the machine at the end to where the balls come from.
    /// </summary>
    public Vector2 Entry { get; private set; }

    /// <summary>
    /// True if the balls end in the black hole.
    /// </summary>
    public bool IsEaten { get; private set; }

    /// <summary>
    /// Beat of the measure where a ball leaves, from 0.
    /// </summary>
    public float StartBeat { get; private set; }

    /// <summary>
    /// Balls that leave in one measure.
    /// </summary>
    public float Rate { get; private set; }

    /// <summary>
    /// The ones that nobody takes in one measure: they stay there and get in the way. Set by GhostPlan.
    /// </summary>
    public float Lost { get; set; }

    /// <summary>
    /// True if the machine at the end has no place for all the balls: one waits at its door, and the machine that makes them waits too. Set by GhostPlan.
    /// </summary>
    public bool IsWaiting { get; set; }

    /// <summary>
    /// Seconds until the end.
    /// </summary>
    public float Duration => _points.Count == 0 ? 0f : _points[_points.Count - 1].Time;

    /// <summary>
    /// Beat of the measure where a ball is in the machine at the end, from the start of the measure it left in.
    /// </summary>
    public float GetArrival(float beatDuration) => StartBeat + (Duration + CaptureDuration) / beatDuration;

    /// <summary>
    /// Plays the whole way.
    /// </summary>
    public void Play(MachineEntity source, BallThrow ball, float startBeat, float rate, BlackHole hole, BlackHolePhysics pull)
    {
        _points.Clear();
        Source = source;
        Ball = ball.Ball;
        IsEaten = false;
        StartBeat = startBeat;
        Rate = rate;
        float beatDuration = PowerTickManager.Instance != null ? PowerTickManager.Instance.BeatDuration : DefaultBeat;
        Taker = Roll(ball, source, hole, pull, beatDuration, out Vector2 entry);
        Entry = entry;
        Lost = IsEaten || Taker != null ? 0f : rate;
        IsWaiting = false;
    }

    /// <summary>
    /// Follows a ball from a machine until something stops it.
    /// </summary>
    /// <param name="entry">From the machine that takes the ball to where it comes from.</param>
    /// <returns>The machine that takes the ball, null when it stops somewhere else.</returns>
    private MachineEntity Roll(BallThrow ball, MachineEntity from, BlackHole hole, BlackHolePhysics pull, float beatDuration, out Vector2 entry)
    {
        entry = Vector2.zero;
        bool isBrown = ball.Ball.id == BrownId;
        Vector2 place = ball.Place;
        Vector2 velocity = ball.Velocity;
        float time = 0f;
        BumperMachine last = null;
        float lastTime = 0f;
        Add(place, time);

        for (int step = 0; step < MaxSteps; step++)
        {
            // Nothing brakes a brown ball: it falls to the wall in front of it
            if (isBrown) velocity += velocity.normalized * (BrownFall * StepDuration);
            else velocity /= 1f + BallSystem.RollingBrake * StepDuration;
            if (pull != null) velocity += pull.GetPull(place, Radius) * StepDuration;
            velocity = Vector2.ClampMagnitude(velocity, BallSystem.MaxBallSpeed);
            float speed = velocity.magnitude;
            if (speed < BallSystem.RestSpeed) break;

            Vector2 way = velocity / speed;
            float length = speed * StepDuration;
            int beat = Mathf.FloorToInt(StartBeat + time / beatDuration) % PowerTickManager.BeatsPerMeasure + 1;
            BumperMachine bumper = null;
            MachineEntity wall = null;
            Vector2 normal = Vector2.zero;
            int count = Physics2D.CircleCast(place, Radius, way, _filter, _hits, length + Skin);
            for (int i = 0; i < count; i++) // The closest first
            {
                RaycastHit2D hit = _hits[i];
                MachineEntity machine = hit.collider.GetComponentInParent<MachineEntity>();
                if (machine == null || machine == from && time < LeaveDuration) continue;
                if (machine is BumperMachine found)
                {
                    bool isBack = found == last && time - lastTime < BumperCooldown;
                    if (isBack || !hit.collider.isTrigger || !found.Takes(ball.Ball, beat)) continue;

                    bumper = found;
                    break;
                }
                if (hit.collider.isTrigger) continue;

                wall = machine;
                normal = hit.normal;
                length = Mathf.Max(0f, hit.distance - Skin);
                break;
            }

            if (bumper != null)
            {
                Add(place, time);
                place = bumper.HoldPlace;
                float caught = StartBeat + time / beatDuration;
                time += (float)(BumperMachine.FindThrowBeat(caught, beatDuration) - caught) * beatDuration;
                velocity = bumper.PushDirection * bumper.GetThrowSpeed(!isBrown);
                last = bumper;
                lastTime = time;
                Add(place, time);
                continue;
            }

            place += way * length;
            time += StepDuration;
            IsEaten = hole != null && Vector2.Distance(place, hole.transform.position) < hole.GRadius;
            if (IsEaten) break;
            if (wall != null && wall.TakesBalls)
            {
                Add(place, time);
                entry = -way;
                return wall;
            }

            Vector2 before = velocity;
            if (wall != null && Vector2.Dot(velocity, normal) < 0f) velocity -= (1f + Bounciness) * Vector2.Dot(velocity, normal) * normal;
            if (GameZone.Instance != null)
            {
                Vector2 inside = GameZone.Instance.Clamp(place, Radius);
                if (inside.x != place.x) velocity.x = -velocity.x;
                if (inside.y != place.y) velocity.y = -velocity.y;
                bool isAtWall = inside != place;
                place = inside;
                if (isBrown && isAtWall) break; // It stays there
            }
            if (velocity != before || IsTurning(place) || time - _points[_points.Count - 1].Time > MaxPointGap) Add(place, time);
        }
        Add(place, time);
        return null;
    }

    private bool IsTurning(Vector2 place)
    {
        if (_points.Count < 2) return false;

        Vector2 end = _points[_points.Count - 1].Place;
        Vector2 before = end - _points[_points.Count - 2].Place;
        return before != Vector2.zero && place != end && Vector2.Dot(before.normalized, (place - end).normalized) < TurnCosine;
    }

    private void Add(Vector2 place, float time)
    {
        if (_points.Count > 0 && _points[_points.Count - 1].Time >= time) return;
        _points.Add(new Point(place, time));
    }

    /// <summary>
    /// Finds the ball at a time.
    /// </summary>
    public Vector2 FindBall(float time)
    {
        if (_points.Count < 2) return _points[0].Place;

        int i = 1;
        while (i < _points.Count - 1 && time > _points[i].Time) i++;
        return Vector2.Lerp(_points[i - 1].Place, _points[i].Place, Mathf.InverseLerp(_points[i - 1].Time, _points[i].Time, time));
    }
}
