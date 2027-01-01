using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Kind = EnergyTopology.Kind;

/// <summary>
/// Checks who is linked to whom in the energy grid, with the sizes of the real balls and machines.
/// </summary>
public class EnergyTopologyTests
{
    private const float CableReach = 3.3f;    // link radius 3 + body 0.3
    private const float MachineReach = 4f;    // link radius 3 + body 1, or 3.5 + 0.3

    private EnergyTopology _topology;

    [SetUp]
    public void SetUp()
    {
        _topology = new EnergyTopology();
    }

    [Test]
    public void LinksDependOnDistanceOnly()
    {
        Add(Kind.Cable, 0f);
        Add(Kind.Cable, CableReach - 0.01f);
        Add(Kind.Cable, 2f * CableReach + 0.01f);

        Assert.That(_topology.Step(), Is.True);
        AssertLinks((0, 1));
        Assert.That(_topology.NetworkCount, Is.EqualTo(2));
    }

    [Test]
    public void GeneratorsDoNotLinkTogether()
    {
        Add(Kind.Generator, 0f);
        Add(Kind.Generator, 1f);

        _topology.Step();
        AssertLinks();
    }

    [Test]
    public void AGeneratorThatIsOff_KeepsItsLinks_ButIsNoSource()
    {
        Add(Kind.Generator, 0f);
        Add(Kind.Cable, 3f);
        Add(Kind.Cable, 6f);
        Add(Kind.Generator, 9f);
        _topology.SetOff(0, true);

        _topology.Step();
        AssertLinks((0, 1), (1, 2), (2, 3));
        Assert.That(_topology.GetNode(1).DistanceToSource, Is.EqualTo(2));

        _topology.SetOff(0, false);
        Assert.That(_topology.Step(), Is.True);
        Assert.That(_topology.GetNode(1).DistanceToSource, Is.EqualTo(1));
    }

    [Test]
    public void ConsumersDoNotLinkTogether()
    {
        Add(Kind.Consumer, 0f);
        Add(Kind.Consumer, 1f);

        _topology.Step();
        AssertLinks();
    }

    [Test]
    public void CablesInARowLinkOnlyToTheNextOne()
    {
        const int count = 40;
        for (int i = 0; i < count; i++) Add(Kind.Cable, i * 0.05f);

        _topology.Step();
        AssertLinks(Enumerable.Range(0, count - 1).Select(i => (i, i + 1)).ToArray());
        Assert.That(_topology.NetworkCount, Is.EqualTo(1));
    }

    [Test]
    public void NoLinkCrossesABall_InAPileOfBalls()
    {
        // Balls that touch, each one in the gap between two others, shaken like physics does
        var random = new System.Random(4);
        for (int i = 0; i < 100; i++)
        {
            var place = new Vector2(i % 10 + i / 10 % 2 * 0.5f, i / 10 * 0.866f) * 0.62f;
            Add(Kind.Cable, place + new Vector2((float)random.NextDouble(), (float)random.NextDouble()) * 0.02f);
        }

        _topology.Step();
        Assert.That(_topology.NetworkCount, Is.EqualTo(1));
        Assert.That(_topology.LinkCount, Is.LessThan(300), "three links per ball fill a pile, more would cross");
        foreach ((int a, int b) in Links())
        {
            Vector2 start = _topology.GetNode(a).Position;
            Vector2 way = _topology.GetNode(b).Position - start;
            for (int c = 0; c < _topology.Count; c++)
            {
                if (c == a || c == b) continue;
                Vector2 ball = _topology.GetNode(c).Position;
                float place = Mathf.Clamp01(Vector2.Dot(ball - start, way) / way.sqrMagnitude);
                Assert.That(Vector2.Distance(ball, start + way * place), Is.GreaterThan(0.3f), $"the link {a}-{b} crosses the ball {c}");
            }
        }
    }

    [Test]
    public void MachineBetweenTwoCables_DoesNotCutThem()
    {
        Add(Kind.Cable, 0f);
        Add(Kind.Cable, 3f);
        Add(Kind.Consumer, 1.4f);

        _topology.Step();
        AssertLinks((0, 1), (0, 2));
    }

    [Test]
    public void ConsumerLinksOnlyToItsNearestNeighbour()
    {
        Add(Kind.Consumer, 0f);
        Add(Kind.Cable, 2.5f);
        Add(Kind.Cable, -2f);
        Add(Kind.Consumer, 0.5f);

        _topology.Step();
        AssertLinks((0, 2), (1, 3));
    }

    [Test]
    public void ConsumerPrefersAGeneratorInItsReach_ToANearerBall([Values(-1.5f, 1.5f)] float ball)
    {
        Add(Kind.Consumer, 0f);
        Add(Kind.Generator, 4.4f);
        Add(Kind.Generator, -4.3f);
        _topology.Step();
        AssertLinks((0, 2));

        // It comes on one side, then right in the way of the arc
        Add(Kind.Cable, ball);
        _topology.Step();
        Assert.That(Links().Where(link => link.Item1 == 0), Is.EquivalentTo(new[] { (0, 2) }));

        _topology.SetOff(2, true);
        _topology.Step();
        Assert.That(Links().Where(link => link.Item1 == 0), Is.EquivalentTo(new[] { (0, 1) }), "the other generator");

        _topology.SetOff(1, true);
        // The current goes away first, then the machine chooses again
        _topology.Step();
        _topology.Step();
        Assert.That(Links().Where(link => link.Item1 == 0), Is.EquivalentTo(new[] { (0, 3) }), "no generator is on: the nearest node");
    }

    /// <summary>
    /// A yellow ball alone is closer than the cable of a generator. The machine changes its mind as soon as the current comes.
    /// </summary>
    [Test]
    public void ConsumerPrefersACableWithCurrent_ToANearerBall()
    {
        Add(Kind.Consumer, 0f);
        Add(Kind.Cable, -1.5f);
        Add(Kind.Cable, 2.5f);
        _topology.Step();
        AssertLinks((0, 1));

        Add(Kind.Generator, 6f);
        _topology.Step();
        _topology.Step();
        AssertLinks((0, 2), (2, 3));
        Assert.That(_topology.Step(), Is.False);

        _topology.SetOff(3, true);
        _topology.Step();
        _topology.Step();
        AssertLinks((0, 1), (2, 3));
    }

    [Test]
    public void DraggedMachineIsDetachedAndDraggedCableIsNot()
    {
        Add(Kind.Generator, 0f);
        Add(Kind.Cable, 2f);
        Add(Kind.Consumer, 5.5f);
        _topology.Step();
        AssertLinks((0, 1), (1, 2));

        _topology.Move(1, new Vector2(2f, 0f), true);
        _topology.Step();
        AssertLinks((0, 1), (1, 2));

        _topology.Move(2, new Vector2(5.5f, 0f), true);
        Assert.That(_topology.Step(), Is.True);
        AssertLinks((0, 1));

        _topology.Move(2, new Vector2(5.5f, 0f), false);
        Assert.That(_topology.Step(), Is.True);
        AssertLinks((0, 1), (1, 2));
    }

    [Test]
    public void PreviewShowsTheLinksOfTheNextDrop()
    {
        Add(Kind.Cable, 0f);
        Add(Kind.Cable, 3f);
        Add(Kind.Consumer, 20f);
        Add(Kind.Generator, 30f);
        _topology.Step();

        // The player holds the consumer and the generator, near the cables
        _topology.Move(2, new Vector2(-1f, 0f), true);
        _topology.Move(3, new Vector2(4f, 0f), true);
        _topology.Step();
        AssertLinks((0, 1));
        List<(int, int)> preview = Enumerable.Range(0, _topology.FindPreviewLinks()).Select(i => Pair(_topology.GetPreviewLink(i))).ToList();

        _topology.Move(2, new Vector2(-1f, 0f), false);
        _topology.Move(3, new Vector2(4f, 0f), false);
        _topology.Step();
        Assert.That(preview, Is.EquivalentTo(Links().Where(link => link != (0, 1))));
        Assert.That(preview, Is.EquivalentTo(new[] { (0, 2), (1, 3) }));
    }

    [Test]
    public void NetworkSplitsAndMergesWhenACableMoves()
    {
        Add(Kind.Generator, 0f);
        Add(Kind.Cable, 3f);
        Add(Kind.Consumer, 6f);
        _topology.Step();
        Assert.That(_topology.NetworkCount, Is.EqualTo(1));

        _topology.Move(1, new Vector2(3f, 50f), false);
        Assert.That(_topology.Step(), Is.True);
        Assert.That(_topology.NetworkCount, Is.EqualTo(3));

        _topology.Move(1, new Vector2(3f, 0f), false);
        Assert.That(_topology.Step(), Is.True);
        Assert.That(_topology.NetworkCount, Is.EqualTo(1));
    }

    [Test]
    public void RemovedNodeLosesItsLinksAtOnce()
    {
        Add(Kind.Generator, 0f);
        Add(Kind.Cable, 3f);
        Add(Kind.Cable, 6f);
        Add(Kind.Cable, 9f);
        _topology.Step();
        AssertLinks((0, 1), (1, 2), (2, 3));

        // The last node takes index 1: only its link to node 2 is left
        _topology.RemoveAt(1);
        AssertLinks((1, 2));

        Assert.That(_topology.Step(), Is.True);
        AssertLinks((1, 2));
        Assert.That(_topology.NetworkCount, Is.EqualTo(2));
    }

    [Test]
    public void DistanceToSourceCountsLinks()
    {
        Add(Kind.Cable, 9f);
        Add(Kind.Cable, 3f);
        Add(Kind.Generator, 0f);
        Add(Kind.Cable, 6f);
        Add(Kind.Cable, 50f);

        _topology.Step();
        int[] distances = Enumerable.Range(0, 5).Select(i => _topology.GetNode(i).DistanceToSource).ToArray();
        Assert.That(distances, Is.EqualTo(new[] { 3, 1, 0, 2, EnergyTopology.NoSource }));
        Assert.That(Enumerable.Range(0, 5).Select(_topology.GetNodeByDistance), Is.EqualTo(new[] { 2, 1, 3, 0, 4 }));
    }

    [Test]
    public void PathGoesFromNodeToNode_ByTheShortestWay()
    {
        Add(Kind.Cable, 9f);
        Add(Kind.Cable, 3f);
        Add(Kind.Generator, 0f);
        Add(Kind.Cable, 6f);
        Add(Kind.Consumer, 12.5f);
        Add(Kind.Cable, 50f);

        // A longer way around, to the third cable
        Add(Kind.Cable, new Vector2(3f, 2.9f));
        Add(Kind.Cable, new Vector2(3f, 5.8f));

        _topology.Step();
        Assert.That(_topology.FindPath(2, 4).ToArray(), Is.EqualTo(new[] { 2, 1, 3, 0, 4 }));
        Assert.That(_topology.FindPath(0, 1).ToArray(), Is.EqualTo(new[] { 0, 3, 1 }));
        Assert.That(_topology.FindPath(2, 5).Length, Is.EqualTo(0), "another network");
    }

    [Test]
    public void LinkBreaksABitFurtherThanItForms()
    {
        Add(Kind.Cable, 0f);
        Add(Kind.Cable, CableReach + 0.05f);
        _topology.Step();
        AssertLinks();

        _topology.Move(1, new Vector2(CableReach - 0.05f, 0f), false);
        _topology.Step();
        AssertLinks((0, 1));

        _topology.Move(1, new Vector2(CableReach + 0.05f, 0f), false);
        Assert.That(_topology.Step(), Is.False);
        AssertLinks((0, 1));

        // Another ball that comes or goes does not cut it
        Add(Kind.Cable, 100f);
        _topology.Step();
        _topology.RemoveAt(2);
        _topology.Step();
        AssertLinks((0, 1));

        _topology.Move(1, new Vector2(CableReach + 0.15f, 0f), false);
        Assert.That(_topology.Step(), Is.True);
        AssertLinks();
    }

    [Test]
    public void NothingIsReportedWhenNothingMoves()
    {
        AddRandomNodes(200, 7);
        Assert.That(_topology.Step(), Is.True);
        _topology.Step(); // The machines around a cable that just got current
        Assert.That(_topology.Step(), Is.False);

        // Smaller than what physics does to a resting ball
        for (int i = 0; i < _topology.Count; i++) _topology.Move(i, _topology.GetNode(i).Position + Vector2.one * 0.01f, false);
        Assert.That(_topology.Step(), Is.False);
    }

    [Test]
    public void SameResultAsComparingEveryPair([Values(1, 2, 3, 4, 5)] int seed)
    {
        AddRandomNodes(300, seed);
        var random = new System.Random(seed);
        for (int step = 0; step < 20; step++)
        {
            var previousLinks = new HashSet<(int, int)>(Links());
            bool[] wasFed = Enumerable.Range(0, _topology.Count).Select(i => _topology.GetNode(i).IsFed).ToArray();
            _topology.Step();
            AssertSameAsReference(previousLinks, wasFed);

            for (int i = 0; i < _topology.Count; i++) _topology.Move(i, _topology.GetNode(i).Position + RandomPosition(random) * 0.02f, random.Next(10) == 0);
            _topology.RemoveAt(random.Next(_topology.Count));
            Add(Kind.Cable, RandomPosition(random));
        }
    }

    [Test]
    public void StepAllocatesNothingOnceWarm()
    {
        AddRandomNodes(300, 3);
        _topology.Step();
        _topology.Step();
        for (int i = 0; i < 3; i++) MoveOneCableAndStep(i);

        Assert.That(() => MoveOneCableAndStep(0), Is.Not.AllocatingGCMemory());
    }

    private void MoveOneCableAndStep(int offset)
    {
        for (int i = 0; i < _topology.Count; i++) _topology.Move(i, _topology.GetNode(i).Position + new Vector2(0.03f, offset * 0.01f), false);
        _topology.Move(0, new Vector2(-20f, -20f - offset), false);
        _topology.Step();
        _topology.Move(0, new Vector2(20f, 20f), true);
        _topology.Step();
        _topology.FindPreviewLinks();
        _topology.FindPath(1, 2);
    }

    private void Add(Kind kind, float x) => Add(kind, new Vector2(x, 0f));

    private void Add(Kind kind, Vector2 position)
    {
        bool isCable = kind == Kind.Cable;
        _topology.Add(kind, position, isCable ? 3f : 3.5f, isCable ? 0.3f : 1f);
    }

    private void AddRandomNodes(int count, int seed)
    {
        var random = new System.Random(seed);
        for (int i = 0; i < count; i++) Add(i % 10 == 0 ? Kind.Generator : i % 5 == 0 ? Kind.Consumer : Kind.Cable, RandomPosition(random));
    }

    private static Vector2 RandomPosition(System.Random random) => new Vector2((float)random.NextDouble() * 40f - 20f, (float)random.NextDouble() * 40f - 20f);

    private static (int, int) Pair(EnergyTopology.Link link) => (link.A, link.B);

    private IEnumerable<(int, int)> Links() => Enumerable.Range(0, _topology.LinkCount).Select(i => Pair(_topology.GetLink(i)));

    private void AssertLinks(params (int, int)[] expected) => Assert.That(Links(), Is.EquivalentTo(expected));

    /// <summary>
    /// Compares links, networks and distances with the slow and obvious way to find them.
    /// </summary>
    private void AssertSameAsReference(HashSet<(int, int)> previousLinks, bool[] wasFed)
    {
        int count = _topology.Count;
        EnergyTopology.Node[] nodes = Enumerable.Range(0, count).Select(i => _topology.GetNode(i)).ToArray();

        bool CanLink(int a, int b)
        {
            if (a == b || nodes[a].IsDetached || nodes[b].IsDetached) return false;
            if (nodes[a].Kind == nodes[b].Kind && nodes[a].Kind != Kind.Cable) return false;
            float reach = nodes[a].Kind == Kind.Cable && nodes[b].Kind == Kind.Cable ? CableReach : MachineReach;
            if (nodes[a].Kind != Kind.Cable && nodes[b].Kind != Kind.Cable) reach = 4.5f;
            if (previousLinks.Contains((Mathf.Min(a, b), Mathf.Max(a, b)))) reach += 0.1f;
            return Vector2.Distance(nodes[a].Position, nodes[b].Position) <= reach;
        }

        int[] suppliers = Enumerable.Range(0, count).Select(a => Enumerable.Range(0, count).Where(b => CanLink(a, b))
            .OrderBy(b => nodes[b].Kind == Kind.Generator ? 0 : wasFed[b] ? 1 : 2).ThenBy(b => (nodes[a].Position - nodes[b].Position).sqrMagnitude).DefaultIfEmpty(-1).First()).ToArray();

        // A cable or a generator in the circle around a link takes it, if it links to both ends. The only link of a consumer stays
        bool HasNodeBetween(int a, int b)
        {
            float limit = (nodes[a].Position - nodes[b].Position).sqrMagnitude * (previousLinks.Contains((a, b)) ? 0.8f : 1f);
            if (nodes[a].Kind == Kind.Consumer || nodes[b].Kind == Kind.Consumer) return false;
            return Enumerable.Range(0, count).Any(c => nodes[c].Kind != Kind.Consumer && CanLink(a, c) && CanLink(b, c)
                && (nodes[a].Position - nodes[c].Position).sqrMagnitude + (nodes[b].Position - nodes[c].Position).sqrMagnitude < limit);
        }

        var inReach = new HashSet<(int, int)>();
        for (int a = 0; a < count; a++)
        {
            for (int b = a + 1; b < count; b++)
            {
                if (!CanLink(a, b)) continue;
                if (nodes[a].Kind == Kind.Consumer && suppliers[a] != b) continue;
                if (nodes[b].Kind == Kind.Consumer && suppliers[b] != a) continue;
                inReach.Add((a, b));
            }
        }
        var expected = new HashSet<(int, int)>(inReach.Where(link => !HasNodeBetween(link.Item1, link.Item2)));
        Assert.That(expected.Count, Is.GreaterThan(300));
        Assert.That(Links().Except(expected), Is.Empty, "links that should not exist");
        Assert.That(expected.Except(Links()), Is.Empty, "missing links");
        Assert.That(_topology.LinkCount, Is.EqualTo(expected.Count), "same link twice");

        // Spread the lowest index and the shortest distance along the links until nothing changes
        int[] group = Enumerable.Range(0, count).ToArray();
        long[] distance = nodes.Select(node => node.Kind == Kind.Generator ? 0L : EnergyTopology.NoSource).ToArray();
        for (bool changed = true; changed;)
        {
            changed = false;
            foreach ((int a, int b) in expected)
            {
                int lowest = Mathf.Min(group[a], group[b]);
                long shortest = System.Math.Min(distance[a], distance[b]) + 1;
                changed |= group[a] != group[b] || distance[a] > shortest || distance[b] > shortest;
                group[a] = group[b] = lowest;
                distance[a] = System.Math.Min(distance[a], shortest);
                distance[b] = System.Math.Min(distance[b], shortest);
            }
        }

        Assert.That(inReach.All(link => group[link.Item1] == group[link.Item2]), "a link that is not made must not cut a network");
        Assert.That(_topology.NetworkCount, Is.EqualTo(group.Distinct().Count()));
        Assert.That(Enumerable.Range(0, count).GroupBy(i => (group[i], nodes[i].Network)).Count(), Is.EqualTo(_topology.NetworkCount), "networks");
        Assert.That(nodes.Select(node => (long)node.DistanceToSource), Is.EqualTo(distance), "distances");
    }
}
