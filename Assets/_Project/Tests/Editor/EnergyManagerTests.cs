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

    // At 60 frames per second, a bit more than a beat
    private const int FramesPerBeat = 42;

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
        for (int i = 0; i < FramesPerBeat && machine.Port.Pending == 0f; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(3));
        Assert.That(machine.CurrentEnergy, Is.EqualTo(0f), "the spark is on its way");
        Assert.That((nearCable.Behavior as YellowBallBehavior).Port.PassBeat, Is.LessThan((farCable.Behavior as YellowBallBehavior).Port.PassBeat), "from ball to ball");
        for (int i = 0; i < FramesPerBeat; i++) yield return null;
        Assert.That(machine.Port.ArrivalBeat, Is.GreaterThan(0d));

        // In the player's hand the machine gets nothing more than the spark on its way, and only its gray preview arc is left on it
        machine.OnDragStart();
        for (int i = 0; i < FramesPerBeat; i++) yield return null;
        double lastSpark = machine.Port.ArrivalBeat;
        for (int i = 0; i < 2 * FramesPerBeat; i++) yield return null;
        Assert.That(machine.Port.ArrivalBeat, Is.EqualTo(lastSpark));
        Assert.That(ShownArcs(), Is.EqualTo(3));

        machine.OnDragEnd();
        machine.CurrentEnergy = 0f;
        for (int i = 0; i < 2 * FramesPerBeat; i++) yield return null;
        Assert.That(machine.Port.ArrivalBeat, Is.GreaterThan(lastSpark));

        // Out of the screen the arcs are not drawn, but the energy still flows
        GameObject camera = new GameObject("Camera", typeof(Camera), typeof(CameraController));
        camera.GetComponent<Camera>().orthographic = true;
        camera.transform.position = new Vector3(500f, 0f);
        machine.CurrentEnergy = 0f;
        lastSpark = machine.Port.ArrivalBeat;
        for (int i = 0; i < 2 * FramesPerBeat; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(0));
        Assert.That(machine.Port.ArrivalBeat, Is.GreaterThan(lastSpark));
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
        machine.CurrentEnergy = 0f;
        for (int i = 0; i < 3 * FramesPerBeat; i++) yield return null;
        lastSpark = machine.Port.ArrivalBeat;
        Assert.That((farCable.Behavior as YellowBallBehavior).CurrentEnergy, Is.EqualTo(0f));
        for (int i = 0; i < 2 * FramesPerBeat; i++) yield return null;
        Assert.That(machine.Port.ArrivalBeat, Is.EqualTo(lastSpark));

        Object.Destroy(machine.gameObject);
        for (int i = 0; i < 15; i++) yield return null;
        Assert.That(ShownArcs(), Is.EqualTo(0));

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// With the real machines, the nearest ones strike once per measure and the third one, without any spark left, never does.
    /// </summary>
    [UnityTest]
    public IEnumerator TheNearestMachinesAreServedFirst()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        CreateManagers();
        yield return null;

        // Generator, ball, red, ball, red, ball, red: each machine is one ball farther than the last one
        CreateMachine("GeneratorMachine", 0f);
        MachineEntity[] machines = new MachineEntity[3];
        for (int i = 0; i < machines.Length; i++)
        {
            CreateCable(3f * (i + 1)).Rb.constraints = RigidbodyConstraints2D.FreezeAll;
            machines[i] = Object.Instantiate(Load<GameObject>("Machines/RedMaterialisorMachine.prefab"), new Vector3(3f * (i + 1), -2.5f), Quaternion.Euler(0f, 0f, -90f)).GetComponent<MachineEntity>();
        }

        // The yellow balls come full: their three sparks go first
        for (int i = 0; i < 8 * 4 * FramesPerBeat; i++) yield return null;
        int[] strikes = new int[machines.Length];
        float[] sinceStrike = new float[machines.Length];
        for (int frame = 0; frame < 4 * 4 * FramesPerBeat; frame++)
        {
            yield return null;
            for (int i = 0; i < machines.Length; i++)
            {
                if (machines[i].BeatsSinceStrike < sinceStrike[i]) strikes[i]++;
                sinceStrike[i] = machines[i].BeatsSinceStrike;
            }
        }
        Assert.That(strikes, Is.EqualTo(new[] { 4, 4, 0 }));
        Assert.That(machines[2].IsPowered, Is.False, "the player sees which one has no current");

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// The first factory of the player: the generator is enough, so the yellow ball never loses its spark.
    /// </summary>
    [UnityTest]
    public IEnumerator TheYellowBallStaysFull_WhenTheGeneratorIsEnough([Values("RedMaterialisorMachine", "LaserMachine")] string prefab)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        CreateManagers();
        yield return null;

        CreateMachine("GeneratorMachine", 0f);
        BallEntity ball = CreateCable(3.5f);
        ball.Rb.constraints = RigidbodyConstraints2D.FreezeAll;
        YellowBallBehavior cable = ball.Behavior as YellowBallBehavior;
        MachineEntity machine = CreateMachine(prefab, 7f);

        // It can help the machine start
        for (int i = 0; i < 4 * 4 * FramesPerBeat; i++) yield return null;
        Assert.That(machine.Port.ArrivalBeat, Is.GreaterThan(0d));
        for (int i = 0; i < 8 * 4 * FramesPerBeat; i++)
        {
            yield return null;
            Assert.That(cable.CurrentEnergy, Is.EqualTo(cable.MaxStorage), $"frame {i}");
        }
        if (machine is BeatMachine) Assert.That(machine.BeatsSinceStrike, Is.LessThan(4.5f), "it strikes in every measure");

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
