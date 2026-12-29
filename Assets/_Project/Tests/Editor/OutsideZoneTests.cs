using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Checks that the rings around the zone leave on the ticks of the factory, and that the ground glitters when the black hole eats.
/// </summary>
public class OutsideZoneTests : InputPlayModeBench
{
    private Renderer _outside;
    private MaterialPropertyBlock _properties;

    private void CreateZone()
    {
        _outside = Spawn<GameZone>("Prefabs/Main/ZONE.prefab").GetComponentInChildren<OutsideZone>().GetComponent<Renderer>();
        _properties = new MaterialPropertyBlock();
    }

    private Vector2 ReadRings()
    {
        _outside.GetPropertyBlock(_properties);
        return _properties.GetVector("_Rings");
    }

    private float ReadGlitter()
    {
        _outside.GetPropertyBlock(_properties);
        return _properties.GetFloat("_Glitter");
    }

    [UnityTest]
    public IEnumerator RingsLeaveOnATick()
    {
        PowerTickManager ticks = Spawn<PowerTickManager>("Prefabs/Managers/Energy&Tick.prefab");
        CreateZone();
        yield return null;

        int born = 0;
        Vector2 rings = ReadRings();
        long tick = ticks.CurrentTickCount;
        for (float time = 0f; time < 12f; time += Time.captureDeltaTime)
        {
            yield return null;
            Vector2 now = ReadRings();
            Assert.That(now.x + now.y, Is.GreaterThanOrEqualTo(rings.x + rings.y - 0.0001f), "the rings never go back to the walls");
            if (now.y > rings.y)
            {
                born++;
                Assert.That(ticks.CurrentTickCount, Is.EqualTo(tick + 1), "a ring left between two ticks");
                Assert.That(now.x, Is.LessThan(0.02f));
            }
            rings = now;
            tick = ticks.CurrentTickCount;
        }
        Assert.That(born, Is.GreaterThanOrEqualTo(2));
    }

    [UnityTest]
    public IEnumerator GlitterGrowsWithTheMealsThenCalmsDown()
    {
        CreateZone();
        BlackHole blackHole = Spawn<BlackHole>("Prefabs/Machines/BlackHole.prefab");
        BallDataSO red = Load<BallDataSO>("Scripts/Entities/Balls/SO_Datas/RedBallSO.asset");
        yield return null;
        Assert.That(ReadGlitter(), Is.Zero);

        void Eat() => blackHole.ConsumeEntity(BallPoolManager.Instance.SpawnBall(red, Vector2.right * 5f).gameObject);

        Eat();
        yield return Wait(0.3f);
        float oneMeal = ReadGlitter();
        Assert.That(oneMeal, Is.InRange(0.03f, 0.2f));

        for (int i = 0; i < 120; i++)
        {
            Eat();
            yield return null;
        }
        Assert.That(ReadGlitter(), Is.InRange(oneMeal * 4f, 1f));

        yield return Wait(10f);
        Assert.That(ReadGlitter(), Is.LessThan(0.01f));
    }
}
