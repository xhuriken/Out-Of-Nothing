using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The piston: its plate on a spring, the energy of the hits and the yellow ball it makes.
/// </summary>
public class PistonTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator Plate_GoesDownWithTheBall_ThenThrowsItBack([Values(0f, 90f)] float angle)
    {
        PistonMachine piston = CreatePiston(angle);
        PistonHead head = piston.GetComponentInChildren<PistonHead>();
        Vector2 up = piston.transform.up;
        Vector3 rest = head.transform.localPosition;
        yield return null;
        Assert.IsFalse(head.enabled, "a piston at rest does nothing");

        BallEntity ball = Throw(piston, 15f);
        float deepest = 0f;
        for (float end = Time.time + 1.5f; Time.time < end;)
        {
            yield return new WaitForFixedUpdate();
            deepest = Mathf.Max(deepest, head.Depth);
            Assert.AreEqual(rest.x, head.transform.localPosition.x, 0.001f, "the plate left its rail");
            Assert.LessOrEqual(head.Depth, 1f);
        }

        Assert.That(deepest, Is.InRange(0.05f, 0.25f), "a normal ball barely pushes it");
        Assert.Greater(Vector2.Dot(ball.Rb.position, up), 4f);
        Assert.Less(Vector3.Distance(rest, head.transform.localPosition), 0.001f);
        Assert.IsFalse(head.enabled);
    }

    [UnityTest]
    public IEnumerator Energy_IsAQuestionOfForce()
    {
        Create("Main/ZONE");
        yield return null;
        float thrown = 0f, bumped = 0f, slowBrown = 0f, brown = 0f, empty = 0f;
        yield return Hit("RedBallSO", 15f, energy => thrown = energy);
        yield return Hit("RedBallSO", 22f, energy => bumped = energy);
        yield return Hit("BrownBallSO", 10f, energy => slowBrown = energy);
        yield return Hit("BrownBallSO", 20f, energy => brown = energy);
        yield return Hit("BrownBallSO", 20f, energy => empty = energy, isEmpty: true);
        Debug.Log($"[PistonTests] Energy of a hit: red at 15 {thrown:F1}, red at 22 (bumper) {bumped:F1}, brown at 10 {slowBrown:F1}, brown at 20 {brown:F1}");

        Assert.AreEqual(0f, thrown);
        Assert.That(bumped, Is.InRange(0.1f, 10f), "a bumper is just strong enough to show it is possible");
        Assert.That(slowBrown, Is.InRange(50f, 95f));
        Assert.AreEqual(100f, brown);
        Assert.AreEqual(100f, empty, "it waits for the next red ball");
    }

    [UnityTest]
    public IEnumerator Plate_ThrowsAnyBallBack_AsFastAsItCame([Values(5f, 10f, 15f)] float speed)
    {
        PistonMachine piston = CreatePiston(0f);
        yield return null;
        BallEntity ball = Throw(piston, speed);
        yield return Play(1.5f);

        Assert.That(ball.Rb.linearVelocity.y, Is.InRange(speed, speed * 1.2f));
    }

    [UnityTest]
    public IEnumerator BrownBall_BouncesForever_AndKeepsThePistonFull()
    {
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        yield return null;
        PistonMachine piston = CreatePiston(0f);
        piston.transform.position = new Vector3(0f, GameZone.Instance.MinY + 1.02f);
        BallCaptureHandler box = piston.GetComponent<BallCaptureHandler>();

        int hits = 0, fullHits = 0;
        piston.GetComponentInChildren<PistonHead>().Hit += _ =>
        {
            hits++;
            if (piston.CurrentEnergy == piston.MaxStorage) fullHits++;
        };
        // High enough to charge the piston from the first fall. From lower, it takes a few bounces to get there
        BallEntity brown = Spawn("BrownBallSO", piston.transform.position + new Vector3(0.3f, 8f));

        // A new red ball comes as soon as the box is empty
        PistonHead head = piston.GetComponentInChildren<PistonHead>();
        float nextRed = 0f, deepest = 0f, top = 0f;
        for (float end = Time.time + 10f; Time.time < end;)
        {
            yield return null;
            deepest = Mathf.Max(deepest, head.Depth);
            if (hits > 0) top = Mathf.Max(top, brown.Rb.position.y - GameZone.Instance.MinY);
            if (Time.time < nextRed || box.CapturedBall != null) continue;
            Spawn("RedBallSO", piston.transform.position + Vector3.left * 1.25f);
            nextRed = Time.time + 0.5f;
        }

        Assert.Greater(deepest, 0.8f, "it pushes the plate almost to the end");
        Assert.That(top, Is.InRange(6f, GameZone.Instance.Height / 2f), "past the middle of the zone, it would fall on the other side");
        Assert.Greater(hits, 6);
        Assert.AreEqual(hits, fullHits);
        Assert.That(CountBalls("YellowBall"), Is.InRange(2, 4), "one per measure");
        Assert.AreEqual(0.3f, brown.Rb.position.x, 0.05f, "it stays above the plate");
    }

    /// <summary>
    /// The brown ball does not bounce with the music, but the yellow balls come with it, wherever the red ones come from.
    /// </summary>
    [UnityTest]
    public IEnumerator Factory_GivesOneYellowBallPerMeasure([Values(4.5f, 6f, 9f)] float gap)
    {
        Create("Managers/Energy&Tick");
        Create("Main/ZONE");
        yield return null;
        PistonMachine piston = CreatePiston(0f);
        piston.transform.position = new Vector3(4f, GameZone.Instance.MinY + 1.02f);
        RedMaterialisatorMachine red = Create("Machines/RedMaterialisorMachine").GetComponent<RedMaterialisatorMachine>();
        red.transform.position = piston.transform.position + Vector3.left * gap;
        red.SetTestBall(UnityEditor.AssetDatabase.LoadAssetAtPath<BallDataSO>("Assets/_Project/Scripts/Entities/Balls/SO_Datas/RedBallSO.asset"));
        Spawn("BrownBallSO", piston.transform.position + new Vector3(0f, 7f));

        var strikes = new List<double>();
        float last = Mathf.Infinity;
        for (float end = Time.time + 24f; Time.time < end;)
        {
            yield return null;
            float since = piston.BeatsSinceStrike;
            if (since < last) strikes.Add(System.Math.Round(PowerTickManager.Instance.BeatTime - since));
            last = since;
        }

        Assert.Greater(strikes.Count, 5);
        for (int i = 1; i < strikes.Count; i++) Assert.AreEqual(PowerTickManager.BeatsPerMeasure, strikes[i] - strikes[i - 1], string.Join(" ", strikes));
    }

    [UnityTest]
    public IEnumerator SideHit_GivesNothing()
    {
        PistonMachine piston = CreatePiston(0f);
        yield return null;
        BallEntity ball = Spawn("RedBallSO", new Vector2(3f, 1.7f));
        ball.Rb.linearVelocity = Vector2.left * 15f;
        yield return Play(0.5f);

        Assert.AreEqual(0f, piston.CurrentEnergy);
        Assert.AreEqual(0f, piston.GetComponentInChildren<PistonHead>().Depth);
    }

    [UnityTest]
    public IEnumerator FullPiston_TurnsItsRedBallIntoAYellowOne()
    {
        Create("Managers/Energy&Tick");
        PistonMachine piston = CreatePiston(0f);
        Spawn("RedBallSO", new Vector2(1.2f, 0f));
        yield return Play(1f);
        Assert.AreEqual(0, CountBalls("YellowBall"));

        // It strikes once per measure
        piston.CurrentEnergy = piston.MaxStorage;
        yield return Play(3.5f);

        Assert.AreEqual(0, CountBalls("RedBall"));
        Assert.AreEqual(1, CountBalls("YellowBall"));
        Assert.AreEqual(0f, piston.CurrentEnergy);
        Assert.AreEqual(null, piston.GetComponent<BallCaptureHandler>().CapturedBall);
    }

    [UnityTest]
    public IEnumerator DraggedPiston_KeepsItsPlate_AndWorksAgain()
    {
        PistonMachine piston = CreatePiston(0f);
        PistonHead head = piston.GetComponentInChildren<PistonHead>();
        Vector3 rest = head.transform.localPosition;
        Throw(piston, 15f);
        while (!head.enabled) yield return null;

        piston.OnDragStart();
        for (int i = 0; i < 50; i++)
        {
            piston.OnDragUpdate(new Vector2(6f, 3f));
            yield return new WaitForFixedUpdate();
            Assert.Less(Vector3.Distance(rest, head.transform.localPosition), 0.001f);
        }
        piston.OnDragEnd();
        Assert.Greater(piston.transform.position.x, 3f);

        yield return Load(piston);
        Throw(piston, 24f);
        yield return Play(0.5f);
        Assert.Greater(piston.CurrentEnergy, 0f);
    }

    [UnityTest]
    public IEnumerator Arcs_StrikeTheSurfaceOfTheBall_WhileAHitChargesIt()
    {
        Create("Main/ZONE");
        PistonMachine piston = CreatePiston(0f);
        piston.transform.position = new Vector3(0f, GameZone.Instance.MinY + 1.02f); // A brown ball falls to the nearest wall
        yield return Load(piston);
        BallEntity red = piston.GetComponent<BallCaptureHandler>().CapturedBall;
        PistonHead head = piston.GetComponentInChildren<PistonHead>();
        ElectricArcs arcs = piston.GetComponentInChildren<ElectricArcs>();
        Assert.AreEqual(0, arcs.Count);

        Throw(piston, 10f, "BrownBallSO");
        while (!head.IsPressed || head.Depth < 0.1f) yield return null;
        yield return null;
        Assert.AreEqual(4, arcs.Count);
        var ends = new List<Vector4>();
        arcs.GetComponent<MeshFilter>().sharedMesh.GetUVs(0, ends);
        Assert.AreEqual(red.ColliderRadius, Vector2.Distance(ends[0], red.transform.position), 0.01f);

        while (head.IsPressed) yield return null;
        yield return Play(0.2f);
        Assert.Greater(piston.CurrentEnergy, 0f);
        Assert.AreEqual(0, arcs.Count, "the plate goes back up: nothing charges the ball");
    }

    [UnityTest]
    public IEnumerator Arcs_DoNotStrikeABallThatComesWhileThePlateGoesBack()
    {
        Create("Main/ZONE");
        PistonMachine piston = CreatePiston(0f);
        yield return null;
        PistonHead head = piston.GetComponentInChildren<PistonHead>();
        ElectricArcs arcs = piston.GetComponentInChildren<ElectricArcs>();
        BallEntity red = Spawn("RedBallSO", new Vector2(-6f, 0f));

        Throw(piston, 20f, "BrownBallSO");
        while (!head.IsPressed) yield return null;
        while (head.IsPressed) yield return null;
        Assert.Greater(head.Depth, 0.1f);
        Assert.IsTrue(piston.GetComponent<BallCaptureHandler>().Capture(red, piston.transform.position));
        for (float end = Time.time + 0.5f; Time.time < end;)
        {
            yield return null;
            Assert.AreEqual(0, arcs.Count);
        }
        Assert.Greater(piston.CurrentEnergy, 0f);
    }

    private static PistonMachine CreatePiston(float angle)
    {
        GameObject piston = Create("Machines/PistonMachine");
        piston.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        return piston.GetComponent<PistonMachine>();
    }

    /// <summary>
    /// Throws a ball at the plate, from above.
    /// </summary>
    private static BallEntity Throw(PistonMachine piston, float speed, string data = "RedBallSO")
    {
        Transform machine = piston.transform;
        BallEntity ball = Spawn(data, machine.position + machine.up * 4f + machine.right * 0.3f);
        ball.Rb.linearDamping = 0f;
        ball.Rb.linearVelocity = -machine.up * speed;
        return ball;
    }

    /// <summary>
    /// Gives the most energy a piston gets from one hit.
    /// </summary>
    private static IEnumerator Hit(string data, float speed, System.Action<float> onEnd, bool isEmpty = false)
    {
        PistonMachine piston = CreatePiston(0f);
        piston.transform.position = new Vector3(0f, GameZone.Instance.MinY + 1.02f);
        yield return null;
        if (!isEmpty) yield return Load(piston);

        float energy = 0f;
        piston.GetComponentInChildren<PistonHead>().Hit += _ => energy = Mathf.Max(energy, piston.CurrentEnergy);
        Throw(piston, speed, data);
        yield return Play(0.6f);

        onEnd(energy);
        Object.Destroy(piston.gameObject);
        foreach (BallEntity ball in Object.FindObjectsByType<BallEntity>(FindObjectsSortMode.None)) Object.Destroy(ball.gameObject);
        yield return null;
    }

    /// <summary>
    /// Puts a red ball in the box.
    /// </summary>
    private static IEnumerator Load(PistonMachine piston)
    {
        Spawn("RedBallSO", piston.transform.position + Vector3.left * 1.25f);
        yield return Play(0.8f);
        Assert.IsNotNull(piston.GetComponent<BallCaptureHandler>().CapturedBall);
    }
}
