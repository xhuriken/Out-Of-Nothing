using UnityEngine;

/// <summary>
/// Machine that captures a Red ball and turns it into a Blue ball on its beat. It leaves by the exit, on the right of the machine.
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
    [Tooltip("The electric points. They turn into the center during the wind-up, and come back after the beat.")]
    private Transform _points;
    [SerializeField]
    [Tooltip("It turns with the points.")]
    private Transform _border;
    [SerializeField] private Transform _core;
    [SerializeField]
    [Tooltip("The waves of the exit, from the closest to the machine.")]
    private Transform[] _waves;

    // Half a turn to the center, and half a turn back
    private const float Turn = 180f;
    private const float ClosedSize = 0.01f;

    // With current, the points breathe: once every two beats
    private const float BreathSize = 0.08f;
    private const float BreathFade = 0.5f;
    private float _breath;

    // The strike goes through the waves of the exit, one after the other
    private const float WaveReach = 0.16f;
    private const float WaveDelay = 0.07f;
    private const float WaveDuration = 0.35f;

    protected override bool IsReady => _captureHandler.HoldsBall;

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (!IsWorking) return;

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

    public override bool FindThrow(out BallThrow next)
    {
        next = new BallThrow(_blueBallData, (Vector2)CapturePosition + (Vector2)transform.right * BallCaptureHandler.EjectionDistance, transform.right, _ejectionForce);
        return true;
    }

    public override bool FindResult(BallDataSO ball, Vector2 entry, out BallThrow next)
    {
        next = default;
        return ball == _redBallData && FindThrow(out next);
    }

    /// <summary>
    /// The new ball takes the place of the old one, and leaves by the exit.
    /// </summary>
    protected override void Strike()
    {
        BallDataSO result = _captureHandler.CapturedBall.Data == _redBallData ? _blueBallData : _ballShitData;

        // The handler lets the old ball go by itself
        BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
        _captureHandler.EjectNew(result, CapturePosition, transform.right, _ejectionForce);
    }

    /// <summary>
    /// Size of the ring of points.
    /// </summary>
    /// <param name="closed">0 at rest, 1 with all the points in the center.</param>
    public static float GetPointsSize(float closed, float breath = 0f) => Mathf.LerpUnclamped(1f + breath, ClosedSize, closed);

    /// <summary>
    /// How far a wave of the exit jumps after a strike.
    /// </summary>
    public static float GetWaveShift(float sinceStrike, int wave)
    {
        float time = sinceStrike - wave * WaveDelay;
        return time is > 0f and < WaveDuration ? WaveReach * Mathf.Sin(time / WaveDuration * Mathf.PI) : 0f;
    }

    protected override void ShowMotion()
    {
        _breath = Mathf.MoveTowards(_breath, IsPowered ? 1f : 0f, Time.deltaTime / BreathFade);
        float breath = 0.5f - 0.5f * Mathf.Cos((float)(PowerTickManager.Instance.BeatTime % 2d) * Mathf.PI);

        // The end of the wind-up and the start of the strike follow each other: the points stay in the center on the beat
        float closed = WindUp + Hit;
        _points.localScale = Vector3.one * GetPointsSize(closed, BreathSize * _breath * breath);
        _points.localRotation = _border.localRotation = Quaternion.Euler(0f, 0f, Turn * closed);
        _core.localScale = Vector3.one * Pop;
        for (int i = 0; i < _waves.Length; i++) _waves[i].localPosition = Vector3.right * GetWaveShift(TimeSinceStrike, i);
    }
}
