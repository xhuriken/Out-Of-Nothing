using DG.Tweening;
using UnityEngine;

/// <summary>
/// Gives life to a BallShit. It is the body, in the center. A red, a blue and a green ball make its soul: each one has its own side.
/// The machine is a round seismograph. It shocks the body three times: each shock melts one ball, whose needle starts to write.
/// Then the heart beats, the lines fall in the body and a black ball wakes up.
/// If the energy is cut between two shocks, the heart stops and everything starts again. The balls inside are not lost.
/// </summary>
public class DefibrillatorMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField]
    [Tooltip("The body.")]
    private BallDataSO _bodyData;
    [SerializeField]
    [Tooltip("The souls, in the order of their entries: from the top, counterclockwise. The colors are also in Defibrillator.shader.")]
    private BallDataSO[] _soulData;
    [SerializeField] private BallDataSO _blackBallData;

    [Header("Holders")]
    [SerializeField] private BallCaptureHandler _bodyHolder;
    [SerializeField]
    [Tooltip("In the same order as the souls.")]
    private BallCaptureHandler[] _soulHolders;

    [Header("Life")]
    [SerializeField] private int _shockCount = 3;
    [SerializeField]
    [Tooltip("Shortest time between two shocks, in seconds.")]
    private float _shockInterval = 1.4f;
    [SerializeField]
    [Tooltip("Time without energy before the heart stops, in seconds.")]
    private float _flatlineDelay = 2f;
    [SerializeField]
    [Tooltip("Time the heart beats before the ball wakes up, in seconds.")]
    private float _fusionDuration = 3.4f;
    [SerializeField]
    [Tooltip("Time the new ball stays in the heart, in seconds.")]
    private float _birthDuration = 1.2f;
    [SerializeField] private float _ejectionForce = 16f;
    [SerializeField]
    [Tooltip("Time before the new ball starts to hunt, in seconds.")]
    private float _sleepDuration = 2f;

    [Header("Energy Settings")]
    [SerializeField] private float _inputTransferSpeed = 2f;
    [SerializeField]
    [Tooltip("Energy of one shock.")]
    private float _consumptionPerAction = 10f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The quad that draws the whole machine.")]
    private MeshRenderer _screen;

    // Same number as in Defibrillator.shader
    private const float EntryDistance = 2f;

    // Each color has a third of the machine
    private const float FirstEntryAngle = 90f;
    private const float EntryAngle = 120f;

    // The lines fall in the body at this part of the fusion
    private const float MergeStart = 0.76f;
    private const float MeltDuration = 0.4f;
    private const float NeverSince = -1f;
    private const float ShockDuration = 0.5f;
    private const float ShockWave = 1.4f;
    private const float BirthWave = 2.2f;
    private const float JoltScale = 0.45f;
    private const float JoltDuration = 0.4f;
    private const float Tremble = 0.05f;
    private const float FadeSpeed = 5f;
    private static readonly Color ShockColor = new Color(0.7f, 0.85f, 1f);
    private static readonly Color LifeColor = new Color(0.86f, 0.86f, 0.92f);
    private static readonly Color LivingColor = new Color(0.08f, 0.04f, 0.08f);

    private static readonly int BallsId = Shader.PropertyToID("_Balls");
    private static readonly int LinesId = Shader.PropertyToID("_Lines");
    private static readonly int SinceId = Shader.PropertyToID("_Since");
    private static readonly int EnergyId = Shader.PropertyToID("_Energy");
    private static readonly int IsFedId = Shader.PropertyToID("_IsFed");
    private static readonly int LifeId = Shader.PropertyToID("_Life");
    private static readonly int ShockId = Shader.PropertyToID("_Shock");
    private static readonly int MergeId = Shader.PropertyToID("_Merge");

    private MaterialPropertyBlock _properties;
    private int _shocks;
    private float _nextShock;
    private float _lastFedTime;
    private float _shockTime = float.NegativeInfinity;
    private bool _isFusing;
    private float _fusion; // From 0 to 1
    private BallEntity _newborn; // The body holder keeps it until it leaves

    // Each soul melts at its shock, and comes back if the heart stops
    private readonly float[] _melted = new float[3];

    // When the needles wrote something: the paper still shows it after the heart stops
    private readonly float[] _shockTimes = { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
    private float _heartTime = float.NegativeInfinity;
    private float _life;
    private float _merge;

    private bool IsGivingBirth => _newborn != null && _bodyHolder.CapturedBall == _newborn;

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    /// <summary>
    /// Shocks the body already got.
    /// </summary>
    public int Shocks => _shocks;

    protected override void Awake()
    {
        base.Awake();
        _captureHandler = _bodyHolder;
        _properties = new MaterialPropertyBlock();
    }

    /// <summary>
    /// Gives all the balls back to the pool.
    /// </summary>
    protected override void OnDisable()
    {
        StopHeart();
        foreach (BallCaptureHandler holder in _soulHolders)
        {
            if (holder.CapturedBall != null && BallPoolManager.Instance != null) BallPoolManager.Instance.ReleaseBall(holder.CapturedBall);
        }
        base.OnDisable();
    }

    /// <summary>
    /// Lets all the balls go.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        StopHeart();
        foreach (BallCaptureHandler holder in _soulHolders)
        {
            if (holder.CapturedBall != null && !holder.IsCentering) holder.CapturedBall.transform.localScale = Vector3.one;
            holder.ReleaseCapturedBall();
        }
        base.ReleaseCapturedBall();
    }

    public override bool OnDragStart()
    {
        if (_isFusing || IsGivingBirth) return false;
        return base.OnDragStart();
    }

    #region Input

    public override void OnPartTriggerEnter(string partId, Collider2D collider)
    {
        if (IsBeingDragged || IsAttracted || !_isRunning || _isFusing || IsGivingBirth) return;
        if (partId != "CENTER" || !collider.gameObject.TryGetComponent(out BallEntity ball)) return;

        // A big BallShit does not fit
        if (ball.Behavior is BallShitBehavior shit && shit.Level > 0) return;

        if (ball.Data == _bodyData)
        {
            _bodyHolder.Capture(ball, transform.position);
            return;
        }

        int entry = System.Array.IndexOf(_soulData, ball.Data);
        if (entry < 0 || !IsAtEntry(ball, entry)) return;
        if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return;

        _soulHolders[entry].Capture(ball, GetEntryPosition(entry));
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
        float angle = (FirstEntryAngle + entry * EntryAngle) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private Vector3 GetEntryPosition(int entry)
    {
        return transform.TransformPoint(GetEntryDirection(entry) * EntryDistance);
    }

    private static bool IsReady(BallCaptureHandler holder) => holder.CapturedBall != null && !holder.IsCentering;

    private bool IsComplete => IsReady(_bodyHolder) && System.Array.TrueForAll(_soulHolders, IsReady);

    #endregion

    #region Life

    protected override void OnTickExecuted()
    {
        if (_isFusing || IsGivingBirth) return;
        if (!IsComplete)
        {
            StopHeart();
            return;
        }

        bool canShock = CurrentEnergy >= _consumptionPerAction - 0.001f;
        if (canShock || LastTransfer > EnergyNetwork.Tolerance) _lastFedTime = Time.time;
        else if (Time.time > _lastFedTime + _flatlineDelay) StopHeart();

        if (Time.time < _nextShock) return;
        if (_shocks >= _shockCount)
        {
            _isFusing = true;
            _heartTime = Time.time;
        }
        else if (canShock) Shock();
    }

    private void Shock()
    {
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
        if (_shocks < _shockTimes.Length) _shockTimes[_shocks] = Time.time;
        _shocks++;
        _nextShock = Time.time + _shockInterval;
        _shockTime = Time.time;

        Transform body = _bodyHolder.CapturedBall.transform;
        body.DOPunchScale(Vector3.one * JoltScale, JoltDuration, 6).SetTarget(_bodyHolder.CapturedBall);
        Shockwaves.Emit(transform.position, ShockWave, ShockColor);
        ElectricBursts.Emit(transform.position, _bodyHolder.CapturedBall.Collider.radius, 1f);
    }

    /// <summary>
    /// The body is dead again. The balls stay where they are.
    /// </summary>
    private void StopHeart()
    {
        _shocks = 0;
        _isFusing = false;
        _fusion = 0f;
        _heartTime = float.NegativeInfinity;
        if (_bodyHolder.CapturedBall != null && !IsGivingBirth) Tint(_bodyHolder.CapturedBall, 0f);
    }

    /// <summary>
    /// The heart beats, then its lines fall in the body.
    /// </summary>
    private void Fuse()
    {
        if (!IsComplete)
        {
            StopHeart();
            return;
        }

        _fusion = Mathf.Min(_fusion + Time.deltaTime / _fusionDuration, 1f);
        if (_fusion >= 1f) GiveBirth();
    }

    private void GiveBirth()
    {
        _isFusing = false;
        _fusion = 0f;

        // The holders let the balls go by themselves
        foreach (BallCaptureHandler holder in _soulHolders) BallPoolManager.Instance.ReleaseBall(holder.CapturedBall);
        BallPoolManager.Instance.ReleaseBall(_bodyHolder.CapturedBall);
        Shockwaves.Emit(transform.position, BirthWave, LifeColor);
        ElectricBursts.Emit(transform.position, 0.36f, 1f);

        BallEntity newborn = BallPoolManager.Instance.SpawnBall(_blackBallData, transform.position);
        if (newborn == null) return;

        _newborn = newborn;
        _bodyHolder.Capture(newborn, transform.position);
        newborn.transform.localScale = Vector3.zero;
        newborn.transform.DOScale(Vector3.one, _birthDuration).SetEase(Ease.OutElastic).SetTarget(newborn).OnComplete(() =>
        {
            _shocks = 0;
            _newborn = null;
            _heartTime = float.NegativeInfinity;

            // It leaves between the blue and the green side
            _bodyHolder.EntryDirection = transform.up;
            _bodyHolder.EjectCapturedBall(_ejectionForce);
            ((BlackBallBehavior)newborn.Behavior).Sleep(_sleepDuration);
        });
    }

    #endregion

    #region Visuals

    private void Update()
    {
        if (_isFusing) Fuse();
        MeltSouls();
        if (!IsOnScreen) return;

        float shock = 1f - Mathf.Clamp01((Time.time - _shockTime) / ShockDuration);
        ShowBody(shock);
        ShowScreen(shock);
    }

    /// <summary>
    /// The balls of the shocks already done are gone in their lines. The holders keep them until the birth.
    /// </summary>
    private void MeltSouls()
    {
        for (int i = 0; i < _melted.Length; i++)
        {
            _melted[i] = Mathf.MoveTowards(_melted[i], i < _shocks ? 1f : 0f, Time.deltaTime / MeltDuration);
            if (IsReady(_soulHolders[i])) _soulHolders[i].CapturedBall.transform.localScale = Vector3.one * (1f - _melted[i]);
        }
    }

    /// <summary>
    /// The body trembles and gets darker as life comes.
    /// </summary>
    private void ShowBody(float shock)
    {
        if (!IsReady(_bodyHolder) || IsGivingBirth) return;

        float life = Mathf.Max((float)_shocks / _shockCount * 0.5f, _fusion);
        Tint(_bodyHolder.CapturedBall, life);
        _bodyHolder.CarryTo(transform.position + (Vector3)(Random.insideUnitCircle * (Tremble * Mathf.Max(shock, _fusion))));
    }

    /// <summary>
    /// The pool gives the ball its own color back.
    /// </summary>
    private static void Tint(BallEntity ball, float life)
    {
        Color color = Color.Lerp(ball.Data.color, LivingColor, life);
        ball.Renderer.ColorInner = color * 0.7f;
        ball.Renderer.ColorOuter = color;
    }

    private void ShowScreen(float shock)
    {
        float fade = 1f - Mathf.Exp(-FadeSpeed * Time.deltaTime);
        _life = Mathf.Lerp(_life, _isFusing ? 1f : 0f, fade);
        _merge = _isFusing ? Mathf.InverseLerp(MergeStart, 1f, _fusion) : IsGivingBirth ? 1f : Mathf.MoveTowards(_merge, 0f, Time.deltaTime);

        _properties.SetVector(BallsId, new Vector4(GetFilled(0), GetFilled(1), GetFilled(2), 0f));
        _properties.SetVector(LinesId, new Vector4(_melted[0], _melted[1], _melted[2], 0f));
        _properties.SetVector(SinceId, new Vector4(GetSince(_shockTimes[0]), GetSince(_shockTimes[1]), GetSince(_shockTimes[2]), GetSince(_heartTime)));
        _properties.SetFloat(EnergyId, Mathf.Clamp01(ShownEnergy / _maxStorage));
        _properties.SetFloat(IsFedId, LastTransfer > EnergyNetwork.Tolerance || CurrentEnergy >= MaxStorage - 0.001f ? 1f : 0f);
        _properties.SetFloat(LifeId, _life);
        _properties.SetFloat(ShockId, shock * shock);
        _properties.SetFloat(MergeId, Mathf.SmoothStep(0f, 1f, _merge));
        _screen.SetPropertyBlock(_properties);
    }

    private float GetFilled(int entry) => IsReady(_soulHolders[entry]) ? 1f - _melted[entry] : 0f;

    /// <summary>
    /// Seconds since this moment, or a negative number if it never came.
    /// </summary>
    private static float GetSince(float time) => float.IsNegativeInfinity(time) ? NeverSince : Time.time - time;

    #endregion
}
