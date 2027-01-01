using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers the links that are on the screen, so that a new one strikes from one node to the other, and a lost one breaks in its middle.
/// Each one also remembers its last sparks: it is dark yellow while it waits for the next one, and gray after two measures without any.
/// The EnergyManager gives it all the links at each drawing. Those it does not give anymore are the lost ones.
/// </summary>
public sealed class ElectricLinks
{
    /// <summary>
    /// A spark that runs along a link.
    /// </summary>
    private readonly struct Spark
    {
        public readonly double Start; // Beat on which it leaves, see PowerTickManager.BeatTime
        public readonly float Beats; // Time to the other end. Negative from the second node of the key to the first one, 0 for an energy that comes everywhere at once

        public Spark(double start, float beats)
        {
            Start = start;
            Beats = beats;
        }
    }

    /// <summary>
    /// A link and how it looks now. It keeps a copy of its two nodes, which may leave the game before its end.
    /// </summary>
    private sealed class Look
    {
        public (IEnergyNode, IEnergyNode) Key;
        public IEnergyNode FromOwner;
        public IEnergyNode ToOwner;
        public EnergyTopology.Node From;
        public EnergyTopology.Node To;
        public Vector2 Start;
        public Vector2 End;
        public bool IsPreview; // True until the grid has it: it is new, or in the player's hand
        public Spark Last;
        public Spark Previous;
        public Spark Oldest; // Its light is about to go out, but the link still has its color
        public int Seed;
        public float Growth; // 0: not there, 1: whole
        public int LastDrawing;
    }

    /// <summary>
    /// The same two nodes are the same link, in any order.
    /// </summary>
    private sealed class PairComparer : IEqualityComparer<(IEnergyNode, IEnergyNode)>
    {
        public bool Equals((IEnergyNode, IEnergyNode) x, (IEnergyNode, IEnergyNode) y)
        {
            return ReferenceEquals(x.Item1, y.Item1) && ReferenceEquals(x.Item2, y.Item2)
                || ReferenceEquals(x.Item1, y.Item2) && ReferenceEquals(x.Item2, y.Item1);
        }

        // The numbers of two neighbours are often next to each other: together as they are, a whole line of balls would give the same few codes
        public int GetHashCode((IEnergyNode, IEnergyNode) pair) => Mix(pair.Item1.GetHashCode()) + Mix(pair.Item2.GetHashCode());

        private static int Mix(int code)
        {
            uint mixed = (uint)code * 2654435761u;
            return (int)((mixed ^ (mixed >> 15)) * 2246822519u);
        }
    }

    private readonly Dictionary<(IEnergyNode, IEnergyNode), Look> _looks = new Dictionary<(IEnergyNode, IEnergyNode), Look>(new PairComparer());
    private readonly List<Look> _gone = new List<Look>();
    private readonly Stack<Look> _unused = new Stack<Look>();
    private readonly ElectricArcs _arcs;
    private int _drawing;
    private double _beat;

    private static readonly Spark NoSpark = new Spark(double.NegativeInfinity, 0f);

    // A bit less than a tick, in beats
    private const double SmallestGap = 0.2;

    /// <summary>
    /// True while an arc strikes or breaks: it must be drawn again at the next frame.
    /// </summary>
    public bool IsAnimating { get; private set; }

    /// <summary>
    /// Creates the memory of the links drawn by these arcs.
    /// </summary>
    public ElectricLinks(ElectricArcs arcs)
    {
        _arcs = arcs;
    }

    /// <summary>
    /// Starts a new drawing. Give it all the links, then call End().
    /// </summary>
    public void Begin()
    {
        _arcs.Clear();
        _drawing++;
        _beat = PowerTickManager.Instance.BeatTime;
        IsAnimating = false;
    }

    /// <summary>
    /// Adds a link to the drawing. It strikes from the first node to the second one.
    /// </summary>
    public void Add(IEnergyNode fromOwner, in EnergyTopology.Node from, IEnergyNode toOwner, in EnergyTopology.Node to, int seed)
    {
        Look look = GetLook(fromOwner, toOwner);
        if (look.IsPreview)
        {
            look.IsPreview = false;
            if (fromOwner.CurrentNetwork != null && fromOwner.CurrentNetwork.HasProducers) Power(look);
        }
        Draw(look, fromOwner, from, toOwner, to, seed);
    }

    /// <summary>
    /// Adds a link that a node in the player's hand would get here.
    /// </summary>
    /// <param name="isPowered">True if it would have energy. Else it is gray.</param>
    public void AddPreview(IEnergyNode fromOwner, in EnergyTopology.Node from, IEnergyNode toOwner, in EnergyTopology.Node to, bool isPowered, int seed)
    {
        Look look = GetLook(fromOwner, toOwner);
        look.IsPreview = true;
        if (isPowered)
        {
            Power(look);
        }
        else
        {
            StopSparks(look);
            look.Oldest = new Spark(Math.Min(look.Oldest.Start, _beat - ElectricArcs.GrayBeats), 0f);
        }
        Draw(look, fromOwner, from, toOwner, to, seed);
    }

    /// <summary>
    /// Sends a spark along a link, which can still be unknown here. It shows from the next drawing on, then moves by itself.
    /// </summary>
    /// <param name="from">Node it leaves.</param>
    /// <param name="to">Node it goes to.</param>
    /// <param name="startBeat">Beat on which it leaves, see PowerTickManager.BeatTime. It can be a moment ahead.</param>
    /// <param name="beats">Time it takes, in beats.</param>
    public void Pulse(IEnergyNode from, IEnergyNode to, double startBeat, float beats)
    {
        Look look = GetLook(from, to);
        if (!ReferenceEquals(look.Key.Item1, from)) beats = -beats;

        // Two sparks that go the same way less than a tick apart look like one
        bool isSameWay = beats * look.Last.Beats > 0f;
        if (isSameWay && startBeat - look.Last.Start < SmallestGap) return;

        if (look.Previous.Start > look.Oldest.Start) look.Oldest = look.Previous;
        look.Previous = look.Last;
        look.Last = new Spark(startBeat, beats);
    }

    /// <summary>
    /// Finds what is known of a link. A new one is gray and not there yet.
    /// </summary>
    private Look GetLook(IEnergyNode first, IEnergyNode second)
    {
        if (_looks.TryGetValue((first, second), out Look look)) return look;

        look = _unused.Count > 0 ? _unused.Pop() : new Look();
        look.Key = (first, second);
        look.IsPreview = true;
        look.Last = NoSpark;
        look.Previous = NoSpark;
        look.Oldest = NoSpark;
        look.Growth = 0f;
        _looks.Add(look.Key, look);
        return look;
    }

    /// <summary>
    /// Gives energy to a whole link. A link waits in gray until then: that is when the lightning strikes.
    /// </summary>
    private void Power(Look look)
    {
        if (_beat - look.Oldest.Start >= ElectricArcs.GrayBeats) look.Growth = 0f;
        look.Oldest = new Spark(_beat, 0f);
    }

    /// <summary>
    /// Removes the sparks of a link that has no way through anymore. It keeps their color.
    /// </summary>
    private static void StopSparks(Look look)
    {
        look.Oldest = new Spark(Math.Max(look.Oldest.Start, Math.Max(look.Last.Start, look.Previous.Start)), 0f);
        look.Last = NoSpark;
        look.Previous = NoSpark;
    }

    private void Draw(Look look, IEnergyNode fromOwner, in EnergyTopology.Node from, IEnergyNode toOwner, in EnergyTopology.Node to, int seed)
    {
        look.FromOwner = fromOwner;
        look.ToOwner = toOwner;
        look.From = from;
        look.To = to;
        look.Seed = seed;
        look.LastDrawing = _drawing;

        // What the player does not see is already finished
        bool isInView = IsInView(look);
        look.Growth = isInView ? Mathf.MoveTowards(look.Growth, 1f, Time.deltaTime / _arcs.StrikeDuration) : 1f;
        if (isInView) Show(look, isBreaking: false);
        if (look.Growth < 1f) IsAnimating = true;
    }

    /// <summary>
    /// Draws the links that break, then shows everything.
    /// </summary>
    public void End()
    {
        foreach (Look look in _looks.Values)
        {
            if (look.LastDrawing == _drawing) continue;

            // The two halves follow their nodes as long as they are in the game
            if (IsInGame(look.FromOwner)) look.From.Position = look.FromOwner.Position;
            if (IsInGame(look.ToOwner)) look.To.Position = look.ToOwner.Position;

            look.Growth = IsInView(look) ? Mathf.MoveTowards(look.Growth, 0f, Time.deltaTime / _arcs.BreakDuration) : 0f;
            if (look.Growth == 0f)
            {
                _gone.Add(look);
                continue;
            }
            StopSparks(look);
            Show(look, isBreaking: true);
            IsAnimating = true;
        }

        foreach (Look look in _gone)
        {
            _looks.Remove(look.Key);
            look.Key = default;
            look.FromOwner = null;
            look.ToOwner = null;
            _unused.Push(look);
        }
        _gone.Clear();
        _arcs.Show(_beat);
    }

    private void Show(Look look, bool isBreaking)
    {
        Land(look);

        // The sparks follow the order of the key, the arc goes from the side of the generator
        float way = ReferenceEquals(look.FromOwner, look.Key.Item1) ? 1f : -1f;
        var sparks = new Vector4(CountFromNow(look.Last.Start), look.Last.Beats * way, CountFromNow(look.Previous.Start), look.Previous.Beats * way);

        // Ahead of time, it would light the whole arc
        var energy = new Vector2(Mathf.Min(0f, CountFromNow(look.Oldest.Start)), look.Oldest.Beats * way);
        _arcs.Add(look.Start, look.End, GetStrength(look), sparks, energy, look.Seed, look.Growth, isBreaking);
    }

    private float CountFromNow(double beat) => Mathf.Max(ElectricArcs.LongAgo, (float)(beat - _beat));

    /// <summary>
    /// Puts the two ends on the edges of the bodies, by the shortest way. The end of a node that left the game stays where it was.
    /// </summary>
    private static void Land(Look look)
    {
        if (IsInGame(look.FromOwner)) look.Start = look.FromOwner.GetEdge(look.To.Position);
        if (IsInGame(look.ToOwner)) look.End = look.ToOwner.GetEdge(look.Start);
    }

    /// <summary>
    /// Gets how strong a link is: 0 when its nodes are too far, 1 when they touch.
    /// </summary>
    private static float GetStrength(Look look)
    {
        return Mathf.Clamp01(1f - Vector2.Distance(look.From.Position, look.To.Position) / (look.From.LinkRadius + look.To.LinkRadius));
    }

    private static bool IsInView(Look look) => CameraController.IsInView(look.From.Position, look.From.LinkRadius + look.To.LinkRadius);

    /// <summary>
    /// A ball sent back to its pool still exists, but far away and disabled.
    /// </summary>
    private static bool IsInGame(IEnergyNode node) => node is MonoBehaviour behaviour && behaviour != null && behaviour.isActiveAndEnabled;
}
