using System.Collections;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Plays the stress scene at several sizes and writes the cost of a frame in the console.
/// Run it by hand before and after a change that touches balls, machines or electricity.
/// </summary>
[Explicit("Measure, about one minute. Run it by hand.")]
public class StressTests
{
    private const string ScenePath = "Assets/_Project/Tests/Stress/StressTest.unity";
    private const float SimulatedStep = 1f / 60f;
    private const int WarmUpFrames = 180;
    private const int MeasuredFrames = 600;

    /// <summary>
    /// Measures the game loop without rendering: scripts, physics and electricity.
    /// </summary>
    [UnityTest]
    public IEnumerator MeasureFrameCost()
    {
        // The game reads the mouse and the keyboard from its first frame: add them before the scene is loaded
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        AddMissingInputDevices();
        Time.captureDeltaTime = SimulatedStep;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;

        yield return Measure("default", 200, 20, 20, 50);
        yield return Measure("large", 400, 40, 40, 200);
        yield return Measure("cables only", 600, 0, 0, 0);
        yield return Measure("moving balls only", 0, 0, 0, 1000);

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// Unity without a window has no mouse and no keyboard, but the game reads both every frame.
    /// </summary>
    private static void AddMissingInputDevices()
    {
        if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
        if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
    }

    private static IEnumerator Measure(string name, int cables, int generators, int machines, int movingBalls)
    {
        var spawner = Object.FindAnyObjectByType<StressTestSpawner>();
        var settings = new SerializedObject(spawner);
        settings.FindProperty("_cableBallCount").intValue = cables;
        settings.FindProperty("_generatorCount").intValue = generators;
        settings.FindProperty("_machineCount").intValue = machines;
        settings.FindProperty("_movingBallCount").intValue = movingBalls;
        settings.ApplyModifiedPropertiesWithoutUndo();
        spawner.Respawn();
        for (int i = 0; i < WarmUpFrames; i++) yield return null;

        var costs = new double[MeasuredFrames];
        var watch = new Stopwatch();
        for (int i = 0; i < MeasuredFrames; i++)
        {
            watch.Restart();
            yield return null;
            costs[i] = watch.Elapsed.TotalMilliseconds;
        }

        MachineEntity[] consumers = Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None).Where(machine => machine is IEnergyConsumer).ToArray();
        int powered = consumers.Count(machine => machine.CurrentEnergy > 0f);
        int balls = Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None).Length;
        System.Array.Sort(costs);
        UnityEngine.Debug.Log($"[OUT] {name}: mean {costs.Average():F2} ms, p95 {costs[(int)(MeasuredFrames * 0.95f)]:F2} ms, max {costs[MeasuredFrames - 1]:F1} ms, {powered}/{consumers.Length} machines powered, {balls} balls");
    }
}
