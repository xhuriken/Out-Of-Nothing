using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Plays the scene that is already full of factories: they must run by themselves and make the black hole grow.
/// </summary>
public class FactorySceneTests
{
    private const string ScenePath = "Assets/_Project/Scenes/TestUsines.unity";
    private const int PlayedFrames = 3000; // 50 seconds

    [UnityTest]
    public IEnumerator FactoriesMakeTheBlackHoleGrow()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        yield return StressFactoryMapTests.LoadScene(ScenePath);

        yield return PlayAndCheck();

        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static IEnumerator PlayAndCheck()
    {
        Assert.IsEmpty(Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include, FindObjectsSortMode.None), "This scene must never touch the save of the player");

        int errors = 0;
        void CountErrors(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log && type != LogType.Warning) errors++;
        }

        BlackHole blackHole = Object.FindAnyObjectByType<BlackHole>();
        float startRadius = blackHole.GRadius;
        Application.logMessageReceived += CountErrors;
        for (int i = 0; i < PlayedFrames; i++) yield return null;
        Application.logMessageReceived -= CountErrors;

        Assert.AreEqual(0, errors, "Errors in the console");
        MachineEntity[] consumers = Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None).Where(machine => machine is IEnergyConsumer).ToArray();
        Assert.IsNotEmpty(consumers);
        Assert.That(consumers.Where(machine => machine.CurrentNetwork == null || !machine.CurrentNetwork.HasProducers).Select(machine => $"{machine.name} {machine.Position}"), Is.Empty, "machines without power");
        Assert.Greater(blackHole.GRadius, startRadius * 1.5f, "The black hole does not grow");
    }
}
