using DG.Tweening;
using UnityEngine;

/// <summary>
/// Makes the cold body of the Sun. A yellow ball waits in the heart, and each of the six other colors has its own entry.
/// An entry has a gauge that empties by itself, and each ball fills a part of it: the balls must never stop.
/// The fusion only goes on while the six gauges hold something and the machine has energy. If one color stops, it goes back slowly.
/// </summary>
public class FusionMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField]
    [Tooltip("The ball of the heart.")]
    private BallDataSO _heartData;
    [SerializeField]
    [Tooltip("The six colors, in the order of their entries: from the right side, counterclockwise. The colors are also in Fusion.shader.")]
    private BallDataSO[] _colorData;
    [SerializeField]
    [Tooltip("The cold body.")]
    private SunMachine _sunPrefab;

    [Header("Fusion")]
    [SerializeField]
    [Tooltip("Time of the whole fusion, in seconds.")]
    private float _fusionDuration = 30f;
    [SerializeField]
    [Tooltip("One ball keeps its entry alive for this long, in seconds.")]
    private float _ballDuration = 5f;
    [SerializeField]
    [Tooltip("Balls that a full gauge holds.")]
    private float _gaugeSize = 2f;
    [SerializeField]
    [Tooltip("Speed at which the fusion goes back when something is missing, 1 for the speed at which it goes on.")]
    private float _lossSpeed = 0.5f;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 2f;
    [SerializeField]
    [Tooltip("Energy taken by each tick of the fusion.")]
    private float _consumptionPerAction = 1f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The quad that draws the whole machine.")]
    private MeshRenderer _screen;

    // Same number as in Fusion.shader
    private const float EntryDistance = 2.02f;

    // Each color has a sixth of the machine
    private const float EntryAngle = 60f;

    // Loaded from a save, the ball of the heart is already in the machine
    private const float InsideDistance = 2f;

    // At rest next to the machine, a yellow ball is a cable
    private const float MinHeartSpeed = 1.5f;

    private const float SwallowDuration = 0.35f;
    private const float SwallowedScale = 0.3f;
    private const float FadeSpeed = 6f;
    private const float BirthWave = 2.2f;

    // The yellow ball gets smaller while the small Sun appears in its place
    private const float HeartHidden = 0.2f;

    // Room between the machine and the new body
    private const float ExitDistance = 5f;
    private static readonly Color BirthColor = new Color(1f, 0.7f, 0.1f);
    private static readonly Vector2[] Exits = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };

    private static readonly int GaugesAId = Shader.PropertyToID("_GaugesA");
    private static readonly int GaugesBId = Shader.PropertyToID("_GaugesB");
    private static readonly int EnergyId = Shader.PropertyToID("_Energy");
    private static readonly int IsFedId = Shader.PropertyToID("_IsFed");
    private static readonly int FusionId = Shader.PropertyToID("_Fusion");

    private readonly float[] _gauges = new float[6]; // From 0 to 1
    private readonly float[] _shownGauges = new float[6];
    private MaterialPropertyBlock _properties;
    private float _fusion; // From 0 to 1
    private float _shownFusion;
    private bool _isFusing;

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    /// <summary>
    /// Part of the fusion that is done, from 0 to 1.
    /// </summary>
    public float Fusion => _fusion;

    private bool HasHeart => _captureHandler.CapturedBall != null && !_captureHandler.IsCentering;

    protected override void Awake()
    {
        base.Awake();
        _properties = new MaterialPropertyBlock();
    }

    /// <summary>
    /// The yellow ball leaves with its normal size, and the fusion starts again.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        _fusion = 0f;
        _isFusing = false;
        base.ReleaseCapturedBall();
    }

    #region Input

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || IsAttracted || !_isRunning || partId != "CENTER") return;
        if (!collider.gameObject.TryGetComponent(out BallEntity ball) || ball.IsProcessing) return;

        if (ball.Data == _heartData)
        {
            bool isInside = Vector2.Distance(ball.Passport.TruePosition, transform.position) < InsideDistance;
            if (isInside || IsThrown(ball, MinHeartSpeed)) _captureHandler.Capture(ball, transform.position);
            return;
        }

        // Without a heart, the balls would be lost for nothing
        int entry = System.Array.IndexOf(_colorData, ball.Data);
        if (entry < 0 || !HasHeart || !IsAtEntry(ball, entry) || _gauges[entry] > 1f - 1f / _gaugeSize) return;
        if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return;

        Swallow(ball, entry);
    }

    public override void OnPartTriggerStay(string partId, Collider2D collider)
    {
        OnPartTriggerEnter(partId, collider);
    }

    private bool IsAtEntry(BallEntity ball, int entry)
    {
        Vector2 local = transform.InverseTransformPoint(ball.Passport.TruePosition);
        return Vector2.Angle(local, GetEntryDirection(entry)) <= EntryAngle * 0.5f;
    }

    private static Vector2 GetEntryDirection(int entry)
    {
        float angle = (entry + 0.5f) * EntryAngle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    /// <summary>
    /// The ball gets small in its entry and is gone. Its color already counts.
    /// </summary>
    private void Swallow(BallEntity ball, int entry)
    {
        _gauges[entry] += 1f / _gaugeSize;
        GameInputManager.Instance?.ForceDrop(ball);
        ball.Lock();
        ball.transform.DOMove(transform.TransformPoint(GetEntryDirection(entry) * EntryDistance), SwallowDuration).SetEase(Ease.OutQuad).SetTarget(ball);
        ball.transform.DOScale(SwallowedScale, SwallowDuration).SetEase(Ease.InQuad).SetTarget(ball).OnComplete(() => BallPoolManager.Instance.ReleaseBall(ball));
    }

    #endregion

    #region Fusion

    protected override void OnTickExecuted()
    {
        bool hasAll = HasHeart && System.Array.TrueForAll(_gauges, gauge => gauge > 0f);
        _isFusing = hasAll && CurrentEnergy >= _consumptionPerAction - 0.001f;
        if (_isFusing) CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
    }

    private void Update()
    {
        if (_isRunning)
        {
            for (int i = 0; i < _gauges.Length; i++) _gauges[i] = Mathf.Max(0f, _gauges[i] - Time.deltaTime / (_ballDuration * _gaugeSize));
        }

        float speed = _isFusing && !IsBeingDragged ? 1f : -_lossSpeed;
        _fusion = Mathf.Clamp01(_fusion + speed * Time.deltaTime / _fusionDuration);
        if (_fusion >= 1f) GiveBirth();
        if (!IsOnScreen) return;

        if (HasHeart) _captureHandler.CapturedBall.transform.localScale = Vector3.one * (1f - Mathf.Clamp01(_fusion / HeartHidden));
        ShowScreen();
    }

    private void GiveBirth()
    {
        _fusion = 0f;
        _isFusing = false;
        Shockwaves.Emit(transform.position, BirthWave, BirthColor);
        ElectricBursts.Emit(transform.position, 0.7f, 1f);
        BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall); // The holder lets it go by itself

        SunMachine sun = Instantiate(_sunPrefab, transform.position, Quaternion.identity);
        sun.Emerge(FindExit());
    }

    /// <summary>
    /// Finds a side with enough room in the zone, the right one if it can.
    /// </summary>
    private Vector2 FindExit()
    {
        Vector2 position = transform.position;
        GameZone zone = GameZone.Instance;
        if (zone != null)
        {
            foreach (Vector2 exit in Exits)
            {
                Vector2 place = position + exit * ExitDistance;
                if ((Vector2)zone.Clamp(place, _sunPrefab.PhysicalRadius) == place) return place;
            }
        }
        return position + Exits[0] * ExitDistance;
    }

    #endregion

    #region Visuals

    private void ShowScreen()
    {
        float fade = 1f - Mathf.Exp(-FadeSpeed * Time.deltaTime);
        for (int i = 0; i < _gauges.Length; i++) _shownGauges[i] = Mathf.Lerp(_shownGauges[i], _gauges[i], fade);
        _shownFusion = Mathf.Lerp(_shownFusion, _fusion, fade);

        _properties.SetVector(GaugesAId, new Vector4(_shownGauges[0], _shownGauges[1], _shownGauges[2], _shownGauges[3]));
        _properties.SetVector(GaugesBId, new Vector4(_shownGauges[4], _shownGauges[5], 0f, 0f));
        _properties.SetFloat(EnergyId, Mathf.Clamp01(ShownEnergy / _maxStorage));
        _properties.SetFloat(IsFedId, LastTransfer > EnergyNetwork.Tolerance || CurrentEnergy >= MaxStorage - 0.001f ? 1f : 0f);
        _properties.SetFloat(FusionId, _shownFusion);
        _screen.SetPropertyBlock(_properties);
    }

    #endregion
}
