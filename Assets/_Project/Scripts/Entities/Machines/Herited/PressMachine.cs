using DG.Tweening;
using Shapes;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Machine that crushes red balls into a brown ball.
/// It is open on its four sides. Each red ball closes the jaws by one notch. With enough of them, the jaws slam:
/// the brown ball leaves by the side that faces its nearest wall, and a shockwave pushes the balls around.
/// </summary>
[RequireComponent(typeof(BallCaptureHandler))]
public class PressMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField] private BallDataSO _brownBallData;

    [Header("Press Settings")]
    [SerializeField] private int _ballsPerCrush = 3;
    [SerializeField] private float _ejectionForce = 6f;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 0.5f;
    [SerializeField] private float _consumptionPerAction = 20f;

    [Header("Shockwave")]
    [SerializeField] private float _shockwaveRadius = 2.5f;
    [SerializeField] private float _shockwaveForce = 4f;
    [SerializeField] private LayerMask _shockwaveMask;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The four corners. They move towards the center.")]
    private Transform[] _jaws;
    [SerializeField] private Rectangle[] _energyRenderers;
    [SerializeField]
    [Tooltip("The red balls already crushed, seen as one ball that grows and turns brown.")]
    private Disc _core;
    [SerializeField] private Disc _shockwave;
    [SerializeField]
    [Tooltip("Shows the side the brown ball will take.")]
    private Transform _exitArrow;
    [SerializeField]
    [Tooltip("How much each red ball closes the jaws.")]
    private float _jawNotch = 0.07f;
    [SerializeField]
    [Tooltip("How much the jaws close when they slam.")]
    private float _jawCrush = 0.45f;

    private const float AbsorbDuration = 0.2f;
    private const float JawSpeed = 1f;
    private const float WindUpDuration = 0.35f;
    private const float SlamDuration = 0.07f;
    private const float HoldDuration = 0.12f;
    private const float ReopenDuration = 0.3f;
    private const float ShockwaveDuration = 0.35f;
    private const float CoreShake = 0.012f;
    private const float DashSpeed = 0.5f;

    // The capture still moves the brown ball during its first 0.4 second: it must not leave before
    private const float RecoverDuration = 0.45f;

    // Without energy at all, the jaws still move a little
    private const float MinEfficiency = 0.1f;

    private readonly List<Collider2D> _ballsInRange = new List<Collider2D>();
    private Vector3[] _jawRests;
    private Color _shockwaveColor;
    private Color _gaugeColor;
    private float _jawOffset;
    private float _dashOffset;

    private Tween _absorbTween;
    private Tween _crushTween;

    // The brown ball on its way out. The handler keeps it until it leaves
    private BallEntity _output;

    private bool IsCrushing => _crushTween.IsActive();
    private bool IsEjecting => _output != null && _captureHandler.CapturedBall == _output;

    /// <summary>
    /// Red balls already crushed, waiting for the next ones.
    /// </summary>
    public int StoredBalls { get; set; }

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    protected override void Awake()
    {
        base.Awake();
        _jawRests = System.Array.ConvertAll(_jaws, jaw => jaw.localPosition);
        _gaugeColor = _energyRenderers[0].Color;
        _shockwaveColor = _shockwave.Color;
        _shockwave.gameObject.SetActive(false);
        _core.gameObject.SetActive(false);
    }

    protected override void OnDisable()
    {
        DOTween.Kill(this);
        base.OnDisable();
    }

    public override bool OnDragStart()
    {
        if (IsCrushing || IsEjecting) return false;
        return base.OnDragStart();
    }

    #region Input

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || !_isRunning) return;
        if (StoredBalls >= _ballsPerCrush || IsCrushing) return;

        if (partId == "CENTER" && collider.gameObject.TryGetComponent(out BallEntity ball) && ball.Data == _redBallData)
        {
            _captureHandler.Capture(ball, CapturePosition);
        }
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    /// <summary>
    /// Crushes the red ball between the jaws and adds it to the core.
    /// </summary>
    private void Absorb(BallEntity ball)
    {
        _absorbTween = ball.transform.DOScale(Vector3.zero, AbsorbDuration).SetEase(Ease.InBack).SetTarget(ball).OnComplete(() =>
        {
            // The handler lets the ball go by itself
            BallPoolManager.Instance.ReleaseBall(ball);
            StoredBalls++;
        });
    }

    #endregion

    #region Crush

    protected override void OnTickExecuted()
    {
        if (StoredBalls < _ballsPerCrush || IsCrushing || IsEjecting) return;
        if (CurrentEnergy < _consumptionPerAction - 0.001f) return;

        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
        StartCrush();
    }

    /// <summary>
    /// The jaws open to gain speed, slam, then open again.
    /// </summary>
    private void StartCrush()
    {
        float efficiency = Mathf.Max(NetworkEfficiency, MinEfficiency);
        _crushTween = DOTween.Sequence().SetTarget(this)
            .Append(MoveJaws(0f, WindUpDuration / efficiency, Ease.OutQuad))
            .Append(MoveJaws(_jawCrush, SlamDuration, Ease.InQuad))
            .AppendCallback(Slam)
            .AppendInterval(HoldDuration)
            .Append(MoveJaws(0f, ReopenDuration, Ease.OutBack));
    }

    private Tween MoveJaws(float offset, float duration, Ease ease)
    {
        return DOTween.To(() => _jawOffset, x => _jawOffset = x, offset, duration).SetEase(ease);
    }

    /// <summary>
    /// Replaces the core by a brown ball, flat at first.
    /// </summary>
    private void Slam()
    {
        StoredBalls = 0;
        SendShockwave();

        BallEntity brown = BallPoolManager.Instance.SpawnBall(_brownBallData, CapturePosition);
        if (brown == null) return;

        _output = brown;
        _captureHandler.Capture(brown, CapturePosition);
        brown.transform.rotation = transform.rotation;
        brown.transform.localScale = new Vector3(1.5f, 0.5f, 1f);
        brown.transform.DOScale(Vector3.one, RecoverDuration).SetEase(Ease.OutElastic).SetTarget(brown).OnComplete(() =>
        {
            brown.transform.rotation = Quaternion.identity;
            _captureHandler.EntryDirection = -GetExitDirection();
            _captureHandler.EjectCapturedBall(_ejectionForce);
            _output = null;
        });
    }

    /// <summary>
    /// The brown ball goes to its nearest wall: it leaves by the side that faces it.
    /// </summary>
    private Vector2 GetExitDirection()
    {
        return GameZone.Instance != null ? (Vector2)GameZone.Instance.GetNearestSide(transform.position, out _) : (Vector2)transform.right;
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

        if (!IsOnScreen) return;

        _shockwave.gameObject.SetActive(true);
        DOVirtual.Float(0f, 1f, ShockwaveDuration, ShowShockwave).SetEase(Ease.OutQuad).SetTarget(this)
            .OnComplete(() => _shockwave.gameObject.SetActive(false));
    }

    private void ShowShockwave(float progress)
    {
        _shockwave.Radius = _shockwaveRadius * progress;
        Color color = _shockwaveColor;
        color.a *= 1f - progress;
        _shockwave.Color = color;
    }

    #endregion

    private void Update()
    {
        BallEntity ball = _captureHandler.CapturedBall;
        if (ball != null && !_captureHandler.IsCentering && !IsEjecting && !_absorbTween.IsActive()) Absorb(ball);

        if (!IsCrushing) _jawOffset = Mathf.MoveTowards(_jawOffset, _jawNotch * StoredBalls, JawSpeed * Time.deltaTime);
        for (int i = 0; i < _jaws.Length; i++) _jaws[i].localPosition = _jawRests[i] - _jawRests[i].normalized * _jawOffset;

        if (!IsOnScreen) return;

        ShowCore();
        ShowEnergy();
        _exitArrow.right = GetExitDirection();
    }

    /// <summary>
    /// The gaps between the dashes close as the energy goes up. The gauges are gray when energy is missing.
    /// </summary>
    private void ShowEnergy()
    {
        bool isReceiving = LastTransfer > EnergyNetwork.Tolerance;
        bool isFull = CurrentEnergy >= MaxStorage - 0.001f;
        if (isReceiving) _dashOffset += Time.deltaTime * DashSpeed;

        foreach (Rectangle gauge in _energyRenderers)
        {
            gauge.DashSpacing = 1f - Mathf.Clamp01(ShownEnergy / _maxStorage);
            float dashPeriod = gauge.DashSize + gauge.DashSpacing;
            if (dashPeriod > 0f) gauge.DashOffset = _dashOffset % dashPeriod;
            gauge.Color = isFull || isReceiving ? _gaugeColor : Color.gray;
        }
    }

    /// <summary>
    /// The core grows, turns brown and shakes more with each red ball.
    /// </summary>
    private void ShowCore()
    {
        bool hasCore = StoredBalls > 0;
        if (_core.gameObject.activeSelf != hasCore) _core.gameObject.SetActive(hasCore);
        if (!hasCore) return;

        float fill = Mathf.Clamp01((float)StoredBalls / _ballsPerCrush);
        _core.Radius = _brownBallData.radius * Mathf.Lerp(0.5f, 1f, fill);
        _core.Color = Color.Lerp(_redBallData.color, _brownBallData.color, fill);
        _core.transform.localPosition = (Vector3)(Random.insideUnitCircle * (CoreShake * (StoredBalls - 1)));
    }
}
