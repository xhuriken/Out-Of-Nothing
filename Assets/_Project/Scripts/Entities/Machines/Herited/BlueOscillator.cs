using DG.Tweening;
using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and converts it into a Blue ball, then ejects it.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class BlueOscillator : MachineEntity, IEnergyConsumer
{
    [Header("Oscillator Settings")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _blueBallData;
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

    // Animation of the ball being converted. It belongs to that ball and ends with it
    private Tween _transformTween;

    private bool IsTransforming => _transformTween.IsActive();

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
        if (IsTransforming)
        {
            return false;
        }
        return base.OnDragStart();
    }

    private void StartTransformation()
    {
        // Deduct energy
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);

        if (_animator != null && IsOnScreen)
        {
            _animator.speed = _animationSpeed * NetworkEfficiency;
            _animator.SetTrigger(_convertTriggerName);
        }

        BallEntity redBall = _captureHandler.CapturedBall;
        Vector3 centerPos = _targetCenterTransform.position;

        float efficiency = NetworkEfficiency;

        float squeezeDur = (_transformationDuration * 0.2f) / efficiency;
        float shrinkDur = (_transformationDuration * 0.3f) / efficiency;
        float expandDur = (_transformationDuration * 0.5f) / efficiency;

        // Sequence: Scale down the red ball, swap it with blue ball at scale 0, scale it up, then eject it!
        Sequence shrinkSeq = DOTween.Sequence().SetTarget(redBall);
        _transformTween = shrinkSeq;

        // Squeeze/squash slightly, then shrink to 0
        shrinkSeq.Append(redBall.transform.DOScale(new Vector3(1.2f, 0.8f, 1f), squeezeDur).SetEase(Ease.OutQuad));
        shrinkSeq.Append(redBall.transform.DOScale(Vector3.zero, shrinkDur).SetEase(Ease.InBack));

        shrinkSeq.OnComplete(() =>
        {
            Vector2 savedEntryDir = _captureHandler.EntryDirection;

            // Release the red ball to the pool: the handler lets it go and can capture again
            BallPoolManager.Instance.ReleaseBall(redBall);

            // Spawn the blue ball at the center position
            BallEntity blueBall = BallPoolManager.Instance.SpawnBall(_blueBallData, centerPos);
            if (blueBall != null)
            {
                // Start blue ball at scale 0
                blueBall.transform.localScale = Vector3.zero;

                // Capture the blue ball instantly (which locks it and disables collider)
                _captureHandler.Capture(blueBall, centerPos);

                // Restore the entry direction so it is ejected in the correct direction
                _captureHandler.EntryDirection = savedEntryDir;

                // Scale it up
                _transformTween = blueBall.transform.DOScale(Vector3.one, expandDur)
                    .SetEase(Ease.OutBack)
                    .OnComplete(() =>
                    {
                        // Eject the blue ball
                        _captureHandler.EjectCapturedBall(_ejectionForce);
                        ResetAnimatorSpeed();
                    });
            }
            else
            {
                ResetAnimatorSpeed();
            }
        });
    }

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || !_isRunning) return;

        // Capture only when entering the CENTER trigger
        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball))
        {
            // Forbid Yellow Balls
            if ((ball.Data != null && ball.Data.id == "YellowBall") || ball.Behavior is YellowBallBehavior)
            {
                return;
            }

            if (ball.Data == _redBallData && _captureHandler.CapturedBall == null && !IsTransforming)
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
        if (_captureHandler.CapturedBall != null && !IsTransforming && !_captureHandler.IsCentering)
        {
            if (_captureHandler.CapturedBall.Data == _redBallData)
            {
                if (CurrentEnergy >= _consumptionPerAction - 0.001f)
                {
                    StartTransformation();
                }
            }
        }
    }
}
