using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and crushes it.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class PressMachine : MachineEntity, IEnergyConsumer
{ 
    [Header("References")]
    /// <summary>
    /// Represents the ball entity used who'll be instanciated when we have enough energy.
    /// </summary>
    [SerializeField] private BallEntity _ballOut;
    /// <summary>
    /// Represent the transform where the ballInside must be.
    /// </summary>
    [SerializeField] private Transform _TargetTransformBall;

    // Holds the ball that is currently inside the piston. (Its the one who'll be destroy)
    private BallCaptureHandler _captureHandler;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 0.5f;
    [SerializeField] private float _consumptionPerAction = 10f;

    public float InputTransferSpeed => _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    protected override void Awake()
    {
        base.Awake();
        _captureHandler = GetComponent<BallCaptureHandler>();
    }

    private void FixedUpdate()
    {
        //Todo  Return when dragged.

        // play SFX, animation, etc...
        if (_captureHandler.CapturedBall != null && !_captureHandler.IsCentering)
        {
            Debug.Log("[PressMachine]  => Ejecting ball !");
            // Animation

            // destroy the ball inside with the BallPoolManager
            // Instanciate the ballOut with the BallPoolManager
            // Eject Her !
            BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
            //var ball = BallPoolManager.Instance.SpawnBall(, _TargetTransformBall);
        }
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged) return;

        // If the ball touch de box part
        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity useBall))
        {
            if (useBall.Data.id == "RedBall" && _captureHandler.Capture(useBall, _TargetTransformBall.position))
            {
                Debug.Log($"[PressMachine] Line Center triggered. Capturing {useBall.Data.id}.");
            }
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    protected override void OnTickExecuted()
    {
    }
}
