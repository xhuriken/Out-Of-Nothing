using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The blueprint: it keeps a part of a factory, and the player pays to build it again.
/// </summary>
public class BlueprintTests : InputPlayModeBench
{
    private static readonly Vector2 PlanPlace = new Vector2(-12f, 6f);

    private BlueprintMachine _plan;
    private IDraggable[] _factory;

    [UnityTest]
    public IEnumerator Price_IsTwiceThePointsOfTheBalls()
    {
        yield return CreateFactory();
        Assert.IsTrue(_plan.Scan(_factory));

        // Generator: 4 yellow and 1 blue. Red Materialisator: 5 red and 1 yellow. Then one cable and one green ball
        int expected = 0;
        foreach (string recipe in new[] { "Generator", "RedMaterialisor" })
        {
            expected += Load<CraftRecipeSO>($"Scripts/Data/CraftData/{recipe}.asset").Points;
        }
        expected += LoadBall("YellowBallSO").pointValue + LoadBall("GreenBallSO").pointValue;
        Assert.AreEqual(2 * expected, _plan.Price);
    }

    [UnityTest]
    public IEnumerator Copy_IsPaid_AndHasTheSamePlacesAndModules()
    {
        yield return CreateFactory();
        _plan.Scan(_factory);
        IncrementManager.Instance.SetPoints(_plan.Price + 5);
        yield return SetMouse(new Vector2(6f, -2f));
        BlueprintGhost ghost = BlueprintGhost.Create(_plan);
        yield return null;
        Assert.IsTrue(ghost.TryBuild());
        yield return Wait(1.5f);

        Assert.AreEqual(5d, IncrementManager.Instance.Points);
        GeneratorMachine[] generators = Object.FindObjectsByType<GeneratorMachine>(FindObjectsSortMode.None);
        RedMaterialisatorMachine[] reds = Object.FindObjectsByType<RedMaterialisatorMachine>(FindObjectsSortMode.None);
        Assert.AreEqual(2, generators.Length);
        Assert.AreEqual(2, reds.Length);
        Assert.AreEqual(2, BallPoolManager.Instance.GetActiveBallCount("YellowBall"));
        foreach (RedMaterialisatorMachine red in reds)
        {
            Assert.AreEqual(3, red.PearlBeat);
            Assert.AreEqual(0, red.FireBeat - (red == (Object)_factory[1] ? 1 : 0), "a fire ball is not copied");
            Assert.AreEqual(1f, red.transform.localScale.x, 0.01f);
        }
        Vector2 first = generators[0].transform.position - generators[1].transform.position;
        Vector2 second = reds[0].transform.position - reds[1].transform.position;
        Assert.AreEqual(first.magnitude, second.magnitude, 0.05f);
    }

    [UnityTest]
    public IEnumerator WithoutPointsOrRoom_NothingIsBuilt()
    {
        yield return CreateFactory();
        _plan.Scan(_factory);
        IncrementManager.Instance.SetPoints(_plan.Price - 1);
        yield return SetMouse(new Vector2(6f, -2f));
        BlueprintGhost ghost = BlueprintGhost.Create(_plan);
        yield return null;
        Assert.IsFalse(ghost.TryBuild());

        // Over the first factory
        IncrementManager.Instance.SetPoints(1000d);
        yield return SetMouse(new Vector2(-6f, -2f));
        yield return null;
        Assert.IsFalse(ghost.TryBuild());
        Assert.AreEqual(1000d, IncrementManager.Instance.Points);
        Assert.AreEqual(1, Object.FindObjectsByType<GeneratorMachine>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator Save_KeepsTheDrawing()
    {
        yield return CreateFactory();
        _plan.Scan(_factory);
        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        Assert.AreEqual(2, data.blueprint.machines.Count);
        Assert.AreEqual(2, data.blueprint.shapes.Count);
        Assert.AreEqual(1, data.blueprint.cables.Count);
        Assert.AreEqual(_plan.Price, data.blueprint.GetPrice(LoadBall("YellowBallSO")));
    }

    /// <summary>
    /// A generator, a cable, and a red machine with a green and a fire ball. Next to them, the machine of the blueprints.
    /// </summary>
    private IEnumerator CreateFactory()
    {
        Spawn<EnergyManager>("Prefabs/Managers/Energy&Tick.prefab");
        Spawn<CraftingManager>("Prefabs/Managers/CraftingManager.prefab");
        new GameObject("Score").AddComponent<IncrementManager>();
        LogAssert.ignoreFailingMessages = true; // The score has no text here
        GeneratorMachine generator = Spawn<GeneratorMachine>("Prefabs/Machines/GeneratorMachine.prefab", new Vector2(-8f, -2f));
        RedMaterialisatorMachine red = Spawn<RedMaterialisatorMachine>("Prefabs/Machines/RedMaterialisorMachine.prefab", new Vector2(-4f, -2f));
        red.PearlBeat = 3;
        red.FireBeat = 1;
        BallEntity cable = BallPoolManager.Instance.SpawnBall(LoadBall("YellowBallSO"), new Vector2(-6f, 0f));
        _plan = Spawn<BlueprintMachine>("Prefabs/Machines/BlueprintMachine.prefab", PlanPlace);
        _factory = new IDraggable[] { generator, red, cable };
        yield return null;
    }

    private static BallDataSO LoadBall(string name) => AssetDatabase.LoadAssetAtPath<BallDataSO>($"Assets/_Project/Scripts/Entities/Balls/SO_Datas/{name}.asset");
}
