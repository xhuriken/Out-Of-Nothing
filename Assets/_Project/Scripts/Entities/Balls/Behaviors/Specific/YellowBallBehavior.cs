using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// The yellow ball: a battery and a cable. It keeps one spark that no machine wants, and gives it back to its network.
/// Bright yellow, it has its spark. Dark yellow, it is empty: gray is for the BallShit. It lights up a little when a spark goes through it. The EnergyManager reads its position, so it keeps its links while it moves.
/// Clicks never duplicate it: each one overloads it a little more and throws it further, until it explodes. Left alone, it calms down.
/// The piston makes new ones, from red balls. Thrown by a bumper, it is no cable for a moment: it reaches a machine with its spark.
/// </summary>
[Serializable]
public class YellowBallBehavior : BallBehavior, IEnergyStorage
{
    [SerializeField] private float _maxStorage = 4f;
    [Tooltip("Time without any link after a bumper throws the ball.")]
    [SerializeField] private float _unpluggedDuration = 1f;

    [Header("Visual Settings")]
    [SerializeField] private Color _colorEmpty = new Color(0.42f, 0.38f, 0.06f);

    [Header("Overload")]
    [Tooltip("Burst of the last click. The first ones are weaker, and the explosion has a force of 1.")]
    [SerializeField, Range(0f, 1f)] private float _clickBurst = 0.6f;
    [Tooltip("Speed the last click would throw the ball at, away from the mouse. The first ones are weaker.")]
    [SerializeField] private float _clickKick = 9f;
    [Tooltip("How far the last click shakes the ball.")]
    [SerializeField] private float _clickShake = 0.16f;
    [Tooltip("How far the ball trembles just before it explodes.")]
    [SerializeField] private float _tremble = 0.05f;
    [Tooltip("Time without a click before the ball calms down.")]
    [SerializeField] private float _calmDelay = 1f;
    [Tooltip("Time it then takes to forget one click.")]
    [SerializeField] private float _calmDuration = 0.4f;

    [Header("Explosion")]
    [Tooltip("Time between the last click and the explosion.")]
    [SerializeField] private float _fuseDuration = 0.35f;
    [Tooltip("Distance at which the other balls are pushed.")]
    [SerializeField] private float _blastRadius = 3f;
    [Tooltip("Push given to a ball next to the explosion. It gets weaker with the distance.")]
    [SerializeField] private float _blastForce = 16f;
    [Tooltip("Size of the shockwave: 1 for the hardest impact of a normal ball.")]
    [SerializeField] private float _blastWave = 1.5f;

    // Look of a click
    private const float ShakeDuration = 0.3f;
    private const float ShakeSpeed = 28f;
    private const float ClickPunch = 0.35f;
    private const float WhiteningSpeed = 5f;

    // Time to go from dark to bright, or back
    private const float FillDuration = 0.25f;

    // Light of a spark that goes through the ball. It falls slowly: under a fast generator the ball stays lit, it does not flicker
    private const float GlowLight = 0.25f;
    private const float GlowRise = 0.08f;
    private const float GlowFall = 0.5f;

    [Header("Live Data")]
    [SerializeField] private float _currentEnergy;

    private BallEntity _me;
    private float _poweredTime; // Last time a generator was in its network

    // End of the time without links that a bumper gives. 0 when there is none
    private float _plugTime;

    // Part of the spark that shows, from 0 to 1
    private float _shownCharge;

    // The light of the last spark, from 0 to 1, and the beat of the last one the ball is done with
    private float _glow;
    private double _seenPassBeat;

    // Colors of the ball when it is full, and when it is calm
    private Color _fullInner;
    private Color _fullOuter;
    private Color _calmInner;
    private Color _calmOuter;

    // Part of the way to the explosion that shows: the ball is white at 1
    private float _overload;
    private float _shake;
    private float _nextCalmTime;
    private bool _isExploding;

    public Vector2 Position => transform.position;
    public float ConnectionRadius => 3f;
    public float PhysicalRadius => _me != null ? _me.Data.radius : 0.5f;
    public bool IsBeingDragged => _me != null && _me.IsBeingDragged;

    public float MaxStorage => _maxStorage;
    public float CurrentEnergy { get => _currentEnergy; set => _currentEnergy = value; }
    public EnergyNetwork CurrentNetwork { get; set; }
    public SparkPort Port { get; } = new SparkPort();

    /// <summary>
    /// True if the ball is linked to a generator, even far away.
    /// </summary>
    public bool IsPowered => CurrentNetwork != null && CurrentNetwork.HasGenerators;

    /// <summary>
    /// Time since a generator was in its network, in seconds. A new ball starts to count when it comes.
    /// </summary>
    public float UnpoweredTime => Time.time - _poweredTime;

    public bool AcceptsSparks => true;
    public bool GivesAlone => false; // One yellow ball per beat gives its spark, in the whole network
    public float ConsumptionPerAction => 0f; // Batteries do not consume energy for actions

    /// <summary>
    /// Fills the battery. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _me = ball;
        _currentEnergy = _maxStorage;
        _plugTime = 0f;
        _poweredTime = Time.time;
        _shownCharge = 1f;
        _glow = 0f;
        _seenPassBeat = Port.PassBeat;

        _fullInner = _calmInner = ball.Renderer.ColorInner;
        _fullOuter = _calmOuter = ball.Renderer.ColorOuter;
        _overload = 0f;
        _shake = 0f;
        _isExploding = false;
        _nextCalmTime = Time.time + _calmDelay;
        ball.Renderer.transform.localPosition = Vector3.zero;
    }

    /// <summary>
    /// Enters the energy grid.
    /// </summary>
    public override void OnEnableBehavior(BallEntity ball)
    {
        EnergyManager.Instance?.RegisterNode(this);
    }

    /// <summary>
    /// Leaves the energy grid.
    /// </summary>
    public override void OnDisableBehavior(BallEntity ball)
    {
        EnergyManager.Instance?.UnregisterNode(this);
    }

    /// <summary>
    /// Each click is stronger than the one before: the ball shakes, throws more electricity and leaves faster.
    /// </summary>
    public override void OnClick(BallEntity ball)
    {
        float progress = GetClickProgress();
        _shake = progress;
        _nextCalmTime = Time.time + _calmDelay;

        ball.ResetShape(); // Animation of the last click
        ball.transform.DOPunchScale(Vector3.one * (ClickPunch * progress), ShakeDuration, 8, 0.6f).SetTarget(ball);

        // The lightning strikes where the mouse is, and the ball leaves the other way, or anywhere if that is right in its middle
        Vector2 center = ball.transform.position;
        Vector2 mouse = GameInputManager.Instance == null ? center : GameInputManager.Instance.GetCursorWorldPosition();
        Vector2 click = Vector2.ClampMagnitude(mouse - center, ball.ColliderRadius);
        Vector2 away = click.magnitude > 0.02f ? -click.normalized : UnityEngine.Random.insideUnitCircle.normalized;

        ElectricBursts.Emit(center + click, ball.ColliderRadius, _clickBurst * progress);
        ball.Passport.ApplyExternalForce(away * (_clickKick * progress * ball.Weight), PhysicsPriority.Behavior, ForceMode2D.Impulse);
    }

    /// <summary>
    /// It forgets the clicks at once: it neither shakes nor stays white.
    /// </summary>
    public override void OnFrozen(BallEntity ball)
    {
        ball.CurrentClickCount = 0;
        _overload = 0f;
        _shake = 0f;
        ball.Renderer.transform.localPosition = Vector3.zero;
        ball.Renderer.ColorInner = _calmInner;
        ball.Renderer.ColorOuter = _calmOuter;
    }

    private float GetClickProgress() => (float)_me.CurrentClickCount / _me.Data.clicksRequiredForDuplication;

    /// <summary>
    /// The ball goes somewhere: no machine takes its spark on the way.
    /// </summary>
    public override void OnBumped(BallEntity ball, Vector2 direction)
    {
        EnergyManager.Instance?.UnregisterNode(this);
        _plugTime = Time.time + _unpluggedDuration;
    }

    /// <summary>
    /// On its way out of a machine it links nothing: it would plug and unplug everything it passes.
    /// </summary>
    public override void OnThrown(BallEntity ball)
    {
        if (!ball.IsRolling || ball.Pinball != null) return;

        EnergyManager.Instance?.UnregisterNode(this);
        _plugTime = Mathf.Max(_plugTime, Time.time);
    }

    /// <summary>
    /// The ball is a cable again some time after the bumper. Not inside a machine or a pinball: there, it waits to be free.
    /// </summary>
    private void PlugAgain()
    {
        if (_plugTime == 0f || Time.time < _plugTime || _me.IsRolling || _me.IsProcessing || _me.Pinball != null) return;

        _plugTime = 0f;
        EnergyManager.Instance?.RegisterNode(this);
    }

    /// <summary>
    /// In a pinball, it is no longer a cable.
    /// </summary>
    public override void OnEnterPinball(BallEntity ball)
    {
        EnergyManager.Instance?.UnregisterNode(this);
    }

    public override void OnLeavePinball(BallEntity ball, bool isAlive)
    {
        if (isAlive) EnergyManager.Instance?.RegisterNode(this);
    }

    public override bool CanBeCut => false;

    /// <summary>
    /// Too many clicks: the battery overloads, then explodes.
    /// </summary>
    public override void OnDuplicate(BallEntity ball)
    {
        DOTween.Kill(ball); // Animation of the last click
        ball.Lock();
        _isExploding = true;

        // The ball owns this tween: it ends with it
        ball.transform.DOScale(1.35f, _fuseDuration).SetEase(Ease.InBack).OnComplete(() => Explode(ball));
    }

    private void Explode(BallEntity ball)
    {
        Vector2 center = ball.transform.position;
        Shockwaves.Emit(center, _blastWave, ball.Data.color);
        ElectricBursts.Emit(center, ball.ColliderRadius, 1f);
        ball.PlayDuplicationParticles();

        foreach (Collider2D other in Physics2D.OverlapCircleAll(center, _blastRadius))
        {
            if (!other.TryGetComponent(out BallPhysicsPassport passport)) continue;

            Vector2 away = (Vector2)other.transform.position - center;
            float force = _blastForce * (1f - Mathf.Clamp01(away.magnitude / _blastRadius));
            passport.ApplyImpulse(away.normalized * force, PhysicsPriority.Behavior);
        }

        BallPoolManager.Instance.ReleaseBall(ball);
    }

    private void Update()
    {
        PlugAgain();
        if (IsPowered) _poweredTime = Time.time;
        CalmDown();

        bool hasNewColor = ShowCharge();
        hasNewColor |= ShowPassingSpark();

        float target = _isExploding ? 1f : GetClickProgress();
        bool isOverloaded = _overload > 0f || target > 0f;
        if (isOverloaded) ShowOverload(target);
        if (!hasNewColor && !isOverloaded) return;

        float light = Mathf.Max(_overload, GlowLight * Mathf.SmoothStep(0f, 1f, _glow));
        _me.Renderer.ColorInner = Color.Lerp(_calmInner, Color.white, light);
        _me.Renderer.ColorOuter = Color.Lerp(_calmOuter, Color.white, light);
    }

    /// <summary>
    /// Fades from empty (dark yellow) to full (bright yellow), or back.
    /// </summary>
    /// <returns>True if the color changes.</returns>
    private bool ShowCharge()
    {
        float charge = _currentEnergy / _maxStorage;
        if (charge == _shownCharge) return false;

        _shownCharge = Mathf.MoveTowards(_shownCharge, charge, Time.deltaTime / FillDuration);
        float part = Mathf.SmoothStep(0f, 1f, _shownCharge);
        _calmInner = Color.Lerp(_colorEmpty, _fullInner, part);
        _calmOuter = Color.Lerp(_colorEmpty, _fullOuter, part);
        return true;
    }

    /// <summary>
    /// Lights the ball up when a spark goes through it. Nobody sees it from far.
    /// </summary>
    /// <returns>True if the light changes.</returns>
    private bool ShowPassingSpark()
    {
        if (_glow == 0f && Port.PassBeat == _seenPassBeat) return false;

        // The spark can still be on its way to the ball
        float since = (float)(PowerTickManager.Instance.BeatTime - Port.PassBeat) * PowerTickManager.Instance.BeatDuration;
        if (since >= GlowRise) _seenPassBeat = Port.PassBeat;

        bool isLit = since >= 0f && since < GlowRise && CameraController.ShowsMotion && CameraController.IsInView(transform.position, PhysicalRadius);
        float glow = Mathf.MoveTowards(_glow, isLit ? 1f : 0f, Time.deltaTime / (isLit ? GlowRise : GlowFall));
        bool hasChanged = glow != _glow;
        _glow = glow;
        return hasChanged;
    }

    /// <summary>
    /// Forgets the clicks one by one when nobody touches the ball.
    /// </summary>
    private void CalmDown()
    {
        if (_me.CurrentClickCount == 0 || Time.time < _nextCalmTime) return;

        _me.CurrentClickCount--;
        _nextCalmTime = Time.time + _calmDuration;
    }

    /// <summary>
    /// Moves the overload to its target, fast after a click and slowly while the ball calms down, and shakes the picture of the ball.
    /// Only its picture shakes: what the mouse clicks does not tremble.
    /// </summary>
    private void ShowOverload(float target)
    {
        float calmSpeed = 1f / (_calmDuration * _me.Data.clicksRequiredForDuplication);
        _overload = Mathf.MoveTowards(_overload, target, (target > _overload ? WhiteningSpeed : calmSpeed) * Time.deltaTime);
        _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime / ShakeDuration);

        float time = Time.time * ShakeSpeed;
        Vector2 direction = new Vector2(Mathf.PerlinNoise(time, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time) - 0.5f) * 2f;
        _me.Renderer.transform.localPosition = direction * (_clickShake * _shake + _tremble * _overload * _overload);
    }

    public override void OnDrawGizmosBehavior(BallEntity ball)
    {
        // The behavior knows its own color and radius
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 1f);
        Gizmos.DrawWireSphere(ball.transform.position, ConnectionRadius);
    }
}
