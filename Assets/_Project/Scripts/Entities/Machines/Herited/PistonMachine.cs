using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and turns it into a Yellow ball, on its first beat once it has all its energy.
/// Any other ball comes out as a BallShit.
/// Its energy comes from the balls that hit the piston. Without a Red ball inside, a hit gives nothing.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class PistonMachine : BeatMachine
{
    [Header("References")]
    /// <summary>
    /// The ball that is turned into another one.
    /// </summary>
    [SerializeField] private BallDataSO _ballIn;
    /// <summary>
    /// Represents the ball who'll be instanciated when we have enough energy.
    /// </summary>
    [SerializeField] private BallDataSO _ballOut;
    [SerializeField]
    [Tooltip("What comes out when a ball is not the right one.")]
    private BallDataSO _ballShitData;
    /// <summary>
    /// Represent the transform where the ballInside must be.
    /// </summary>
    [SerializeField] private Transform _TargetTransformBall;
    /// <summary>
    /// The plate that receives the hits.
    /// </summary>
    [SerializeField] private PistonHead _head;
    /// <summary>
    /// Place of the plate at rest. It stops the other machines, and the balls too while the piston is dragged.
    /// </summary>
    [SerializeField] private Collider2D _headFootprint;
    /// <summary>
    /// Everything that shows the stored energy.
    /// </summary>
    [SerializeField] private PistonElectricity _electricity;

    [Header("Settings")]
    [Tooltip("Force of an impact (weight x speed) the piston takes without giving energy. A normal ball reaches 25 at most, a brown one that falls about 100.")]
    [SerializeField] private float _resistance = 20f;
    [Tooltip("Energy given by each unit of force above the resistance.")]
    [SerializeField] private float _energyPerForce = 1.7f;
    [SerializeField] private float _ejectionForce = 10f;

    private LayerMask _ballLayers;

    // True while a hit that gave energy still pushes the plate down
    private bool _isCharging;

    // The ball that waits to be turned into another one. Once it changes, it takes no more energy
    private bool HasBallToCharge => _captureHandler.CapturedBall != null && !IsArmed;

    // The hits give the energy, and the piston uses all of it
    protected override float EnergyCost => _maxStorage;
    protected override bool IsReady => _captureHandler.HoldsBall;

    // The hits do not follow the music: without a pearl, the piston takes the first beat after them
    protected override bool PlaysOn(int beatInMeasure) => PearlBeat == 0 || base.PlaysOn(beatInMeasure);

    // It already strikes as often as it is hit
    protected override bool TakesFire => false;

    // It already waits for the balls that hit it
    protected override bool TakesTimer => false;

    protected override void Awake()
    {
        base.Awake();
        _ballLayers = _headFootprint.excludeLayers;
        _head.Hit += AddImpact;
    }

    /// <summary>
    /// Turns the force of a hit into energy. Only what the piston cannot resist counts, so one heavy hit gives far more than many light ones.
    /// An empty box only lets a few sparks go.
    /// </summary>
    private void AddImpact(float force)
    {
        float energy = (force - _resistance) * _energyPerForce;
        if (energy <= 0f) return;

        if (HasBallToCharge)
        {
            CurrentEnergy = Mathf.Min(CurrentEnergy + energy, _maxStorage);
            _isCharging = true;
        }
        if (IsOnScreen) _electricity.Spark(HasBallToCharge ? Mathf.Clamp01(energy / _maxStorage) : 0f);
    }

    protected override void OnDisarmed() => GiveBack(_captureHandler.CapturedBall);

    public override bool FindResult(BallDataSO ball, Vector2 entry, out BallThrow next)
    {
        next = default;
        if (ball != _ballIn) return false;

        Vector2 exit = Vector2.Dot(entry, transform.right) > 0f ? -transform.right : transform.right;
        next = new BallThrow(_ballOut, (Vector2)_TargetTransformBall.position + exit * BallCaptureHandler.EjectionDistance, exit, _ejectionForce);
        return true;
    }

    /// <summary>
    /// The new ball leaves by the side: the piston is above. It crosses the machine, like in the other ones.
    /// </summary>
    protected override void Strike()
    {
        Vector2 right = transform.right;
        Vector2 exit = Vector2.Dot(_captureHandler.EntryDirection, right) > 0f ? -right : right;

        BallDataSO result = _captureHandler.CapturedBall.Data == _ballIn ? _ballOut : _ballShitData;

        // The handler lets the old ball go by itself
        BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
        _captureHandler.EjectNew(result, _TargetTransformBall.position, exit, _ejectionForce);
        _electricity.Eject(exit);
    }

    protected override void Update()
    {
        base.Update();
        if (IsArmed) Consume(_captureHandler.CapturedBall);

        _isCharging &= _head.IsPressed;
        _electricity.Show(CurrentEnergy / _maxStorage, _isCharging ? Mathf.Clamp01(_head.Depth) : 0f, _captureHandler.CapturedBall);
    }

    public override bool OnDragStart()
    {
        SetHeadFree(false);
        return base.OnDragStart();
    }

    public override void OnDragEnd()
    {
        base.OnDragEnd();
        SetHeadFree(IsOn);
    }

    protected override void OnSwitched() => SetHeadFree(IsWorking);

    // The footprint also covers the empty space on both sides of the rod
    protected override bool IsBody(Collider2D part) => part != _headFootprint && base.IsBody(part);

    /// <summary>
    /// While the piston is off or dragged, its plate does not move and the footprint pushes the balls instead of it.
    /// </summary>
    private void SetHeadFree(bool isFree)
    {
        _head.SetFree(isFree);
        _headFootprint.excludeLayers = isFree ? _ballLayers : 0;
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (!IsWorking) return;

        // If the ball touch de box part
        if (partId == "Box" && collider.gameObject.TryGetComponent(out BallEntity useBall))
        {
            if (CanTake(useBall)) _captureHandler.Capture(useBall, _TargetTransformBall.position);
        }
    }

    /// <summary>
    /// The brown balls give the energy, and the yellow ones come out: they never enter.
    /// </summary>
    private bool CanTake(BallEntity ball)
    {
        if (ball.Data == _ballIn) return true;
        return ball.Data != _ballOut && !(ball.Behavior is BrownBallBehavior) && CanSpoil(ball);
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }
}
