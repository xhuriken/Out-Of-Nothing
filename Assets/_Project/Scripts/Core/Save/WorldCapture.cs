using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reads the running scene into the data of a save.
/// </summary>
public static class WorldCapture
{
    // A ball held by a machine is saved as if it was arriving there: the machine catches it again after the load,
    // and sends it out on the same side as before
    private const float HeldBallSpeed = 1f;

    /// <summary>
    /// Describes the current world. Objects that are switched off are not part of it:
    /// the scenes keep an inactive copy of most prefabs.
    /// </summary>
    public static SaveData Capture()
    {
        SaveData data = new SaveData();

        if (IncrementManager.Instance != null)
        {
            data.points = IncrementManager.Instance.Points;
        }

        if (GameZone.Instance != null)
        {
            Vector3 zoneSize = GameZone.Instance.TargetSize;
            data.zoneWidth = zoneSize.x;
            data.zonePushGrowth = GameZone.Instance.PushGrowth;
            data.zoneHeight = zoneSize.y;
            data.zoneThickness = zoneSize.z;
        }

        if (MonologueManager.Instance != null)
        {
            data.hasTriggered20PointsEvent = MonologueManager.Instance.HasTriggered20PointsEvent;
            data.triggeredMonologueEvents = MonologueManager.Instance.GetTriggeredEventNames();
        }

        if (WishManager.Instance != null) WishManager.Instance.Capture(data);
        if (NothingVoice.Instance != null) data.voice = NothingVoice.Instance.Capture();

        BlackHole blackHole = Object.FindAnyObjectByType<BlackHole>();
        if (blackHole != null)
        {
            data.blackHoleExists = true;
            data.blackHolePosition = blackHole.transform.position;
            data.blackHoleRadius = blackHole.GRadius;
            data.blackHoleStage = blackHole.Room.Stage + 1;
        }

        Shop shop = Object.FindAnyObjectByType<Shop>();
        if (shop != null)
        {
            data.shopExists = true;
            data.shopPosition = BlackHolePush.GetPlace(shop.transform);
        }

        data.hasSeenTheSun = SunMachine.HasShownTitle;
        data.hasSeenTheQuasar = Quasar.HasShownTitle;
        data.hasSeenThePulsar = Pulsar.HasShownTitle;
        CaptureBalls(data.balls);
        CaptureMachines(data.machines);

        BlueprintMachine plan = Object.FindAnyObjectByType<BlueprintMachine>();
        if (plan != null) data.blueprint = plan.Drawing;
        else if (Heritage.Drawing != null) data.blueprint = Heritage.Drawing;
        Heritage.Capture(data);
        return data;
    }

    /// <summary>
    /// Gives the name of the prefab an object was made from: "Bumper" for "Bumper(Clone)" or "Bumper (2)".
    /// </summary>
    public static string GetPrefabName(string objectName)
    {
        return objectName.Split('(')[0].Trim();
    }

    private static void CaptureBalls(List<BallSaveData> balls)
    {
        Dictionary<BallEntity, BallCaptureHandler> holders = new Dictionary<BallEntity, BallCaptureHandler>();
        foreach (BallCaptureHandler handler in Object.FindObjectsByType<BallCaptureHandler>(FindObjectsSortMode.None))
        {
            if (handler.CapturedBall != null)
            {
                holders[handler.CapturedBall] = handler;
            }
        }

        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            if (ball.Data == null)
            {
                continue;
            }

            bool isHeld = holders.TryGetValue(ball, out BallCaptureHandler holder);

            // An exploding White Ball has already given its zone growth: it is gone, only its animation is left
            if (ball.Behavior is WhiteBallBehavior && !ball.Collider.enabled && !isHeld)
            {
                continue;
            }

            balls.Add(CaptureBall(ball, isHeld ? holder : null));
        }
    }

    /// <summary>
    /// Describes one ball.
    /// </summary>
    /// <param name="holder">The machine part that holds it. Null for a free ball.</param>
    public static BallSaveData CaptureBall(BallEntity ball, BallCaptureHandler holder = null)
    {
        GreenBallBehavior green = ball.Behavior as GreenBallBehavior;
        return new BallSaveData
        {
            ballDataId = ball.Data.id,
            position = BlackHolePush.GetPlace(ball.transform),
            velocity = holder != null ? -holder.EntryDirection * HeldBallSpeed : ball.Rb.linearVelocity,
            currentClickCount = ball.CurrentClickCount,
            isCut = ball.Cut.IsCut,
            isCracked = ball.Cut.IsCracked,
            currentEnergy = ball.Behavior is YellowBallBehavior battery ? GetEnergy(battery) : 0f,
            circleCenter = green != null ? green.Center : Vector2.zero,
            circleTurn = green != null ? green.Turn : 0f,
            bonusPoints = ball.Behavior is OrangeBallBehavior orange ? orange.BonusPoints : ball.Behavior is BlackBallBehavior black ? black.EatenPoints : ball.Behavior is BallShitBehavior shit ? shit.Level : 0
        };
    }

    /// <summary>
    /// The sparks on their way are not saved: their target already has them.
    /// </summary>
    private static float GetEnergy(IEnergyNode node) => node.CurrentEnergy + node.Port.Pending;

    private static void CaptureMachines(List<MachineSaveData> machines)
    {
        foreach (MachineEntity machine in Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            // It only lives with its quasar, which is not saved
            if (machine is ShieldMachine) continue;

            machines.Add(CaptureMachine(machine));
        }
    }

    /// <summary>
    /// Describes one machine.
    /// </summary>
    public static MachineSaveData CaptureMachine(MachineEntity machine)
    {
        SunMachine sun = machine as SunMachine;
        LaserMachine laser = machine as LaserMachine;
        TimedMachine timed = machine as TimedMachine;
        return new MachineSaveData
        {
            prefabName = GetPrefabName(machine.name),
            position = BlackHolePush.GetPlace(machine.transform),
            rotationZ = machine.transform.eulerAngles.z,
            currentEnergy = GetEnergy(machine),
            storedBalls = machine is PressMachine press ? press.StoredBalls : laser != null ? laser.StoredBalls : 0,
            isSpoiled = machine is PressMachine { IsSpoiled: true },
            motorUses = machine is AcceleratorMachine accelerator ? accelerator.MotorUses : 0,
            socketTurn = machine is PinballCore pinball ? pinball.SocketTurn : 0f,
            testBallId = machine is RedMaterialisatorMachine spawner && spawner.TestBall != null ? spawner.TestBall.id : laser != null && laser.StoredData != null ? laser.StoredData.id : string.Empty,
            isLit = sun != null && sun.IsLit,
            powerOffset = sun != null ? sun.PowerOffset : 0f,
            strikeAge = machine is BeatMachine player ? player.StrikeAge : 0,
            pearlBeat = timed != null ? timed.PearlBeat : 0,
            fireBeat = timed != null ? timed.FireBeat : 0,
            timerBeat = timed != null ? timed.TimerBeat : 0,
            timerMeasures = timed != null ? timed.TimerMeasures : 0,
            timerStep = timed != null ? timed.TimerStep : 0,
            isOff = !machine.IsOn,
            filterBallId = machine is BumperMachine bumper && bumper.Filter != null ? bumper.Filter.id : string.Empty,
            isModuleCut = timed != null && timed.IsModuleCut,
            isFilterCut = machine is BumperMachine { IsFilterCut: true }
        };
    }
}
