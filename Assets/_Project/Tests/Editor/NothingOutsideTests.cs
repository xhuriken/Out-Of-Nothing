using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// What Nothing does out of the game: it must always give back what it takes.
/// </summary>
public class NothingOutsideTests : BallPlayModeTests
{
    [Test]
    public void Year_EndsOnlyAtMidnight()
    {
        Assert.AreEqual(0, YearMeal.FindEndingYear(new DateTime(2026, 12, 31, 23, 59, 0), out _));
        Assert.AreEqual(2026, YearMeal.FindEndingYear(new DateTime(2026, 12, 31, 23, 59, 45), out DateTime midnight));
        Assert.AreEqual(new DateTime(2027, 1, 1), midnight);
        Assert.AreEqual(2026, YearMeal.FindEndingYear(new DateTime(2027, 1, 1, 0, 1, 0), out _));
        Assert.AreEqual(0, YearMeal.FindEndingYear(new DateTime(2027, 1, 1, 0, 5, 0), out _));
        Assert.AreEqual(0, YearMeal.FindEndingYear(new DateTime(2027, 6, 1), out _));
    }

    [Test]
    public void Icon_HasTheSizeWindowsWants()
    {
        byte[] icon = WindowIcon.Write(TaskbarFace.Draw(32, 1f, 1f), 32);
        Assert.AreEqual(40 + 32 * 32 * 4 + 32 * 4, icon.Length);
        Assert.AreEqual(64, BitConverter.ToInt32(icon, 8));
    }

    [Test]
    public void Icon_GrowsAndCloses()
    {
        int Count(float size, float open) => TaskbarFace.Draw(64, size, open).Count(pixel => pixel.a > 128);
        Assert.Greater(Count(1f, 1f), Count(0.4f, 1f));
        Assert.Greater(Count(1f, 1f), 4 * Count(1f, 0.06f));
    }

    [Test]
    public void Drawing_WorksWithoutAnyMachine()
    {
        Color32[] picture = new ChildDrawing(1).Draw(new List<DrawnThing>(), Vector2.zero, 1f, Vector2.zero);
        Assert.AreEqual(ChildDrawing.Width * ChildDrawing.Height, picture.Length);
        Assert.Greater(picture.Count(pixel => pixel.r > 200), 500);
    }

    [Test]
    public void Stream_RunsUntilItsLastLine()
    {
        string folder = System.IO.Path.Combine(Application.temporaryCachePath, "StreamTest");
        System.IO.Directory.CreateDirectory(folder);
        string file = System.IO.Path.Combine(folder, "2026-12-31 20-00-00.txt");
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "2026-12-30 20-00-00.txt"), "20:00:01.000: ==== Streaming Start ====\n");
            System.IO.File.WriteAllText(file, "20:00:01.000: OBS\n");
            Assert.IsEmpty(StreamWatch.FindStream(folder), "the one before is not read");
            System.IO.File.AppendAllText(file, "20:01:01.000: ==== Streaming Start ===============================================\n");
            string stream = StreamWatch.FindStream(folder);
            Assert.IsNotEmpty(stream);
            System.IO.File.AppendAllText(file, "20:02:01.000: ==== Streaming Stop ================================================\n");
            Assert.IsEmpty(StreamWatch.FindStream(folder));
            System.IO.File.AppendAllText(file, "20:03:01.000: ==== Streaming Start ===============================================\n");
            Assert.AreNotEqual(stream, StreamWatch.FindStream(folder));
        }
        finally
        {
            System.IO.Directory.Delete(folder, true);
        }
    }

    [Test]
    public void Form_PutsTheEdgeBackOnACircle()
    {
        Vector4 form = HolePose.GetForm(0.3f, 25f);
        for (int angle = 0; angle < 360; angle += 30)
        {
            Vector2 round = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            Vector2 edge = Quaternion.Euler(0f, 0f, 25f) * new Vector2(round.x, round.y * 0.3f);
            Vector2 back = edge + new Vector2(form.x * edge.x + form.y * edge.y, form.z * edge.x + form.w * edge.y);
            Assert.AreEqual(1f, back.magnitude, 0.001f);
        }
        Assert.AreEqual(Vector4.zero, HolePose.GetForm(1f, 0f));
    }

    [UnityTest]
    public IEnumerator Pose_GivesTheHoleBack()
    {
        BlackHole hole = Create("Machines/BlackHole", new Vector2(50f, 50f)).GetComponent<BlackHole>();
        hole.FinishAppearing();
        yield return null;

        float radius = hole.GRadius;
        HolePose pose = hole.gameObject.AddComponent<HolePose>();
        pose.CanPose = true;
        pose.Take(1.3f, 0.2f, 20f, 1f);
        yield return Play(0.8f);
        Assert.Less(hole.transform.localScale.y, 0.4f);
        Assert.AreEqual(radius, hole.GRadius, "only its look changes");

        yield return Play(3f);
        Assert.AreEqual(Vector3.one, hole.transform.localScale);

        pose.Take(1.3f, 0.2f, 20f, 10f);
        yield return Play(0.8f);
        pose.CanPose = false;
        yield return null;
        yield return null;
        Assert.AreEqual(Vector3.one, hole.transform.localScale, "something else needs it");
    }
}
