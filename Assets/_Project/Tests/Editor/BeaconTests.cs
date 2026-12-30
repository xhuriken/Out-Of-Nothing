using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The beacon: its beam, which purple balls it calls, and what it does with them.
/// </summary>
public class BeaconTests : BallPlayModeTests
{
    private const string Purple = "PurpleBallSO";

    [UnityTest]
    public IEnumerator PurpleBall_InTheBeam_LeavesByTheBack()
    {
        BeaconMachine beacon = CreateBeacon(Vector2.zero, 40f);
        yield return null;
        BallEntity ball = Spawn(Purple, new Vector2(-50f, 1f));
        ball.ReceiveClick();
        yield return Play(3f);

        Assert.AreEqual(30f, beacon.CurrentEnergy);
        Assert.IsFalse(ball.IsProcessing);
        Assert.AreEqual(0f, ball.Rb.position.y, 0.3f);
        Assert.Greater(ball.Rb.position.x, 2.5f);
        Assert.IsFalse(beacon.Watches(ball.Rb.position), "a second click would not call it back");
    }

    [UnityTest]
    public IEnumerator Beam_IsLongAndThin_AndTurnsWithTheMachine()
    {
        BeaconMachine beacon = CreateBeacon(Vector2.zero, 40f);
        yield return null;
        Assert.IsTrue(beacon.Watches(new Vector2(-59f, 1.4f)));
        Assert.IsFalse(beacon.Watches(new Vector2(-61f, 0f)), "too far");
        Assert.IsTrue(beacon.Watches(new Vector2(-6f, 1.4f)));
        Assert.IsFalse(beacon.Watches(new Vector2(-6f, 1.7f)), "on the side");
        Assert.IsFalse(beacon.Watches(new Vector2(6f, 0f)), "at the back");

        beacon.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
        Assert.IsTrue(beacon.Watches(new Vector2(6f, 0f)));

        // Only the antenna turns, by small steps
        beacon.transform.rotation = Quaternion.identity;
        beacon.OnDragStart();
        beacon.OnDragRotate(1f);
        yield return Play(0.3f);
        beacon.OnDragEnd();
        Assert.AreEqual(5f, beacon.transform.eulerAngles.z, 0.1f);
        Assert.AreEqual(0f, beacon.transform.Find("Core").eulerAngles.z, 0.1f);
    }

    [UnityTest]
    public IEnumerator Ground_ShowsTheBeam_OnlyWithEnergy()
    {
        BeaconMachine full = CreateBeacon(Vector2.zero, 40f);
        BeaconMachine empty = CreateBeacon(new Vector2(0f, 6f), 0f);
        yield return Play(0.6f);
        full.GetComponent<GroundBeam>().Write(0, out Vector4 _, out Vector4 fullShape, out Vector4 _, out Vector4 _);
        empty.GetComponent<GroundBeam>().Write(0, out Vector4 _, out Vector4 emptyShape, out Vector4 _, out Vector4 _);
        Assert.AreEqual(1f, fullShape.y, 0.01f);
        Assert.AreEqual(0f, emptyShape.y, 0.01f);
    }

    [UnityTest]
    public IEnumerator Aiming_StopsOnAFarClicker()
    {
        BeaconMachine beacon = CreateBeacon(Vector2.zero, 40f);
        ClickerMachine clicker = Create("Machines/ClickMachine", new Vector2(-50f, -6.7f)).GetComponent<ClickerMachine>();
        yield return null;
        beacon.OnDragStart();
        int steps = 0;
        while (!beacon.Watches(clicker.CapturePosition) && steps < 5)
        {
            beacon.OnDragRotate(1f);
            yield return Play(0.2f);
            steps++;
        }
        Assert.AreEqual(2, steps, "5 degrees, then the Clicker before 10");
        beacon.OnDragRotate(1f);
        yield return Play(0.2f);
        Assert.AreEqual(10f, beacon.transform.eulerAngles.z, 0.1f, "then the steps go on");
    }

    [UnityTest]
    public IEnumerator Mirror_BendsTheBeam_AndKeepsItsLength()
    {
        BeaconMachine beacon = CreateBeacon(Vector2.zero, 40f);
        Transform mirror = Create("Machines/MirrorMachine", new Vector2(-25f, 0f)).transform;
        mirror.rotation = Quaternion.Euler(0f, 0f, -45f);
        yield return null;
        Assert.IsTrue(beacon.Watches(new Vector2(-20f, 0f)));
        Assert.IsFalse(beacon.Watches(new Vector2(-30f, 0f)), "behind the mirror");
        Assert.IsTrue(beacon.Watches(new Vector2(-25f, 34f)));
        Assert.IsFalse(beacon.Watches(new Vector2(-25f, 36f)), "25 + 35 = 60");
        Assert.IsFalse(beacon.Watches(new Vector2(-24.5f, -1.2f)), "the corner behind the glass");

        // The other side of the glass is a mirror too
        mirror.rotation = Quaternion.Euler(0f, 0f, 45f);
        Assert.IsTrue(beacon.Watches(new Vector2(-25f, -34f)));
        Assert.IsFalse(beacon.Watches(new Vector2(-25f, 34f)));
    }

    [UnityTest]
    public IEnumerator TwoMirrorsFaceToFace_DoNotMakeAnEndlessBeam()
    {
        BeaconMachine beacon = CreateBeacon(Vector2.zero, 40f);
        Create("Machines/MirrorMachine", new Vector2(-8f, 0f)).transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Create("Machines/MirrorMachine", new Vector2(5f, 0f)).transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        yield return null;
        Assert.IsTrue(beacon.Watches(new Vector2(-6f, 0f)));
        Assert.IsTrue(beacon.Watches(new Vector2(3f, 0f)), "it comes back behind the antenna");
        Assert.IsFalse(beacon.Watches(new Vector2(-10f, 0f)));
    }

    [UnityTest]
    public IEnumerator Mirror_StopsWhenTheBeamGoesToAClicker()
    {
        BeaconMachine beacon = CreateBeacon(Vector2.zero, 40f);
        ClickerMachine clicker = Create("Machines/ClickMachine", new Vector2(-22f, 30f)).GetComponent<ClickerMachine>();
        MirrorMachine mirror = Create("Machines/MirrorMachine", new Vector2(-25f, 0f)).GetComponent<MirrorMachine>();
        mirror.transform.rotation = Quaternion.Euler(0f, 0f, -50f);
        yield return null;
        mirror.OnDragStart();
        int steps = 0;
        while (!beacon.Watches(clicker.CapturePosition) && steps < 8)
        {
            mirror.OnDragRotate(1f);
            yield return Play(0.2f);
            steps++;
        }
        Assert.IsTrue(beacon.Watches(clicker.CapturePosition));
    }

    [UnityTest]
    public IEnumerator InSeveralBeams_TheNearestOneWithEnergyCalls()
    {
        BeaconMachine near = CreateBeacon(new Vector2(4f, 0f), 10f);
        BeaconMachine far = CreateBeacon(new Vector2(9f, 0f), 40f);
        yield return null;
        Assert.AreEqual(near, BeaconMachine.FindCaller(Vector2.zero));
        near.Call();
        Assert.AreEqual(far, BeaconMachine.FindCaller(Vector2.zero), "the near one is empty");

        far.OnDragStart();
        Assert.IsNull(BeaconMachine.FindCaller(Vector2.zero), "in the hand, it calls nothing");
        far.OnDragEnd();
        Object.Destroy(far.gameObject);
        yield return null;
        Assert.IsNull(BeaconMachine.FindCaller(Vector2.zero));
    }

    [UnityTest]
    public IEnumerator SeveralBalls_AtOnce_AllGetOut()
    {
        CreateBeacon(Vector2.zero, 40f);
        yield return null;
        for (int i = 0; i < 4; i++) Spawn(Purple, new Vector2(-8f - i * 2f, 0f)).ReceiveClick();
        yield return Play(3f);

        Assert.AreEqual(4, CountBalls("PurpleBall"));
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            Assert.IsFalse(ball.IsProcessing);
            Assert.Greater(ball.Rb.position.x, 2.2f);
        }
    }

    [UnityTest]
    public IEnumerator Recipe_GivesTheMachine()
    {
        yield return null;
        CraftRecipeSO recipe = AssetDatabase.LoadAssetAtPath<CraftRecipeSO>("Assets/_Project/Scripts/Data/CraftData/Beacon.asset");
        Assert.IsNotNull(recipe.resultPrefab.GetComponent<BeaconMachine>());
        Assert.IsNotNull(recipe.shadowPrefab);
        Assert.AreEqual(3, recipe.requirements.Count);
    }

    /// <summary>
    /// No network here: the energy only goes down when a ball arrives.
    /// </summary>
    private static BeaconMachine CreateBeacon(Vector2 position, float energy)
    {
        BeaconMachine beacon = Create("Machines/BeaconMachine", position).GetComponent<BeaconMachine>();
        beacon.CurrentEnergy = energy;
        return beacon;
    }
}
