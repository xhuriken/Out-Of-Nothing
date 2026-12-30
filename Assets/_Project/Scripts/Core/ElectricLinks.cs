using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers the links that are on the screen, so that a new one strikes from one node to the other, and a lost one breaks in its middle.
/// The EnergyManager gives it all the links at each drawing. Those it does not give anymore are the lost ones.
/// </summary>
public sealed class ElectricLinks
{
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
        public bool IsActive;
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

        public int GetHashCode((IEnergyNode, IEnergyNode) pair) => pair.Item1.GetHashCode() ^ pair.Item2.GetHashCode();
    }

    private readonly Dictionary<(IEnergyNode, IEnergyNode), Look> _looks = new Dictionary<(IEnergyNode, IEnergyNode), Look>(new PairComparer());
    private readonly List<Look> _gone = new List<Look>();
    private readonly Stack<Look> _unused = new Stack<Look>();
    private readonly ElectricArcs _arcs;
    private int _drawing;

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
        IsAnimating = false;
    }

    /// <summary>
    /// Adds a link to the drawing. The energy goes from the first node to the second one.
    /// </summary>
    public void Add(IEnergyNode fromOwner, in EnergyTopology.Node from, IEnergyNode toOwner, in EnergyTopology.Node to, bool isActive, int seed)
    {
        if (!_looks.TryGetValue((fromOwner, toOwner), out Look look))
        {
            look = _unused.Count > 0 ? _unused.Pop() : new Look();
            look.Key = (fromOwner, toOwner);
            look.IsActive = false;
            look.Growth = 0f;
            _looks.Add(look.Key, look);
        }

        // A link waits in gray until the energy comes: that is when the lightning strikes
        if (isActive && !look.IsActive) look.Growth = 0f;

        look.FromOwner = fromOwner;
        look.ToOwner = toOwner;
        look.From = from;
        look.To = to;
        look.IsActive = isActive;
        look.Seed = seed;
        look.LastDrawing = _drawing;

        // What the player does not see is already finished
        bool isInView = IsInView(look);
        look.Growth = isInView ? Mathf.MoveTowards(look.Growth, 1f, Time.deltaTime / _arcs.StrikeDuration) : 1f;
        if (isInView)
        {
            Land(look);
            _arcs.Add(look.Start, look.End, GetStrength(look), isActive, seed, look.Growth, false);
        }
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
            Land(look);
            _arcs.Add(look.Start, look.End, GetStrength(look), look.IsActive, look.Seed, look.Growth, true);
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
        _arcs.Show();
    }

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
