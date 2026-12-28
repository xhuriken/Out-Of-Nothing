using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

/// <summary>
/// A machine that push balls on contact.
/// Requires no energy or storage.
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
    [SerializeField] private LayerMask _objectsLayerMask;
    [SerializeField] private Vector2 _localCenterOffset = new Vector2(0f, -0.4f);

    [Header("Animation Settings")]
    [SerializeField]
    [Tooltip("Child that grows when the bumper pushes. Never the root: the colliders must keep their shape.")]
    private Transform _visual;
    [SerializeField] private float _bumpScale = 1.15f;
    [SerializeField] private float _bumpDuration = 0.23f;

    // Time before the bumper can push the same ball again
    private const float PushCooldown = 0.2f;

    private PhysicsPriority _physicsPriority = PhysicsPriority.Machine;

    // Balls pushed a moment ago, the oldest first
    private readonly List<(BallEntity Ball, float Time)> _recentPushes = new List<(BallEntity Ball, float Time)>();

    public override bool IsDemanding => false;

    protected override void OnDrawGizmos()
    {
        // Bumper doesn't need energy connection radius gizmo, so we override it to do nothing.
    }

    protected override void Awake()
    {
        base.Awake();

        // Set default layer mask if not configured
        if (_objectsLayerMask == 0)
        {
            _objectsLayerMask = LayerMask.GetMask("Objects");
        }
    }

    /// <summary>
    /// Handles trigger with ball forwarded by proxy.
    /// </summary>
    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (!_isRunning || IsBeingDragged) return;

        if (partId == "Bumper" && collider.gameObject.TryGetComponent(out BallEntity ball))
        {
            Push(ball);
        }
    }

    /// <summary>
    /// Brings the ball to the center of the bumper, then throws it.
    /// </summary>
    private void Push(BallEntity ball)
    {
        // A ball about to split or used by a craft stays on its way. Any other ball is taken over, even from the machine that ejects it.
        if (ball.IsProcessing && ball.IsDuplicating) return;
        if (CraftingManager.Instance != null && CraftingManager.Instance.OwnsBall(ball)) return;

        if (WasJustPushed(ball)) return; // Cooldown active, prevent double-push
        _recentPushes.Add((ball, Time.time));

        if (IsOnScreen) PlayBump();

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
                // Restore physics state
                ball.Unlock();

                // Override velocity directly to the tip direction with repulsion force, resetting previous momentum
                Vector2 pushDirection = _pushDirectionMode == BumperPushDirection.BumperFacingUp ? transform.up : -transform.up;
                ball.Passport.RequestVelocity(pushDirection * _repulsionForce, _physicsPriority, VelocityMode.Override);
                ball.Behavior?.OnBumped(ball);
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

    /// <summary>
    /// Detects overlap with other objects on drop and triggers repulsion.
    /// </summary>
    public override void OnDragEnd()
    {
        base.OnDragEnd();
        CheckLayerCollisionAndRepulse();
    }

    private void CheckLayerCollisionAndRepulse()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        Collider2D[] hits = null;

        if (col is CircleCollider2D circle)
        {
            float radius = circle.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
            hits = Physics2D.OverlapCircleAll(transform.position, radius, _objectsLayerMask);
        }
        else if (col is PolygonCollider2D)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = true;
            filter.SetLayerMask(_objectsLayerMask);
            Collider2D[] results = new Collider2D[10];
            int count = col.Overlap(filter, results);
            hits = new Collider2D[count];
            for (int i = 0; i < count; i++)
            {
                hits[i] = results[i];
            }
        }
        else
        {
            Vector2 size = col.bounds.size;
            float angle = transform.eulerAngles.z;
            hits = Physics2D.OverlapBoxAll(transform.position, size, angle, _objectsLayerMask);
        }

        if (hits == null)
            return;

        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject != gameObject)
            {
                Debug.Log("Found collision with: " + hit.gameObject.name);
                RepulseDraggedWith(hit.gameObject);
                break;
            }
        }
    }

    private void RepulseDraggedWith(GameObject other)
    {
        Rigidbody2D myRb = GetComponent<Rigidbody2D>();
        if (myRb == null) return;

        bool thisWasKinematic = myRb.isKinematic;
        if (myRb.isKinematic)
        {
            SetMovable(true);
            Debug.Log(gameObject.name + " set to dynamic for dragged repulsion");
        }

        Vector2 repulseDirection = (transform.position - other.transform.position).normalized;
        if (repulseDirection == Vector2.zero)
        {
            repulseDirection = Random.insideUnitCircle.normalized;
        }

        Debug.Log("RepulseDraggedWith direction: " + repulseDirection);
        myRb.AddForce(repulseDirection * _repulsionForce, ForceMode2D.Impulse);

        StartCoroutine(ResetKinematicState(myRb, thisWasKinematic));
    }

    private IEnumerator ResetKinematicState(Rigidbody2D rb, bool originalState)
    {
        yield return new WaitForSeconds(0.15f);
        rb.linearVelocity = Vector2.zero;
        SetMovable(!originalState);
        Debug.Log("Reset " + rb.gameObject.name + " to isKinematic: " + originalState);
        CheckLayerCollisionAndRepulse();
    }
}
