using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fills the stress test scene with yellow balls, generators, machines and moving balls.
/// The panel drawn in Play mode changes the amounts and shows the frame time and how many machines are powered.
/// The layout uses a fixed seed: the same amounts always give the same world, so two runs can be compared.
/// </summary>
public class StressTestSpawner : StressScene
{
    [Header("Prefabs")]
    [SerializeField] private BallDataSO _cableBall;
    [SerializeField] private BallDataSO _movingBall;
    [SerializeField] private MachineEntity _generator;
    [Tooltip("Placed one after the other until Machine Count is reached.")]
    [SerializeField] private MachineEntity[] _machines;

    [Header("Amounts")]
    [SerializeField, Range(0, 1000)] private int _cableBallCount = 200;
    [SerializeField, Range(0, 200)] private int _generatorCount = 20;
    [SerializeField, Range(0, 200)] private int _machineCount = 20;
    [SerializeField, Range(0, 2000)] private int _movingBallCount = 50;

    [Header("Layout")]
    [Tooltip("Distance between two places of the grid. Above 3.5 a yellow ball no longer reaches its neighbour.")]
    [SerializeField] private float _spacing = 3f;
    [SerializeField] private float _movingBallSpeed = 6f;
    [SerializeField] private int _seed = 1;

    protected override void Build()
    {
        int total = _cableBallCount + _generatorCount + _machineCount;
        // One place per object of the grid, and one per moving ball, so that nothing starts on top of something else
        int side = Mathf.Max(4, Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(total, _movingBallCount))));
        float size = (side + 1) * _spacing;
        GameZone.Instance.SetSize(size, size, GameZone.Instance.Thickness);

        var random = new System.Random(_seed);
        List<Vector2> places = ShuffledGrid(side, random);

        int place = 0;
        for (int i = 0; i < _generatorCount; i++) SpawnMachine(_generator, places[place++]);
        for (int i = 0; i < _machineCount; i++) SpawnMachine(_machines[i % _machines.Length], places[place++]);
        for (int i = 0; i < _cableBallCount; i++) BallPoolManager.Instance.SpawnBall(_cableBall, places[place++]);

        for (int i = 0; i < _movingBallCount; i++)
        {
            // Half a step away from the grid, between the fixed objects
            Vector2 position = places[i] + Vector2.one * (_spacing * 0.5f);
            float angle = (float)random.NextDouble() * 2f * Mathf.PI;
            BallEntity ball = BallPoolManager.Instance.SpawnBall(_movingBall, position);
            ball.Rb.linearVelocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _movingBallSpeed;
        }
    }

    private List<Vector2> ShuffledGrid(int side, System.Random random)
    {
        var places = new List<Vector2>(side * side);
        float start = -(side - 1) * _spacing * 0.5f;
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++) places.Add(new Vector2(start + x * _spacing, start + y * _spacing));
        }

        for (int i = places.Count - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (places[i], places[other]) = (places[other], places[i]);
        }
        return places;
    }

    protected override void DrawSettings()
    {
        _cableBallCount = Slider("Yellow balls", _cableBallCount, 0, 1000);
        _generatorCount = Slider("Generators", _generatorCount, 0, 200);
        _machineCount = Slider("Machines", _machineCount, 0, 200);
        _movingBallCount = Slider("Moving balls", _movingBallCount, 0, 2000);
    }
}
