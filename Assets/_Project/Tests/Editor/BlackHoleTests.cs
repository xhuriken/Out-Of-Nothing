using System.Collections;
using DG.Tweening;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Checks which balls the black hole acts on.
/// </summary>
public class BlackHoleTests
{
    private const int BallCount = 100;
    private const int MaxFrames = 100;

    private BlackHolePhysics _blackHole;
    private BallDataSO _redBall;

    /// <summary>
    /// Starts play mode with a black hole in the center and one physics step per frame.
    /// </summary>
    [UnitySetUp]
    public IEnumerator StartGame()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = Time.fixedDeltaTime;

        Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Managers/BallPoolManager.prefab"));
        _redBall = AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        _blackHole = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BlackHolePhysics>("Assets/_Project/Prefabs/Machines/BlackHole.prefab"), Vector3.zero, Quaternion.identity);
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
    /// Every ball in range is attracted, however many there are.
    /// </summary>
    [UnityTest]
    public IEnumerator Attraction_ActsOnEveryBallInRange()
    {
        for (int i = 0; i < BallCount; i++)
        {
            BallEntity ball = BallPoolManager.Instance.SpawnBall(_redBall, Quaternion.Euler(0f, 0f, i * 360f / BallCount) * Vector2.up * 2f);
            ball.Collider.isTrigger = true; // The balls share the same small ring: they must not push each other
        }

        for (int frame = 0; frame < MaxFrames && _blackHole.AttractedObjects.Count == 0; frame++)
        {
            yield return null;
        }

        Assert.AreEqual(BallCount, _blackHole.AttractedObjects.Count);
    }

    /// <summary>
    /// A ball that was eaten and came back from the pool elsewhere keeps the animation of its new life.
    /// </summary>
    [UnityTest]
    public IEnumerator EatenBall_StartsACleanLife()
    {
        BallEntity ball = BallPoolManager.Instance.SpawnBall(_redBall, Vector2.up * 2f);
        for (int frame = 0; frame < MaxFrames && !ball.IsAttracted; frame++)
        {
            yield return null;
        }
        Assert.IsTrue(ball.IsAttracted);

        _blackHole.GetComponent<BlackHole>().ConsumeEntity(ball.gameObject);
        _blackHole.enabled = false;
        Assert.AreSame(ball, BallPoolManager.Instance.SpawnBall(_redBall, Vector2.up * 50f));
        Tween spawnAnimation = ball.transform.DOScale(Vector3.one, 5f).From(Vector3.zero);
        yield return null;
        yield return null;

        Assert.IsTrue(spawnAnimation.IsActive(), "The black hole stopped the animation of the new ball");
        Assert.IsFalse(ball.IsAttracted, "The black hole still holds the new ball");
    }
}
