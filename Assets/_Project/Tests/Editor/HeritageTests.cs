using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Checks what a world gives to the next one, and that the scene of the heritage never jumps.
/// </summary>
public class HeritageTests
{
    private static readonly HeritageTimeline.Start Start = new HeritageTimeline.Start
    {
        Aspect = 1.775f, Unit = 2f, View = 11f, Center = new Vector2(0.4f, 0f), Hole = 0.9f,
        Ball = new Vector2(-16f, -7f), NewBall = new Vector2(-8f, -3.5f), BallRadius = 0.36f
    };

    [TestCase(0, 1, 0d, 2)]
    [TestCase(0, 1, 999d, 3)]
    [TestCase(0, 1, 1000d, 4)]
    [TestCase(0, 1, 48210d, 5)]
    [TestCase(1, 5, 480000d, 11)]
    [TestCase(2, 11, 20d, 13)]
    public void EachWorldAddsItsDigitsToTheAppetite(int count, int before, double points, int after)
    {
        Assert.That(Heritage.GetAppetite(count, before, points), Is.EqualTo(after));
    }

    [Test]
    public void TheFirstBallStaysAwayFromTheHoleAndTheWalls()
    {
        Vector2 from = new Vector2(35.5f, 20f);
        Vector2 to = new Vector2(17.75f, 10f);
        for (float x = -35f; x <= 35f; x += 2.5f)
        {
            for (float y = -20f; y <= 20f; y += 2.5f)
            {
                Vector2 place = Heritage.GetNewPlace(new Vector2(x, y), from, to);
                Assert.That(place.magnitude, Is.GreaterThan(5.4f), $"from {x}, {y}");
                Assert.That(Mathf.Abs(place.x), Is.LessThan(to.x - 2.4f));
                Assert.That(Mathf.Abs(place.y), Is.LessThan(to.y - 2.4f));
            }
        }
    }

    [Test]
    public void OnlyTheFirstBallStays()
    {
        Heritage.Forget();
        SaveData data = new SaveData { points = 48210d, wish = 11, shopExists = true };
        data.balls.Add(new BallSaveData { ballDataId = "FirstBall", position = new Vector2(10f, 0f) });
        data.balls.Add(new BallSaveData { ballDataId = "BlueBall", position = new Vector2(11f, 1f) });
        data.machines.Add(new MachineSaveData { prefabName = "Generator", position = new Vector2(10f, -2f) });

        Heritage.Pass(data, 48210d, new Vector2(6f, 1f), new Vector3(35.5f, 20f, 0.1f), 0.5f);

        Assert.That(data.balls.ConvertAll(ball => ball.ballDataId), Is.EqualTo(new[] { "FirstBall" }));
        Assert.That(data.balls[0].position, Is.EqualTo(new Vector2(6f, 1f)));
        Assert.That(data.machines, Is.Empty);
        Assert.That(data.points, Is.Zero);
        Assert.That(data.appetite, Is.EqualTo(5));
        Assert.That(data.heritages, Is.EqualTo(1));
        Assert.That(data.wish, Is.EqualTo(11), "the player keeps what the wishes gave");
        Assert.That(data.shopExists, Is.False);
    }

    [Test]
    public void NothingJumps()
    {
        const float Step = 1f / 240f;
        HeritagePicture last = HeritageTimeline.Get(HeritageTimeline.Contact, Start);
        Assert.That(last.View, Is.EqualTo(Start.View), "the scene begins with the view of the game");
        Assert.That(last.Center, Is.EqualTo(Start.Center));
        Assert.That((Vector2)last.Ball, Is.EqualTo(Start.Ball / Start.Unit));
        Assert.That(last.Grip, Is.EqualTo(1f));
        for (float time = HeritageTimeline.Contact + Step; time < HeritageTimeline.End; time += Step)
        {
            HeritagePicture now = HeritageTimeline.Get(time, Start);
            Assert.That(Vector2.Distance(now.Ball, last.Ball), Is.LessThan(0.1f), $"place of the ball at {time}");
            Assert.That(now.Ball.z / last.Ball.z, Is.InRange(0.96f, 1.04f), $"size of the ball at {time}");
            Assert.That(now.View / last.View, Is.InRange(0.99f, 1.01f), $"view at {time}");
            Assert.That(Mathf.Abs(now.Shield - last.Shield), Is.LessThan(0.03f), $"shield at {time}");
            foreach ((float before, float after, string name) in new[]
            {
                (last.Light, now.Light, "light"), (last.Grip, now.Grip, "breath"), (last.Power, now.Power, "hole"), (last.Dim, now.Dim, "dark"), (last.ShieldLight, now.ShieldLight, "shield"),
                (last.Heat, now.Heat, "heat"), (last.Aura, now.Aura, "aura"), (last.Beat, now.Beat, "beat"), (last.Flash, now.Flash, "flash"), (last.Inside, now.Inside, "inside")
            })
            {
                Assert.That(Mathf.Abs(after - before), Is.LessThan(0.12f), $"{name} at {time}");
            }
            Assert.That(now.Flow, Is.GreaterThanOrEqualTo(last.Flow));
            last = now;
        }
        Assert.That(Vector2.Distance(last.Ball, Start.NewBall), Is.LessThan(0.001f));
        Assert.That(last.Ball.z, Is.EqualTo(1f).Within(0.001f));
    }
}
