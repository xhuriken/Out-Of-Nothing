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
    public IEnumerator GreenBall_FallsInByHand_AndThePearlComesOutAsABall()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        BallEntity green = SpawnBall("GreenBallSO");
        yield return SetMouse(green.transform.position, MouseButton.Right);
        for (float x = BallPlace.x; x > 1f; x -= 0.1f) yield return SetMouse(new Vector2(x, 0f), MouseButton.Right);
        yield return Wait(0.2f);
        Assert.AreEqual(2, machine.PearlBeat, "the machine pulls the ball out of the hand");
        Assert.IsFalse(green.isActiveAndEnabled);
        yield return SetMouse(new Vector2(1f, 0f));
        yield return Wait(0.6f);

        // Around the gauge, then out
        yield return SetMouse(new Vector2(0.86f, 0f), MouseButton.Right);
        yield return Wait(0.3f);
        for (float angle = 0f; angle > -Mathf.PI / 2f; angle -= 0.1f) yield return SetMouse(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), MouseButton.Right);
        yield return Wait(0.1f);
        Assert.AreEqual(3, machine.PearlBeat);
        for (float y = -1f; y > -4f; y -= 0.1f) yield return SetMouse(new Vector2(0f, y), MouseButton.Right);
        yield return Wait(0.1f);
        Assert.AreEqual(0, machine.PearlBeat);
        Assert.AreEqual(1, BallPoolManager.Instance.GetActiveBallCount("GreenBall"));
        Assert.IsInstanceOf<BallEntity>(Input.CurrentDraggedObject);
        yield return SetMouse(new Vector2(0f, -4f));
        yield return Wait(0.3f);
        Assert.AreEqual(0, machine.PearlBeat, "it does not fall in again");
    }

    [UnityTest]
    public IEnumerator GreenBall_FallsIn_FromEverySide(
        [Values("RedMaterialisorMachine", "ClickMachine", "BlueMachine", "PressMachine", "CentrifugeMachine", "PistonMachine")] string prefab)
    {
        BeatMachine machine = SpawnMachine<BeatMachine>(prefab);
        for (int beat = 1; beat <= PowerTickManager.BeatsPerMeasure; beat++)
        {
            Vector2 side = Quaternion.Euler(0f, 0f, 90f * (1 - beat)) * Vector2.up;
            BallEntity green = SpawnBall("GreenBallSO");
            green.Rb.position = green.transform.position = side * 4f;
            yield return SetMouse(side * 4f, MouseButton.Right);
            for (float way = 4f; way > 1f; way -= 0.1f) yield return SetMouse(side * way, MouseButton.Right);
            yield return Wait(0.2f);

            Assert.AreEqual(beat, machine.PearlBeat, $"the machine takes the ball that comes from side {beat}");
            Assert.IsFalse(green.isActiveAndEnabled);
            yield return SetMouse(side * 4f);
            machine.PearlBeat = 0;
        }
    }

    [UnityTest]
    public IEnumerator Pearl_ComesOut_FromEveryPlace_OfATurnedMachine()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        machine.transform.rotation = Quaternion.Euler(0f, 0f, 30f);
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        yield return Wait(0.6f);

        for (int beat = 1; beat <= PowerTickManager.BeatsPerMeasure; beat++)
        {
            machine.PearlBeat = beat;
            Vector2 place = gauge.GetPlace(beat);
            yield return SetMouse(place);
            yield return Wait(0.6f);
            yield return SetMouse(place, MouseButton.Right);
            yield return Wait(0.3f);

            Vector2 hand = place;
            for (int i = 0; i < 25; i++) yield return SetMouse(hand += place.normalized * 0.1f, MouseButton.Right);
            yield return Wait(0.3f);
            Assert.AreEqual(0, machine.PearlBeat, $"no pearl left on beat {beat}");
            Assert.IsInstanceOf<BallEntity>(Input.CurrentDraggedObject);
            BallEntity ball = (BallEntity)Input.CurrentDraggedObject;
            Assert.AreEqual("GreenBall", ball.Data.id);
            Assert.Less(Vector2.Distance(ball.transform.position, hand), 0.3f, "the ball is in the hand");

            yield return SetMouse(hand);
            yield return Wait(0.3f);
            Assert.AreEqual(0, machine.PearlBeat, "it does not fall in again");
            BallPoolManager.Instance.ReleaseBall(ball);
        }
    }

    [UnityTest]
    public IEnumerator Click_MovesThePearl()
    {
        BeatMachine machine = SpawnMachine<BeatMachine>("RedMaterialisorMachine");
        machine.PearlBeat = 2;
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        Vector2 place = gauge.GetPlace(4);
        yield return SetMouse(place);
        yield return Wait(0.5f);
        yield return SetMouse(place, MouseButton.Left);
        yield return SetMouse(place);
        yield return Wait(0.1f);

        Assert.AreEqual(4, machine.PearlBeat);
    }

    [UnityTest]
    public IEnumerator Save_KeepsThePearlAndTheColor()
    {
        SpawnMachine<BeatMachine>("ClickMachine").PearlBeat = 3;
        BumperMachine bumper = Spawn<BumperMachine>("Prefabs/Machines/Bumper.prefab", BallPlace);
        bumper.Filter = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/BlueBallSO.asset");
        yield return null;

        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        MachineSaveData click = data.machines.Find(machine => machine.prefabName == "ClickMachine");
        Assert.AreEqual(3, click.pearlBeat);
        Assert.AreEqual("BlueBall", data.machines.Find(machine => machine.prefabName == "Bumper").filterBallId);
        Assert.AreEqual(string.Empty, click.filterBallId);

        SaveWorldTests.NewRestorer().Restore(data);
        yield return null;
        Assert.AreEqual(3, Object.FindAnyObjectByType<ClickerMachine>().PearlBeat);
        Assert.AreEqual("BlueBall", Object.FindAnyObjectByType<BumperMachine>().Filter.id);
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

    private IEnumerator PressCraftKey()
    {
        yield return HoldKey(Key.Space);
        yield return HoldKey();
    }
}
