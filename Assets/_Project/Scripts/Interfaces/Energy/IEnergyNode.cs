using UnityEngine;

/// <summary>
/// Base contract for any object part of the energy grid.
/// </summary>
public interface IEnergyNode
{
    /// <summary>Where the node is now.</summary>
    Vector2 Position { get; }

    /// <summary>How far the node can reach the body of another one.</summary>
    float ConnectionRadius { get; }

    /// <summary>Size of the node itself.</summary>
    float PhysicalRadius { get; }

    /// <summary>
    /// Gets the point of the body that is the nearest to a place: the lightning lands there. By default the body is round.
    /// </summary>
    Vector2 GetEdge(Vector2 place) => Position + (place - Position).normalized * PhysicalRadius;

    /// <summary>Network of the node since the last tick, or null.</summary>
    EnergyNetwork CurrentNetwork { get; set; }

    /// <summary>Largest amount of energy the node can hold.</summary>
    float MaxStorage { get; }

    /// <summary>Energy the node holds. It only changes on a tick.</summary>
    float CurrentEnergy { get; set; }

    /// <summary>Energy received (positive) or given (negative) on the last tick.</summary>
    float LastTransfer { get; set; }

    /// <summary>True while the player holds the node.</summary>
    bool IsBeingDragged { get; }

    /// <summary>False if the node never asks for energy.</summary>
    bool IsDemanding { get; }
}
