using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and consumes it once it has all its energy.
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
    /// Represents the ball entity used who'll be instanciated when we have enough energy.
    /// </summary>
    [SerializeField] private BallEntity _ballOut;
    /// <summary>
    /// Represent the transform where the ballInside must be.
    /// </summary>
    [SerializeField] private Transform _TargetTransformBall;

    [Header("Settings")]
    /// <summary>
    /// When the piston is hit, the energy produced is proportional to the velocity of the ball. 
    /// This variable is a multiplier for that energy calculation.
    /// </summary>
    [SerializeField] private float _energyProducedIntensity;

    // Holds the ball that is currently inside the piston. (Its the one who'll be destroy)
    private BallCaptureHandler _captureHandler;

    // This is local, did i need to make it in the IEnergyStorage ?
    public float AddEnergy(float amount)
    {
        // We clamp between 0 and Max ! 
        CurrentEnergy = Mathf.Clamp(CurrentEnergy + amount, 0f, _maxStorage);
        Debug.Log($"[PistonMachine] Added {amount} energy. Actually {CurrentEnergy}/{_maxStorage}");
        return amount;
    }

    protected override void Awake()
    {
        base.Awake();
        _captureHandler = GetComponent<BallCaptureHandler>();
    }

    protected override void Start()
    {
        base.Start();
        CurrentEnergy = _maxStorage;
    }

    // I choose the fixed update because if we have a lag, i dont want the machine to be desync with other...
    private void FixedUpdate()
    {
        //Todo  Return when dragged.

        if (CurrentEnergy >= _maxStorage)
        {
            // play SFX, animation, etc...
            if (_captureHandler.CapturedBall != null && !_captureHandler.IsCentering)
            {
                Debug.Log("[PistonMachine] Max energy and ball => Ejecting ball !");
                // Animation
                // remove the actual energy (with dotween animation too)
                CurrentEnergy = 0f;
                // destroy the ball inside with the BallPoolManager
                // Instanciate the ballOut with the BallPoolManager
                // Eject Her !
                BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
                //var ball = BallPoolManager.Instance.SpawnBall(, _TargetTransformBall);
            }
        }
    }

    /// <summary>
    /// Handles collisions specifically for the bumper mechanics.
    /// </summary>
    public override void OnPartCollisionEnter(string partId, Collision2D collision)
    {
        if (!_isRunning || IsBeingDragged)
        {
            return;
        }

        // If an ball touch the piston part
        if (partId == "Piston" && collision.gameObject.TryGetComponent(out BallEntity pusherBall))
        {
            // Get the velocity of the ball, Get the velocity magnitude of the good axis (x or y depending on the piston orientation)
            // and calculate the energy produced with the multiplier

            Debug.Log($"[PistonMachine] Piston hit by {pusherBall.Data.id}. Calculating energy...");

            // its temp TODO MAKE AN BETTER THING
            float force = collision.relativeVelocity.magnitude;
            float energyGenerated = force * _energyProducedIntensity;

            AddEnergy(energyGenerated);
        }
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged) return;

        // If the ball touch de box part
        if (partId == "Box" && collider.gameObject.TryGetComponent(out BallEntity useBall))
        {
            if (useBall.Data.id == "RedBall" && _captureHandler.Capture(useBall, _TargetTransformBall.position))
            {
                Debug.Log($"[PistonMachine] Box triggered. Capturing {useBall.Data.id}.");
            }
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    protected override void OnTickExecuted()
    {
        // Add synchronized SFX or particle triggers here
    }
}