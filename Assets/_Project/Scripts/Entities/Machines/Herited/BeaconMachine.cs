using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// A long antenna that turns around a still core. Its thin beam has a fixed length, on with enough energy and off without. The mirrors bend it.
/// A purple ball that vanishes in the beam comes back in the core, with the balls it took,
/// and they all leave at the back of the antenna, one after the other, like shots.
/// The purple ball is shot first and farther than the others, so that a Clicker can take it alone and send it back. In several beams, the nearest beacon takes them.
/// Without energy, it calls nothing.
/// </summary>
public class BeaconMachine : MachineEntity, IEnergyConsumer
{
    [Header("Beam")]
    [SerializeField]
    [Tooltip("Length of the beam, from the core.")]
    private float _range = 60f;
    [SerializeField] private float _width = 3f;
    [SerializeField]
    [Tooltip("The beam is thin: the player aims with small steps, in degrees. It also stops on the Clickers.")]
    private float _turnStep = 5f;

    [Header("Beacon Settings")]
    [SerializeField] private float _purpleForce = 25f;
    [SerializeField]
    [Tooltip("Weaker than the one of the purple ball: the others stop before it.")]
    private float _passengerForce = 12f;
    [SerializeField] private float _inputTransferSpeed = 1f;
    [SerializeField]
    [Tooltip("Energy taken by each trip, whatever the distance and the number of balls.")]
    private float _consumptionPerAction = 10f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("Does not turn with the antenna.")]
    private Transform _core;
    [SerializeField]
    [Tooltip("Goes back a little at each ball it shoots.")]
    private Transform _antenna;
    [SerializeField]
    [Tooltip("Light of the core. Gray when the beacon cannot call.")]
    private Disc _eye;
    [SerializeField]
    [Tooltip("Bars of the antenna, from the tip to the core. A light runs along them.")]
    private ShapeRenderer[] _bars;
    [SerializeField]
    [Tooltip("The ground itself shows the beam.")]
    private GroundBeam _beam;
    [SerializeField]
    [Tooltip("Only there while the player aims.")]
    private Line[] _beamSides;
    [SerializeField]
    [Tooltip("Ring that grows when a ball arrives.")]
    private Disc _wave;

    private const float TurnDuration = 0.08f;
    private const int MaxBounces = 5;

    // The balls go through the machine on their way out
    private const float ExitDuration = 0.5f;

    // The beam is drawn from the tip of the antenna
    private const float BeamStart = 4.3f;

    private const float LookMargin = 3f;
    private const float SideAlpha = 0.5f;

    private const float BarSpeed = 1.6f;

    private const float WaveDuration = 0.4f;
    private const float WaveRadius = 2.8f;
    private const float WaveThickness = 0.2f;
    private const float CorePunch = 0.25f;

    // Each shot
    private const float Recoil = 0.22f;
    private const float RecoilDuration = 0.07f;
    private const float ShotWave = 0.4f;
    private const float BarrelEnd = 2.2f;
    private static readonly Color OffColor = new Color(0.35f, 0.35f, 0.35f);

    private static readonly List<BeaconMachine> _beacons = new List<BeaconMachine>();

    // Reused by the search of the angles where it stops
    private static readonly List<float> _stops = new List<float>();

    /// <summary>
    /// A mirror on the way of the beam.
    /// </summary>
    private struct Bounce
    {
        public MirrorMachine Mirror;
        public Vector2 Direction; // Of the beam before the mirror
        public float LengthLeft;
    }

    // The beam, from the antenna to its end
    private readonly List<BeamSegment> _path = new List<BeamSegment>();
    private readonly List<Bounce> _bounces = new List<Bounce>();

    private Color _color;
    private Color _barColor;
    private float _waveTime = float.NegativeInfinity;
    private float _aim; // Angle asked by the player

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    private bool IsReady => _isRunning && !IsBeingDragged && !IsAttracted && CurrentEnergy >= _consumptionPerAction - 0.001f;

    /// <summary>
    /// Finds the beacon that calls a ball from a place: the nearest one that has it in its beam.
    /// </summary>
    /// <returns>Null out of every beam.</returns>
    public static BeaconMachine FindCaller(Vector2 position)
    {
        BeaconMachine nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (BeaconMachine beacon in _beacons)
        {
            float distance = Vector2.Distance(beacon.transform.position, position);
            if (distance >= nearestDistance || !beacon.IsReady || !beacon.Watches(position)) continue;

            nearest = beacon;
            nearestDistance = distance;
        }
        return nearest;
    }

    /// <summary>
    /// Tells if a place is in the beam.
    /// </summary>
    public bool Watches(Vector2 position)
    {
        FindPath();
        foreach (BeamSegment segment in _path)
        {
            Vector2 way = segment.End - segment.Start;
            Vector2 forward = way.normalized;
            Vector2 offset = position - segment.Start;
            float along = Vector2.Dot(offset, forward);
            float across = Vector2.Dot(offset, Vector2.Perpendicular(forward));

            // The corners behind a tilted mirror are not in the beam
            if (Vector2.Dot(offset, segment.StartNormal) < 0f || Vector2.Dot(position - segment.End, segment.EndNormal) < 0f) continue;
            if (along >= 0f && along <= way.magnitude && Mathf.Abs(across) <= _width * 0.5f) return true;
        }
        return false;
    }

    /// <summary>
    /// Follows the beam from mirror to mirror. The bounces do not change its whole length.
    /// </summary>
    private void FindPath()
    {
        _path.Clear();
        _bounces.Clear();

        // The antenna looks to the left of the machine, away from the exit
        Vector2 place = transform.position;
        Vector2 direction = -transform.right;
        float travelled = 0f;
        MirrorMachine mirror = null;
        Vector2 startNormal = Vector2.zero;
        for (int i = 0; i <= MaxBounces; i++)
        {
            mirror = MirrorMachine.FindFirst(place, direction, _range - travelled, mirror, out float length);
            float visibleLength = CutByWalls(place, direction, length);
            bool isReflected = mirror != null && visibleLength >= length;

            // Both faces are mirrors: takes the side the beam comes from
            Vector2 endNormal = isReflected ? -mirror.Normal * Mathf.Sign(Vector2.Dot(direction, mirror.Normal)) : Vector2.zero;
            _path.Add(new BeamSegment { Start = place, End = place + direction * visibleLength, Distance = travelled, StartNormal = startNormal, EndNormal = endNormal });
            if (!isReflected) return;

            startNormal = endNormal;

            place += direction * length;
            travelled += length;
            _bounces.Add(new Bounce { Mirror = mirror, Direction = direction, LengthLeft = _range - travelled });
            direction = Vector2.Reflect(direction, mirror.Normal);
        }
    }

    /// <summary>
    /// Finds the angles of a mirror that send the beams on it to a Clicker or to another mirror.
    /// </summary>
    public static void FindMirrorStops(MirrorMachine mirror, List<float> stops)
    {
        Vector2 center = mirror.transform.position;
        foreach (BeaconMachine beacon in _beacons)
        {
            beacon.FindPath();
            foreach (Bounce bounce in beacon._bounces)
            {
                if (bounce.Mirror != mirror) continue;

                foreach (Vector2 target in FindTargets(center, bounce.LengthLeft, mirror))
                {
                    // The normal is halfway between the way in, seen backwards, and the way out
                    Vector2 normal = (target - center).normalized - bounce.Direction;
                    if (normal != Vector2.zero) stops.Add(Vector2.SignedAngle(Vector2.up, normal));
                }
            }
        }
    }

    /// <summary>
    /// Lists the Clickers and the mirrors that a beam can reach.
    /// </summary>
    private static IEnumerable<Vector2> FindTargets(Vector2 start, float length, MirrorMachine ignored)
    {
        foreach (ClickerMachine clicker in FindObjectsByType<ClickerMachine>(FindObjectsSortMode.None))
        {
            if (Vector2.Distance(clicker.CapturePosition, start) <= length) yield return clicker.CapturePosition;
        }
        foreach (MirrorMachine mirror in MirrorMachine.All)
        {
            if (mirror != ignored && Vector2.Distance(mirror.transform.position, start) <= length) yield return mirror.transform.position;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        _color = _eye.Color;
        _barColor = _bars[0].Color;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _beacons.Add(this);
    }

    protected override void OnDisable()
    {
        _beacons.Remove(this);
        _core.DOKill();
        _core.localScale = Vector3.one;
        _antenna.DOKill();
        _antenna.localPosition = Vector3.zero;
        base.OnDisable();
    }

    public override bool OnDragStart()
    {
        _aim = transform.eulerAngles.z;
        return base.OnDragStart();
    }

    /// <summary>
    /// Goes to the next step, or to a Clicker or a mirror if there is one before it.
    /// </summary>
    public override void OnDragRotate(float scrollDelta)
    {
        if (Mathf.Approximately(scrollDelta, 0f)) return;

        // The antenna looks to the left of the machine
        Vector2 position = transform.position;
        _stops.Clear();
        foreach (Vector2 target in FindTargets(position, _range, null)) _stops.Add(Vector2.SignedAngle(Vector2.left, target - position));

        _aim = AimSteps.GetNext(_aim, Mathf.Sign(scrollDelta), _turnStep, _stops, 360f);
        DOTween.Kill(transform);
        transform.DORotate(new Vector3(0f, 0f, _aim), TurnDuration).SetTarget(transform);
    }

    /// <summary>
    /// Pays for a purple ball on its way here, with all the balls that come with it.
    /// </summary>
    public void Call()
    {
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
    }

    /// <summary>
    /// Shows that a purple ball arrives.
    /// </summary>
    public void Receive()
    {
        if (!ShowsMotion) return;

        _waveTime = Time.time;
        _core.DOKill();
        _core.localScale = Vector3.one;
        _core.DOPunchScale(Vector3.one * CorePunch, WaveDuration, 4);
    }

    /// <summary>
    /// Throws a ball out at the back.
    /// </summary>
    public void Eject(BallEntity ball)
    {
        ball.Throw(transform.right * (ball.Behavior is PurpleBallBehavior ? _purpleForce : _passengerForce));
        ball.IgnoreCollisionFor(PhysicsCollider, ExitDuration);
        if (!ShowsMotion) return;

        // The antenna is pushed away from the shot. It is back in place just before the next one
        _antenna.DOKill();
        _antenna.localPosition = Vector3.left * Recoil;
        _antenna.DOLocalMove(Vector3.zero, RecoilDuration).SetEase(Ease.OutQuad);
        Shockwaves.Emit(transform.position + transform.right * BarrelEnd, ShotWave, ball.Data.color);
    }

    private void Update()
    {
        // The beam can be on the screen without the machine
        FindPath();
        if (!IsOnScreen && !_path.Exists(IsInView)) return;

        bool isReady = IsReady;
        ShowBeam(isReady);
        ShowBars(isReady);
        _eye.Color = isReady ? _color : OffColor;
        ShowWave((Time.time - _waveTime) / WaveDuration);
    }

    /// <summary>
    /// Only the antenna turns.
    /// </summary>
    private void LateUpdate()
    {
        _core.rotation = Quaternion.identity;
    }

    private static bool IsInView(BeamSegment segment)
    {
        return CameraController.IsInView((segment.Start + segment.End) * 0.5f, Vector2.Distance(segment.Start, segment.End) * 0.5f + LookMargin);
    }

    /// <summary>
    /// Length of a part of the beam inside the zone.
    /// </summary>
    private static float CutByWalls(Vector2 place, Vector2 direction, float length)
    {
        GameZone zone = GameZone.Instance;
        if (zone == null) return length;

        if (Mathf.Abs(direction.x) > 0.001f) length = Mathf.Min(length, ((direction.x > 0f ? zone.MaxX : zone.MinX) - place.x) / direction.x);
        if (Mathf.Abs(direction.y) > 0.001f) length = Mathf.Min(length, ((direction.y > 0f ? zone.MaxY : zone.MinY) - place.y) / direction.y);
        return Mathf.Max(length, 0f);
    }

    private void ShowBeam(bool isReady)
    {
        // Easier to see while the player aims the antenna or one of the mirrors
        bool isAiming = IsBeingDragged;
        foreach (Bounce bounce in _bounces)
        {
            isAiming |= bounce.Mirror.IsBeingDragged;
            if (isReady || IsBeingDragged) bounce.Mirror.LightUp(_color);
        }

        // The beam is drawn from the tip of the antenna
        BeamSegment first = _path[0];
        float length = Vector2.Distance(first.Start, first.End);
        first.Start = Vector2.MoveTowards(first.Start, first.End, BeamStart);
        _path[0] = first;
        _beam.Show(_path, _width, isReady || IsBeingDragged, isAiming);

        Color color = _color;
        color.a = SideAlpha;
        for (int i = 0; i < _beamSides.Length; i++)
        {
            Line side = _beamSides[i];
            side.gameObject.SetActive(IsBeingDragged);
            if (!IsBeingDragged) continue;

            float y = (i == 0 ? 0.5f : -0.5f) * _width;
            side.Start = new Vector2(-BeamStart, y);
            side.End = new Vector2(-length, y);
            side.Color = color;
        }
    }

    private void ShowBars(bool isReady)
    {
        float light = Time.time * BarSpeed % 1f * _bars.Length;
        for (int i = 0; i < _bars.Length; i++)
        {
            float nearness = isReady ? 1f - Mathf.Clamp01(Mathf.Abs(i + 0.5f - light) / 1.5f) : 0f;
            _bars[i].Color = Color.Lerp(isReady ? _barColor : OffColor, _color, nearness);
        }
    }

    private void ShowWave(float age)
    {
        _wave.gameObject.SetActive(age < 1f);
        if (age >= 1f) return;

        float remaining = 1f - age;
        _wave.Radius = WaveRadius * (1f - remaining * remaining);
        _wave.Thickness = WaveThickness * remaining;
        Color color = _color;
        color.a = remaining;
        _wave.Color = color;
    }
}
