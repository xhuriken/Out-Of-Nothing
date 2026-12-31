using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Checks what the white ball sends to the shaders: a light that grows with its clicks, then a wave that ends with the zone at its new size.
/// </summary>
public class ZoneWaveTests : InputPlayModeBench
{
    private BallEntity CreateWhiteBall()
    {
        Spawn<GameZone>("Prefabs/Main/ZONE.prefab").SetSize(35.5f, 20f, 0.1f);
        return BallPoolManager.Instance.SpawnBall(Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/WhiteBallSo.asset"), new Vector2(6f, 2f));
    }

    private static float Heat => Shader.GetGlobalVector("_GroundHeat").z;
    private static float WaveSpeed => Shader.GetGlobalVector("_ZoneWave").z;

    [UnityTest]
    public IEnumerator TheGroundWarmsUpWithTheClicks_AndCoolsDownWithoutTheBall()
    {
        BallEntity ball = CreateWhiteBall();
        yield return null;

        ball.CountClick();
        yield return Wait(0.6f);
        float oneClick = Heat;
        Assert.That(oneClick, Is.GreaterThan(0f));

        for (int i = 0; i < 4; i++) ball.CountClick();
        yield return Wait(0.6f);
        Assert.That(Heat, Is.GreaterThan(oneClick * 3f));

        BallPoolManager.Instance.ReleaseBall(ball);
        yield return Wait(1f);
        Assert.That(Heat, Is.Zero);
    }

    [UnityTest]
    public IEnumerator TheWaveEnds_AndTheZoneHasItsNewSize()
    {
        BallEntity ball = CreateWhiteBall();
        yield return null;

        ball.Behavior.OnDuplicate(ball);
        Assert.That(WaveSpeed, Is.GreaterThan(0f));
        Assert.That(GameZone.Instance.TargetSize.y, Is.EqualTo(25f).Within(0.01f));

        yield return Wait(4f);
        Assert.That(WaveSpeed, Is.Zero);
        Assert.That(GameZone.Instance.Height, Is.EqualTo(25f).Within(0.01f));
        Assert.That(GameZone.Instance.Width / 2f, Is.EqualTo(Shader.GetGlobalVector("_ZoneWaveSizes").z).Within(0.01f), "the walls would jump at the end of the wave");
    }
}
