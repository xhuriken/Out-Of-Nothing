using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// What the links write in the mesh of the arcs: the shader finds the sparks and the color of a link from there.
/// </summary>
public class ElectricLinksTests : BallPlayModeTests
{
    private sealed class FakeNode : IEnergyNode
    {
        public Vector2 Position { get; set; }
        public float ConnectionRadius => 3f;
        public float PhysicalRadius => 0.5f;
        public EnergyNetwork CurrentNetwork { get; set; }
        public SparkPort Port { get; } = new SparkPort();
        public float MaxStorage => 4f;
        public float CurrentEnergy { get; set; }
        public bool IsBeingDragged => false;

        public EnergyTopology.Node Node => new EnergyTopology.Node { Position = Position, LinkRadius = ConnectionRadius, BodyRadius = PhysicalRadius };
    }

    private ElectricArcs _arcs;
    private ElectricLinks _links;
    private FakeNode _left;
    private FakeNode _right;

    private static double Now => PowerTickManager.Instance.BeatTime;

    [UnityTest]
    public IEnumerator Sparks_RunBothWays_AndTheClockFollowsTheTempo()
    {
        CreateLinks();
        yield return null;

        // Before the first drawing of the link, and against the way it is drawn
        double start = Now;
        _links.Pulse(_right, _left, start, 0.5f);
        Draw();
        Assert.That(_arcs.GetComponent<MeshFilter>().sharedMesh.GetVertexBufferStride(0), Is.EqualTo(52), "same size as ArcVertex");
        Assert.That(Read(2).x, Is.EqualTo(0f).Within(0.001f));
        Assert.That(Read(2).y, Is.EqualTo(-0.5f));
        Assert.That(Read(3).x, Is.EqualTo(ElectricArcs.LongAgo), "gray until the spark goes by");

        // The spark moves without a new drawing
        for (int i = 0; i < 10; i++) yield return null;
        var properties = new MaterialPropertyBlock();
        _arcs.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
        Assert.That(Now, Is.GreaterThan(start));
        Assert.That(properties.GetFloat("_ArcClock"), Is.EqualTo((float)(Now - start)).Within(0.05f));

        // The strike has its own light: it must be over
        for (int i = 0; i < 10; i++)
        {
            Draw();
            yield return null;
        }

        // Less than a tick later it is the same light. Then the sparks move one place down
        _links.Pulse(_right, _left, start + 0.1, 0.5f);
        _links.Pulse(_left, _right, start + 0.25, 0.5f);
        _links.Pulse(_right, _left, start + 0.5, 0.25f);
        Draw();
        Assert.That(Read(2).y, Is.EqualTo(-0.25f));
        Assert.That(Read(2).w, Is.EqualTo(0.5f));
        Assert.That(Read(2).x - Read(2).z, Is.EqualTo(0.25f).Within(0.001f));
        Assert.That(Read(3).y, Is.EqualTo(-0.5f));
    }

    [UnityTest]
    public IEnumerator Preview_IsGrayWithoutEnergy_AndBreaksWhenItIsLost()
    {
        CreateLinks();
        yield return null;

        for (int i = 0; i < 10; i++)
        {
            DrawPreview(true);
            yield return null;
        }
        Assert.That(_links.IsAnimating, Is.False);
        Assert.That(Read(3).x, Is.EqualTo(0f));

        DrawPreview(false);
        Assert.That(Read(3).x, Is.EqualTo(-ElectricArcs.GrayBeats).Within(0.001f), "it fades from here");

        yield return null;
        _links.Begin();
        _links.End();
        Assert.That(_arcs.Count, Is.EqualTo(2), "two halves");
        for (int i = 0; i < 15; i++)
        {
            yield return null;
            _links.Begin();
            _links.End();
        }
        Assert.That(_arcs.Count, Is.EqualTo(0));
    }

    private void CreateLinks()
    {
        Create("Managers/Energy&Tick");
        _arcs = Create("ElectricArcs").GetComponent<ElectricArcs>();
        _links = new ElectricLinks(_arcs);
        _left = new FakeNode { Position = Vector2.left };
        _right = new FakeNode { Position = Vector2.right };
    }

    private void Draw()
    {
        _links.Begin();
        _links.Add(_left, _left.Node, _right, _right.Node, 1);
        _links.End();
    }

    private void DrawPreview(bool isPowered)
    {
        _links.Begin();
        _links.AddPreview(_left, _left.Node, _right, _right.Node, isPowered, 1);
        _links.End();
    }

    /// <summary>
    /// Reads what the shader gets for the first point of the first arc.
    /// </summary>
    private Vector4 Read(int channel)
    {
        var values = new List<Vector4>();
        _arcs.GetComponent<MeshFilter>().sharedMesh.GetUVs(channel, values);
        return values[0];
    }
}
