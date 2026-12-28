using System;
using UnityEngine;

/// <summary>
/// The yellow ball: a battery and a cable. It takes energy, keeps it and gives it back to its network.
/// Its color shows how full it is. The EnergyManager reads its position, so it keeps its links while it moves.
/// </summary>
[Serializable]
public class YellowBallBehavior : BallBehavior, IEnergyStorage
{
    [SerializeField] private float _maxStorage = 1f;
    [SerializeField] private float _inputTransferSpeed = 5f;
    [SerializeField] private float _outputTransferSpeed = 5f;

    [Header("Visual Settings")]
    [SerializeField] private Color _colorFull = new Color(1f, 0.92f, 0.016f, 1f);
    [SerializeField] private Color _colorEmpty = Color.gray;

    [Header("Live Data")]
    [SerializeField] private float _currentEnergy;

    private BallEntity _me;
    private float _shownEnergy;

    public Vector2 Position => transform.position;
    public float ConnectionRadius => 3f;
    public float PhysicalRadius => _me != null ? _me.Renderer.Radius : 0.5f;
    public bool IsBeingDragged => _me != null && _me.IsBeingDragged;
    public bool IsDemanding => true;

    public float MaxStorage => _maxStorage;
    public float CurrentEnergy { get => _currentEnergy; set => _currentEnergy = value; }
    public float LastTransfer { get; set; }
    public EnergyNetwork CurrentNetwork { get; set; }

    public float InputTransferSpeed => _inputTransferSpeed;
    public float OutputTransferSpeed => _outputTransferSpeed;
    public float ConsumptionPerAction => 0f; // Batteries do not consume energy for actions
    public float ProductionPerTick => 0f; // Batteries do not produce energy

    /// <summary>
    /// Fills the battery. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _me = ball;
        _currentEnergy = _maxStorage;
        _shownEnergy = _maxStorage;
    }

    /// <summary>
    /// Enters the energy grid.
    /// </summary>
    public override void OnEnableBehavior(BallEntity ball)
    {
        EnergyManager.Instance?.RegisterNode(this);
    }

    /// <summary>
    /// Leaves the energy grid.
    /// </summary>
    public override void OnDisableBehavior(BallEntity ball)
    {
        EnergyManager.Instance?.UnregisterNode(this);
    }

    private void Update()
    {
        // A ball that never gave nor received energy keeps the color of its data
        float energy = PowerTickManager.Smooth(_currentEnergy, LastTransfer);
        if (energy == _shownEnergy) return;

        // Smooth transition from empty (gray) to full (yellow)
        _shownEnergy = energy;
        _me.Renderer.Color = Color.Lerp(_colorEmpty, _colorFull, energy / _maxStorage);
    }

    public override void OnDrawGizmosBehavior(BallEntity ball)
    {
        // The behavior knows its own color and radius
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 1f);
        Gizmos.DrawWireSphere(ball.transform.position, ConnectionRadius);
    }
}
