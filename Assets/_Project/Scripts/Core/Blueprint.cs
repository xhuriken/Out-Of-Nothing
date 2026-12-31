using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The drawing of a part of a factory: its machines with their modules, and the yellow balls that link them. The places are from its middle.
/// A machine is written in it like in a save.
/// </summary>
[Serializable]
public class Blueprint
{
    /// <summary>
    /// A drawing cannot hold more machines.
    /// </summary>
    public const int MaxMachines = 8;

    // The balls of the copy would give half of its price in the black hole: a copy costs more than a machine made by hand
    private const int PriceFactor = 2;

    public List<MachineSaveData> machines = new List<MachineSaveData>();

    /// <summary>
    /// Room each machine takes, from its own center.
    /// </summary>
    public List<Rect> shapes = new List<Rect>();

    public List<Vector2> cables = new List<Vector2>();

    /// <summary>
    /// Points of the balls on the machines: green, blue, and the ones of the bumpers.
    /// </summary>
    public int modulePoints;

    public bool IsEmpty => machines.Count == 0;

    /// <summary>
    /// Draws the things that can be copied. The other ones are left out.
    /// </summary>
    /// <returns>An empty drawing if there is no machine to copy, or too many of them.</returns>
    public static Blueprint Draw(IEnumerable<IDraggable> things)
    {
        Blueprint drawing = new Blueprint();
        foreach (IDraggable thing in things)
        {
            if (thing is BallEntity { IsProcessing: false } ball && ball.Behavior is YellowBallBehavior)
            {
                drawing.cables.Add(ball.transform.position);
                continue;
            }
            if (!(thing is MachineEntity machine) || !CanCopy(machine)) continue;

            drawing.machines.Add(Describe(machine));
            drawing.shapes.Add(ObjectShape.Find(machine.transform, out _));
            drawing.modulePoints += machine is BeatMachine beat ? beat.GetPoints(BeatModule.Pearl) + beat.GetPoints(BeatModule.Timer) : machine.ModulePoints;
        }
        if (drawing.IsEmpty || drawing.machines.Count > MaxMachines) return new Blueprint();

        drawing.Center();
        return drawing;
    }

    /// <summary>
    /// The unique machines and the ones that no recipe makes, like the Sun, stay alone.
    /// </summary>
    private static bool CanCopy(MachineEntity machine)
    {
        return !machine.IsUnique && !machine.IsAttracted && CraftingManager.FindRecipe(WorldCapture.GetPrefabName(machine.name)) != null;
    }

    /// <summary>
    /// Describes a machine without what it holds. A fire ball only comes from the Sun: nobody can buy a copy of it.
    /// </summary>
    private static MachineSaveData Describe(MachineEntity machine)
    {
        MachineSaveData data = WorldCapture.CaptureMachine(machine);
        data.currentEnergy = 0f;
        data.storedBalls = 0;
        data.isSpoiled = false;
        data.fireBeat = 0;
        if (machine is LaserMachine) data.testBallId = string.Empty;
        return data;
    }

    private void Center()
    {
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        for (int i = 0; i < machines.Count; i++)
        {
            float reach = GetReach(shapes[i]);
            min = Vector2.Min(min, machines[i].position - Vector2.one * reach);
            max = Vector2.Max(max, machines[i].position + Vector2.one * reach);
        }
        foreach (Vector2 cable in cables)
        {
            min = Vector2.Min(min, cable);
            max = Vector2.Max(max, cable);
        }

        Vector2 center = (min + max) * 0.5f;
        foreach (MachineSaveData machine in machines) machine.position -= center;
        for (int i = 0; i < cables.Count; i++) cables[i] -= center;
    }

    /// <summary>
    /// Finds how far a machine goes from its center, whatever its angle.
    /// </summary>
    public static float GetReach(Rect shape) => shape.center.magnitude + shape.size.magnitude * 0.5f;

    /// <summary>
    /// Half of the size of the drawing.
    /// </summary>
    public Vector2 GetExtents()
    {
        Vector2 extents = Vector2.zero;
        for (int i = 0; i < machines.Count; i++) Add(machines[i].position, GetReach(shapes[i]));
        foreach (Vector2 cable in cables) Add(cable, 0f);
        return extents;

        void Add(Vector2 place, float reach) => extents = Vector2.Max(extents, new Vector2(Mathf.Abs(place.x) + reach, Mathf.Abs(place.y) + reach));
    }

    /// <summary>
    /// Price of one copy, in points: twice what all its balls would give.
    /// </summary>
    /// <param name="cable">The ball that links the machines.</param>
    public int GetPrice(BallDataSO cable)
    {
        int points = modulePoints + cables.Count * cable.pointValue;
        foreach (MachineSaveData machine in machines)
        {
            CraftRecipeSO recipe = CraftingManager.FindRecipe(machine.prefabName);
            if (recipe == null) continue;

            points += recipe.Points;
        }
        return points * PriceFactor;
    }
}
