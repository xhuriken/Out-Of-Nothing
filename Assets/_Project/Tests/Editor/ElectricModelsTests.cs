using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The three generators and the three batteries: what they give, what they keep, and how the player gets them.
/// </summary>
public class ElectricModelsTests : BallPlayModeTests
{
    private static readonly (string Prefab, int Sparks)[] Generators =
    {
        ("GeneratorMachine", 4), ("DoubleGeneratorMachine", 8), ("QuadGeneratorMachine", 16)
    };

    private static readonly (string Prefab, int Sparks)[] Batteries =
    {
        ("SmallBatteryMachine", 8), ("MediumBatteryMachine", 16), ("LargeBatteryMachine", 32)
    };

    [Test]
    public void Gauge_HasOneBarPerSpark()
    {
        foreach ((string prefab, int sparks) in Generators) Assert.AreEqual(sparks, Load<GeneratorMachine>(prefab).Bars, prefab);
        foreach ((string prefab, int sparks) in Batteries)
        {
            BatteryMachine battery = Load<BatteryMachine>(prefab);
            Assert.AreEqual(sparks, battery.Bars, prefab);
            Assert.AreEqual(sparks * EnergyNetwork.SparkEnergy, battery.MaxStorage, prefab);
            Assert.AreEqual(0f, battery.CurrentEnergy, prefab + ": full, a new one would give a part of its price back");
        }
    }

    [Test]
    public void EveryModel_HasItsOwnRecipe()
    {
        CraftingManager crafting = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Managers/CraftingManager.prefab").GetComponent<CraftingManager>();
        foreach ((string prefab, int _) in Generators.Concat(Batteries))
        {
            Assert.AreEqual(1, crafting.Recipes.Count(recipe => recipe.resultPrefab == Load<MachineEntity>(prefab).gameObject), prefab);
        }

        string[] needs = crafting.Recipes.Select(recipe => string.Join(" ", recipe.requirements.Select(need => need.ballData.id + need.count).OrderBy(need => need))).ToArray();
        CollectionAssert.AllItemsAreUnique(needs);
    }

    [Test]
    public void Journal_CountsInSparks()
    {
        JournalManager journal = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Canvas.prefab").GetComponentInChildren<JournalManager>(true);
        MethodInfo getFacts = typeof(JournalManager).GetMethod("GetFacts", BindingFlags.Static | BindingFlags.NonPublic);
        (string Prefab, string Facts)[] sheets =
        {
            ("QuadGeneratorMachine", "Gives 16 sparks per measure"),
            ("SmallBatteryMachine", "Holds 8 sparks"),
            ("RedMaterialisorMachine", "Uses 2 sparks"),
            ("PinballCoreMachine", "Uses 1 spark"),
            ("FusionMachine", "Uses 4 sparks per measure"),
            ("Bumper", string.Empty)
        };
        foreach ((string prefab, string facts) in sheets)
        {
            ItemData sheet = journal.Items.Single(item => item.previewPrefab.name == prefab);
            Assert.AreEqual(facts, getFacts.Invoke(null, new object[] { sheet }));
        }
    }

    [UnityTest]
    public IEnumerator Generator_GivesItsSparksInAMeasure([Values(0, 1, 2)] int model)
    {
        Create("Managers/Energy&Tick");
        (string prefab, int sparks) = Generators[model];
        Create("Machines/" + prefab);
        MachineEntity battery = Create("Machines/LargeBatteryMachine", Vector2.right * 4.8f).GetComponent<MachineEntity>();

        // From just after a beat: all the sparks are at rest there
        yield return PlayBeats(1f);
        while (PowerTickManager.Instance.BeatTime % 1d > 0.2d) yield return null;
        float energy = battery.CurrentEnergy;
        yield return PlayBeats(PowerTickManager.BeatsPerMeasure);
        Assert.AreEqual(sparks * EnergyNetwork.SparkEnergy, battery.CurrentEnergy - energy);
    }

    [UnityTest]
    public IEnumerator Battery_KeepsWhatNobodyWants_ThenFeedsAMachineAlone()
    {
        Create("Managers/Energy&Tick");
        GameObject generator = Create("Machines/DoubleGeneratorMachine");
        MachineEntity battery = Create("Machines/SmallBatteryMachine", Vector2.right * 4f).GetComponent<MachineEntity>();
        yield return null;
        Assert.IsFalse(battery.IsPowered);

        yield return PlayBeats(7f);
        Assert.AreEqual(battery.MaxStorage, battery.CurrentEnergy);
        Assert.AreEqual(1f, battery.Charge);

        // Without a ball, this machine fills up and waits
        Object.Destroy(generator);
        MachineEntity machine = Create("Machines/BlueMachine", Vector2.right * 8f).GetComponent<MachineEntity>();
        yield return PlayBeats(7f);
        Assert.AreEqual(machine.MaxStorage, machine.CurrentEnergy);
        Assert.AreEqual(battery.MaxStorage - machine.MaxStorage, battery.CurrentEnergy);

        // Like a yellow ball, it keeps its links in the hand of the player
        battery.OnDragStart();
        machine.CurrentEnergy = 0f;
        yield return PlayBeats(7f);
        Assert.AreEqual(machine.MaxStorage, machine.CurrentEnergy);
        Assert.AreEqual(0f, battery.CurrentEnergy);
        Assert.IsFalse(battery.IsPowered);
    }

    [UnityTest]
    public IEnumerator Save_KeepsTheEnergyOfABattery()
    {
        Create("Machines/MediumBatteryMachine").GetComponent<BatteryMachine>().CurrentEnergy = 20f;
        yield return null;

        SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(WorldCapture.Capture()));
        SaveWorldTests.NewRestorer().Restore(data);
        yield return null;

        BatteryMachine battery = Object.FindObjectsByType<BatteryMachine>(FindObjectsSortMode.None).Single();
        Assert.AreEqual("MediumBatteryMachine", WorldCapture.GetPrefabName(battery.name));
        Assert.AreEqual(20f, battery.CurrentEnergy);
    }

    [UnityTest]
    public IEnumerator NoModel_TakesAFireOrAGreenBall()
    {
        Create("Managers/Energy&Tick");
        BallEntity[] balls = { Spawn("FireBallSO", new Vector2(0f, 6f)), Spawn("GreenBallSO", new Vector2(3f, 6f)) };
        foreach ((string prefab, int _) in Generators.Concat(Batteries))
        {
            MachineEntity machine = Create("Machines/" + prefab).GetComponent<MachineEntity>();
            yield return null;
            Assert.IsFalse(machine.IsUpgradable, prefab);
            foreach (BallEntity ball in balls) Assert.IsFalse(machine.CanUpgradeWith(ball), prefab + " and " + ball.Data.id);
            Object.DestroyImmediate(machine.gameObject);
        }
    }

    private static T Load<T>(string prefab) where T : MachineEntity
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Machines/" + prefab + ".prefab").GetComponent<T>();
    }

    private static IEnumerator PlayBeats(float beats)
    {
        double end = PowerTickManager.Instance.BeatTime + beats;
        while (PowerTickManager.Instance.BeatTime < end) yield return null;
    }
}
