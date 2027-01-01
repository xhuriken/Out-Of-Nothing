using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// A ball improves a machine: with the craft mode for all of them, and by hand for the green ball. A save keeps it.
/// </summary>
public class MachineUpgradeTests : InputPlayModeBench
{
    private const float LongerThanAnUpgrade = 0.6f;
    private static readonly Vector2 BallPlace = new Vector2(4f, 0f);

    [UnityTest]
    public IEnumerator BumperAndABall_GiveAColoredBumper_AndTheSameBallTakesItBack()
    {
        BumperMachine bumper = SpawnMachine<BumperMachine>("Bumper");
        BallEntity blue = SpawnBall("BlueBallSO");
        BallDataSO color = blue.Data;
        yield return Improve(bumper, blue);
        Assert.AreEqual(color, bumper.Filter);
        Assert.IsFalse(blue.isActiveAndEnabled, "the ball is in the bumper");

        yield return Improve(bumper, SpawnBall("BlueBallSO"));
        Assert.IsNull(bumper.Filter);
        Assert.AreEqual(2, BallPoolManager.Instance.GetActiveBallCount(color.id), "both balls are back");
    }

    [UnityTest]
    public IEnumerator AnotherColor_GivesTheOldBallBack()
    {
        BumperMachine bumper = SpawnMachine<BumperMachine>("Bumper");
        BallEntity red = SpawnBall("RedBallSO");
        bumper.Filter = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/BlueBallSO.asset");
        yield return Improve(bumper, red);

        Assert.AreEqual("RedBall", bumper.Filter.id);
        Assert.AreEqual(1, BallPoolManager.Instance.GetActiveBallCount("BlueBall"));
        Assert.AreEqual(0, BallPoolManager.Instance.GetActiveBallCount("RedBall"));
    }

    [UnityTest]
    public IEnumerator EveryBeatMachine_TakesAPearl(
        [Values("RedMaterialisorMachine", "ClickMachine", "BlueMachine", "PressMachine", "CentrifugeMachine", "AcceleratorMachine", "PistonMachine")] string prefab)
    {
        BeatMachine machine = SpawnMachine<BeatMachine>(prefab);
        BallEntity green = SpawnBall("GreenBallSO");
        yield return Improve(machine, green);

        // The ball was on the right of the machine
        Assert.AreEqual(2, machine.PearlBeat);
        Assert.IsFalse(green.isActiveAndEnabled);
    }

    [UnityTest]
    public IEnumerator WrongBall_IsFreeAgain()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        BallEntity red = SpawnBall("RedBallSO");
        yield return Improve(machine, red);

        Assert.AreEqual(0, machine.PearlBeat);
        Assert.IsTrue(red.isActiveAndEnabled);
        Assert.IsFalse(red.IsProcessing);
    }

    [UnityTest]
    public IEnumerator GreenBall_IsPutOnAPlaceByHand_AndTakenBack()
    {
        yield return PutAndTakeBack(SpawnMachine<BeatMachine>("RedMaterialisorMachine"));
        foreach (string prefab in new[] { "ClickMachine", "BlueMachine", "PressMachine", "CentrifugeMachine", "PistonMachine", "Bumper" })
        {
            yield return PutAndTakeBack(Spawn<TimedMachine>($"Prefabs/Machines/{prefab}.prefab"));
        }
    }

    /// <summary>
    /// Puts a green ball on each place of a turned machine and takes it back, then removes both.
    /// </summary>
    private IEnumerator PutAndTakeBack(TimedMachine machine)
    {
        machine.transform.rotation = Quaternion.Euler(0f, 0f, 30f);
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        yield return Wait(0.6f);

        Vector2 outside = Vector2.right * 5f;
        BallEntity ball = SpawnBall("GreenBallSO");
        ball.Rb.position = ball.transform.position = outside;
        yield return HoldKey(Key.LeftAlt);
        for (int beat = 1; beat <= PowerTickManager.BeatsPerMeasure; beat++)
        {
            // Through the machine, over the place
            Vector2 place = gauge.GetPlace(beat);
            yield return DragTo(outside, place);
            Assert.AreEqual(0, machine.PearlBeat, $"{machine.name}: it does not go in while the player holds it");
            Assert.AreEqual(beat, machine.TargetBeat, machine.name);
            Assert.Less(Vector2.Distance(ball.transform.position, place), 0.1f, $"{machine.name}: nothing stops the ball on the way to beat {beat}");

            yield return SetMouse(place);
            yield return Wait(0.6f);
            Assert.AreEqual(beat, machine.PearlBeat, machine.name);
            Assert.IsFalse(ball.isActiveAndEnabled);

            yield return DragTo(place, outside);
            Assert.AreEqual(0, machine.PearlBeat, $"{machine.name}: no pearl left on beat {beat}");
            Assert.IsInstanceOf<BallEntity>(Input.CurrentDraggedObject);
            ball = (BallEntity)Input.CurrentDraggedObject;
            Assert.AreEqual("GreenBall", ball.Data.id);
            Assert.Less(Vector2.Distance(ball.transform.position, outside), 0.1f, "the ball is in the hand");
            Assert.AreEqual(0, ball.Rb.excludeLayers.value, "it is solid again");
            yield return SetMouse(outside);
        }

        yield return HoldKey();
        Assert.AreEqual(1, BallPoolManager.Instance.GetActiveBallCount("GreenBall"));
        BallPoolManager.Instance.ReleaseBall(ball);
        Object.Destroy(machine.gameObject);
        yield return null;
    }

    /// <summary>
    /// The player moves balls and machines all the time: he must not touch the modules by mistake.
    /// </summary>
    [UnityTest]
    public IEnumerator WithoutAlt_NoModuleGoesInOrOut()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        Vector2 place = machine.GetComponentInChildren<BeatGauge>().GetPlace(2);
        BallEntity ball = SpawnBall("GreenBallSO");
        yield return DragTo(ball.transform.position, place);
        yield return SetMouse(place);
        yield return Wait(0.5f);
        Assert.AreEqual(0, machine.PearlBeat);
        Assert.IsTrue(ball.isActiveAndEnabled);
        BallPoolManager.Instance.ReleaseBall(ball);

        machine.PearlBeat = 2;
        yield return DragTo(place, place + Vector2.up * 3f);
        yield return SetMouse(place + Vector2.up * 3f);
        Assert.AreEqual(2, machine.PearlBeat);
        Assert.AreEqual(0, BallPoolManager.Instance.GetActiveBallCount("GreenBall"));
    }

    [UnityTest]
    public IEnumerator GreenBall_DoesNotGoInByItself()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        BallEntity ball = SpawnBall("GreenBallSO");
        ball.Rb.linearVelocity = Vector2.left * 10f;
        yield return Wait(1f);

        Assert.AreEqual(0, machine.PearlBeat);
        Assert.IsTrue(ball.isActiveAndEnabled);
    }

    [UnityTest]
    public IEnumerator Click_MovesThePearl()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        machine.PearlBeat = 2;
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        Vector2 place = gauge.GetPlace(4);
        yield return HoldKey(Key.LeftAlt);
        yield return SetMouse(place);
        yield return Wait(0.5f);
        yield return SetMouse(place, MouseButton.Left);
        yield return SetMouse(place);
        yield return Wait(0.1f);

        Assert.AreEqual(4, machine.PearlBeat);
    }

    [UnityTest]
    public IEnumerator Click_ChangesTheTimer([Values("RedMaterialisorMachine", "Bumper")] string prefab)
    {
        TimedMachine machine = SpawnMachine<TimedMachine>(prefab);
        machine.TimerBeat = 2;
        Vector2 place = machine.GetComponentInChildren<BeatGauge>().GetPlace(2);
        yield return SetMouse(place);
        yield return Wait(0.5f);
        yield return Click(place);
        yield return Wait(0.1f);

        Assert.AreEqual(2, machine.TimerBeat);
        Assert.AreEqual(4, machine.TimerMeasures);
    }

    [UnityTest]
    public IEnumerator BlueBall_IsATimerOnAPlace_AndFoodInTheMiddle()
    {
        CentrifugeMachine machine = SpawnMachine<CentrifugeMachine>("CentrifugeMachine");
        Vector2 place = machine.GetComponentInChildren<BeatGauge>().GetPlace(4);
        BallEntity blue = SpawnBall("BlueBallSO");
        yield return HoldKey(Key.LeftAlt);
        yield return DragTo(blue.transform.position, place);
        yield return SetMouse(place);
        yield return Wait(0.6f);
        yield return HoldKey();
        Assert.AreEqual(4, machine.TimerBeat);
        Assert.IsFalse(blue.isActiveAndEnabled);

        machine.TimerBeat = 0;
        blue = SpawnBall("BlueBallSO");
        yield return DragTo(blue.transform.position, machine.transform.position);
        yield return SetMouse(machine.transform.position);
        yield return Wait(0.6f);
        Assert.AreEqual(0, machine.TimerBeat);
        Assert.IsTrue(blue.IsProcessing, "the machine holds it");
    }

    [UnityTest]
    public IEnumerator BlueBall_IsATimerOnAPlaceOfABumper_AndKeepsItsColor()
    {
        BumperMachine bumper = SpawnMachine<BumperMachine>("Bumper");
        BallDataSO red = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        bumper.Filter = red;
        Vector2 place = bumper.GetComponentInChildren<BeatGauge>().GetPlace(4);
        BallEntity blue = SpawnBall("BlueBallSO");
        yield return HoldKey(Key.LeftAlt);
        yield return DragTo(blue.transform.position, place);
        yield return SetMouse(place);
        yield return Wait(0.6f);

        Assert.AreEqual(4, bumper.TimerBeat);
        Assert.IsFalse(blue.isActiveAndEnabled, "the ball is the timer");
        Assert.AreEqual(red, bumper.Filter);
    }

    [UnityTest]
    public IEnumerator Save_KeepsThePearlAndTheColor()
    {
        SpawnMachine<BeatMachine>("ClickMachine").PearlBeat = 3;
        BumperMachine bumper = Spawn<BumperMachine>("Prefabs/Machines/Bumper.prefab", BallPlace);
        bumper.Filter = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/BlueBallSO.asset");
        bumper.TimerBeat = 2;
        bumper.TimerMeasures = 8;
        yield return null;

        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        MachineSaveData click = data.machines.Find(machine => machine.prefabName == "ClickMachine");
        Assert.AreEqual(3, click.pearlBeat);
        Assert.AreEqual("BlueBall", data.machines.Find(machine => machine.prefabName == "Bumper").filterBallId);
        Assert.AreEqual(string.Empty, click.filterBallId);

        SaveWorldTests.NewRestorer().Restore(data);
        yield return null;
        Assert.AreEqual(3, Object.FindAnyObjectByType<ClickerMachine>().PearlBeat);
        bumper = Object.FindAnyObjectByType<BumperMachine>();
        Assert.AreEqual("BlueBall", bumper.Filter.id);
        Assert.AreEqual(2, bumper.TimerBeat);
        Assert.AreEqual(8, bumper.TimerMeasures);
    }

    /// <summary>
    /// Creates a machine in the center, with what it needs to work.
    /// </summary>
    private static T SpawnMachine<T>(string prefab) where T : MachineEntity
    {
        Spawn<EnergyManager>("Prefabs/Managers/Energy&Tick.prefab");
        Spawn<CraftingManager>("Prefabs/Managers/CraftingManager.prefab");
        return Spawn<T>($"Prefabs/Machines/{prefab}.prefab");
    }

    private static BallEntity SpawnBall(string data)
    {
        return BallPoolManager.Instance.SpawnBall(Load<BallDataSO>($"Scripts/Entities/Balls/SO_Datas/{data}.asset"), BallPlace);
    }

    /// <summary>
    /// Selects a machine and a ball in craft mode, then leaves the mode.
    /// </summary>
    private IEnumerator Improve(MachineEntity machine, BallEntity ball)
    {
        yield return PressCraftKey();
        yield return Click(machine.transform.position);
        yield return Click(ball.transform.position);
        yield return Wait(0.3f);
        yield return PressCraftKey();
        yield return Wait(LongerThanAnUpgrade);
    }

    private IEnumerator Click(Vector2 position)
    {
        yield return SetMouse(position, MouseButton.Left);
        yield return SetMouse(position);
    }

    /// <summary>
    /// Takes what is at a place, brings it to another one and still holds it.
    /// </summary>
    private IEnumerator DragTo(Vector2 start, Vector2 end)
    {
        yield return SetMouse(start);
        yield return SetMouse(start, MouseButton.Right);
        for (float way = 0f; way < 1f; way += 0.04f) yield return SetMouse(Vector2.Lerp(start, end, way), MouseButton.Right);
        yield return SetMouse(end, MouseButton.Right);
        yield return Wait(0.3f);
    }

    private IEnumerator PressCraftKey()
    {
        yield return HoldKey(Key.Space);
        yield return HoldKey();
    }
}
