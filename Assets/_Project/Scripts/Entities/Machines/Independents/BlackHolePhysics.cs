using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Data representing an object currently attracted by the black hole.
/// </summary>
public struct AttractedObjectData
{
    /// <summary>
    /// How deep the object is in the attraction zone (0 at the outer edge, 1 at the event horizon).
    /// </summary>
    public float Depth;

    /// <summary>
    /// The BallEntity component of the attracted object, if it is a ball.
    /// </summary>
    public BallEntity Ball;

    /// <summary>
    /// The Shop component of the attracted object, if it is the shop.
    /// </summary>
    public Shop Shop;

    /// <summary>
    /// The MachineEntity component of the attracted object, if it is a machine.
    /// </summary>
    public MachineEntity Machine;
}

/// <summary>
/// Handles gravity attraction forces and event horizon consumption for the BlackHole.
/// </summary>
public class BlackHolePhysics : MonoBehaviour
{
    [Header("Physics Settings")]
    [SerializeField]
    [Tooltip("The force applied to pull objects toward the center.")]
    private float _attractForce = 30f;

    [SerializeField]
    [Tooltip("The offset added to the event horizon radius to define the outer attraction range.")]
    private float _attractRadiusOffset = 2f;

    [SerializeField]
    [Tooltip("Defines which layers the black hole can interact with (e.g., Balls, Machines).")]
    private LayerMask _targetLayerMask;

    // A ball is easier to pull than a machine
    private const float BallPull = 1.5f;

    private BlackHole _blackHole;
    private ContactFilter2D _targetFilter;
    private readonly List<Collider2D> _collidersInRange = new List<Collider2D>();
    private readonly HashSet<Rigidbody2D> _processedBodies = new HashSet<Rigidbody2D>();
    private readonly Dictionary<Transform, AttractedObjectData> _attractedObjectsThisFrame = new Dictionary<Transform, AttractedObjectData>();

    /// <summary>
    /// Gets the list of attracted objects and their capture depth during this frame.
    /// </summary>
    public IReadOnlyDictionary<Transform, AttractedObjectData> AttractedObjects => _attractedObjectsThisFrame;

    /// <summary>
    /// Exposes the attraction radius offset.
    /// </summary>
    public float AttractRadiusOffset => _attractRadiusOffset;

    /// <summary>
    /// Gets or sets how far the attraction goes: 1 for its whole range. At 0 the hole attracts and eats nothing, as in its birth.
    /// </summary>
    public float Reach { get; set; } = 1f;

    /// <summary>
    /// Gets the width of the attraction zone around the event horizon, now.
    /// </summary>
    public float AttractWidth => _attractRadiusOffset * Reach;

    /// <summary>
    /// How hard it pulls a free ball at a place. Zero out of its reach.
    /// </summary>
    public Vector2 GetPull(Vector2 place, float ballRadius)
    {
        Vector2 way = (Vector2)transform.position - place;
        float distance = way.magnitude;
        float range = AttractWidth;
        if (range <= 0f || distance <= 0f || distance - ballRadius > _blackHole.GRadius + range) return Vector2.zero;

        float depth = 1f - Mathf.Clamp01((distance - ballRadius - _blackHole.GRadius) / range);
        return way / distance * (_attractForce * BallPull * depth);
    }

    /// <summary>
    /// Initializes reference to the core BlackHole component and the filter of the range query.
    /// </summary>
    private void Awake()
    {
        _blackHole = GetComponent<BlackHole>();
        _targetFilter.SetLayerMask(_targetLayerMask);
        _targetFilter.useTriggers = Physics2D.queriesHitTriggers;
    }

    /// <summary>
    /// Forgets the attracted objects: nothing is attracted while this component is off.
    /// </summary>
    private void OnDisable()
    {
        _attractedObjectsThisFrame.Clear();
    }

    /// <summary>
    /// Processes physical attraction force and event horizon checks on target entities.
    /// </summary>
    private void FixedUpdate()
    {
        if (_blackHole == null || Reach <= 0f)
        {
            _attractedObjectsThisFrame.Clear();
            return;
        }

        float gRadius = _blackHole.GRadius;
        float currentAttractRadius = _blackHole.OverrideAttractShader ? _blackHole.CurrentAttractPhysicsRadius : (gRadius + AttractWidth);
        Vector2 center = transform.position;
        Physics2D.OverlapCircle(center, currentAttractRadius, _targetFilter, _collidersInRange);

        _attractedObjectsThisFrame.Clear();
        _processedBodies.Clear();

        foreach (Collider2D col in _collidersInRange)
        {
            Rigidbody2D targetRb = col.attachedRigidbody;

            // A body with several colliders is processed once
            if (targetRb == null || !_processedBodies.Add(targetRb))
            {
                continue;
            }

            // Nightmare Ball is completely immune to the black hole attraction and consumption
            bool isBall = targetRb.TryGetComponent(out BallEntity ball);
            if (isBall && ball.IsUnmovable)
            {
                continue;
            }

            // Once it ate one and was sorry, a black ball that comes by itself is safe. The player can still throw it
            if (isBall && ball.Behavior is BlackBallBehavior && !ball.IsFromHand && NothingVoice.HasTold("black"))
            {
                continue;
            }

            // A lit Sun is too big for it: the quasar deals with it
            if (!isBall && targetRb.TryGetComponent(out SunMachine sun) && !sun.IsCold)
            {
                continue;
            }

            Vector2 direction = center - targetRb.position;
            float distanceToCenter = direction.magnitude;
            float distanceToEdge = Vector2.Distance(center, col.ClosestPoint(center));

            // Consume only if the center has crossed the event horizon
            if (distanceToCenter <= gRadius)
            {
                _blackHole.ConsumeEntity(targetRb.gameObject);
            }
            // Attract if the edge has entered the attraction zone. A ball of a craft does not move
            else if (distanceToEdge <= currentAttractRadius && !(isBall && ball.IsFrozen))
            {
                AttractEntity(targetRb, isBall, direction, distanceToEdge, gRadius, currentAttractRadius);

                Shop shop = null;
                MachineEntity machine = null;
                if (!isBall && !targetRb.TryGetComponent(out shop)) targetRb.TryGetComponent(out machine);

                // Track for visual glitch
                float range = currentAttractRadius - gRadius;
                if (range > 0f)
                {
                    float distanceFromHorizon = distanceToEdge - gRadius;
                    float depth = 1f - Mathf.Clamp01(distanceFromHorizon / range);
                    _attractedObjectsThisFrame[targetRb.transform] = new AttractedObjectData 
                    { 
                        Depth = depth, 
                        Ball = ball, 
                        Shop = shop,
                        Machine = machine
                    };
                }
            }
        }
    }

    /// <summary>
    /// Applies a gravitational pull to the target.
    /// </summary>
    private void AttractEntity(Rigidbody2D targetRb, bool isBall, Vector2 direction, float distanceToEdge, float gRadius, float attractRadius)
    {
        float distanceToCenter = direction.magnitude;
        if (distanceToCenter <= 0f)
        {
            return;
        }

        Vector2 pullDirection = direction / distanceToCenter;
        
        float range = attractRadius - gRadius;
        if (range <= 0f)
        {
            return;
        }

        float distanceFromHorizon = distanceToEdge - gRadius;
        float forceMultiplier = 1f - Mathf.Clamp01(distanceFromHorizon / range);

        if (targetRb.bodyType == RigidbodyType2D.Kinematic)
        {
            float pullSpeed = _attractForce * forceMultiplier * 0.1f;
            Vector2 targetPos = Vector2.MoveTowards(targetRb.position, transform.position, pullSpeed * Time.fixedDeltaTime);
            targetRb.MovePosition(targetPos);
        }
        else
        {
            float force = _attractForce * forceMultiplier;

            if (isBall)
            {
                force *= BallPull;
            }

            targetRb.AddForce(pullDirection * force, ForceMode2D.Force);
        }
    }

    /// <summary>
    /// Draws wire sphere gizmos for general debugging.
    /// </summary>
    private void OnDrawGizmos()
    {
        if (_blackHole == null)
        {
            _blackHole = GetComponent<BlackHole>();
        }
        if (_blackHole == null)
        {
            return;
        }

        float gRadius = _blackHole.GRadius;
        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, gRadius);

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.2f);
        float attractRadius = _blackHole.OverrideAttractShader ? _blackHole.CurrentAttractPhysicsRadius : (gRadius + _attractRadiusOffset);
        Gizmos.DrawWireSphere(transform.position, attractRadius);
    }

    /// <summary>
    /// Draws wire sphere gizmos when selected.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (_blackHole == null)
        {
            _blackHole = GetComponent<BlackHole>();
        }
        if (_blackHole == null)
        {
            return;
        }

        float gRadius = _blackHole.GRadius;
        Gizmos.color = new Color(0f, 1f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, gRadius);

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.5f);
        float attractRadius = _blackHole.OverrideAttractShader ? _blackHole.CurrentAttractPhysicsRadius : (gRadius + _attractRadiusOffset);
        Gizmos.DrawWireSphere(transform.position, attractRadius);
    }
}
