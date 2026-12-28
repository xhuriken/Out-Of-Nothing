using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents a group of connected energy nodes.
/// Handles synchronized energy distribution between producers and consumers using proportional load balancing.
/// </summary>
public class EnergyNetwork
{
    /// <summary>
    /// Smaller amounts of energy are rounding errors, not a real flow.
    /// </summary>
    public const float Tolerance = 0.0001f;

    private readonly List<IEnergyProducer> _generators = new List<IEnergyProducer>();
    private readonly List<IEnergyStorage> _cables = new List<IEnergyStorage>();
    private readonly List<IEnergyConsumer> _machines = new List<IEnergyConsumer>();

    /// <summary>
    /// Speed of the machines of this network: 1 when they get all they ask for, less when energy is missing.
    /// </summary>
    public float Efficiency { get; private set; } = 1f;

    /// <summary>
    /// True when energy flows to a machine or keeps one full. The arcs are lit.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// True if the network had at least one generator or a cable with energy on the last tick.
    /// </summary>
    public bool HasProducers { get; private set; }

    /// <summary>
    /// Adds a node to the network. Cables must come in order, from the nearest to a generator to the farthest.
    /// </summary>
    public void AddNode(IEnergyNode node)
    {
        node.CurrentNetwork = this;
        if (node is IEnergyStorage cable) _cables.Add(cable);
        else if (node is IEnergyProducer generator) _generators.Add(generator);
        else if (node is IEnergyConsumer machine) _machines.Add(machine);
    }

    /// <summary>
    /// Removes all the nodes, so that the network can be filled again.
    /// </summary>
    public void Clear()
    {
        _generators.Clear();
        _cables.Clear();
        _machines.Clear();
    }

    /// <summary>
    /// Moves the energy of one tick. What leaves generators and cables is what enters cables and machines.
    /// Executed synchronously by the EnergyManager when a PowerTick occurs.
    /// </summary>
    public void Distribute()
    {
        HasProducers = _generators.Count > 0 || HasChargedCable();

        // 1. What generators can give and what machines ask for
        float supply = 0f;
        foreach (IEnergyProducer generator in _generators) supply += GetOffer(generator);

        float demand = 0f;
        foreach (IEnergyConsumer machine in _machines) demand += GetDemand(machine);

        // 2. Phase A: Fill Cables from Source (Near -> Far)
        float source = supply;
        foreach (IEnergyStorage cable in _cables)
        {
            float pull = Mathf.Min(GetDemand(cable), source);
            cable.LastTransfer = pull;
            source -= pull;
        }

        // 3. Phase B: Supply Machines from remaining Source
        float sourceToMachines = Mathf.Min(demand, source);
        source -= sourceToMachines;
        float missing = demand - sourceToMachines;

        // 4. Phase C: Draw from Cables for Machines (Far -> Near)
        for (int i = _cables.Count - 1; i >= 0 && missing > 0f; i--)
        {
            float take = Mathf.Min(GetOffer(_cables[i]), missing);
            _cables[i].LastTransfer -= take;
            missing -= take;
        }

        // 5. Share between machines, then between generators (Pro-rata)
        float machineShare = demand > 0f ? (demand - missing) / demand : 0f;
        foreach (IEnergyConsumer machine in _machines) machine.LastTransfer = GetDemand(machine) * machineShare;

        float generatorShare = supply > 0f ? (supply - source) / supply : 0f;
        foreach (IEnergyProducer generator in _generators) generator.LastTransfer = -GetOffer(generator) * generatorShare;

        Efficiency = missing > Tolerance ? GetEfficiency(machineShare) : 1f;
        IsActive = HasProducers && IsServingMachine();
        LogDeficit(demand, missing);

        // 6. Offers and demands are settled, the energy can move
        foreach (IEnergyProducer generator in _generators) ApplyTransfer(generator);
        foreach (IEnergyStorage cable in _cables) ApplyTransfer(cable);
        foreach (IEnergyConsumer machine in _machines) ApplyTransfer(machine);
    }

    private static float GetOffer(IEnergyProducer producer)
    {
        return Mathf.Min(producer.OutputTransferSpeed, producer.CurrentEnergy);
    }

    private static float GetDemand(IEnergyConsumer consumer)
    {
        return Mathf.Clamp(consumer.MaxStorage - consumer.CurrentEnergy, 0f, consumer.InputTransferSpeed);
    }

    private static void ApplyTransfer(IEnergyNode node)
    {
        if (node.LastTransfer == 0f) return;
        node.CurrentEnergy = Mathf.Clamp(node.CurrentEnergy + node.LastTransfer, 0f, node.MaxStorage);
    }

    private bool HasChargedCable()
    {
        foreach (IEnergyStorage cable in _cables)
        {
            if (cable.CurrentEnergy > 0.001f) return true;
        }
        return false;
    }

    private bool IsServingMachine()
    {
        foreach (IEnergyConsumer machine in _machines)
        {
            if (!machine.IsDemanding) continue;
            if (machine.LastTransfer > Tolerance || machine.CurrentEnergy >= machine.MaxStorage - 0.001f) return true;
        }
        return false;
    }

    /// <summary>
    /// Custom Curve matching user's exact specifications:
    /// - S = 1.0 -> E = 1.0 (Full speed)
    /// - S = 0.666 (3 machines) -> E = 0.5 (50% speed)
    /// - S = 0.5 (4 machines) -> E = 0.05 (5% speed / extremely slow)
    /// - S less than 0.5 -> decays exponentially, down to 0.01
    /// </summary>
    private static float GetEfficiency(float satisfactionRatio)
    {
        if (satisfactionRatio >= 0.666f)
        {
            return Mathf.Lerp(0.5f, 1f, (satisfactionRatio - 0.666f) / (1f - 0.666f));
        }
        if (satisfactionRatio >= 0.5f)
        {
            return Mathf.Lerp(0.05f, 0.5f, (satisfactionRatio - 0.5f) / (0.666f - 0.5f));
        }

        float ratioOfHalf = satisfactionRatio / 0.5f;
        return Mathf.Max(0.01f, 0.05f * ratioOfHalf * ratioOfHalf * ratioOfHalf);
    }

    private void LogDeficit(float demand, float missing)
    {
        if (missing <= Tolerance || !EnergyManager.LogsEnabled || PowerTickManager.Instance.CurrentTickCount % 10 != 0) return;
        Debug.Log($"[EnergyNetwork Deficit] Efficiency: {Efficiency:F2} | Supply: {demand - missing:F2} / {demand:F2} | Machines: {_machines.Count}");
    }
}
