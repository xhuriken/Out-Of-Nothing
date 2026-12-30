using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and turns it into a Blue ball on its beat.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class BlueOscillator : GridMachine
{
    [Header("Oscillator Settings")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _blueBallData;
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
        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball) && ball.Data == _redBallData)
        {
            _captureHandler.Capture(ball, CapturePosition);
        }
    }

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
    /// The blue ball takes the place of the red one, and goes on the same way.
    /// </summary>
    protected override void Strike()
    {
        // The handler lets the red ball go by itself
        BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
        _captureHandler.EjectNew(_blueBallData, CapturePosition, -_captureHandler.EntryDirection, _ejectionForce);
    }

    protected override void ShowMotion()
    {
        _points.localRotation = Quaternion.Euler(0f, 0f, PointsTurn * WindUp);
        _points.localScale = Vector3.one * (1f - PointsSqueeze * (WindUp - Hit));
        _core.localScale = Vector3.one * Pop;
    }
}
