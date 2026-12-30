using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Plays a small grid with the real prefabs: generator, two yellow balls, red machine, all in a line.
/// </summary>
public class EnergyManagerTests
{
    private const string Prefabs = "Assets/_Project/Prefabs/";

    [UnityTest]
    public IEnumerator TicksKeepTheirRhythm()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        Object.Instantiate(Load<GameObject>("Managers/Energy&Tick.prefab"));
        yield return null;

        float start = Time.fixedTime;
        long firstTick = PowerTickManager.Instance.CurrentTickCount;
        for (int i = 0; i < 1200; i++) yield return null;

        float expected = (Time.fixedTime - start) / PowerTickManager.Instance.TickRate;
        Assert.That(PowerTickManager.Instance.CurrentTickCount - firstTick, Is.EqualTo(expected).Within(1f));

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// The generator is wider than high: its body is not round for the lightning.
    /// </summary>
    [UnityTest]
    public IEnumerator Lightning_LandsOnTheOutlineOfAMachine()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        CreateManagers();
        MachineEntity generator = CreateMachine("GeneratorMachine", 0f);
        yield return null;
        Assert.That(generator.GetEdge(new Vector2(10f, 0f)).x, Is.EqualTo(1.65f).Within(0.02f));
        Assert.That(generator.GetEdge(new Vector2(0f, 10f)).y, Is.EqualTo(1.05f).Within(0.02f));

        generator.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Physics2D.SyncTransforms();
        Assert.That(generator.GetEdge(new Vector2(10f, 0f)).x, Is.EqualTo(1.05f).Within(0.02f));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EnergyFollowsTheLinks()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        CreateManagers();
        yield return null;

        CreateMachine("GeneratorMachine", 0f);
        BallEntity nearCable = CreateCable(3.5f);
        BallEntity farCable = CreateCable(6.5f);
        MachineEntity machine = CreateMachine("RedMaterialisorMachine", 10f);
        for (int i = 0; i < 60; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(3));
        Assert.That(machine.CurrentEnergy, Is.GreaterThan(1f));

        // The machine receives 0.5 at once on each tick, but its gauge moves by small steps
        float shown = ShownEnergy(machine);
        for (int i = 0; i < 30; i++)
        {
            yield return null;
            Assert.That(ShownEnergy(machine) - shown, Is.InRange(0f, 0.15f));
            shown = ShownEnergy(machine);
        }

        // In the player's hand the machine gets nothing, and only its gray preview arc is left on it
        machine.OnDragStart();
        float energy = machine.CurrentEnergy;
        for (int i = 0; i < 30; i++) yield return null;
        Assert.That(machine.CurrentEnergy, Is.EqualTo(energy));
        Assert.That(ShownArcs(), Is.EqualTo(3));

        machine.OnDragEnd();
        for (int i = 0; i < 30; i++) yield return null;
        Assert.That(machine.CurrentEnergy, Is.GreaterThan(energy));

        // Out of the screen the arcs are not drawn, but the energy still flows
        GameObject camera = new GameObject("Camera", typeof(Camera), typeof(CameraController));
        camera.GetComponent<Camera>().orthographic = true;
        camera.transform.position = new Vector3(500f, 0f);
        energy = machine.CurrentEnergy;
        for (int i = 0; i < 30; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(0));
        Assert.That(machine.CurrentEnergy, Is.GreaterThan(energy));
        camera.transform.position = Vector3.zero;
        for (int i = 0; i < 10; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(3));

        // A ball that goes back to the pool breaks its two arcs in halves, without waiting for a tick
        BallPoolManager.Instance.ReleaseBall(nearCable);
        yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(5));
        for (int i = 0; i < 15; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(1));
        Assert.That((nearCable.Behavior as YellowBallBehavior).CurrentNetwork, Is.Null);

        // The machine takes what is left in the far cable, then stops
        for (int i = 0; i < 60; i++) yield return null;
        energy = machine.CurrentEnergy;
        Assert.That((farCable.Behavior as YellowBallBehavior).CurrentEnergy, Is.EqualTo(0f).Within(0.001f));
        for (int i = 0; i < 30; i++) yield return null;
        Assert.That(machine.CurrentEnergy, Is.EqualTo(energy));

        Object.Destroy(machine.gameObject);
        for (int i = 0; i < 15; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(0));

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MachinesLeaveNoTickSubscriberBehind()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        CreateManagers();
        yield return null;

        MachineEntity bumper = CreateMachine("Bumper", 0f);
        MachineEntity generator = CreateMachine("GeneratorMachine", 5f);
        yield return null;
        Assert.That(TickSubscribers(), Is.EqualTo(1), "only the generator uses ticks");

        Object.Destroy(bumper.gameObject);
        Object.Destroy(generator.gameObject);
        yield return null;
        yield return null;
        Assert.That(TickSubscribers(), Is.EqualTo(0));

        yield return new ExitPlayMode();
    }

    private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Prefabs + path);

    private static void CreateManagers()
    {
        Object.Instantiate(Load<GameObject>("Managers/BallPoolManager.prefab"));
        Object.Instantiate(Load<GameObject>("Managers/Energy&Tick.prefab"));
    }

    private static MachineEntity CreateMachine(string prefab, float x)
    {
        return Object.Instantiate(Load<GameObject>($"Machines/{prefab}.prefab"), new Vector3(x, 0f), Quaternion.identity).GetComponent<MachineEntity>();
    }

    private static BallEntity CreateCable(float x)
    {
        var data = AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/YellowBallSO.asset");
        return BallPoolManager.Instance.SpawnBall(data, new Vector2(x, 0f));
    }

    private static float ShownEnergy(IEnergyNode node) => PowerTickManager.Smooth(node.CurrentEnergy, node.LastTransfer);

    private static int ShownArcs()
    {
        ElectricArcs arcs = EnergyManager.Instance.GetComponentInChildren<ElectricArcs>();
        Assert.That(arcs.GetComponent<MeshRenderer>().enabled, Is.EqualTo(arcs.Count > 0));
        return arcs.Count;
    }

    private static int TickSubscribers()
    {
        FieldInfo field = typeof(PowerTickManager).GetField("OnPowerTick", BindingFlags.Instance | BindingFlags.NonPublic);
        return ((Delegate)field.GetValue(PowerTickManager.Instance))?.GetInvocationList().Length ?? 0;
    }
}
