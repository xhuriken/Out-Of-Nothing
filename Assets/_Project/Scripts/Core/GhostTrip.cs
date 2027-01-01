using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole way a ball would take, from the machine that makes it to its end, through every other machine on its way and on the beat of each one.
/// Nothing has to be plugged: it is the factory as if it was running. It follows the same rules as a real ball: its brake, the bumpers, the walls,
/// the solid machines and the black hole. It knows nothing of the other balls, so a real one can still go somewhere else.
/// </summary>
public class GhostTrip
{
    private const float StepDuration = 0.04f;
    private const int MaxSteps = 420;
    private const int MaxMachines = 12;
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
    private const float DefaultBeat = 0.6667f;

    /// <summary>
    /// A turn of the way.
    /// </summary>
    public readonly struct Point
    {
        public readonly Vector2 Place;
        public readonly float Time; // In seconds from the start
        public readonly Color Color;
        public readonly bool IsInside; // In a machine until the next point

        public Point(Vector2 place, float time, Color color, bool isInside)
        {
            Place = place;
            Time = time;
            Color = color;
            IsInside = isInside;
        }
    }

    private static readonly RaycastHit2D[] _hits = new RaycastHit2D[16];
    private static readonly ContactFilter2D _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = ~(1 << BallLayer) };

    private readonly List<Point> _points = new List<Point>();
    private readonly List<MachineEntity> _machines = new List<MachineEntity>();
    private Color _color;

    public IReadOnlyList<Point> Points => _points;

    /// <summary>
    /// The machines that take the ball on its way, without the first one.
    /// </summary>
    public IReadOnlyList<MachineEntity> Machines => _machines;

    /// <summary>
    /// The machine that makes the ball.
    /// </summary>
    public MachineEntity Source { get; private set; }

    /// <summary>
    /// True if the ball ends in the black hole.
    /// </summary>
    public bool IsEaten { get; private set; }

    /// <summary>
    /// Beat of the measure where the ball leaves, from 0.
    /// </summary>
    public float StartBeat { get; private set; }

    /// <summary>
    /// Seconds until the end.
    /// </summary>
    public float Duration => _points.Count == 0 ? 0f : _points[_points.Count - 1].Time;

    /// <summary>
    /// Plays the whole way again.
    /// </summary>
    /// <returns>False if the machine throws nothing alone.</returns>
    public bool Play(MachineEntity source, BlackHole hole, BlackHolePhysics pull)
    {
        _points.Clear();
        _machines.Clear();
        Source = source;
        IsEaten = false;
        if (!source.FindThrow(out BallThrow ball)) return false;

        float beatDuration = PowerTickManager.Instance != null ? PowerTickManager.Instance.BeatDuration : DefaultBeat;
        StartBeat = source is BeatMachine first ? first.PlayedBeat - 1 : 0;
        float time = 0f;
        int steps = 0;
        MachineEntity from = source;
        while (steps < MaxSteps)
        {
            float start = time;
            MachineEntity taker = Roll(ball, from, hole, pull, beatDuration, ref time, ref steps, out Vector2 entry);
            if (taker == null || _machines.Count == MaxMachines || !taker.FindResult(ball.Ball, entry, out BallThrow next)) break;

            // The ball waits for the strike, then goes on with its new color
            _machines.Add(taker);
            Add(taker.CapturePosition, time + CaptureDuration, true);
            float ready = StartBeat + (time + CaptureDuration) / beatDuration;
            float strike = taker is BeatMachine machine ? machine.FindStrike(ready) : ready;
            time = Mathf.Max((strike - StartBeat) * beatDuration, time + CaptureDuration);
            ball = next;
            from = taker;
            if (time <= start) break;
        }
        return _points.Count > 1;
    }

    /// <summary>
    /// Follows a ball from a machine until something stops it.
    /// </summary>
    /// <param name="entry">From the machine that takes the ball to where it comes from.</param>
    /// <returns>The machine that takes the ball, null when it stops somewhere else.</returns>
    private MachineEntity Roll(BallThrow ball, MachineEntity from, BlackHole hole, BlackHolePhysics pull, float beatDuration, ref float time, ref int steps, out Vector2 entry)
    {
        entry = Vector2.zero;
        _color = ball.Ball.color;
        bool isBrown = ball.Ball.id == BrownId;
        Vector2 place = ball.Place;
        Vector2 velocity = ball.Velocity;
        float start = time;
        BumperMachine last = null;
        float lastTime = 0f;
        Add(place, time);

        while (steps++ < MaxSteps)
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
                if (machine == null || machine == from && time - start < LeaveDuration) continue;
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

    private void Add(Vector2 place, float time, bool isInside = false)
    {
        if (_points.Count > 0 && _points[_points.Count - 1].Time >= time) return;
        _points.Add(new Point(place, time, _color, isInside));
    }

    /// <summary>
    /// Finds the ball at a time.
    /// </summary>
    /// <returns>False while it is in a machine, which hides it.</returns>
    public bool FindBall(float time, out Vector2 place, out Color color)
    {
        int i = 1;
        while (i < _points.Count - 1 && time > _points[i].Time) i++;
        Point start = _points[i - 1];
        Point end = _points[i];
        place = Vector2.Lerp(start.Place, end.Place, Mathf.InverseLerp(start.Time, end.Time, time));
        color = start.Color;
        return !start.IsInside;
    }
}
