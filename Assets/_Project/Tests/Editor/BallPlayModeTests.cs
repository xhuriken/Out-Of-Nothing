using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Common base of the ball tests: an empty scene in play mode, with the ball pool and a steady frame time.
/// </summary>
public abstract class BallPlayModeTests
{
    protected const string Prefabs = "Assets/_Project/Prefabs/";
    private const string BallData = "Assets/_Project/Scripts/Entities/Balls/SO_Datas/";

    [UnitySetUp]
    public IEnumerator EnterEmptyScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        Create("Managers/BallPoolManager");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator LeaveScene()
    {
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// Instantiates a prefab of the project from its path under Prefabs.
    /// </summary>
    protected static GameObject Create(string prefab, Vector2 position = default)
    {
        return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab"), position, Quaternion.identity);
    }

    /// <summary>
    /// Spawns a ball from the pool, from the name of its data ("RedBallSO").
    /// </summary>
    protected static BallEntity Spawn(string data, Vector2 position = default)
    {
        return BallPoolManager.Instance.SpawnBall(AssetDatabase.LoadAssetAtPath<BallDataSO>(BallData + data + ".asset"), position);
    }

    /// <summary>
    /// Counts the balls of a type that are in the scene.
    /// </summary>
    protected static int CountBalls(string id)
    {
        int count = 0;
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            if (ball.Data.id == id) count++;
        }
        return count;
    }

    /// <summary>
    /// Lets the game run for a time.
    /// </summary>
    protected static IEnumerator Play(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
    }
}
