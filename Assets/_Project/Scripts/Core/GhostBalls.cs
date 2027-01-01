using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A key shows where every ball will go before the factory runs: the patches of the ground gather into the ring of a ball, which plays its whole trip
/// on the music, from the machine that makes it to its end. The same key hides them. GameInputManager owns it.
/// It lists the trips and gives their parts to GhostMap, which draws them for the ground.
/// </summary>
public class GhostBalls
{
    // A trip is long to play: one at a time, and the others keep their last one for a moment
    private const float PlayPeriod = 0.04f;
    private const float SearchPeriod = 0.5f;

    private const float ComeSpeed = 4f;
    private const float LeaveSpeed = 3f;

    // The ball opens, goes, then fades before it starts again
    private const float BirthDuration = 0.12f;
    private const float EndDuration = 0.6f;
    private const float DefaultBeat = 0.6667f;

    private static readonly Dictionary<MachineEntity, GhostTrip> _trips = new Dictionary<MachineEntity, GhostTrip>();

    private readonly List<MachineEntity> _sources = new List<MachineEntity>();
    private readonly HashSet<MachineEntity> _reached = new HashSet<MachineEntity>();
    private GhostMap _map;
    private BlackHole _hole;
    private BlackHolePhysics _pull;
    private int _next;
    private float _nextSearch;
    private float _nextPlay;
    private float _light;

    /// <summary>
    /// True while the ghosts show.
    /// </summary>
    public static bool IsOn { get; private set; }

    /// <summary>
    /// The trips that are played now.
    /// </summary>
    public static IEnumerable<GhostTrip> Trips => _trips.Values;

    /// <summary>
    /// Shows the ghosts, or hides them.
    /// </summary>
    public void Toggle()
    {
        IsOn = !IsOn;
        _nextSearch = 0f;
    }

    /// <summary>
    /// Plays the trips. Call it at each frame.
    /// </summary>
    public void Show()
    {
        if (!IsOn && _light == 0f) return;

        _light = Mathf.MoveTowards(_light, IsOn ? 1f : 0f, (IsOn ? ComeSpeed : LeaveSpeed) * Time.unscaledDeltaTime);
        if (_light == 0f)
        {
            Hide();
            return;
        }
        if (IsOn) Play();
        Write();
    }

    /// <summary>
    /// Gives the ground back at once.
    /// </summary>
    public void Hide()
    {
        IsOn = false;
        _light = 0f;
        _trips.Clear();
        if (_map != null) _map.Clear();
    }

    /// <summary>
    /// Plays all the trips once, then one of them at a time: the player can move the machines.
    /// </summary>
    private void Play()
    {
        bool isFirst = _trips.Count == 0;
        if (Time.unscaledTime >= _nextSearch)
        {
            _nextSearch = Time.unscaledTime + SearchPeriod;
            FindSources();
        }
        if (!isFirst && Time.unscaledTime < _nextPlay) return;

        _nextPlay = Time.unscaledTime + PlayPeriod;
        for (int i = 0; i < (isFirst ? _sources.Count : Mathf.Min(1, _sources.Count)); i++)
        {
            MachineEntity source = _sources[_next++ % _sources.Count];
            if (source == null || !source.isActiveAndEnabled)
            {
                _trips.Remove(source);
                continue;
            }
            if (!_trips.TryGetValue(source, out GhostTrip trip)) _trips[source] = trip = new GhostTrip();
            if (!trip.Play(source, _hole, _pull)) _trips.Remove(source);
        }

        // A machine on the way of another trip is already in this one
        _reached.Clear();
        foreach (GhostTrip trip in _trips.Values)
        {
            foreach (MachineEntity machine in trip.Machines)
            {
                if (machine != trip.Source) _reached.Add(machine);
            }
        }
    }

    private void FindSources()
    {
        _sources.Clear();
        foreach (MachineEntity machine in Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            if (machine.FindThrow(out BallThrow ball) && ball.Ball != null) _sources.Add(machine);
        }
        if (_hole != null) return;

        _hole = Object.FindAnyObjectByType<BlackHole>();
        _pull = _hole != null ? _hole.GetComponent<BlackHolePhysics>() : null;
    }

    private void Write()
    {
        if (_map == null) _map = new GameObject(nameof(GhostMap)).AddComponent<GhostMap>();

        PowerTickManager ticks = PowerTickManager.Instance;
        float beatDuration = ticks != null ? ticks.BeatDuration : DefaultBeat;
        double beats = ticks != null ? ticks.BeatTime : Time.timeAsDouble / DefaultBeat;
        _map.Clear();
        foreach (GhostTrip trip in _trips.Values)
        {
            // In a loop of machines each one is on the way of another: only the ones that need no ball always show
            bool isFirst = trip.Source is RedMaterialisatorMachine || !_reached.Contains(trip.Source);
            if (!isFirst || trip.Points.Count < 2) continue;

            // It starts again on its own beat, once it is over
            float length = trip.StartBeat + (trip.Duration + EndDuration) / beatDuration;
            int period = Mathf.CeilToInt(length / PowerTickManager.BeatsPerMeasure) * PowerTickManager.BeatsPerMeasure;
            float time = ((float)(beats % period) - trip.StartBeat) * beatDuration;
            float end = 1f - Mathf.Clamp01((time - trip.Duration) / EndDuration);
            WriteWay(trip, time, _light, end, beatDuration);
            if (time >= 0f && end > 0f && trip.FindBall(time, out Vector2 place, out Color color)) _map.AddBall(place, _light * end * Mathf.Clamp01(time / BirthDuration), color);
        }
    }

    private void WriteWay(GhostTrip trip, float time, float light, float end, float beatDuration)
    {
        IReadOnlyList<GhostTrip.Point> points = trip.Points;
        for (int i = 1; i < points.Count; i++)
        {
            if (!points[i - 1].IsInside) _map.AddWay(points[i - 1].Place, points[i].Place, time - points[i - 1].Time, time - points[i].Time, light, end);
        }

        // A knot for each beat on the way: the player counts them
        for (float beat = 1f; beat * beatDuration < trip.Duration; beat++)
        {
            float at = beat * beatDuration;
            if (trip.FindBall(at, out Vector2 place, out _)) _map.AddKnot(place, time - at, light);
        }
    }
}
