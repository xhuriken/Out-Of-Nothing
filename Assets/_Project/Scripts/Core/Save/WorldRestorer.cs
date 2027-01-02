using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rebuilds the world described by a save, in place of what the scene holds.
/// </summary>
public class WorldRestorer
{
    private const string FirstBallId = "FirstBall";
    private const string BlackHoleEventName = "BlackHoleStart";

    // A yellow ball is full or empty. In the old saves a full one had an energy of 1, and it could be anywhere in between
    private const float FullBallEnergy = 0.5f;

    private readonly List<BallDataSO> _ballTypes;
    private readonly List<GameObject> _machinePrefabs;
    private readonly GameObject _blackHolePrefab;
    private readonly GameObject _shopPrefab;
    private readonly GameObject _firstBallPrefab;
    private Blueprint _blueprint;

    /// <summary>
    /// Creates a restorer that builds the world from the given ball types and prefabs.
    /// </summary>
    public WorldRestorer(List<BallDataSO> ballTypes, List<GameObject> machinePrefabs, GameObject blackHolePrefab, GameObject shopPrefab, GameObject firstBallPrefab)
    {
        _ballTypes = ballTypes;
        _machinePrefabs = machinePrefabs;
        _blackHolePrefab = blackHolePrefab;
        _shopPrefab = shopPrefab;
        _firstBallPrefab = firstBallPrefab;
    }

    /// <summary>
    /// Replaces the current world by the saved one.
    /// </summary>
    public void Restore(SaveData data)
    {
        if (GameInputManager.Instance != null) GameInputManager.Instance.ForgetPast();
        ClearBallsAndMachines();
        _blueprint = data.blueprint;
        Heritage.Restore(data);

        if (IncrementManager.Instance != null)
        {
            IncrementManager.Instance.SetPoints(data.points);
        }

        if (GameZone.Instance != null && data.zoneWidth > 0f && data.zoneHeight > 0f)
        {
            GameZone.Instance.SetSize(data.zoneWidth, data.zoneHeight, data.zoneThickness);
            GameZone.Instance.PushGrowth = data.zonePushGrowth > 0f ? data.zonePushGrowth : 1f;
        }

        if (MonologueManager.Instance != null)
        {
            MonologueManager.Instance.RestoreState(data.triggeredMonologueEvents, data.hasTriggered20PointsEvent);
        }

        // Before the balls: they must not count as new
        if (WishManager.Instance != null) WishManager.Instance.Restore(data);

        // After a heritage it is the same memory: the player did not leave
        if (NothingVoice.Instance != null && NothingVoice.Instance.Memory != data.voice) NothingVoice.Instance.Restore(data.voice);

        SunMachine.HasShownTitle = data.hasSeenTheSun;
        Quasar.HasShownTitle = data.hasSeenTheQuasar;
        Pulsar.HasShownTitle = data.hasSeenThePulsar;
        RestoreBlackHole(data);
        RestoreShop(data);

        foreach (BallSaveData ball in data.balls)
        {
            RestoreBall(ball);
        }

        foreach (MachineSaveData machine in data.machines)
        {
            RestoreMachine(machine);
        }
    }

    private static void ClearBallsAndMachines()
    {
        // They hold balls and machines
        if (Pulsar.Current != null) Object.DestroyImmediate(Pulsar.Current.gameObject);
        if (Quasar.Current != null) Object.DestroyImmediate(Quasar.Current.gameObject);

        // Machines first: one that is switched off sends the ball it holds back to the pool
        foreach (MachineEntity machine in Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            Remove(machine.gameObject);
        }

        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            ball.gameObject.SetActive(false);
            BallPoolManager.Instance.ReleaseBall(ball);
        }
    }

    private void RestoreBlackHole(SaveData data)
    {
        BlackHole blackHole = Object.FindAnyObjectByType<BlackHole>();

        // Nothing destroys the Black Hole once the story has called it. A save can still miss it:
        // it appears a moment after its event
        if (!data.blackHoleExists && !data.triggeredMonologueEvents.Contains(BlackHoleEventName))
        {
            if (blackHole != null)
            {
                Remove(blackHole.gameObject);
            }
            return;
        }

        if (blackHole == null)
        {
            blackHole = Object.Instantiate(_blackHolePrefab, data.blackHolePosition, Quaternion.identity).GetComponent<BlackHole>();
        }

        blackHole.transform.position = data.blackHolePosition;

        // It is there at once, even if the one of the scene was in its birth
        blackHole.FinishAppearing();

        // It only grows: an old save can hold a smaller radius, taken while it was appearing
        float radius = Mathf.Max(blackHole.StartRadius, data.blackHoleRadius);
        bool isOld = data.blackHoleStage == 0;
        if (isOld) radius = blackHole.ConvertOldRadius(radius);
        blackHole.GRadius = radius;
        blackHole.Room.Restore(isOld ? blackHole.Room.GetStage(radius) : data.blackHoleStage - 1);
    }

    private void RestoreShop(SaveData data)
    {
        Shop shop = Object.FindAnyObjectByType<Shop>();

        if (data.shopExists)
        {
            if (shop == null)
            {
                shop = Object.Instantiate(_shopPrefab, data.shopPosition, Quaternion.identity).GetComponentInChildren<Shop>();
            }

            shop.transform.position = data.shopPosition;
            return;
        }

        if (shop != null)
        {
            // The visuals of the shop are next to it, under the same parent
            Transform parent = shop.transform.parent;
            Remove(parent != null ? parent.gameObject : shop.gameObject);
        }

        // The Shop was on its way when the game was saved
        if (data.hasTriggered20PointsEvent && MonologueManager.Instance != null)
        {
            MonologueManager.Instance.RequestShopSpawn();
        }
    }

    private void RestoreBall(BallSaveData data)
    {
        BallDataSO type = FindBallType(data.ballDataId);
        if (type == null)
        {
            Debug.LogWarning($"[WorldRestorer] A ball of the save is lost: no ball type has the id '{data.ballDataId}'.");
            return;
        }

        // The First Ball is unique and does not come from the pool
        BallEntity ball = type.id == FirstBallId
            ? Object.Instantiate(_firstBallPrefab, data.position, Quaternion.identity).GetComponent<BallEntity>()
            : BallPoolManager.Instance.SpawnBall(type, data.position);
        Describe(ball, data);
    }

    /// <summary>
    /// Gives a new ball everything a save says about it, except its place.
    /// </summary>
    public static void Describe(BallEntity ball, BallSaveData data)
    {
        ball.CurrentClickCount = data.currentClickCount;
        if (data.isCut) ball.Cut.Cut(Vector2.down, isTorn: false);
        else if (data.isCracked) ball.ShowCrack(Vector2.down);
        ball.Rb.linearVelocity = data.velocity;

        if (ball.Behavior is YellowBallBehavior battery)
        {
            battery.CurrentEnergy = data.currentEnergy > FullBallEnergy ? battery.MaxStorage : 0f;
        }

        if (ball.Behavior is GreenBallBehavior green && data.circleTurn != 0f)
        {
            green.RestoreCircle(data.circleCenter, data.circleTurn);
        }

        if (ball.Behavior is OrangeBallBehavior orange) orange.BonusPoints = data.bonusPoints;
        if (ball.Behavior is BlackBallBehavior black) black.EatenPoints = data.bonusPoints;
        if (ball.Behavior is BallShitBehavior shit) shit.Level = data.bonusPoints;
    }

    private void RestoreMachine(MachineSaveData data)
    {
        GameObject prefab = _machinePrefabs.Find(machinePrefab => machinePrefab != null && machinePrefab.name == data.prefabName);
        if (prefab == null)
        {
            Debug.LogWarning($"[WorldRestorer] A machine of the save is lost: the SaveManager has no prefab named '{data.prefabName}'.");
            return;
        }

        MachineEntity machine = BuildMachine(prefab, data, FindBallType);
        if (machine is BlueprintMachine plan) plan.Drawing = _blueprint;
    }

    /// <summary>
    /// Creates a machine as it is described.
    /// </summary>
    /// <param name="findBall">Gives the type of a ball from its id, or null.</param>
    public static MachineEntity BuildMachine(GameObject prefab, MachineSaveData data, System.Func<string, BallDataSO> findBall)
    {
        GameObject machine = Object.Instantiate(prefab, data.position, Quaternion.Euler(0f, 0f, data.rotationZ));
        MachineEntity entity = machine.GetComponent<MachineEntity>();

        // Before the energy: a fire ball makes the storage larger
        if (entity is TimedMachine player)
        {
            player.PearlBeat = data.pearlBeat;
            player.TimerBeat = data.timerBeat;
            player.TimerMeasures = data.timerMeasures;
            player.TimerStep = data.timerStep;
            player.FireBeat = data.fireBeat;
            player.IsModuleCut = data.isModuleCut;
        }
        if (entity is BeatMachine striker) striker.StrikeAge = data.strikeAge;

        // The storages were larger in the old saves
        entity.CurrentEnergy = Mathf.Min(data.currentEnergy, entity.MaxStorage);

        // They also held parts of a spark: too much for one more spark, too little to strike, the machine would wait forever
        if (entity is GridMachine) entity.CurrentEnergy = Mathf.Floor(entity.CurrentEnergy / EnergyNetwork.SparkEnergy) * EnergyNetwork.SparkEnergy;

        if (machine.TryGetComponent(out PressMachine press))
        {
            press.StoredBalls = data.storedBalls;
            press.IsSpoiled = data.isSpoiled;
        }
        if (machine.TryGetComponent(out AcceleratorMachine accelerator)) accelerator.MotorUses = data.motorUses;
        if (machine.TryGetComponent(out PinballCore pinball)) pinball.SocketTurn = data.socketTurn;

        entity.IsOn = !data.isOff;
        if (entity is BumperMachine bumper)
        {
            bumper.Filter = findBall(data.filterBallId);
            bumper.IsFilterCut = data.isFilterCut;
        }

        BallDataSO testBall = findBall(data.testBallId);
        if (testBall != null && machine.TryGetComponent(out RedMaterialisatorMachine spawner)) spawner.SetTestBall(testBall);
        if (testBall != null && machine.TryGetComponent(out LaserMachine laser)) laser.Fill(testBall, data.storedBalls);
        if (machine.TryGetComponent(out SunMachine sun))
        {
            sun.IsLit = data.isLit;
            sun.PowerOffset = data.powerOffset;
        }
        return entity;
    }

    private BallDataSO FindBallType(string id) => _ballTypes.Find(ballType => ballType != null && ballType.id == id);

    // Destroy waits for the end of the frame: switched off, the object leaves the game at once
    private static void Remove(GameObject target)
    {
        target.SetActive(false);
        Object.Destroy(target);
    }
}
