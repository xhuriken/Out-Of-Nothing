using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and turns it into a Yellow ball once it has all its energy.
/// Any other ball comes out as a BallShit.
/// Its energy comes from the balls that hit the piston. Without a Red ball inside, a hit gives nothing.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class PistonMachine : MachineEntity
{
    // No energy required
    // Stock energy
    // Can take a ball.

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
    [SerializeField] private float _transformationDuration = 0.6f;
    [SerializeField] private float _ejectionForce = 10f;

    private LayerMask _ballLayers;

    // True while a hit that gave energy still pushes the plate down
    private bool _isCharging;

    // The ball that waits to be turned into another one. Once it changes, it takes no more energy
    private bool HasBallToCharge => _captureHandler.CapturedBall != null && !_captureHandler.IsTransforming;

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

    // I choose the fixed update because if we have a lag, i dont want the machine to be desync with other...
    private void FixedUpdate()
    {
        if (CurrentEnergy < _maxStorage || _captureHandler.IsTransforming) return;

        // play SFX, animation, etc...
        if (_captureHandler.CapturedBall != null && !_captureHandler.IsCentering)
        {
            // remove the actual energy
            CurrentEnergy = 0f;

            // The new ball leaves by the side: the piston is above. It crosses the machine, like in the other ones
            Vector2 right = transform.right;
            Vector2 exit = Vector2.Dot(_captureHandler.EntryDirection, right) > 0f ? -right : right;
            BallDataSO result = _captureHandler.CapturedBall.Data == _ballIn ? _ballOut : _ballShitData;
            _captureHandler.TransformCapturedBall(result, _transformationDuration, exit, _ejectionForce, _ => _electricity.Eject(exit));
        }
    }

    private void Update()
    {
        _isCharging &= _head.IsPressed;
        _electricity.Show(CurrentEnergy / _maxStorage, _isCharging ? Mathf.Clamp01(_head.Depth) : 0f, _captureHandler.CapturedBall);
    }

    public override bool OnDragStart()
    {
        // Prevent drag if we are performing a transformation
        if (_captureHandler.IsTransforming) return false;

        SetHeadFree(false);
        return base.OnDragStart();
    }

    public override void OnDragEnd()
    {
        base.OnDragEnd();
        SetHeadFree(true);
    }

    /// <summary>
    /// While the piston is dragged, its plate does not move and the footprint pushes the balls instead of it.
    /// </summary>
    private void SetHeadFree(bool isFree)
    {
        _head.SetFree(isFree);
        _headFootprint.excludeLayers = isFree ? _ballLayers : 0;
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged) return;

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
