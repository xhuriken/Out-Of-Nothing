using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The circle of the black hole: nothing out of it is ever reached, and each push makes more room than it takes.
/// </summary>
public class BlackHolePushTests : BallPlayModeTests
{
    private const float Limit = 5f;
    private const float MaxShift = 1.6f;

    [Test]
    public void AGroupOnOneSide_MovesAsOneBlock()
    {
        Vector2[] shifts = PushPlan.GetShifts(new[] { new Vector2(5.5f, 0f), new Vector2(9f, 1f), new Vector2(8f, -3f) }, new[] { 1f, 1f, 1f }, Limit, MaxShift);
        Assert.AreEqual(shifts[0], shifts[1]);
        Assert.AreEqual(shifts[0], shifts[2]);
        Assert.Less(Vector2.Angle(Vector2.right, shifts[0]), 1f);
        Assert.Less(shifts[0].magnitude, 0.75f, "no farther than it has to");
    }

    [Test]
    public void AGroupAllAround_GoesAwayFromTheHole()
    {
        Vector2[] places = { Vector2.right * 5.5f, Vector2.left * 5.5f, Vector2.up * 5.5f, Vector2.down * 9f };
        Vector2[] shifts = PushPlan.GetShifts(places, new[] { 1f, 1f, 1f, 1f }, Limit, MaxShift);
        for (int i = 0; i < places.Length; i++)
        {
            Assert.Less(Vector2.Angle(places[i], shifts[i]), 0.1f);
            Assert.GreaterOrEqual((places[i] + shifts[i]).magnitude - 1f, Limit);
        }
    }

    [Test]
    public void OutOfTheCircle_NothingMoves()
    {
        Assert.IsNull(PushPlan.GetShifts(new[] { Vector2.right * 6.5f }, new[] { 1f }, Limit, MaxShift));
    }

    [UnityTest]
    public IEnumerator Push_MovesWhatIsInTheWay_AndGivesRoom()
    {
        Create("Managers/Energy&Tick");
        GameZone zone = Create("Main/ZONE").GetComponent<GameZone>();
        BlackHole hole = Create("Machines/BlackHole").GetComponent<BlackHole>();
        float limit = hole.Room.Limit;
        Transform near = Create("Machines/SmallBatteryMachine", Vector2.right * (limit + 1.1f)).transform;
        Transform beside = Create("Machines/SmallBatteryMachine", Vector2.right * (limit + 3.3f)).transform;
        Transform far = Create("Machines/SmallBatteryMachine", new Vector2(-12f, 5f)).transform;
        yield return Play(0.3f);
        Assert.AreEqual(limit + 1.1f, near.position.x, 0.01f, "out of the circle, nothing pulls it");

        float height = zone.Height;
        int price = WhiteBallBehavior.CountAll();
        hole.GRadius = hole.StartRadius + 1.01f;
        yield return Play(2.5f);

        Assert.AreEqual(1, hole.Room.Stage);
        Assert.AreEqual(limit + 1f, hole.Room.Limit, 0.001f);
        Assert.Greater(near.position.x - 1.05f, hole.Room.Limit);
        Assert.AreEqual(2.2f, beside.position.x - near.position.x, 0.02f, "the block keeps its shape");
        Assert.AreEqual(-12f, far.position.x, 0.001f);
        Assert.Greater((zone.Height - height) / 2f, 1f, "the walls go back more than the circle");
        Assert.AreEqual(price, WhiteBallBehavior.CountAll(), "a push does not make the white ball more expensive");
    }

    [UnityTest]
    public IEnumerator Growth_IsTheSameSurfaceForEachMeal()
    {
        BlackHole hole = Create("Machines/BlackHole").GetComponent<BlackHole>();
        yield return null;
        Assert.AreEqual(1.5f, hole.GetRadiusAfter(200f), 0.06f, "like before at the start");
        Assert.AreEqual(hole.GetRadiusAfter(3385f), hole.ConvertOldRadius(17.425f), 0.01f, "an old save keeps its meals");
        Assert.AreEqual(6f, hole.ConvertOldRadius(17.425f), 0.1f);
    }
}
