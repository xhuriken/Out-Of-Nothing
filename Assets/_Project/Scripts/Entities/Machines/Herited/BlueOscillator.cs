using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and converts it into a Blue ball, then ejects it.
/// Any other ball comes out as a BallShit.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class BlueOscillator : MachineEntity, IEnergyConsumer
{
    [Header("Oscillator Settings")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _blueBallData;
    [SerializeField]
    [Tooltip("What comes out when a ball is not the right one.")]
    private BallDataSO _ballShitData;
    [SerializeField] private Transform _targetCenterTransform;
    [SerializeField] private float _ejectionForce = 6.0f;
    [SerializeField] private float _transformationDuration = 1.0f;

    [Header("Animation Settings")]
    [SerializeField] private Animator _animator;
    [SerializeField] private string _convertTriggerName = "Convert";
    [SerializeField] private float _animationSpeed = 1.0f;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 1.0f;
    [SerializeField] private float _consumptionPerAction = 20f;

    public override Vector3 CapturePosition => _targetCenterTransform != null ? _targetCenterTransform.position : transform.position;

    public float InputTransferSpeed
    {
        get
        {
            if (CurrentEnergy >= MaxStorage - 0.0001f) return 0f;
            return _inputTransferSpeed;
        }
    }
    public float ConsumptionPerAction => _consumptionPerAction;
    public override bool IsDemanding => true;

    protected override void Awake()
    {
        base.Awake();
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }
        if (_targetCenterTransform == null)
        {
            _targetCenterTransform = transform;
        }
    }

    public override void ReleaseCapturedBall()
    {
        ResetAnimatorSpeed();
        base.ReleaseCapturedBall();
    }

    private void ResetAnimatorSpeed()
    {
        if (_animator != null)
        {
            _animator.speed = 1f;
        }
    }

    public override bool OnDragStart()
    {
        // Prevent drag if we are performing a transformation
        if (_captureHandler.IsTransforming)
        {
            return false;
        }
        return base.OnDragStart();
    }

    private void StartTransformation()
    {
        // Deduct energy
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);

        if (_animator != null && ShowsMotion)
        {
            _animator.speed = _animationSpeed * NetworkEfficiency;
            _animator.SetTrigger(_convertTriggerName);
        }

        BallDataSO result = _captureHandler.CapturedBall.Data == _redBallData ? _blueBallData : _ballShitData;
        _captureHandler.TransformCapturedBall(result, _transformationDuration / NetworkEfficiency,
            -_captureHandler.EntryDirection, _ejectionForce, _ => ResetAnimatorSpeed());
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || !_isRunning) return;

        // Capture only when entering the CENTER trigger
        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball))
        {
            // It does not take its own blue balls back
            bool isTaken = ball.Data == _redBallData || (ball.Data != _blueBallData && CanSpoil(ball));
            if (isTaken && _captureHandler.CapturedBall == null && !_captureHandler.IsTransforming)
            {
                _captureHandler.Capture(ball, _targetCenterTransform.position);
            }
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    protected override void OnTickExecuted()
    {
        if (IsBeingDragged || !_isRunning) return;

        // Synchronized action check on global tick
        if (_captureHandler.CapturedBall != null && !_captureHandler.IsTransforming && !_captureHandler.IsCentering)
        {
            if (CurrentEnergy >= _consumptionPerAction - 0.001f)
            {
                StartTransformation();
            }
        }
    }
}
