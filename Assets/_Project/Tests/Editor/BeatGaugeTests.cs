using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The gauge has one bar for each spark of the price, and its signs follow the tempo.
/// </summary>
public class BeatGaugeTests : BallPlayModeTests
{
    // Way of the white mark during one frame and one physics step
    private const float MarkTolerance = 0.15f;

    [TestCase("ClickMachine", 2)]
    [TestCase("RedMaterialisorMachine", 2)]
    [TestCase("BlueMachine", 4)]
    [TestCase("PressMachine", 4)]
    [TestCase("CentrifugeMachine", 8)]
    [TestCase("AcceleratorMachine", 8)]
    public void Bars_FollowThePrice(string prefab, int bars)
    {
        GridMachine machine = Load(prefab).GetComponent<GridMachine>();
        Assert.AreEqual(bars, machine.GetComponentInChildren<BeatGauge>(true).Bars);
        Assert.AreEqual(machine.ConsumptionPerAction, bars * EnergyNetwork.SparkEnergy, 0.001f);
    }

    /// <summary>
    /// Out of the beat, a bar is a spark in store.
    /// </summary>
    [TestCase("BeaconMachine", 10)]
    [TestCase("PenMachine", 15)]
    [TestCase("PinballCoreMachine", 10)]
    [TestCase("SmallBatteryMachine", 8)]
    public void Bars_FollowTheStorage(string prefab, int bars)
    {
        Assert.AreEqual(bars, Load(prefab).GetComponentInChildren<BeatGauge>(true).Bars);
    }

    /// <summary>
    /// The journal, the shop and the creative mode show copies without the scripts of the machines.
    /// </summary>
    [UnityTest]
    public IEnumerator Copy_KeepsItsBars()
    {
        yield return null;
        foreach (GameObject prefab in GetPrefabsWithGauge())
        {
            BeatGauge copy = EntityLook.Create(prefab, null).GetComponentInChildren<BeatGauge>();
            int bars = prefab.GetComponentInChildren<MachineEntity>(true).Bars;
            Assert.AreEqual(bars, copy.Bars, prefab.name);

            Vector4 drawn = Read(copy, "_Bars");
            Assert.AreEqual(bars, drawn.x * PowerTickManager.BeatsPerMeasure / drawn.y, 0.001f, prefab.name);
            Assert.AreEqual(bars, Read(copy, "_Lit").y, 0.001f, $"{prefab.name} is full");
        }
    }

    [UnityTest]
    public IEnumerator Spark_LightsOneBar([Values("RedMaterialisorMachine", "BlueMachine", "CentrifugeMachine")] string prefab)
    {
        Create("Managers/Energy&Tick");
        MachineEntity machine = Create("Machines/" + prefab).GetComponent<MachineEntity>();
        machine.CurrentEnergy = EnergyNetwork.SparkEnergy;
        yield return Play(0.3f);

        Assert.AreEqual(1f, Read(machine.GetComponentInChildren<BeatGauge>(), "_Lit").y, 0.001f);
    }

    [UnityTest]
    public IEnumerator Mark_IsOnEachPlace_OnItsBeat([Values(0f, 30f, 180f)] float angle)
    {
        Create("Managers/Energy&Tick");
        Transform machine = Create("Machines/ClickMachine").transform;
        machine.rotation = Quaternion.Euler(0f, 0f, angle);
        BeatGauge gauge = machine.GetComponentInChildren<BeatGauge>();
        yield return Play(0.6f);

        HashSet<int> beats = new HashSet<int>();
        long last = (long)PowerTickManager.Instance.BeatTime;
        while (beats.Count < PowerTickManager.BeatsPerMeasure)
        {
            yield return null;
            long beat = (long)PowerTickManager.Instance.BeatTime;
            if (beat == last) continue;

            // The gauge draws at the end of the frame
            last = beat;
            yield return null;
            int place = PowerTickManager.GetBeatInMeasure(beat);
            Vector4 mark = Read(gauge, "_Mark");
            Assert.Greater(mark.z, 0f, "it shows");
            Assert.Less(Vector2.Distance(gauge.GetPlace(place), gauge.transform.TransformPoint(mark.x, mark.y, 0f)), MarkTolerance, $"beat {place}");
            beats.Add(place);
        }
    }

    [UnityTest]
    public IEnumerator Machine_IsDarkWithoutCurrent()
    {
        Create("Managers/Energy&Tick");
        MachineEntity machine = Create("Machines/ClickMachine").GetComponent<MachineEntity>();
        Color[] colors = GetColors(Load("ClickMachine"));
        yield return Play(0.6f);

        Color[] dark = GetColors(machine.gameObject);
        for (int i = 0; i < colors.Length; i++) Assert.LessOrEqual(dark[i].maxColorComponent, colors[i].maxColorComponent * 0.5f);

        machine.CurrentEnergy = machine.MaxStorage;
        yield return Play(0.6f);

        Color[] lit = GetColors(machine.gameObject);
        for (int i = 0; i < colors.Length; i++) Assert.AreEqual(0f, ((Vector4)(lit[i] - colors[i])).magnitude, 0.001f, "it has its own colors again");
    }

    private static Color[] GetColors(GameObject machine)
    {
        return machine.GetComponentsInChildren<Shapes.ShapeRenderer>(true).Select(shape => shape.Color).ToArray();
    }

    /// <summary>
    /// Reads what the gauge gives to its shader.
    /// </summary>
    private static Vector4 Read(BeatGauge gauge, string property)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        gauge.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(block);
        return block.GetVector(property);
    }

    private static GameObject Load(string prefab) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}Machines/{prefab}.prefab");

    /// <summary>
    /// Finds the machines that draw their energy with the gauge.
    /// </summary>
    private static IEnumerable<GameObject> GetPrefabsWithGauge()
    {
        return AssetDatabase.FindAssets("t:Prefab", new[] { Prefabs + "Machines" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(prefab => prefab.TryGetComponent(out MachineEntity _) && prefab.GetComponentInChildren<BeatGauge>(true) != null)
            .Where(prefab => prefab.GetComponentInChildren<BeatGauge>(true).TryGetComponent(out MeshRenderer _));
    }
}
