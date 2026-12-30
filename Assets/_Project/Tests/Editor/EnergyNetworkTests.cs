using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Checks how one network shares its energy on a tick.
/// </summary>
public class EnergyNetworkTests
{
    /// <summary>A node without any scene object.</summary>
    private abstract class FakeNode : IEnergyNode
    {
        public Vector2 Position => Vector2.zero;
        public float ConnectionRadius => 3f;
        public float PhysicalRadius => 1f;
        public EnergyNetwork CurrentNetwork { get; set; }
        public float MaxStorage { get; set; }
        public float CurrentEnergy { get; set; }
        public float LastTransfer { get; set; }
        public bool IsBeingDragged => false;
        public bool IsDemanding => true;
        public float ProductionPerTick => 0f;
        public float ConsumptionPerAction => MaxStorage;
        public float OutputTransferSpeed => 5f;
        public float InputTransferSpeed { get; set; }
    }

    private class FakeGenerator : FakeNode, IEnergyProducer { }

    private class FakeMachine : FakeNode, IEnergyConsumer { }

    private class FakeCable : FakeNode, IEnergyStorage { }

    [Test]
    public void EnergyIsNeitherCreatedNorLost()
    {
        var random = new System.Random(5);
        FakeNode[] generators = Enumerable.Range(0, 4).Select(_ => Generator(0f)).ToArray();
        FakeNode[] machines = Enumerable.Range(0, 15).Select(i => Machine(0f, i % 3 == 0 ? 1f : 0.5f)).ToArray();
        FakeNode[] nodes = generators.Concat(Enumerable.Range(0, 30).Select(_ => Cable(1f))).Concat(machines).ToArray();
        EnergyNetwork network = Network(nodes);

        double expected = nodes.Sum(node => (double)node.CurrentEnergy);
        for (int tick = 0; tick < 2000; tick++)
        {
            // Production changes over time, so the network goes from too much energy to not enough
            foreach (FakeNode generator in generators)
            {
                float produced = Mathf.Min((float)random.NextDouble() * (tick / 200 % 2 + 1) * 2f, generator.MaxStorage - generator.CurrentEnergy);
                generator.CurrentEnergy += produced;
                expected += produced;
            }
            foreach (FakeNode machine in machines.Where(machine => machine.CurrentEnergy >= machine.MaxStorage - 0.0001f))
            {
                expected -= machine.CurrentEnergy;
                machine.CurrentEnergy = 0f;
            }

            network.Distribute();

            Assert.That(nodes.Sum(node => (double)node.LastTransfer), Is.EqualTo(0d).Within(0.0001d), $"tick {tick}");
            Assert.That(nodes.All(node => node.CurrentEnergy >= 0f && node.CurrentEnergy <= node.MaxStorage), Is.True, $"tick {tick}");
        }
        Assert.That(nodes.Sum(node => (double)node.CurrentEnergy), Is.EqualTo(expected).Within(0.01d));
    }

    [Test]
    public void CablesFillFromTheNearestAndEmptyFromTheFarthest()
    {
        FakeNode generator = Generator(1.5f);
        FakeNode near = Cable(0f);
        FakeNode far = Cable(0f);
        EnergyNetwork network = Network(generator, near, far);

        network.Distribute();
        Assert.That(new[] { generator.CurrentEnergy, near.CurrentEnergy, far.CurrentEnergy }, Is.EqualTo(new[] { 0f, 1f, 0.5f }));

        FakeNode machine = Machine(0f, 0.75f);
        network.AddNode(machine);
        network.Distribute();
        Assert.That(new[] { near.CurrentEnergy, far.CurrentEnergy, machine.CurrentEnergy }, Is.EqualTo(new[] { 0.75f, 0f, 0.75f }));
    }

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void MachinesShareWhatIsMissing(int machineCount)
    {
        FakeNode[] machines = Enumerable.Range(0, machineCount).Select(_ => Machine(0f, 0.5f)).ToArray();
        EnergyNetwork network = Network(machines.Prepend(Generator(1f)).ToArray());

        network.Distribute();
        Assert.That(machines.Select(machine => machine.CurrentEnergy), Is.All.EqualTo(1f / machineCount).Within(0.0001f));
    }

    /// <summary>
    /// A line of empty cables used to feed its machine one tick out of two: its gauge flickered.
    /// </summary>
    [Test]
    public void EmptyCables_FeedTheirMachineOnEveryTick()
    {
        FakeNode generator = Generator(0f);
        FakeNode machine = Machine(0f, 1f);
        EnergyNetwork network = Network(generator, Cable(0f), Cable(0f), machine);
        for (int tick = 0; tick < 8; tick++)
        {
            generator.CurrentEnergy = 0.5f;
            network.Distribute();
            Assert.That(machine.LastTransfer, Is.EqualTo(0.5f).Within(0.0001f), $"tick {tick}");
        }
    }

    [Test]
    public void ArcsAreLitOnlyWhenAMachineIsServed()
    {
        FakeNode generator = Generator(5f);
        EnergyNetwork network = Network(generator, Cable(1f));
        network.Distribute();
        Assert.That(network.IsActive, Is.False, "no machine");

        FakeNode machine = Machine(0f, 0.5f);
        network.AddNode(machine);
        network.Distribute();
        Assert.That(network.IsActive, Is.True, "machine filling up");

        machine.CurrentEnergy = machine.MaxStorage;
        network.Distribute();
        Assert.That(network.IsActive, Is.True, "machine full");

        network = Network(Cable(0f), Machine(0f, 0.5f));
        network.Distribute();
        Assert.That(network.IsActive, Is.False, "no energy");
    }

    private static FakeNode Generator(float energy) => new FakeGenerator { MaxStorage = 20f, CurrentEnergy = energy };

    private static FakeNode Cable(float energy) => new FakeCable { MaxStorage = 1f, CurrentEnergy = energy, InputTransferSpeed = 5f };

    private static FakeNode Machine(float energy, float inputSpeed) => new FakeMachine { MaxStorage = 10f, CurrentEnergy = energy, InputTransferSpeed = inputSpeed };

    private static EnergyNetwork Network(params FakeNode[] nodes)
    {
        var network = new EnergyNetwork();
        foreach (FakeNode node in nodes) network.AddNode(node);
        return network;
    }
}
