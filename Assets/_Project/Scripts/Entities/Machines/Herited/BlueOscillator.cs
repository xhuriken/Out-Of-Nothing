using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and turns it into a Blue ball on its beat.
/// Any other ball comes out as a BallShit.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class BlueOscillator : GridMachine
{
    [Header("Oscillator Settings")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _blueBallData;
    [SerializeField]
    [Tooltip("What comes out when a ball is not the right one.")]
    private BallDataSO _ballShitData;
    [SerializeField] private float _ejectionForce = 6.0f;

    [Header("Parts")]
    [SerializeField]
    [Tooltip("The electric points. They turn and tighten during the wind-up, and jump on the beat.")]
    private Transform _points;
    [SerializeField] private Transform _core;

    // The eight points look the same after this turn
    private const float PointsTurn = 45f;
    private const float PointsSqueeze = 0.09f;

    protected override bool IsReady => _captureHandler.HoldsBall;

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || !_isRunning) return;

        // Capture only when entering the CENTER trigger
        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball) && CanTake(ball))
        {
            _captureHandler.Capture(ball, CapturePosition);
        }
    }

    /// <summary>
    /// It does not take its own blue balls back.
    /// </summary>
    private bool CanTake(BallEntity ball) => ball.Data == _redBallData || ball.Data != _blueBallData && CanSpoil(ball);

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    protected override void Update()
    {
        base.Update();
        if (IsArmed) Consume(_captureHandler.CapturedBall);
    }

    protected override void OnDisarmed() => GiveBack(_captureHandler.CapturedBall);

    /// <summary>
    /// The new ball takes the place of the old one, and goes on the same way.
    /// </summary>
    protected override void Strike()
    {
        BallDataSO result = _captureHandler.CapturedBall.Data == _redBallData ? _blueBallData : _ballShitData;

        // The handler lets the old ball go by itself
        BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
        _captureHandler.EjectNew(result, CapturePosition, -_captureHandler.EntryDirection, _ejectionForce);
    }

    protected override void ShowMotion()
    {
        _points.localRotation = Quaternion.Euler(0f, 0f, PointsTurn * WindUp);
        _points.localScale = Vector3.one * (1f - PointsSqueeze * (WindUp - Hit));
        _core.localScale = Vector3.one * Pop;
    }
}
