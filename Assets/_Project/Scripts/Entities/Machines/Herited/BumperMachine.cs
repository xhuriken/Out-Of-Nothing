using UnityEngine;
using System.Collections;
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
    [SerializeField] private Animator _animator;
    [SerializeField] private string _bumpTriggerName = "Bump";
    [SerializeField] private float _animationSpeed = 1.0f;

    private PhysicsPriority _physicsPriority = PhysicsPriority.Machine;

    private readonly System.Collections.Generic.Dictionary<BallEntity, float> _lastPushTimes = new System.Collections.Generic.Dictionary<BallEntity, float>();

    public override bool IsDemanding => false;

    protected override void OnDrawGizmos()
    {
        // Bumper doesn't need energy connection radius gizmo, so we override it to do nothing.
    }

    protected override void Awake()
    {
        base.Awake();
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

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
        // A ball about to split stays on the spot. Any other ball is taken over, even from the machine that ejects it.
        if (ball.IsProcessing && ball.IsDuplicating) return;

        PrunePushTimes();
        if (_lastPushTimes.TryGetValue(ball, out float lastTime) && Time.time - lastTime < 0.2f)
        {
            return; // Cooldown active, prevent double-push
        }
        _lastPushTimes[ball] = Time.time;

        if (_animator != null)
        {
            _animator.speed = _animationSpeed;
            _animator.SetTrigger(_bumpTriggerName);
        }

        // Lock physics state
        if (ball.IsProcessing) ball.Free();
        ball.IsProcessing = true;
        ball.Passport.SetLockState(true);

        // Smoothly center the ball
        ball.transform.DOMove(transform.TransformPoint(_localCenterOffset), 0.08f)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Restore physics state
                ball.Unlock();

                // Override velocity directly to the tip direction with repulsion force, resetting previous momentum
                Vector2 pushDirection = _pushDirectionMode == BumperPushDirection.BumperFacingUp ? transform.up : -transform.up;
                ball.Passport.RequestVelocity(pushDirection * _repulsionForce, _physicsPriority, VelocityMode.Override);
            });
    }

    private void PrunePushTimes()
    {
        float now = Time.time;
        var keysToRemove = new System.Collections.Generic.List<BallEntity>();
        foreach (var kvp in _lastPushTimes)
        {
            if (kvp.Key == null || now - kvp.Value > 1.0f)
            {
                keysToRemove.Add(kvp.Key);
            }
        }
        foreach (var key in keysToRemove)
        {
            _lastPushTimes.Remove(key);
        }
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
            myRb.isKinematic = false;
            myRb.bodyType = RigidbodyType2D.Dynamic;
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
        rb.isKinematic = originalState;
        rb.bodyType = originalState ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        Debug.Log("Reset " + rb.gameObject.name + " to isKinematic: " + originalState);
        CheckLayerCollisionAndRepulse();
    }

    protected override void OnTickExecuted()
    {
        // Bumper doesn't need tick executions (doesn't consume or generate energy over ticks)
    }
}
