using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A key shows where every ball will go before the factory runs: the patches of the ground gather into the ring of a ball, which plays its whole trip
/// on the music, from the machine that makes it to its end. The balls that nobody takes pile up, before a real one does, and one waits at the door of a machine that misses something. The same key hides them.
/// GameInputManager owns it. GhostPlan finds the trips, and GhostMap draws them for the ground.
/// </summary>
public class GhostBalls
{
    private const float ComeSpeed = 4f;
    private const float LeaveSpeed = 3f;

    // The ball opens, goes, then fades at its end
    private const float BirthDuration = 0.12f;
    private const float EndDuration = 0.6f;

    // The balls that stay pile up around the end of their trip, lose their color, and start again once the player has seen them
    private const int LargestPile = 7;
    private const float PileGap = 0.78f;
    private const float PileTurn = 137.5f;
    private const float SideTurn = 36f; // In front of a machine
    private const float PileStrength = 0.75f;
    private const float PileGray = 0.45f;
    private static readonly Color PileColor = new Color(0.55f, 0.5f, 0.45f);

    private static readonly GhostPlan _plan = new GhostPlan();

    private GhostMap _map;
    private float _light;
    private double _startBeat;

    /// <summary>
    /// True while the ghosts show.
    /// </summary>
    public static bool IsOn { get; private set; }

    /// <summary>
    /// The trips of the factory now.
    /// </summary>
    public static IReadOnlyList<GhostTrip> Trips => _plan.Trips;

    private static float BeatDuration => PowerTickManager.Instance != null ? PowerTickManager.Instance.BeatDuration : GhostTrip.DefaultBeat;

    private static double BeatTime => PowerTickManager.Instance != null ? PowerTickManager.Instance.BeatTime : Time.timeAsDouble / GhostTrip.DefaultBeat;

    /// <summary>
    /// Shows the ghosts, or hides them.
    /// </summary>
    public void Toggle()
    {
        IsOn = !IsOn;
        if (!IsOn) return;

        _startBeat = BeatTime;
        _plan.Clear();
        _plan.Find(true);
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

        // The player can move the machines
        if (IsOn) _plan.Find(false);
        Write();
    }

    /// <summary>
    /// Gives the ground back at once.
    /// </summary>
    public void Hide()
    {
        IsOn = false;
        _light = 0f;
        _plan.Clear();
        if (_map != null) _map.Clear();
    }

    private void Write()
    {
        if (_map == null) _map = new GameObject(nameof(GhostMap)).AddComponent<GhostMap>();

        float beatDuration = BeatDuration;
        double beats = BeatTime;
        _map.Clear();
        foreach (GhostTrip trip in _plan.Trips)
        {
            if (trip.Points.Count < 2 || trip.Rate <= 0f) continue;

            // Several balls in a measure, or one ball every few measures
            float period = PowerTickManager.BeatsPerMeasure / trip.Rate;
            float last = (float)((beats - trip.StartBeat) % period) * beatDuration;
            WriteWay(trip, last, period * beatDuration, beatDuration);
            for (float time = last; time < trip.Duration + EndDuration; time += period * beatDuration) WriteBall(trip, time);
            if (trip.Lost > 0f) WritePile(trip, (beats - _startBeat) / PowerTickManager.BeatsPerMeasure);
            else if (trip.IsWaiting) _map.AddBall(trip.Points[trip.Points.Count - 1].Place, _light * PileStrength, trip.Ball.color);
        }
    }

    private void WriteBall(GhostTrip trip, float time)
    {
        float end = 1f - Mathf.Clamp01((time - trip.Duration) / EndDuration);

        // A machine hides the ball at once
        if (trip.Taker != null && time > trip.Duration) return;
        _map.AddBall(trip.FindBall(time), _light * end * Mathf.Clamp01(time / BirthDuration), trip.Ball.color);
    }

    private void WriteWay(GhostTrip trip, float time, float period, float beatDuration)
    {
        // The way keeps the mark of the ball before as long as the new one did not come there
        IReadOnlyList<GhostTrip.Point> points = trip.Points;
        for (int i = 1; i < points.Count; i++)
        {
            float since = time - points[i - 1].Time;
            float sinceEnd = time - points[i].Time;
            if (since < 0f)
            {
                float before = Mathf.Ceil(-since / period) * period;
                since += before;
                sinceEnd += before;
            }
            _map.AddWay(points[i - 1].Place, points[i].Place, since, sinceEnd, _light, 1f);
        }

        // A knot for each beat on the way: the player counts them
        for (float beat = 1f; beat * beatDuration < trip.Duration; beat++)
        {
            float at = beat * beatDuration;
            _map.AddKnot(trip.FindBall(at), Mathf.Repeat(time - at, period), _light);
        }
    }

    /// <summary>
    /// What the factory would leave on the ground after some measures.
    /// </summary>
    private void WritePile(GhostTrip trip, double measures)
    {
        double lost = measures * trip.Lost % (LargestPile + 1);
        int count = (int)lost;
        Vector2 end = trip.Points[trip.Points.Count - 1].Place;
        Color color = Color.Lerp(trip.Ball.color, PileColor, PileGray);

        // The full pile fades, then it starts again
        float fade = count == LargestPile ? 1f - (float)(lost - count) : 1f;
        for (int i = 0; i < count; i++)
        {
            bool isBlocked = trip.Taker != null;
            float turn = isBlocked ? (i + 1) / 2 * (i % 2 == 0 ? SideTurn : -SideTurn) : PileTurn * i;
            Vector2 side = Quaternion.Euler(0f, 0f, turn) * (isBlocked ? trip.Entry.normalized : Vector2.up);
            _map.AddBall(end + side * (PileGap * Mathf.Sqrt(i)), _light * PileStrength * fade, color);
        }
    }
}
