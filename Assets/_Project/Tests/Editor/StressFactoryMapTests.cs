using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Plays the factory map: its networks must stay separate and its balls must reach the black hole.
/// </summary>
public class StressFactoryMapTests
{
    private const float SimulatedStep = 1f / 60f;
    // The first blue balls need about ten seconds to be made and to arrive
    private const int PlayedFrames = 1500;

    [UnityTest]
    public IEnumerator FactoriesFeedTheBlackHole()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        yield return LoadScene(StressBuild.ScenePath);

        yield return PlayAndCheck();

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// Loads a scene of the game in play mode, at a fixed frame rate. The caller puts Time.captureDeltaTime back to 0.
    /// </summary>
    internal static IEnumerator LoadScene(string path)
    {
        // The game reads the mouse and the keyboard from its first frame: add them before the scene is loaded
        if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
        if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
        Time.captureDeltaTime = SimulatedStep;
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
        while (!load.isDone) yield return null;
        yield return null;
    }

    private static IEnumerator PlayAndCheck()
    {
        MachineEntity[] machines = Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None);
        int swallowed = 0;
        Object.FindAnyObjectByType<BlackHole>().OnRadiusChanged += _ => swallowed++;
        for (int i = 0; i < PlayedFrames; i++) yield return null;

        Assert.IsTrue(machines.All(machine => machine != null), "The black hole swallowed a machine");
        MachineEntity[] generators = machines.Where(machine => machine is IEnergyProducer).ToArray();
        MachineEntity[] consumers = machines.Where(machine => machine is IEnergyConsumer).ToArray();
        // Two generators per line, and one network per line
        var networks = new HashSet<EnergyNetwork>(consumers.Select(machine => machine.CurrentNetwork));
        Assert.AreEqual(generators.Length / 2, networks.Count);
        Assert.IsTrue(networks.All(network => network.HasProducers), "A line has no generator");
        Assert.IsTrue(consumers.All(machine => machine.LastTransfer > EnergyNetwork.Tolerance || machine.CurrentEnergy >= machine.MaxStorage - 0.001f), "A machine lacks energy");
        Assert.Greater(swallowed, networks.Count);
    }
}
