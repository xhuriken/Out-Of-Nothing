using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Checks how the shop acts on the balls around it.
/// </summary>
public class ShopTests
{
    private const int BallCount = 100;

    private BallDataSO _redBall;

    /// <summary>
    /// Starts play mode with a shop in the center and one physics step per frame.
    /// </summary>
    [UnitySetUp]
    public IEnumerator StartGame()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = Time.fixedDeltaTime;

        Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Managers/BallPoolManager.prefab"));
        _redBall = AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Machines/Shop.prefab"), Vector3.zero, Quaternion.identity);
        yield return null;
    }

    /// <summary>
    /// Leaves play mode.
    /// </summary>
    [UnityTearDown]
    public IEnumerator StopGame()
    {
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// Every ball in range is pushed away, however many there are.
    /// </summary>
    [UnityTest]
    public IEnumerator Repulsion_ActsOnEveryBallInRange()
    {
        var balls = new BallEntity[BallCount];
        for (int i = 0; i < BallCount; i++)
        {
            balls[i] = BallPoolManager.Instance.SpawnBall(_redBall, Quaternion.Euler(0f, 0f, i * 360f / BallCount) * Vector2.up * 2f);
            balls[i].Collider.isTrigger = true; // The balls share the same small ring: they must not push each other
        }

        for (int i = 0; i < 5; i++)
        {
            yield return null;
        }

        int pushed = balls.Count(ball => Vector2.Dot(ball.Rb.linearVelocity, ball.Rb.position) > 0f);
        Assert.AreEqual(BallCount, pushed);
    }
}
