using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// What a Clicker does to the ring of a ball. Its first click cracks it, each click opens the crack a bit more, and once the ball splits, both halves stay cut.
/// A Clicker never splits a cut ball again. The hand of the player still can, and the halves are cut too: only a machine makes a whole ball.
/// </summary>
public class BallCut
{
    // Half of the slit, in radians. It is narrow on the first click
    private const float FirstCrack = 0.05f;
    private const float Slit = 0.15f;

    // The two halves tear apart wide open, then only the slit is left
    private const float TornOpen = 0.9f;
    private const float CloseDuration = 0.4f;

    private readonly Disc _ring;
    private float _angle; // Of the middle of the slit, for the ring
    private float _half;

    /// <summary>
    /// True for a half of a ball that a Clicker split.
    /// </summary>
    public bool IsCut { get; private set; }

    /// <summary>
    /// True once a Clicker clicked the ball: whoever gives the last click, its halves will be cut.
    /// </summary>
    public bool IsCracked { get; private set; }

    public BallCut(Disc ring)
    {
        _ring = ring;
    }

    /// <summary>
    /// Makes the ring whole again, for a new ball.
    /// </summary>
    public void Reset()
    {
        if (!IsCut && !IsCracked) return;

        DOTween.Kill(this);
        IsCut = IsCracked = false;
        Show(0f);
    }

    /// <summary>
    /// Opens the crack, as far as the ball is on its way to split.
    /// </summary>
    /// <param name="side">Where the crack looks, in the world. It stays there for the next clicks.</param>
    /// <param name="progress">1 when the ball has all its clicks but one.</param>
    public void Crack(Vector2 side, float progress)
    {
        if (IsCut) return;
        if (!IsCracked) Face(side);

        IsCracked = true;
        Show(Mathf.Lerp(FirstCrack, Slit, progress));
    }

    /// <summary>
    /// Cuts the ring for good.
    /// </summary>
    /// <param name="side">Where the other half is, in the world.</param>
    /// <param name="isTorn">True to see the ring tear. False for a ball that was already cut before, in a save or in a machine.</param>
    public void Cut(Vector2 side, bool isTorn)
    {
        DOTween.Kill(this);
        Face(side);
        IsCut = true;
        IsCracked = false;
        if (isTorn) DOVirtual.Float(TornOpen, Slit, CloseDuration, Show).SetEase(Ease.OutCubic).SetTarget(this).SetLink(_ring.gameObject);
        else Show(Slit);
    }

    /// <summary>
    /// The ball gets a new rotation: its slit does not move for the player.
    /// </summary>
    /// <param name="turn">What the ball loses, in degrees.</param>
    public void KeepPlace(float turn)
    {
        _angle += turn * Mathf.Deg2Rad;
        Show(_half);
    }

    /// <summary>
    /// Shows a cut ring. The menus use it too.
    /// </summary>
    public static void ShowSlit(Disc ring, float angle, float half = Slit)
    {
        ring.Type = half > 0f ? DiscType.Arc : DiscType.Ring;
        if (half <= 0f) return;

        ring.ArcEndCaps = ArcEndCap.None;
        ring.AngRadiansStart = angle + half;
        ring.AngRadiansEnd = angle + 2f * Mathf.PI - half;
    }

    private void Face(Vector2 side) => _angle = Mathf.Atan2(side.y, side.x) - _ring.transform.eulerAngles.z * Mathf.Deg2Rad;

    private void Show(float half)
    {
        _half = half;
        ShowSlit(_ring, _angle, half);
    }
}
