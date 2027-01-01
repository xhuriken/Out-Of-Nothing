using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Machine that crushes red balls into a brown ball. It takes other balls too, but a single one
/// spoils the mix: it gives a BallShit.
/// It is open on three sides, the last one is its exit. On each beat, the jaws bite the ball that waits between them, then stay a bit more closed.
/// With enough balls, they slam on the beat of the machine: the new ball leaves by the exit, on the right of the machine,
/// and a shockwave pushes the balls around.
/// Each jaw carries one quarter of the gauge.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class PressMachine : GridMachine
{
    [Header("Balls")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _brownBallData;
    [SerializeField]
    [Tooltip("What comes out when a ball is not the right one.")]
    private BallDataSO _ballShitData;

    [Header("Press Settings")]
    [SerializeField] private int _ballsPerCrush = 3;
    [SerializeField] private float _ejectionForce = 6f;

    [Header("Shockwave")]
    [SerializeField] private float _shockwaveRadius = 2.5f;
    [SerializeField] private float _shockwaveForce = 4f;
    [SerializeField] private LayerMask _shockwaveMask;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The four corners. They move towards the center.")]
    private Transform[] _jaws;
    [SerializeField]
    [Tooltip("The balls already crushed, seen as one ball that grows and takes the color of the result.")]
    private Disc _core;
    [SerializeField] private Disc _shockwave;

    // How far the jaws go to the center. Each ball leaves them a bit more closed, but another one can still enter
    private const float JawNotch = 0.085f;
    private const float JawWindUp = -0.12f;
    private const float JawBite = 0.4f;
    private const float JawSlam = 0.47f;

    // A bite: the jaws open a little, snap on the beat, hold, then come back
    private const float JawInspire = 0.08f;
    private const float InspireDuration = 0.25f;
    private const float SnapDuration = 0.06f;
    private const float BiteHold = 0.08f;
    private const float BiteReturn = 0.28f;

    private const float CoreShake = 0.012f;
    private const float CorePop = 0.3f;
    private const float CorePopDuration = 0.3f;

    private const float ShockwaveDuration = 0.35f;
    private const float BiteWaveRadius = 1.4f;

    // The new ball is flat first, then leaves as soon as the jaws open
    private const float RecoverDuration = 0.45f;
    private const float ExitDelay = 0.12f;

    private const long NoBite = -1;

    private readonly List<Collider2D> _ballsInRange = new List<Collider2D>();
    private Vector3[] _jawRests;
    private Color _shockwaveColor;

    private long _biteBeat = NoBite;
    private long _bittenBeat = NoBite;

    /// <summary>
    /// Balls already crushed, waiting for the next ones.
    /// </summary>
    public int StoredBalls { get; set; }

    /// <summary>
    /// True if one of them was not red.
    /// </summary>
    public bool IsSpoiled { get; set; }

    private BallDataSO Result => IsSpoiled ? _ballShitData : _brownBallData;

    protected override bool IsReady => StoredBalls >= _ballsPerCrush;

    protected override void Awake()
    {
        base.Awake();
        _captureHandler.HasPlace = () => StoredBalls < _ballsPerCrush;
        _jawRests = System.Array.ConvertAll(_jaws, jaw => jaw.localPosition);
        _shockwaveColor = _shockwave.Color;
        _shockwave.gameObject.SetActive(false);
        _core.gameObject.SetActive(false);
    }

    protected override void OnDisable()
    {
        DOTween.Kill(this, true);
        _biteBeat = NoBite;
        base.OnDisable();
    }

    public override void ReleaseCapturedBall()
    {
        _biteBeat = NoBite;
        base.ReleaseCapturedBall();
    }

    #region Bite

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (!IsWorking) return;

        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball) && CanTake(ball))
        {
            _captureHandler.Capture(ball, CapturePosition);
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// The brown balls bounce back from the wall: they must not go back in.
    /// </summary>
    private bool CanTake(BallEntity ball) => ball.Data == _redBallData || ball.Data != _brownBallData && CanSpoil(ball);

    /// <summary>
    /// A bite needs no energy: it falls on every beat of the measure, as long as there is a ball to crush.
    /// </summary>
    protected override void OnTickExecuted()
    {
        long tick = PowerTickManager.Instance.CurrentTickCount;
        long beat = tick / PowerTickManager.TicksPerBeat;

        // A ball that enters in the first half of a beat is at the center before the next one
        bool comesInTime = _captureHandler.CapturedBall != null && tick % PowerTickManager.TicksPerBeat <= PowerTickManager.TicksPerBeat / 2;
        if (beat == _biteBeat) Bite(beat);
        else if (_biteBeat == NoBite && (comesInTime || _captureHandler.HoldsBall)) _biteBeat = beat + 1;

        base.OnTickExecuted();
    }

    private void Bite(long beat)
    {
        _biteBeat = NoBite;
        if (!_captureHandler.HoldsBall) return;

        IsSpoiled |= _captureHandler.CapturedBall.Data != _redBallData;

        // The handler lets the ball go by itself
        BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
        StoredBalls++;
        _bittenBeat = beat;
        if (IsOnScreen) ShowWave(BiteWaveRadius);
    }

    #endregion

    #region Slam

    public override bool FindResult(BallDataSO ball, Vector2 entry, out BallThrow next)
    {
        next = new BallThrow(_brownBallData, (Vector2)CapturePosition + (Vector2)transform.right * BallCaptureHandler.EjectionDistance, transform.right, _ejectionForce);
        return ball == _redBallData;
    }

    public override float FindRate(BallDataSO ball, System.Func<BallDataSO, float> comes) => comes(ball) / _ballsPerCrush;

    public override float GetUse(BallDataSO ball) => _ballsPerCrush;

    /// <summary>
    /// Replaces the core by a new ball, flat at first. A brown ball falls to the wall in front of the exit, or the nearest one would pull it back in.
    /// </summary>
    protected override void Strike()
    {
        BallDataSO result = Result;
        StoredBalls = 0;
        IsSpoiled = false;
        SendShockwave();

        BallEntity output = BallPoolManager.Instance.SpawnBall(result, CapturePosition);
        if (output == null) return;

        output.Lock();
        output.transform.rotation = transform.rotation;
        output.transform.localScale = new Vector3(1.5f, 0.5f, 1f);
        output.transform.DOScale(Vector3.one, RecoverDuration).SetEase(Ease.OutElastic).SetTarget(output)
            .OnComplete(() => output.transform.rotation = Quaternion.identity);
        Vector2 way = _captureHandler.Eject(output, transform.right, _ejectionForce, ExitDelay);
        if (output.Behavior is BrownBallBehavior brown && GameZone.Instance != null) brown.Aim(GetFacingSide(way));
    }

    /// <summary>
    /// Finds the wall a ball meets if it goes straight out of the machine.
    /// </summary>
    private Vector2 GetFacingSide(Vector2 way)
    {
        Vector2 across = Vector2.right * Mathf.Sign(way.x);
        Vector2 along = Vector2.up * Mathf.Sign(way.y);
        GameZone zone = GameZone.Instance;
        float acrossWay = zone.GetDistance(transform.position, across) / Mathf.Max(Mathf.Abs(way.x), 0.0001f);
        float alongWay = zone.GetDistance(transform.position, along) / Mathf.Max(Mathf.Abs(way.y), 0.0001f);
        return acrossWay < alongWay ? across : along;
    }

    /// <summary>
    /// Pushes the free balls around. The yellow ones stay: they are the cables of the machine.
    /// </summary>
    private void SendShockwave()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(_shockwaveMask);
        Vector2 center = CapturePosition;
        Physics2D.OverlapCircle(center, _shockwaveRadius, filter, _ballsInRange);

        foreach (Collider2D collider in _ballsInRange)
        {
            if (!collider.TryGetComponent(out BallEntity ball) || ball.IsProcessing || ball.Behavior is YellowBallBehavior) continue;

            Vector2 offset = ball.Rb.position - center;
            float strength = 1f - Mathf.Clamp01(offset.magnitude / _shockwaveRadius);
            ball.Passport.ApplyImpulse(offset.normalized * (_shockwaveForce * strength), PhysicsPriority.Behavior);
        }

        if (IsOnScreen) ShowWave(_shockwaveRadius);
    }

    /// <summary>
    /// Draws a circle that opens and fades.
    /// </summary>
    private void ShowWave(float radius)
    {
        DOTween.Kill(this);
        _shockwave.gameObject.SetActive(true);
        DOVirtual.Float(0f, 1f, ShockwaveDuration, progress =>
        {
            _shockwave.Radius = radius * progress;
            Color color = _shockwaveColor;
            color.a *= (1f - progress) * radius / _shockwaveRadius;
            _shockwave.Color = color;
        }).SetEase(Ease.OutQuad).SetTarget(this).OnComplete(() => _shockwave.gameObject.SetActive(false));
    }

    #endregion

    #region Visuals

    protected override void ShowMotion()
    {
        float beatDuration = PowerTickManager.Instance.BeatDuration;
        double time = PowerTickManager.Instance.BeatTime;
        float before = _biteBeat == NoBite ? Mathf.Infinity : (float)(_biteBeat - time) * beatDuration;
        float since = _bittenBeat == NoBite ? Mathf.Infinity : (float)(time - _bittenBeat) * beatDuration;

        float offset = GetJawOffset(before, since);
        for (int i = 0; i < _jaws.Length; i++) _jaws[i].localPosition = _jawRests[i] - _jawRests[i].normalized * offset;

        // The jaws go to the center along a diagonal: the same way on each axis
        Gauge.Shift = offset / Mathf.Sqrt(2f);

        ShowCore(since);
    }

    /// <summary>
    /// Finds how far the jaws are to the center. Each movement ends exactly on its beat.
    /// </summary>
    /// <param name="before">Time before the next bite, in seconds.</param>
    /// <param name="since">Time since the last one.</param>
    private float GetJawOffset(float before, float since)
    {
        float inspire = Mathf.SmoothStep(0f, 1f, 1f - before / InspireDuration);
        float rest = Mathf.Lerp(JawNotch * StoredBalls, JawWindUp, WindUp) - JawInspire * inspire;

        float snap = Mathf.Clamp01(1f - before / SnapDuration);
        float comeBack = since < BiteHold + BiteReturn
            ? 1f - DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01((since - BiteHold) / BiteReturn), Ease.OutBack)
            : 0f;
        float bite = snap > 0f ? Mathf.Max(snap * snap, comeBack) : comeBack;
        return Mathf.LerpUnclamped(Mathf.LerpUnclamped(rest, JawBite, bite), JawSlam, Hit);
    }

    /// <summary>
    /// The core grows, takes the color of the result and shakes more with each ball. It jumps on each bite.
    /// </summary>
    private void ShowCore(float since)
    {
        bool hasCore = StoredBalls > 0;
        if (_core.gameObject.activeSelf != hasCore) _core.gameObject.SetActive(hasCore);
        if (!hasCore) return;

        float fill = Mathf.Clamp01((float)StoredBalls / _ballsPerCrush);
        _core.Radius = Result.radius * Mathf.Lerp(0.5f, 1f, fill) * (1f + CorePop * Fall(since, CorePopDuration));
        _core.Color = Color.Lerp(_redBallData.color, Result.color, fill);
        _core.transform.localPosition = (Vector3)(Random.insideUnitCircle * (CoreShake * (StoredBalls - 1)));
    }

    #endregion
}
