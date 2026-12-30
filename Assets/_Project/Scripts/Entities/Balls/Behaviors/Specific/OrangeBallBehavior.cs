using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The orange ball: each click turns it into a rocket. It trembles, flies very fast in a random direction, then runs out of fuel.
/// A bumper launches it again, in its own direction.
/// In flight it bounces on walls and machines, and pushes the other balls out of its way.
/// With points won in a pinball, it is a jackpot: a big golden ball that only the black hole can take.
/// </summary>
[Serializable]
public class OrangeBallBehavior : BallBehavior
{
    private enum Phase { Rest, Ignition, Flight }

    [Header("Rocket")]
    [SerializeField]
    [Tooltip("Time between the click and the takeoff, in seconds.")]
    private float _ignitionDuration = 0.15f;

    [SerializeField]
    [Tooltip("Speed in flight. Physics never goes above 100.")]
    private float _speed = 60f;

    [SerializeField]
    [Tooltip("Time before the rocket runs out of fuel, in seconds.")]
    private float _flightDuration = 0.4f;

    [SerializeField]
    [Tooltip("Speed left when the fuel runs out.")]
    private float _brakeSpeed = 4f;

    [SerializeField]
    [Tooltip("Mass in flight. Too heavy, it crushes the other balls through thin walls.")]
    private float _massMultiplier = 5f;

    [Header("Look")]
    [SerializeField]
    [Tooltip("How far the ball trembles before the takeoff.")]
    private float _tremble = 0.06f;

    [SerializeField]
    [Tooltip("Shockwave of the takeoff. Above 1, it also shakes the camera.")]
    private float _shockStrength = 1.3f;

    [SerializeField]
    [Tooltip("Flames thrown at the takeoff, on top of the trail.")]
    private int _burstCount = 35;

    [SerializeField]
    [Tooltip("Smoke thrown when the fuel runs out.")]
    private int _puffCount = 12;

    [SerializeField]
    [Tooltip("Trail of the rocket. The smoke is its child: they start and stop together.")]
    private ParticleSystem _flames;
    [SerializeField] private ParticleSystem _smoke;

    // The ball turns back this close to a wall of the zone
    private const float WallMargin = 0.05f;

    // No camera shake: between two bumpers, the ball never stops
    private const float BumperShockStrength = 1f;

    // The jackpot is bigger for each power of ten of its points
    private static readonly Color JackpotColor = new Color(1f, 0.85f, 0.2f);
    private const float JackpotGrowth = 0.25f;
    private const float MaxJackpotSize = 2.2f;

    private Phase _phase;
    private float _timeLeft;
    private Vector2 _direction;
    private BallEntity _me;
    private int _bonusPoints;

    // Reused by the search of the bumpers, which runs at each physics step of a flight
    private static readonly List<RaycastHit2D> _way = new List<RaycastHit2D>();

    /// <summary>
    /// Points won in a pinball. The black hole pays them.
    /// </summary>
    public int BonusPoints
    {
        get => _bonusPoints;
        set
        {
            _bonusPoints = value;
            if (IsJackpot) ShowJackpot();
        }
    }

    public bool IsJackpot => _bonusPoints > 0;

    /// <summary>
    /// Puts the ball at rest. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _me = ball;
        _bonusPoints = 0;
        StopRocket(ball);
    }

    /// <summary>
    /// Clears the trail with the ball.
    /// </summary>
    public override void OnDisableBehavior(BallEntity ball)
    {
        StopRocket(ball);
        _flames.Clear();
    }

    /// <summary>
    /// Starts the ignition. A ball held by a machine or splitting in two waits until it is free.
    /// </summary>
    public override void OnClick(BallEntity ball)
    {
        base.OnClick(ball);

        // In a pinball it already flies, and a jackpot must not run away
        if (ball.Pinball != null || IsJackpot) return;

        StopRocket(ball);
        _phase = Phase.Ignition;
        _timeLeft = _ignitionDuration;
    }

    /// <summary>
    /// Runs the ignition and the flight. Not called while something holds the ball.
    /// </summary>
    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        if (_phase == Phase.Rest) return;

        // The black hole is stronger than the rocket
        if (ball.IsAttracted)
        {
            StopRocket(ball);
            return;
        }

        _timeLeft -= fixedDeltaTime;
        if (_phase == Phase.Ignition)
        {
            ball.Renderer.transform.localPosition = Random.insideUnitCircle * _tremble;
            if (_timeLeft <= 0f) TakeOff(ball, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector2.right, _shockStrength);
        }
        else if (_timeLeft > 0f)
        {
            Fly(ball);
        }
        else
        {
            RunOutOfFuel(ball);
        }
    }

    /// <summary>
    /// Lets the rocket pass the speed limit, only in flight.
    /// </summary>
    public override float GetMaxSpeed(float commonLimit)
    {
        return _phase == Phase.Flight ? Mathf.Max(_speed, commonLimit) : commonLimit;
    }

    /// <summary>
    /// Bounces on everything but the balls at rest. Fly() handles the walls of the zone.
    /// </summary>
    public override void OnBallCollisionEnter(BallEntity ball, Collision2D collision)
    {
        if (_phase != Phase.Flight) return;
        if (collision.gameObject.TryGetComponent(out GameZone _)) return;

        // Two rockets bounce on each other. The other balls are pushed away
        if (collision.gameObject.TryGetComponent(out BallEntity other) && !(other.Behavior is OrangeBallBehavior { _phase: Phase.Flight })) return;

        Vector2 normal = (ball.Rb.position - collision.GetContact(0).point).normalized;
        if (Vector2.Dot(_direction, normal) < 0f) _direction = Vector2.Reflect(_direction, normal);
    }

    /// <summary>
    /// The rocket turns back inside a pen.
    /// </summary>
    public override void OnFenceImpact(BallEntity ball, Vector2 inward)
    {
        if (_phase == Phase.Flight && Vector2.Dot(_direction, inward) < 0f) _direction = Vector2.Reflect(_direction, inward);
    }

    /// <summary>
    /// The hand of the player stops the rocket.
    /// </summary>
    public override void OnDragStart(BallEntity ball)
    {
        StopRocket(ball);
    }

    /// <summary>
    /// A machine that throws the ball ends its flight, but not the ignition of a click made inside the machine.
    /// </summary>
    public override void OnThrown(BallEntity ball)
    {
        if (_phase == Phase.Flight) StopRocket(ball);
    }

    /// <summary>
    /// A bumper fills the rocket up: it takes off at once, at full speed, even without a click.
    /// </summary>
    public override void OnBumped(BallEntity ball, Vector2 direction)
    {
        if (ball.Pinball == null) TakeOff(ball, direction, BumperShockStrength);
    }

    public override int GetPointValue(BallEntity ball) => base.GetPointValue(ball) + BonusPoints;

    /// <summary>
    /// Launches the ball at once, like a click but in a chosen direction.
    /// </summary>
    public void Launch(BallEntity ball, Vector2 direction)
    {
        TakeOff(ball, direction, _shockStrength);
    }

    /// <summary>
    /// The engine runs as long as the ball plays.
    /// </summary>
    public override void OnEnterPinball(BallEntity ball)
    {
        StopRocket(ball);
        _flames.Play();
        _flames.Emit(_burstCount);
    }

    public override void OnPinballMove(BallEntity ball, Vector2 velocity)
    {
        PointFlames(velocity);
    }

    public override void OnLeavePinball(BallEntity ball, bool isAlive)
    {
        StopRocket(ball);
    }

    /// <summary>
    /// A jackpot never duplicates.
    /// </summary>
    public override void OnDuplicate(BallEntity ball)
    {
        if (!IsJackpot) base.OnDuplicate(ball);
    }

    private void ShowJackpot()
    {
        float size = Mathf.Min(1f + JackpotGrowth * Mathf.Log10(_bonusPoints), MaxJackpotSize);
        _me.Renderer.Radius = _me.Data.radius * size;
        _me.Collider.radius = _me.Renderer.Radius + _me.Renderer.Thickness * 0.5f;
        _me.Renderer.ColorInner = JackpotColor * 0.8f;
        _me.Renderer.ColorOuter = JackpotColor;
    }

    private void TakeOff(BallEntity ball, Vector2 direction, float shockStrength)
    {
        _phase = Phase.Flight;
        _direction = direction;
        _timeLeft = _flightDuration;
        ball.SetTemporaryHeavyMass(_flightDuration, _massMultiplier);
        ball.Renderer.transform.localPosition = Vector3.zero;
        Fly(ball);

        _flames.Play();
        _flames.Emit(_burstCount);
        Shockwaves.Emit(ball.Rb.position, shockStrength, ball.Data.color, -_direction);
    }

    private void Fly(BallEntity ball)
    {
        TurnBackAtWalls(ball);
        PointFlames(_direction);
        if (MeetsBumper(ball)) return;

        ball.Passport.RequestVelocity(_direction * _speed, PhysicsPriority.Behavior, VelocityMode.Override);
    }

    /// <summary>
    /// Physics only sees a ball in a bumper where a step ends, and a rocket goes farther than the size of a bumper in one step.
    /// So it looks for them on its way, until the first thing it would bounce on.
    /// </summary>
    /// <returns>True if a bumper takes the ball.</returns>
    private bool MeetsBumper(BallEntity ball)
    {
        int layer = ball.gameObject.layer;
        ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(layer));
        Physics2D.CircleCast(ball.Rb.position, ball.ColliderRadius, _direction, filter, _way, _speed * Time.fixedDeltaTime);

        foreach (RaycastHit2D hit in _way)
        {
            Collider2D collider = hit.collider;
            if (collider.GetComponentInParent<BumperMachine>() is { } bumper)
            {
                bumper.Push(ball, Vector2.Dot(_direction, bumper.PushDirection) < 0f);
                if (ball.IsProcessing) return true;
                continue;
            }

            // Balls get out of its way. What it already touches is behind it: it just bounced there
            bool isSolid = !collider.isTrigger && (collider.excludeLayers & (1 << layer)) == 0 && !collider.TryGetComponent(out BallEntity _);
            if (isSolid && hit.distance > 0f) return false;
        }
        return false;
    }

    /// <summary>
    /// The flames leave on the other side.
    /// </summary>
    private void PointFlames(Vector2 direction)
    {
        _flames.transform.rotation = Quaternion.LookRotation(-direction, Vector3.back);
    }

    /// <summary>
    /// Turns the rocket back inside the zone. Its place is enough to know the wall, even in a corner.
    /// </summary>
    private void TurnBackAtWalls(BallEntity ball)
    {
        GameZone zone = GameZone.Instance;
        if (zone == null) return;

        Vector2 position = ball.Rb.position;
        float margin = ball.ColliderRadius + WallMargin;
        if (position.x < zone.MinX + margin) _direction.x = Mathf.Abs(_direction.x);
        else if (position.x > zone.MaxX - margin) _direction.x = -Mathf.Abs(_direction.x);
        if (position.y < zone.MinY + margin) _direction.y = Mathf.Abs(_direction.y);
        else if (position.y > zone.MaxY - margin) _direction.y = -Mathf.Abs(_direction.y);
    }

    private void RunOutOfFuel(BallEntity ball)
    {
        StopRocket(ball);
        _smoke.Emit(_puffCount);
        ball.Passport.RequestVelocity(_direction * _brakeSpeed, PhysicsPriority.Behavior, VelocityMode.Override);
    }

    private void StopRocket(BallEntity ball)
    {
        _phase = Phase.Rest;
        _flames.Stop();
        ball.Renderer.transform.localPosition = Vector3.zero;
    }
}
