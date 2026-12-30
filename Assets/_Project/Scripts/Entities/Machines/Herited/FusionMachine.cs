using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Makes the cold body of the Sun. A yellow ball waits in the heart, and each of the six other colors has its own entry.
/// An entry has a gauge that empties by itself, and each ball fills a part of it: the balls must never stop.
/// The fusion only goes on while the six gauges hold something and the machine has energy. If one color stops, it goes back slowly.
/// At the end its six quarters bloom like a flower, and the body jumps to the dock, on the right side of the machine. The dock must be free.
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

    // The birth, in seconds. The colors fall in the heart, the shell cracks between its quarters, they bloom, the heart holds the body
    // like a spring, then lets it jump to the dock. The quarters close behind it
    private const float GatherDuration = 1.1f;
    private const float CrackDuration = 0.4f;
    private const float BloomDuration = 0.4f;
    private const float PressDuration = 0.55f;
    private const float JumpDuration = 0.36f; // Same number as in Fusion.shader
    private const float SettleDuration = 0.85f;
    private const float LandingWave = 1.8f;
    private const float GripSpeed = 7f;

    // The quarters do not move together: time between two of them, in seconds
    private const float BloomDelay = 0.025f;
    private const float CloseStart = 0.12f;
    private const float CloseDelay = 0.045f;
    private const float CloseDuration = 0.13f;

    // Sizes, in units
    private const float CrackSize = 0.1f;
    private const float WideBloom = 1.12f;
    private const float DockKick = 0.38f;
    private const float BodyScale = 0.8f;
    private const float OpenBodyScale = 0.95f;
    private const float PressedScale = 0.68f;
    private const float JumpHeight = 0.42f;

    // How far the quarters go past their end, for a moment
    private const float Overshoot = 2.2f;

    // The body is still in the dock at this distance from its center
    private const float DockTolerance = 0.4f;

    // The yellow ball gets smaller while the small Sun appears in its place
    private const float HeartHidden = 0.2f;

    // Center of the dock. Same number as in Fusion.shader
    private const float DockDistance = 5f;
    private static readonly Color BirthColor = new Color(1f, 0.7f, 0.1f);
    private static readonly Collider2D[] _hits = new Collider2D[16];

    private static readonly int GaugesAId = Shader.PropertyToID("_GaugesA");
    private static readonly int GaugesBId = Shader.PropertyToID("_GaugesB");
    private static readonly int EnergyId = Shader.PropertyToID("_Energy");
    private static readonly int IsFedId = Shader.PropertyToID("_IsFed");
    private static readonly int FusionId = Shader.PropertyToID("_Fusion");
    private static readonly int PetalsAId = Shader.PropertyToID("_PetalsA");
    private static readonly int PetalsBId = Shader.PropertyToID("_PetalsB");
    private static readonly int DrainId = Shader.PropertyToID("_Drain");
    private static readonly int GlowId = Shader.PropertyToID("_Glow");
    private static readonly int PressId = Shader.PropertyToID("_Press");
    private static readonly int DockId = Shader.PropertyToID("_Dock");

    // The ones on the side of the dock close last, once the body is out
    private static readonly int[] _closeOrder = { 5, 3, 1, 0, 2, 4 };

    private readonly float[] _gauges = new float[6]; // From 0 to 1
    private readonly float[] _shownGauges = new float[6];
    private MaterialPropertyBlock _properties;
    private float _fusion; // From 0 to 1
    private float _shownFusion;
    private bool _isFusing;

    // The birth. See Fusion.shader for what each one draws
    private bool _isGivingBirth;
    private readonly float[] _petals = new float[6]; // How far each quarter is
    private float _drain;
    private float _glow;
    private float _press;
    private float _grip; // Of the dock
    private float _dockShift;
    private float _jumpTime = float.NegativeInfinity;
    private SunMachine _newborn; // On its way
    private SunMachine _body; // The last one, while it is in the dock

    public float InputTransferSpeed => CurrentEnergy >= MaxStorage - 0.0001f ? 0f : _inputTransferSpeed;
    public float ConsumptionPerAction => _consumptionPerAction;

    /// <summary>
    /// Part of the fusion that is done, from 0 to 1.
    /// </summary>
    public float Fusion => _fusion;

    /// <summary>
    /// Center of the dock, inside the zone.
    /// </summary>
    private Vector2 Dock
    {
        get
        {
            Vector2 place = transform.TransformPoint(new Vector3(DockDistance, 0f, 0f));
            return GameZone.Instance != null ? (Vector2)GameZone.Instance.Clamp(place, _sunPrefab.PhysicalRadius) : place;
        }
    }

    private bool HasHeart => _captureHandler.CapturedBall != null && !_captureHandler.IsCentering;

    protected override void Awake()
    {
        base.Awake();
        _properties = new MaterialPropertyBlock();
    }

    protected override void OnDisable()
    {
        // Destroyed in the middle of a birth: the body stays where it is
        if (_newborn != null) _newborn.EndBirth();
        _newborn = null;
        base.OnDisable();
    }

    /// <summary>
    /// It stays in place while the body leaves.
    /// </summary>
    public override bool OnDragStart()
    {
        return !_isGivingBirth && base.OnDragStart();
    }

    /// <summary>
    /// The yellow ball leaves with its normal size, and the fusion starts again.
    /// </summary>
    public override void ReleaseCapturedBall()
    {
        _fusion = 0f;
        _isFusing = false;

        // The heart is a cable again
        BallEntity heart = _captureHandler.CapturedBall;
        if (heart != null && heart.Behavior is YellowBallBehavior yellow) EnergyManager.Instance?.RegisterNode(yellow);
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
            if ((isInside || IsThrown(ball, MinHeartSpeed)) && _captureHandler.Capture(ball, transform.position))
            {
                // Inside, it stops being a cable. Else the machine would be plugged on its own heart, and on nothing else
                EnergyManager.Instance?.UnregisterNode((YellowBallBehavior)ball.Behavior);
            }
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

        if (!_isGivingBirth)
        {
            float speed = _isFusing && !IsBeingDragged ? 1f : -_lossSpeed;
            _fusion = Mathf.Clamp01(_fusion + speed * Time.deltaTime / _fusionDuration);
            if (_fusion >= 1f && IsDockFree()) StartCoroutine(GiveBirth());
        }
        HoldBody();
        if (!IsOnScreen) return;

        if (HasHeart) _captureHandler.CapturedBall.transform.localScale = Vector3.one * (1f - Mathf.Clamp01(_fusion / HeartHidden));
        ShowScreen();
    }

    /// <summary>
    /// The whole birth, from the last colors to the dock.
    /// </summary>
    private IEnumerator GiveBirth()
    {
        _isGivingBirth = true;
        yield return Gather();

        // The holder lets its ball go by itself
        if (_captureHandler.CapturedBall != null) BallPoolManager.Instance.ReleaseBall(_captureHandler.CapturedBall);
        _fusion = 0f;
        _shownFusion = 0f;
        _isFusing = false;
        _newborn = Instantiate(_sunPrefab, transform.position, Quaternion.identity);
        _newborn.BeginBirth();
        Carry(0f, BodyScale);

        yield return Bloom();
        yield return Press();
        yield return Jump();
        yield return Land();
        _isGivingBirth = false;
    }

    /// <summary>
    /// All the colors fall in the heart: only its light is left.
    /// </summary>
    private IEnumerator Gather()
    {
        for (float time = 0f; time < GatherDuration; time += Time.deltaTime)
        {
            _drain = Mathf.SmoothStep(0f, 1f, time / GatherDuration);
            _glow = 0.5f * _drain;
            Shake(0.35f * _drain * _drain * _drain, 0.1f);
            yield return null;
        }
        _drain = 1f;
    }

    /// <summary>
    /// The light cracks the shell between its quarters. It holds for a moment, then they bloom.
    /// </summary>
    private IEnumerator Bloom()
    {
        ElectricBursts.Emit(transform.position, 0.9f, 1f);
        Shake(0.55f, 0.3f);
        _glow = 1f;
        for (float time = 0f; time < CrackDuration; time += Time.deltaTime)
        {
            for (int i = 0; i < _petals.Length; i++) _petals[i] = CrackSize * Random.Range(0.8f, 1.3f) * Mathf.Min(1f, time / 0.06f);
            Carry(Random.Range(-0.03f, 0.03f), BodyScale * Random.Range(1f, 1.03f));
            Shake(0.2f + 0.2f * time / CrackDuration, 0.1f);
            yield return null;
        }

        Shockwaves.Emit(transform.position, BirthWave, BirthColor);
        Shake(0.8f, 0.4f);
        for (float time = 0f; time < BloomDuration; time += Time.deltaTime)
        {
            for (int i = 0; i < _petals.Length; i++) _petals[i] = Mathf.LerpUnclamped(CrackSize, 1f, GetOvershoot((time - BloomDelay * (i % 3)) / (BloomDuration - 2f * BloomDelay)));
            Carry(0f, Mathf.LerpUnclamped(BodyScale, OpenBodyScale, GetOvershoot(time / BloomDuration)));
            yield return null;
        }
    }

    /// <summary>
    /// The three jaws of the heart hold the body like a spring.
    /// </summary>
    private IEnumerator Press()
    {
        for (float time = 0f; time < PressDuration; time += Time.deltaTime)
        {
            _press = Mathf.SmoothStep(0f, 1f, time / (PressDuration * 0.8f));
            _glow = Mathf.Lerp(1f, 0.7f, _press);
            SetPetals(Mathf.Lerp(1f, WideBloom, _press));
            Carry(0.02f * _press * Mathf.Sin(time * 90f), Mathf.Lerp(OpenBodyScale, PressedScale, _press));
            Shake(0.2f * _press, 0.1f);
            yield return null;
        }
    }

    /// <summary>
    /// The body jumps over the machine: it looks larger in the middle of its way. The rings behind it are in the shader.
    /// </summary>
    private IEnumerator Jump()
    {
        _press = 0f;
        _jumpTime = Time.time;
        ElectricBursts.Emit(transform.position, 1.2f, 0.9f);
        Shake(0.7f, 0.25f);
        for (float time = 0f; time < JumpDuration; time += Time.deltaTime)
        {
            float part = time / JumpDuration;
            _glow = Mathf.Lerp(1f, 0.3f, part);
            ClosePetals();
            Carry(DockDistance * Mathf.Pow(part, 1f / 0.7f), Mathf.Lerp(PressedScale, 1f, part) + JumpHeight * Mathf.Sin(Mathf.PI * part));
            yield return null;
        }
    }

    /// <summary>
    /// The jaws of the dock close on the body and swing with it, while the last quarters close. Then the colors turn again.
    /// </summary>
    private IEnumerator Land()
    {
        ElectricBursts.Emit(Dock, 1.1f, 1f);
        Shockwaves.Emit(Dock, LandingWave, BirthColor);
        Shake(1.1f, 0.45f);
        for (float time = 0f; time < SettleDuration; time += Time.deltaTime)
        {
            _dockShift = 1.3f * DockKick * Mathf.Exp(-time * 7f) * Mathf.Sin(time * 20f);
            _grip = 1f - Mathf.Exp(-time * 26f) + 0.35f * Mathf.Exp(-time * 9f) * Mathf.Sin(time * 30f);
            _glow = 0.3f * Mathf.Max(0f, 1f - 2f * time);
            _drain = 1f - Mathf.SmoothStep(0f, 1f, (time - 0.35f) / (SettleDuration - 0.35f));
            ClosePetals();
            Carry(DockDistance + _dockShift, 1f - 0.22f * Mathf.Exp(-time * 8f) * Mathf.Cos(time * 27f));
            yield return null;
        }
        SetPetals(0f);
        _drain = 0f;
        _glow = 0f;
        _grip = 1f;
        _dockShift = 0f;
        if (_newborn != null)
        {
            _newborn.transform.position = Dock;
            _newborn.EndBirth();
        }
        _body = _newborn;
        _newborn = null;
    }

    private void SetPetals(float distance)
    {
        for (int i = 0; i < _petals.Length; i++) _petals[i] = distance;
    }

    /// <summary>
    /// One after the other, faster and faster.
    /// </summary>
    private void ClosePetals()
    {
        float time = Time.time - _jumpTime - CloseStart;
        for (int i = 0; i < _petals.Length; i++)
        {
            float part = Mathf.Clamp01((time - CloseDelay * _closeOrder[i]) / CloseDuration);
            _petals[i] = WideBloom * (1f - part * part);
        }
    }

    /// <summary>
    /// Goes from 0 to 1, a little past it, then comes back.
    /// </summary>
    private static float GetOvershoot(float part)
    {
        float left = Mathf.Clamp01(part) - 1f;
        return 1f + left * left * ((Overshoot + 1f) * left + Overshoot);
    }

    /// <summary>
    /// Puts the body on its way.
    /// </summary>
    /// <param name="place">Distance from the heart, to the dock.</param>
    private void Carry(float place, float size)
    {
        if (_newborn == null) return;

        // The zone can hold the dock back
        Vector2 center = transform.position;
        float reach = Vector2.Distance(center, Dock) / DockDistance;
        _newborn.transform.position = center + (Vector2)transform.right * (place * reach);
        _newborn.transform.localScale = new Vector3(size, size, 1f);
    }

    /// <summary>
    /// The player only feels what he can see.
    /// </summary>
    private void Shake(float force, float duration)
    {
        if (IsOnScreen) CameraShake.Shake(force, duration);
    }

    /// <summary>
    /// The jaws of the dock hold the body, and open once the player takes it.
    /// </summary>
    private void HoldBody()
    {
        if (_isGivingBirth) return;

        bool isThere = _body != null && !_body.IsBeingDragged && Vector2.Distance(_body.transform.position, Dock) < DockTolerance;
        if (!isThere) _body = null;
        _grip = Mathf.MoveTowards(_grip, isThere ? 1f : 0f, GripSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Two bodies cannot be at the same place: the machine waits, ready, until the dock is free.
    /// </summary>
    private bool IsDockFree()
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(1 << gameObject.layer);
        int count = Physics2D.OverlapCircle(Dock, _sunPrefab.PhysicalRadius * 0.9f, filter, _hits);
        for (int i = 0; i < count; i++)
        {
            if (_hits[i].attachedRigidbody != null && _hits[i].attachedRigidbody.gameObject != gameObject) return false;
        }
        return true;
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
        _properties.SetVector(PetalsAId, new Vector4(_petals[0], _petals[1], _petals[2], _petals[3]));
        _properties.SetVector(PetalsBId, new Vector4(_petals[4], _petals[5], 0f, 0f));
        _properties.SetFloat(DrainId, _drain);
        _properties.SetFloat(GlowId, _glow);
        _properties.SetFloat(PressId, _press);
        float jump = Time.time - _jumpTime;
        _properties.SetVector(DockId, new Vector4(_grip, _dockShift, jump < 2f ? jump : -1f, 0f));
        _screen.SetPropertyBlock(_properties);
    }

    #endregion
}
