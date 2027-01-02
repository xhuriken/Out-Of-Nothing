using System.Collections;
using NUnit.Framework;
using Shapes;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// What is under the score, in the real canvas: the pool of dust, and the notice of what the player just got.
/// </summary>
public class ScoreTests : BallPlayModeTests
{
    private const int RedBlue = 8; // Place in the journey
    private const float ComeTime = 2f;
    private const float LeaveTime = 7f;

    private NewsNotice _notice;
    private PowderPool _pool;

    [UnityTest]
    public IEnumerator Pool_FollowsTheWidthOfTheNumber()
    {
        yield return StartScore();
        float small = GetPool().size.x;
        float number = IncrementManager.Instance.GetComponent<TMP_Text>().textBounds.size.x;

        IncrementManager.Instance.SetPoints(123400d);
        yield return Play(ComeTime);
        float grown = IncrementManager.Instance.GetComponent<TMP_Text>().textBounds.size.x - number;
        Assert.Greater(grown, 50f);
        Assert.That(GetPool().size.x - small, Is.EqualTo(grown).Within(1f));

        IncrementManager.Instance.SetPoints(0d);
        yield return Play(ComeTime);
        Assert.That(GetPool().size.x, Is.EqualTo(small).Within(1f));
    }

    /// <summary>
    /// The balls that wait make a line, then the pool closes with the wish.
    /// </summary>
    [UnityTest]
    public IEnumerator Pool_HoldsTheSign_AndClosesWithIt()
    {
        yield return StartScore();
        float empty = GetPool().size.y;
        WishSign sign = Object.FindAnyObjectByType<WishSign>();
        WishManager wishes = Object.FindAnyObjectByType<WishManager>();
        Create("Machines/Shop", new Vector2(-50f, 50f));
        wishes.Restore(new SaveData { version = SaveData.CurrentVersion, wish = RedBlue, hasWishBegun = true });
        float end = Time.time + 15f;
        while (wishes.Current == null && Time.time < end) yield return null;
        yield return Play(ComeTime);
        Assert.AreEqual(WishKind.Order, wishes.Current.kind);
        Assert.Greater(sign.Extent.width, sign.Extent.height * 1.5f);
        Assert.Greater(GetPool().size.y, empty + 30f);

        // The shop that was born can still have its notice
        wishes.Restore(new SaveData { version = SaveData.CurrentVersion, wish = RedBlue, hasWishBegun = false });
        yield return Play(ComeTime);
        end = Time.time + 15f;
        while (_notice.Extent.width > 0f && Time.time < end) yield return null;
        yield return Play(ComeTime * 1.5f);
        Assert.IsFalse(sign.IsShown);
        Assert.That(GetPool().size.y, Is.EqualTo(empty).Within(1f));
    }

    [UnityTest]
    public IEnumerator News_GivenTogether_MakeOneNotice_ThatLeaves()
    {
        yield return StartScore();
        float empty = GetPool().size.x;
        _notice.Add(new News(Item("Balls/BlueBall"), Knowledge.Known, true));
        _notice.Add(new News(Item("Machines/Bumper"), Knowledge.Known, false));
        _notice.Add(new News(Item("Balls/BlueBall"), Knowledge.Known, true)); // Said twice, shown once
        _notice.Add(new News(Item("Balls/BrownBall"), Knowledge.Known, false));
        WishManager.MarkSeen(Item("Balls/BrownBall")); // Read before the notice comes
        yield return Play(ComeTime);
        Assert.AreEqual(2, _notice.GetComponentsInChildren<EntityLook>().Length);
        StringAssert.EndsWith("Rainbow Hole and Journal", _notice.GetComponentInChildren<TMP_Text>().text);
        Assert.Greater(GetPool().size.x, empty + 100f);

        yield return Play(LeaveTime);
        Assert.IsEmpty(_notice.GetComponentsInChildren<EntityLook>());
        Assert.That(GetPool().size.x, Is.EqualTo(empty).Within(1f));
    }

    [UnityTest]
    public IEnumerator Hint_IsGrey([Values(Knowledge.Hinted, Knowledge.Known)] Knowledge knowledge)
    {
        yield return StartScore();
        _notice.Add(new News(Item("Balls/BlueBall"), knowledge, false));
        yield return Play(ComeTime);
        Color color = _notice.GetComponentInChildren<EntityLook>().GetComponentInChildren<ShapeRenderer>().Color;
        Assert.AreEqual(knowledge == Knowledge.Hinted, Mathf.Approximately(color.r, color.b));
        StringAssert.EndsWith("Journal", _notice.GetComponentInChildren<TMP_Text>().text);
    }

    private IEnumerator StartScore()
    {
        GameObject canvas = CreateCanvasWithVoice();
        _notice = canvas.GetComponentInChildren<NewsNotice>();
        _pool = canvas.GetComponentInChildren<PowderPool>();
        yield return Play(ComeTime);
    }

    private Bounds GetPool()
    {
        Mesh mesh = _pool.canvasRenderer.GetMesh();
        mesh.RecalculateBounds();
        return mesh.bounds;
    }

    private static ItemData Item(string path) => AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/_Project/Scripts/Data/ItemData/{path}.asset");
}
