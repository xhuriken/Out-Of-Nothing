using UnityEngine;

/// <summary>
/// Builds a big map where everything flows to the black hole in the center.
/// Roads of bumpers go straight to the black hole. Factories stand on the roads, ring after ring, with one production line on each side.
/// Each line has its own generators and its own cables, so each line is a separate electric network.
/// </summary>
public class StressFactoryMap : StressScene
{
    // Places on the map are given by their road, their distance to the black hole, and their side: positive on the left of the road, negative on the right.
    private const int RoadCount = 16;
    private const int MaxRingCount = 6;

    // Roads: a thrown ball flies 7 units, so it always reaches the next bumper
    private const float HopLength = 4.5f;
    // Outside the attraction of the black hole, which would swallow the bumper
    private const float RoadEnd = 10f;

    // Factories
    private const float FirstRing = RoadEnd + 2f * HopLength;
    private const float RingPitch = 6f * HopLength;
    private const float LineSide = 3.6f;
    private const int ClickerCount = 3; // A red ball splits at its third click
    private const float ClickerPitch = 4f;
    private const float MaterialisatorGap = 4.4f;
    private const float ExitGap = 2.6f;

    // Electricity: a yellow ball reaches another one at 3.3 units
    private const float CableSide = 6f;
    private const float CablePitch = 3f;
    private const float GeneratorGap = 3f;

    [Header("Prefabs")]
    [SerializeField] private BallDataSO _cableBall;
    [SerializeField] private BallDataSO _redBall;
    [SerializeField] private BallDataSO _blueBall;
    [SerializeField] private MachineEntity _generator;
    [SerializeField] private MachineEntity _materialisator;
    [SerializeField] private MachineEntity _clicker;
    [SerializeField] private MachineEntity _oscillator;
    [SerializeField] private MachineEntity _bumper;

    [Header("Scene")]
    [SerializeField] private BlackHole _blackHole;

    [Header("Size")]
    [Tooltip("8 factories in the first ring, 16 in each of the others.")]
    [SerializeField, Range(1, MaxRingCount)] private int _ringCount = 3;

    private int _swallowedCount;

    private void OnEnable()
    {
        _blackHole.OnRadiusChanged += CountSwallowed;
    }

    private void OnDisable()
    {
        _blackHole.OnRadiusChanged -= CountSwallowed;
    }

    // The black hole reports its radius each time it swallows something
    private void CountSwallowed(float radius)
    {
        _swallowedCount++;
    }

    protected override void Build()
    {
        _swallowedCount = 0;
        float size = 2f * (FirstRing + _ringCount * RingPitch);
        GameZone.Instance.SetSize(size, size, GameZone.Instance.Thickness);

        for (int road = 0; road < RoadCount; road++)
        {
            // Close to the black hole there is only room for a factory on every other road
            int firstRing = road % 2;
            if (_ringCount <= firstRing) continue;

            BuildRoad(road, FirstRing + (_ringCount - 1) * RingPitch + HopLength);
            for (int ring = firstRing; ring < _ringCount; ring++)
            {
                // A blue ball flies straight for two seconds only: its factories stay close to the black hole
                bool isBlue = ring == 0 && road % 4 == 0;
                float front = FirstRing + ring * RingPitch;
                BuildLine(road, front, 1, isBlue);
                // One bumper further: the two lines work in step, their balls would hit each other where they join the road
                BuildLine(road, front + HopLength, -1, isBlue);
            }
        }
    }

    /// <summary>
    /// Builds the bumpers of a road, up to the last clicker of the farthest line: the new balls of a clicker land on the road.
    /// </summary>
    private void BuildRoad(int road, float length)
    {
        Vector2 forward = -GetDirection(road);
        for (float distance = RoadEnd; distance <= length + 0.1f; distance += HopLength)
        {
            SpawnBumper(GetPlace(road, distance, 0f), forward);
        }
    }

    /// <summary>
    /// Builds one side of a factory: red balls go through the workers, then join the road.
    /// </summary>
    /// <param name="front">Distance between the black hole and the last worker of the line.</param>
    /// <param name="side">1 on the left of the road, -1 on the right.</param>
    private void BuildLine(int road, float front, int side, bool isBlue)
    {
        float forwardAngle = GetAngle(-GetDirection(road));
        float line = side * LineSide;

        // The clicker drops the new ball under itself: its bottom faces the road
        float clickerAngle = side > 0 ? forwardAngle + 180f : forwardAngle;
        int workerCount = isBlue ? 1 : ClickerCount;
        for (int i = 0; i < workerCount; i++)
        {
            SpawnMachine(isBlue ? _oscillator : _clicker, GetPlace(road, front + i * ClickerPitch, line), clickerAngle);
        }

        float back = front + (workerCount - 1) * ClickerPitch + MaterialisatorGap;
        SpawnMachine(_materialisator, GetPlace(road, back, line), forwardAngle);

        // The way out is aimed at the next bumper of the road
        Vector2 exit = GetPlace(road, front - ExitGap, line);
        SpawnBumper(exit, GetPlace(road, front - HopLength, 0f) - exit);

        BuildPower(road, front, back + MaterialisatorGap, side);
    }

    /// <summary>
    /// Builds the two generators behind a line, and the cables that follow the line.
    /// </summary>
    private void BuildPower(int road, float front, float back, int side)
    {
        SpawnCable(road, back, side * (CableSide - CablePitch));
        for (float distance = back; distance > front; distance -= CablePitch)
        {
            SpawnCable(road, distance, side * CableSide);
        }

        float angle = GetAngle(GetDirection(road));
        SpawnMachine(_generator, GetPlace(road, back + GeneratorGap, side * (CableSide - CablePitch)), angle);
        SpawnMachine(_generator, GetPlace(road, back + GeneratorGap, side * CableSide), angle);
    }

    private void SpawnCable(int road, float distance, float side)
    {
        BallPoolManager.Instance.SpawnBall(_cableBall, GetPlace(road, distance, side));
    }

    // A bumper throws with its bottom
    private void SpawnBumper(Vector2 position, Vector2 throwDirection)
    {
        SpawnMachine(_bumper, position, GetAngle(throwDirection) + 90f);
    }

    private Vector2 GetPlace(int road, float distance, float side)
    {
        Vector2 direction = GetDirection(road);
        return (Vector2)_blackHole.transform.position + direction * distance + Vector2.Perpendicular(direction) * side;
    }

    // From the black hole to the start of the road
    private static Vector2 GetDirection(int road)
    {
        float angle = road * 2f * Mathf.PI / RoadCount;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private static float GetAngle(Vector2 direction) => Vector2.SignedAngle(Vector2.right, direction);

    protected override void DrawSettings()
    {
        _ringCount = Slider("Rings of factories", _ringCount, 1, MaxRingCount);
    }

    protected override string DescribeWorld()
    {
        int red = BallPoolManager.Instance.GetActiveBallCount(_redBall.id);
        int blue = BallPoolManager.Instance.GetActiveBallCount(_blueBall.id);
        return $"{base.DescribeWorld()}\n{red} red and {blue} blue balls\n{_swallowedCount} swallowed by the black hole";
    }
}
