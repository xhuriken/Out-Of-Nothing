using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

/// <summary>
/// A machine that push balls on contact.
/// Requires no energy or storage. It also works in the hand of the player.
/// Its solid collider only stops machines (Exclude Layers on the prefab): balls go through it and meet the "Bumper" trigger.
/// </summary>
public class BumperMachine : MachineEntity
{
    public enum BumperPushDirection
    {
        BumperFacingUp,
        BumperFacingDown
    }

    [Header("Bumper Settings")]
    [SerializeField] private float _repulsionForce = 10f;
    [SerializeField] private BumperPushDirection _pushDirectionMode = BumperPushDirection.BumperFacingDown;
    [SerializeField] private Vector2 _localCenterOffset = new Vector2(0f, -0.4f);

    [Header("Animation Settings")]
    [SerializeField]
    [Tooltip("Child that grows when the bumper pushes. Never the root: the colliders must keep their shape.")]
    private Transform _visual;
    [SerializeField] private float _bumpScale = 1.15f;
    [SerializeField] private float _bumpDuration = 0.23f;

    // Time before the bumper can push the same ball again
    private const float PushCooldown = 0.2f;

    // Balls pushed a moment ago, the oldest first
    private readonly List<(BallEntity Ball, float Time)> _recentPushes = new List<(BallEntity Ball, float Time)>();

    public override bool IsDemanding => false;

    /// <summary>
    /// Direction the balls leave in.
    /// </summary>
    public Vector2 PushDirection => _pushDirectionMode == BumperPushDirection.BumperFacingUp ? transform.up : -transform.up;

    protected override void OnDrawGizmos()
    {
        // Bumper doesn't need energy connection radius gizmo, so we override it to do nothing.
    }

    /// <summary>
    /// Handles trigger with ball forwarded by proxy.
    /// </summary>
    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (partId == "Bumper" && collider.gameObject.TryGetComponent(out BallEntity ball))
        {
            Push(ball);
        }
    }

    /// <summary>
    /// Pushes a ball that was already there: the bumper was put on it, or it came back during the cooldown.
    /// </summary>
    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// Brings the ball to the center of the bumper, then throws it.
    /// </summary>
    /// <param name="isComingBack">True if the ball surely comes back from its last push: it needs no cooldown.</param>
    public void Push(BallEntity ball, bool isComingBack = false)
    {
        if (ball.IsUnmovable) return;
        if (ball.Behavior is BlackBallBehavior black && black.IsRaging) return; // Too heavy: it eats the bumper

        // A ball about to split or used by a craft stays on its way. Any other ball is taken over, even from the machine that ejects it.
        if (ball.IsProcessing && ball.IsDuplicating) return;
        if (CraftingManager.Instance != null && CraftingManager.Instance.OwnsBall(ball)) return;

        if (WasJustPushed(ball) && !isComingBack) return; // Cooldown active, prevent double-push
        _recentPushes.Add((ball, Time.time));

        if (ShowsMotion) PlayBump();

        // The player cannot hold it back
        GameInputManager.Instance?.ForceDrop(ball);

        // Lock physics state
        if (ball.IsProcessing) ball.Free();
        ball.IsProcessing = true;
        ball.Passport.SetLockState(true);

        // Smoothly center the ball
        ball.transform.DOMove(transform.TransformPoint(_localCenterOffset), 0.08f)
            .SetEase(Ease.OutQuad)
            .SetRecyclable(true)
            .OnComplete(() =>
            {
                Vector2 pushDirection = PushDirection;
                ball.Throw(pushDirection * _repulsionForce);
                ball.Behavior?.OnBumped(ball, pushDirection);
            });
    }

    private bool WasJustPushed(BallEntity ball)
    {
        while (_recentPushes.Count > 0 && Time.time - _recentPushes[0].Time >= PushCooldown) _recentPushes.RemoveAt(0);

        for (int i = 0; i < _recentPushes.Count; i++)
        {
            if (ReferenceEquals(_recentPushes[i].Ball, ball)) return true;
        }
        return false;
    }

    /// <summary>
    /// The bumper grows, then takes its normal size again.
    /// </summary>
    private void PlayBump()
    {
        _visual.DOKill();
        _visual.localScale = Vector3.one;
        _visual.DOScale(_bumpScale, _bumpDuration / 2f).SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo).SetRecyclable(true);
    }

    protected override void OnDisable()
    {
        _visual.DOKill();
        _visual.localScale = Vector3.one;
        base.OnDisable();
    }
}
