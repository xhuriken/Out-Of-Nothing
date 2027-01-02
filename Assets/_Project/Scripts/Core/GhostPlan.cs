using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// The whole factory as if it was running: every trip of the balls, how many there are in each measure, and the ones that nobody takes.
/// It starts from the machines that need no ball. Another one only throws its ball once all the balls it needs come to it.
/// Nothing has to be plugged. It is found a bit at a time, then shows at once.
/// </summary>
public class GhostPlan
{
    // A machine is found again when one more ball comes to it. A loop of machines must end
    private const int MaxVisits = 5;
    private const float Budget = 0.0015f; // In seconds, for each frame
    private const float MinLoss = 0.05f;

    private readonly List<GhostTrip> _found = new List<GhostTrip>();
    private readonly Queue<MachineEntity> _queue = new Queue<MachineEntity>();
    private readonly Dictionary<MachineEntity, int> _visits = new Dictionary<MachineEntity, int>();
    private readonly List<GhostTrip> _coming = new List<GhostTrip>();
    private readonly Func<BallDataSO, float> _count;
    private BlackHole _hole;
    private BlackHolePhysics _pull;

    public GhostPlan() => _count = Count;

    /// <summary>
    /// The trips of the last whole plan.
    /// </summary>
    public List<GhostTrip> Trips { get; private set; } = new List<GhostTrip>();

    /// <summary>
    /// Forgets everything.
    /// </summary>
    public void Clear()
    {
        Trips.Clear();
        _found.Clear();
        _queue.Clear();
    }

    /// <summary>
    /// Goes on with the plan for a moment.
    /// </summary>
    /// <param name="isWhole">True to find all of it now.</param>
    public void Find(bool isWhole)
    {
        if (_queue.Count == 0) Begin();

        float end = Time.realtimeSinceStartup + Budget;
        while (_queue.Count > 0)
        {
            MachineEntity machine = _queue.Dequeue();
            if (machine != null && machine.isActiveAndEnabled) Visit(machine);
            if (!isWhole && Time.realtimeSinceStartup > end && _queue.Count > 0) return;
        }

        foreach (GhostTrip trip in _found) LookAtEnd(trip);
        Trips.Clear();
        Trips.AddRange(_found);
    }

    private void Begin()
    {
        _found.Clear();
        _visits.Clear();
        if (_hole == null)
        {
            _hole = Object.FindAnyObjectByType<BlackHole>();
            _pull = _hole != null ? _hole.GetComponent<BlackHolePhysics>() : null;
        }
        foreach (MachineEntity machine in Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            if (machine.FindThrow(out BallThrow ball) && ball.Ball != null) _queue.Enqueue(machine);
        }
    }

    /// <summary>
    /// Finds what a machine throws with the balls that come to it now.
    /// </summary>
    private void Visit(MachineEntity machine)
    {
        _visits.TryGetValue(machine, out int visits);
        if (visits >= MaxVisits) return;

        _visits[machine] = visits + 1;
        _found.RemoveAll(trip => trip.Source == machine);
        if (machine.FindThrow(out BallThrow first))
        {
            Throw(machine, first, machine is BeatMachine player ? player.ExpectedBeat - 1 : 0f, machine.MaxRate);
            return;
        }

        FindComing(machine);
        float beatDuration = PowerTickManager.Instance != null ? PowerTickManager.Instance.BeatDuration : GhostTrip.DefaultBeat;
        float ready = 0f;
        foreach (GhostTrip trip in _coming)
        {
            if (machine.FindResult(trip.Ball, trip.Entry, out _)) ready = Mathf.Max(ready, trip.GetArrival(beatDuration) % PowerTickManager.BeatsPerMeasure);
        }

        GhostTrip best = null;
        float bestRate = 0f;
        for (int i = 0; i < _coming.Count; i++)
        {
            GhostTrip trip = _coming[i];
            if (_coming.FindIndex(other => other.Ball == trip.Ball) < i || !machine.FindResult(trip.Ball, trip.Entry, out BallThrow next)) continue;

            float rate = machine.FindRate(trip.Ball, _count);
            if (rate <= 0f) continue;
            if (machine.PassesBalls) Throw(machine, next, FindStrike(machine, trip.GetArrival(beatDuration)), Mathf.Min(rate, machine.MaxRate));
            else if (rate > bestRate)
            {
                best = trip;
                bestRate = rate;
            }
        }
        if (best == null) return;

        machine.FindResult(best.Ball, best.Entry, out BallThrow result);
        Throw(machine, result, FindStrike(machine, ready), Mathf.Min(bestRate, machine.MaxRate));
    }

    private static float FindStrike(MachineEntity machine, float ready) => (machine is BeatMachine player ? player.FindStrike(ready) : ready) % PowerTickManager.BeatsPerMeasure;

    private void Throw(MachineEntity machine, BallThrow ball, float beat, float rate)
    {
        GhostTrip trip = new GhostTrip();
        trip.Play(machine, ball, beat, rate, _hole, _pull);
        _found.Add(trip);
        if (trip.Taker != null && !_queue.Contains(trip.Taker)) _queue.Enqueue(trip.Taker);
    }

    private void FindComing(MachineEntity machine)
    {
        _coming.Clear();
        foreach (GhostTrip trip in _found)
        {
            if (trip.Taker == machine) _coming.Add(trip);
        }
    }

    private float Count(BallDataSO ball)
    {
        float rate = 0f;
        foreach (GhostTrip trip in _coming)
        {
            if (trip.Ball == ball) rate += trip.Rate;
        }
        return rate;
    }

    /// <summary>
    /// Finds what the balls of a trip do at its end.
    /// </summary>
    private void LookAtEnd(GhostTrip trip)
    {
        if (trip.Taker == null) return;
        if (!trip.Taker.FindResult(trip.Ball, trip.Entry, out _))
        {
            trip.Lost = trip.Rate;
            return;
        }

        float made = 0f;
        foreach (GhostTrip other in _found)
        {
            if (other.Source == trip.Taker && (!trip.Taker.PassesBalls || other.Ball == trip.Ball)) made += other.Rate;
        }
        FindComing(trip.Taker);
        trip.IsWaiting = made * trip.Taker.GetUse(trip.Ball) < Count(trip.Ball) * (1f - MinLoss);
    }
}
