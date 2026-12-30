using DG.Tweening;
using UnityEngine;

/// <summary>
/// Gives life to a BallShit. It is the body, in the center. Six other balls, one of each color, make its soul: each one has its own entry.
/// The machine shocks the body three times, then the six souls turn faster and faster and merge into it: a black ball wakes up.
/// If the energy is cut between two shocks, the heart stops and everything starts again. The balls inside are not lost.
/// </summary>
public class DefibrillatorMachine : MachineEntity, IEnergyConsumer
{
    [Header("Balls")]
    [SerializeField]
    [Tooltip("The body.")]
    private BallDataSO _bodyData;
    [SerializeField]
    [Tooltip("The six souls, in the order of their entries: from the right side, counterclockwise. The colors are also in Defibrillator.shader.")]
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
    [SerializeField] private float _fusionDuration = 2.4f;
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
    private float _consumptionPerAction = 40f;

    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The quad that draws the whole machine.")]
    private MeshRenderer _screen;

    // Same number as in Defibrillator.shader
    private const float EntryDistance = 2.02f;

    // Each color has a sixth of the machine
    private const float EntryAngle = 60f;

    private const float FusionTurns = 1.75f;
    private const float FusedScale = 0.25f;
    private const float ShockDuration = 0.5f;
    private const float ShockWave = 1.4f;
    private const float BirthWave = 2.2f;
    private const float JoltScale = 0.45f;
    private const float JoltDuration = 0.4f;
    private const float Tremble = 0.05f;
    private const float WeakBeat = 0.3f;
    private const float FadeSpeed = 5f;
    private static readonly Color ShockColor = new Color(0.7f, 0.85f, 1f);
    private static readonly Color LifeColor = new Color(1f, 0.16f, 0.27f);
    private static readonly Color LivingColor = new Color(0.08f, 0.04f, 0.08f);

    private static readonly int FilledAId = Shader.PropertyToID("_FilledA");
    private static readonly int FilledBId = Shader.PropertyToID("_FilledB");
    private static readonly int EnergyId = Shader.PropertyToID("_Energy");
    private static readonly int IsFedId = Shader.PropertyToID("_IsFed");
    private static readonly int LifeId = Shader.PropertyToID("_Life");
    private static readonly int BeatId = Shader.PropertyToID("_Beat");
    private static readonly int ShockId = Shader.PropertyToID("_Shock");
    private static readonly int FusionId = Shader.PropertyToID("_Fusion");

    private MaterialPropertyBlock _properties;
    private int _shocks;
    private float _nextShock;
    private float _lastFedTime;
    private float _shockTime = float.NegativeInfinity;
    private bool _isFusing;
    private float _fusion; // From 0 to 1
    private BallEntity _newborn; // The body holder keeps it until it leaves

    // What the screen shows, a little late
    private readonly float[] _filled = new float[6];
    private float _life;
    private float _beat;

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
        foreach (BallCaptureHandler holder in _soulHolders) holder.ReleaseCapturedBall();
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
        return Vector2.Angle(local, GetDirection(entry * EntryAngle + EntryAngle * 0.5f)) <= EntryAngle * 0.5f;
    }

    private static Vector2 GetDirection(float angle)
    {
        return new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
    }

    private Vector3 GetEntryPosition(int entry)
    {
        return transform.TransformPoint(GetDirection(entry * EntryAngle + EntryAngle * 0.5f) * EntryDistance);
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
        if (_shocks >= _shockCount) _isFusing = true;
        else if (canShock) Shock();
    }

    private void Shock()
    {
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - _consumptionPerAction);
        _shocks++;
        _nextShock = Time.time + _shockInterval;
        _shockTime = Time.time;

        Transform body = _bodyHolder.CapturedBall.transform;
        body.DOPunchScale(Vector3.one * JoltScale, JoltDuration, 6).SetTarget(_bodyHolder.CapturedBall);
        Shockwaves.Emit(transform.position, ShockWave, ShockColor);
        ElectricBursts.Emit(transform.position, _bodyHolder.CapturedBall.Collider.radius, 1f);
        for (int i = 0; i < _soulHolders.Length; i++) ElectricBursts.Emit(GetEntryPosition(i), 0.2f, 0.4f);
    }

    /// <summary>
    /// The body is dead again. The balls stay where they are.
    /// </summary>
    private void StopHeart()
    {
        _shocks = 0;
        _isFusing = false;
        _fusion = 0f;
        if (_bodyHolder.CapturedBall != null && !IsGivingBirth) Tint(_bodyHolder.CapturedBall, 0f);
    }

    /// <summary>
    /// The souls leave their entries, turn faster and faster around the heart and fall in it.
    /// </summary>
    private void Fuse()
    {
        if (!IsComplete)
        {
            StopHeart();
            return;
        }

        _fusion = Mathf.Min(_fusion + Time.deltaTime / _fusionDuration, 1f);
        float progress = _fusion * _fusion;
        for (int i = 0; i < _soulHolders.Length; i++)
        {
            Vector2 direction = GetDirection(i * EntryAngle + EntryAngle * 0.5f + 360f * FusionTurns * progress);
            _soulHolders[i].CarryTo(transform.TransformPoint(direction * (EntryDistance * (1f - progress))));
            _soulHolders[i].CapturedBall.transform.localScale = Vector3.one * Mathf.Lerp(1f, FusedScale, progress);
        }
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
            _bodyHolder.EntryDirection = -transform.right;
            _bodyHolder.EjectCapturedBall(_ejectionForce);
            ((BlackBallBehavior)newborn.Behavior).Sleep(_sleepDuration);
        });
    }

    #endregion

    #region Visuals

    private void Update()
    {
        if (_isFusing) Fuse();
        if (!IsOnScreen) return;

        float shock = 1f - Mathf.Clamp01((Time.time - _shockTime) / ShockDuration);
        ShowBody(shock);
        ShowScreen(shock);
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
        for (int i = 0; i < _filled.Length; i++) _filled[i] = Mathf.Lerp(_filled[i], _soulHolders[i].CapturedBall != null ? 1f : 0f, fade);

        // Flat, then one jump at each shock, then a real heart
        bool isAlive = _isFusing || IsGivingBirth;
        _life = Mathf.Lerp(_life, isAlive ? 1f : (float)_shocks / _shockCount * 0.8f, fade);
        float beat = isAlive ? 1f : WeakBeat * _shocks / _shockCount;
        _beat = Mathf.Max(Mathf.Lerp(_beat, beat, fade), shock);

        _properties.SetVector(FilledAId, new Vector4(_filled[0], _filled[1], _filled[2], _filled[3]));
        _properties.SetVector(FilledBId, new Vector4(_filled[4], _filled[5], 0f, 0f));
        _properties.SetFloat(EnergyId, Mathf.Clamp01(ShownEnergy / _maxStorage));
        _properties.SetFloat(IsFedId, LastTransfer > EnergyNetwork.Tolerance || CurrentEnergy >= MaxStorage - 0.001f ? 1f : 0f);
        _properties.SetFloat(LifeId, _life);
        _properties.SetFloat(BeatId, _beat);
        _properties.SetFloat(ShockId, shock * shock);
        _properties.SetFloat(FusionId, _isFusing ? _fusion : IsGivingBirth ? 1f : 0f);
        _screen.SetPropertyBlock(_properties);
    }

    #endregion
}
