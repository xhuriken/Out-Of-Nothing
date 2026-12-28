using Shapes;
using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and turns it into a Yellow ball once it has all its energy.
/// Its energy comes from the balls that hit the piston.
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
    /// Disc that grows in the box with the stored energy.
    /// </summary>
    [SerializeField] private Disc _core;

    [Header("Settings")]
    /// <summary>
    /// When the piston is hit, the energy produced is proportional to the energy of the impact: weight x speed x speed.
    /// This variable is a multiplier for that energy calculation.
    /// </summary>
    [SerializeField] private float _energyProducedIntensity = 0.3f;
    [SerializeField] private float _transformationDuration = 0.6f;
    [SerializeField] private float _ejectionForce = 6f;

    [Header("Core Animation")]
    [SerializeField] private float _coreRadius = 0.24f;
    [Tooltip("Part of the core that fills up in one second.")]
    [SerializeField] private float _coreFillSpeed = 3f;

    private LayerMask _ballLayers;
    private float _shownFill;

    protected override void Awake()
    {
        base.Awake();
        _ballLayers = _headFootprint.excludeLayers;
        _head.Hit += AddImpact;
    }

    private void AddImpact(float impact)
    {
        // We clamp between 0 and Max !
        CurrentEnergy = Mathf.Clamp(CurrentEnergy + impact * _energyProducedIntensity, 0f, _maxStorage);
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
            _captureHandler.TransformCapturedBall(_ballOut, _transformationDuration, exit, _ejectionForce);
        }
    }

    private void Update()
    {
        float fill = CurrentEnergy / _maxStorage;
        if (_shownFill == fill || !IsOnScreen) return;

        _shownFill = Mathf.MoveTowards(_shownFill, fill, _coreFillSpeed * Time.deltaTime);
        _core.Radius = _coreRadius * Mathf.Sqrt(_shownFill);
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
            if (useBall.Data == _ballIn) _captureHandler.Capture(useBall, _TargetTransformBall.position);
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }
}
