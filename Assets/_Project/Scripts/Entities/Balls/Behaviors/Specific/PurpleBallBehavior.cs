using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The purple ball: each click makes it vanish. A moment later it comes back anywhere on the map.
/// If it vanishes in the beam of a beacon, it comes back in the beacon instead.
/// It takes the balls around it on its trip: a group that arrives in a beacon leaves it together.
/// It never lands on another ball nor on a machine. The last click splits it: one half stays, the other one vanishes.
/// In a Clicker, it vanishes from the machine with every ball around it.
/// </summary>
[Serializable]
public class PurpleBallBehavior : BallBehavior
{
    [Header("Teleportation")]
    [SerializeField]
    [Tooltip("Time the ball trembles before it vanishes, in seconds.")]
    private float _delay = 0.12f;
    [SerializeField]
    [Tooltip("Time the ball is nowhere, in seconds.")]
    private float _absence = 0.45f;
    [SerializeField]
    [Tooltip("The balls this close come with it.")]
    private float _passengerRadius = 1.2f;

    [Header("Look")]
    [SerializeField]
    [Tooltip("How far the ball trembles before it vanishes.")]
    private float _tremble = 0.07f;
    [SerializeField]
    [Tooltip("Shockwave where the ball vanishes. Above 1, it also shakes the camera.")]
    private float _vanishWave = 0.6f;
    [SerializeField]
    [Tooltip("Shockwave where the ball comes back: stronger, so that the eye finds it.")]
    private float _returnWave = 1f;
    [SerializeField]
    [Tooltip("Small squares sucked in when the ball vanishes, and thrown out when it comes back.")]
    private ParticleSystem _portal;
    [SerializeField] private int _particleCount = 30;

    // The passengers come back one after the other, after the purple ball, which chooses the place.
    // It is long enough for a beacon to throw them in a line
    private const float PassengerDelay = 0.08f;

    // In a full place, the ball gives up after this many tries and comes back where it was
    private const int MaxTries = 60;

    // Room left around the ball where it lands
    private const float LandingMargin = 0.05f;

    // Without a zone (test scenes), it stays this close
    private const float DefaultRange = 8f;

    // The ball gets thin before it vanishes, and pops when it comes back
    private static readonly Vector3 ThinScale = new Vector3(0.1f, 1.7f, 1f);
    private const float VanishDuration = 0.1f;
    private const float ReturnDuration = 0.3f;

    // The squares fly around the ball and turn a little
    private const float PortalRadius = 1.2f;
    private const float PortalSwirl = 1.2f;
    private const float PortalSpeed = 2f;
    private static readonly Color DarkSquare = new Color(0.35f, 0.04f, 0.6f);
    private static readonly Color LightSquare = new Color(0.88f, 0.45f, 1f);

    // Reused by the search of a free place
    private static readonly List<Collider2D> _obstacles = new List<Collider2D>();

    /// <summary>
    /// Shared by the balls that travel together.
    /// </summary>
    private class Trip
    {
        public float Radius;
        public bool IsDecided;
        public Vector2 Place;
        public BeaconMachine Beacon; // Null if no beacon calls them
    }

    private bool _isCharging;
    private float _timeLeft;

    /// <summary>
    /// Puts the ball at rest. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        StopCharging(ball);
    }

    public override void OnDisableBehavior(BallEntity ball)
    {
        StopCharging(ball);
    }

    /// <summary>
    /// Prepares the jump. A ball held by a machine or splitting in two waits until it is free.
    /// </summary>
    public override void OnClick(BallEntity ball)
    {
        base.OnClick(ball);

        // In a pinball, the targets make it jump
        if (ball.Pinball != null) return;

        _isCharging = true;
        _timeLeft = _delay;
    }

    /// <summary>
    /// Trembles, then vanishes. Not called while something holds the ball.
    /// </summary>
    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        if (!_isCharging || ball.IsDuplicating) return;

        // The black hole is stronger
        if (ball.IsAttracted)
        {
            StopCharging(ball);
            return;
        }

        _timeLeft -= fixedDeltaTime;
        ball.Renderer.transform.localPosition = Random.insideUnitCircle * _tremble;
        if (_timeLeft > 0f) return;

        StopCharging(ball);
        Travel(ball, ball.Rb.position, _passengerRadius);
    }

    /// <summary>
    /// The hand of the player holds the ball back.
    /// </summary>
    public override void OnDragStart(BallEntity ball)
    {
        StopCharging(ball);
    }

    public override void OnFrozen(BallEntity ball)
    {
        StopCharging(ball);
    }

    public override void OnEnterPinball(BallEntity ball)
    {
        StopCharging(ball);
    }

    /// <summary>
    /// Makes the ball vanish, then come back in a random place.
    /// </summary>
    /// <param name="pick">Gives a random place. Called until one is free.</param>
    /// <param name="absence">Time the ball is nowhere, in seconds.</param>
    /// <param name="onReturn">Called when the ball is in its new place.</param>
    public void Teleport(BallEntity ball, Func<Vector2> pick, float absence, Action onReturn)
    {
        Vanish(ball, absence, () =>
        {
            Appear(ball, FindPlace(ball, pick));
            Free(ball);
            onReturn();
        });
    }

    /// <summary>
    /// Vanishes with the balls around, then comes back anywhere on the map, or in the beacon that calls it.
    /// </summary>
    /// <param name="center">Center of the group. A beacon must have it in its beam.</param>
    /// <param name="radius">The free balls this close to the center come too.</param>
    public void Travel(BallEntity ball, Vector2 center, float radius)
    {
        StopCharging(ball);
        Trip trip = new Trip { Radius = radius };
        TakePassengers(center, trip);
        BeaconMachine beacon = BeaconMachine.FindCaller(center);
        if (beacon != null) beacon.Call();

        Vanish(ball, _absence, () =>
        {
            // The beacon can be gone in the meantime
            if (beacon != null)
            {
                beacon.Receive();
                trip.Beacon = beacon;
                trip.Place = beacon.transform.position;
            }
            else
            {
                trip.Place = FindPlace(ball, PickOnMap);
            }
            trip.IsDecided = true;
            Arrive(ball, trip, Vector2.zero);
        });
    }

    /// <summary>
    /// Takes the free balls that are close enough. The other purple balls do not come: each one travels alone.
    /// </summary>
    private void TakePassengers(Vector2 center, Trip trip)
    {
        int count = 0;
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, trip.Radius))
        {
            if (!collider.TryGetComponent(out BallEntity passenger) || !CanCome(passenger)) continue;

            count++;
            Vector2 offset = passenger.Rb.position - center;
            Vector2 start = passenger.Rb.position;

            // Each passenger has its own trip: if the purple ball leaves the game on the way, it goes back where it was
            Vanish(passenger, _absence + PassengerDelay * count, () =>
            {
                if (trip.IsDecided) Arrive(passenger, trip, offset);
                else Arrive(passenger, new Trip { Place = start }, Vector2.zero);
            });
        }
    }

    private static bool CanCome(BallEntity ball)
    {
        if (ball.IsProcessing || ball.IsDuplicating || ball.IsBeingDragged || ball.IsAttracted || ball.IsUnmovable) return false;
        if (ball.Pinball != null || ball.Behavior is PurpleBallBehavior) return false;
        return CraftingManager.Instance == null || !CraftingManager.Instance.OwnsBall(ball);
    }

    /// <summary>
    /// Puts a ball at the end of the trip. On the map, the passengers keep their place around the purple ball.
    /// In a beacon, they all go through its core.
    /// </summary>
    private void Arrive(BallEntity ball, Trip trip, Vector2 offset)
    {
        if (trip.Beacon == null)
        {
            // Without any room there, the ball does not leave
            Vector2 place = trip.Place + offset;
            if (!IsFree(ball, place)) place = FindPlace(ball, () => trip.Place + Random.insideUnitCircle * trip.Radius);
            Appear(ball, place);
            Free(ball);
            ball.Behavior?.OnTeleported(ball);
            return;
        }

        // The beacon holds the ball until it is whole, then throws it
        BeaconMachine beacon = trip.Beacon;
        Appear(ball, trip.Place).OnComplete(() =>
        {
            if (beacon != null) beacon.Eject(ball);
            else Free(ball);
            ball.Behavior?.OnTeleported(ball);
        });
    }

    /// <summary>
    /// Nothing can touch the ball while it is nowhere.
    /// </summary>
    private void Vanish(BallEntity ball, float absence, TweenCallback onAbsent)
    {
        DOTween.Kill(ball); // Animation of the click
        ball.Lock();
        ball.transform.localScale = Vector3.one;
        if (ball.Behavior == this) Shockwaves.Emit(ball.transform.position, _vanishWave, ball.Data.color);
        ThrowSquares(ball.transform.position, true, GetSquareCount(ball));

        // The ball owns these tweens: they end with it.
        // Not a sequence: it applies its first tween again at each frame, and the ball would stay thin instead of leaving
        ball.transform.DOScale(ThinScale, VanishDuration).SetEase(Ease.InQuad).SetTarget(ball).OnComplete(() =>
        {
            ball.transform.localScale = Vector3.zero;
            DOVirtual.DelayedCall(absence, onAbsent, false).SetTarget(ball);
        });
    }

    /// <summary>
    /// Shows the ball in its new place. It is still locked.
    /// </summary>
    /// <returns>The animation of the ball that gets its size back.</returns>
    private Tween Appear(BallEntity ball, Vector2 place)
    {
        ball.transform.position = place;
        ball.Rb.position = place;
        if (ball.Behavior == this) Shockwaves.Emit(place, _returnWave, ball.Data.color);
        ThrowSquares(place, false, GetSquareCount(ball));
        return ball.transform.DOScale(Vector3.one, ReturnDuration).SetEase(Ease.OutBack).SetTarget(ball);
    }

    private static void Free(BallEntity ball)
    {
        ball.Unlock();
        ball.Passport.RequestVelocity(Vector2.zero, PhysicsPriority.Behavior, VelocityMode.Override);
    }

    // The passengers have fewer squares: the purple ball stays the center of the group
    private int GetSquareCount(BallEntity ball) => ball.Behavior == this ? _particleCount : _particleCount / 4;

    /// <summary>
    /// Throws small purple squares that turn around a place. The farther the view, the fewer there are.
    /// </summary>
    /// <param name="isInward">True if the place sucks them in, false if it throws them out.</param>
    private void ThrowSquares(Vector2 center, bool isInward, int count)
    {
        count = Mathf.RoundToInt(count * (1f - CameraController.Simplicity));
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector2.right;
            float lifetime = Random.Range(0.35f, 0.9f);
            float distance = Random.Range(0.3f, 1f) * PortalRadius;
            Vector2 speed = isInward ? -direction * distance / lifetime : direction * Random.Range(0.3f, 1f) * PortalSpeed;
            _portal.Emit(new ParticleSystem.EmitParams
            {
                position = center + direction * (isInward ? distance : 0.15f),
                velocity = speed + Vector2.Perpendicular(direction) * PortalSwirl,
                startLifetime = lifetime,
                startSize = Random.Range(0.06f, 0.15f),
                startColor = Color.Lerp(DarkSquare, LightSquare, Random.value)
            }, 1);
        }
    }

    /// <summary>
    /// Finds a place with no ball and no machine on it. In a full map, the ball comes back where it was.
    /// </summary>
    private static Vector2 FindPlace(BallEntity ball, Func<Vector2> pick)
    {
        GameZone zone = GameZone.Instance;
        for (int i = 0; i < MaxTries; i++)
        {
            Vector2 place = pick();
            if (zone != null) place = zone.Clamp(place, ball.Collider.radius + LandingMargin);

            if (IsFree(ball, place)) return place;
        }
        return ball.transform.position;
    }

    private static bool IsFree(BallEntity ball, Vector2 place)
    {
        GameZone zone = GameZone.Instance;
        if (zone != null && (Vector2)zone.Clamp(place, ball.Collider.radius) != place) return false;

        // The triggers are not in the way: only what is solid counts
        return Physics2D.OverlapCircle(place, ball.Collider.radius + LandingMargin, new ContactFilter2D(), _obstacles) == 0;
    }

    private Vector2 PickOnMap()
    {
        GameZone zone = GameZone.Instance;
        if (zone == null) return (Vector2)transform.position + Random.insideUnitCircle * DefaultRange;

        return new Vector2(Random.Range(zone.MinX, zone.MaxX), Random.Range(zone.MinY, zone.MaxY));
    }

    private void StopCharging(BallEntity ball)
    {
        _isCharging = false;
        ball.Renderer.transform.localPosition = Vector3.zero;
    }
}
