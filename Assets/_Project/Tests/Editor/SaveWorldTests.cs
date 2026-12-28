using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Captures a small world in play mode, rebuilds it, and checks that it can still be played.
/// The SaveManager stays out of it, so no real save is read or written.
/// </summary>
public class SaveWorldTests
{
    private const string Prefabs = "Assets/_Project/Prefabs/";
    private const float CaptureTimeout = 3f;

    [UnityTest]
    public IEnumerator RestoredWorld_IsTheSame_AndEveryBallIsUsable()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        yield return new EnterPlayMode();

        Spawn<BallPoolManager>("Managers/BallPoolManager");
        Spawn<EnergyManager>("Managers/Energy&Tick");
        GameZone zone = Spawn<GameZone>("Main/ZONE");
        yield return null;

        // The scenes keep an inactive Black Hole next to the real one
        Spawn<BlackHole>("Machines/BlackHole").gameObject.SetActive(false);
        BlackHole blackHole = Spawn<BlackHole>("Machines/BlackHole", new Vector2(-12f, 6f));
        float blackHoleRadius = blackHole.StartRadius + 0.5f;
        blackHole.GRadius = blackHoleRadius;

        Spawn<MachineEntity>("Machines/MultiSelectorMachine", new Vector2(10f, -6f));
        BallCaptureHandler holder = Spawn<MachineEntity>("Machines/BlueMachine", new Vector2(10f, 6f)).GetComponent<BallCaptureHandler>();
        BallEntity heldBall = SpawnBall("RedBall", holder.transform.position);
        holder.Capture(heldBall, holder.transform.position);
        holder.EntryDirection = Vector2.up;

        // Locked in the middle of an animation, as during a duplication or a purchase
        BallEntity lockedBall = SpawnBall("BlueBall", new Vector2(0f, 6f));
        lockedBall.CurrentClickCount = 2;
        lockedBall.IsProcessing = true;
        lockedBall.Collider.enabled = false;
        lockedBall.Passport.SetLockState(true);

        ((YellowBallBehavior)SpawnBall("YellowBall", new Vector2(0f, -6f)).Behavior).CurrentEnergy = 1f;

        Vector3 zoneSize = zone.TargetSize;
        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        Assert.AreEqual(3, data.balls.Count);
        Assert.AreEqual(2, data.machines.Count);

        NewRestorer().Restore(data);

        Assert.AreEqual(zoneSize, zone.TargetSize);
        BlackHole restoredBlackHole = Object.FindObjectsByType<BlackHole>(FindObjectsSortMode.None).Single();
        Assert.AreEqual(blackHoleRadius, restoredBlackHole.GRadius, 0.001f);
        CollectionAssert.AreEquivalent(new[] { "BlueMachine", "MultiSelectorMachine" }, FindMachineNames());

        Dictionary<string, BallEntity> balls = Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).ToDictionary(ball => ball.Data.id);
        CollectionAssert.AreEquivalent(new[] { "BlueBall", "RedBall", "YellowBall" }, balls.Keys);
        Assert.AreEqual(1f, ((YellowBallBehavior)balls["YellowBall"].Behavior).CurrentEnergy, 0.001f);
        Assert.AreEqual(2, balls["BlueBall"].CurrentClickCount);

        foreach (BallEntity ball in balls.Values)
        {
            Assert.IsFalse(ball.IsProcessing, ball.name);
            Assert.IsTrue(ball.Collider.enabled, ball.name);
            Assert.AreEqual(RigidbodyType2D.Dynamic, ball.Rb.bodyType, ball.name);
        }

        // The machine catches its ball again, and will send it out on the same side
        BallCaptureHandler restoredHolder = Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None)
            .Single(machine => machine.name.StartsWith("BlueMachine")).GetComponent<BallCaptureHandler>();
        float timeout = Time.time + CaptureTimeout;
        while (restoredHolder.CapturedBall == null && Time.time < timeout)
        {
            yield return null;
        }

        Assert.AreEqual(balls["RedBall"], restoredHolder.CapturedBall);
        Assert.Greater(Vector2.Dot(restoredHolder.EntryDirection, Vector2.up), 0.9f);

        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator UnknownBallOrMachine_IsReported_AndTheRestIsRebuilt()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        yield return new EnterPlayMode();

        Spawn<BallPoolManager>("Managers/BallPoolManager");
        SaveData data = new SaveData();
        data.balls.Add(new BallSaveData { ballDataId = "LostBall" });
        data.balls.Add(new BallSaveData { ballDataId = "RedBall" });
        data.machines.Add(new MachineSaveData { prefabName = "LostMachine" });
        data.machines.Add(new MachineSaveData { prefabName = "Bumper", position = Vector2.one * 5f });

        LogAssert.Expect(LogType.Warning, new Regex("LostBall"));
        LogAssert.Expect(LogType.Warning, new Regex("LostMachine"));
        NewRestorer().Restore(data);

        Assert.AreEqual("RedBall", Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Single().Data.id);
        CollectionAssert.AreEqual(new[] { "Bumper" }, FindMachineNames());

        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Piston_KeepsItsSavedEnergy()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        yield return new EnterPlayMode();

        // A new piston starts empty: its first yellow ball is earned
        MachineEntity piston = Spawn<MachineEntity>("Machines/PistonMachine");
        Assert.AreEqual(0f, piston.CurrentEnergy);

        SaveData data = new SaveData();
        data.machines.Add(new MachineSaveData { prefabName = "PistonMachine", currentEnergy = 12f });
        NewRestorer().Restore(data);
        yield return null;
        yield return null;
        Assert.AreEqual(12f, Object.FindAnyObjectByType<PistonMachine>().CurrentEnergy);

        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BlackHoleOnItsWay_IsThereAfterTheLoad()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        yield return new EnterPlayMode();

        // Saved between the event of the story and the moment the Black Hole appears
        SaveData data = new SaveData();
        data.triggeredMonologueEvents.Add("BlackHoleStart");
        NewRestorer().Restore(data);

        BlackHole blackHole = Object.FindObjectsByType<BlackHole>(FindObjectsSortMode.None).Single();
        Assert.AreEqual(blackHole.StartRadius, blackHole.GRadius, 0.001f);

        yield return new ExitPlayMode();
    }

    private static T Spawn<T>(string prefab, Vector2 position = default) where T : Component
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
        return Object.Instantiate(asset, position, Quaternion.identity).GetComponentInChildren<T>(true);
    }

    private static BallEntity SpawnBall(string id, Vector2 position)
    {
        return BallPoolManager.Instance.SpawnBall(SaveManagerPrefabTests.ReadList<BallDataSO>("_ballDataList").Find(type => type.id == id), position);
    }

    private static WorldRestorer NewRestorer()
    {
        return new WorldRestorer(
            SaveManagerPrefabTests.ReadList<BallDataSO>("_ballDataList"),
            SaveManagerPrefabTests.ReadList<GameObject>("_machinePrefabs"),
            AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Machines/BlackHole.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Machines/Shop.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Balls/FirstBall.prefab"));
    }

    private static IEnumerable<string> FindMachineNames()
    {
        return Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None).Select(machine => WorldCapture.GetPrefabName(machine.name)).ToArray();
    }
}
