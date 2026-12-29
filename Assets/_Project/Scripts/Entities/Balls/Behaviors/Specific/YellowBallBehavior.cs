using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// The yellow ball: a battery and a cable. It takes energy, keeps it and gives it back to its network.
/// Its color shows how full it is. The EnergyManager reads its position, so it keeps its links while it moves.
/// Clicks never duplicate it: each one overloads it a little more and throws it further, until it explodes. Left alone, it calms down.
/// The piston makes new ones, from red balls.
/// </summary>
[Serializable]
public class YellowBallBehavior : BallBehavior, IEnergyStorage
{
    [SerializeField] private float _maxStorage = 1f;
    [SerializeField] private float _inputTransferSpeed = 5f;
    [SerializeField] private float _outputTransferSpeed = 5f;

    [Header("Visual Settings")]
    [SerializeField] private Color _colorFull = new Color(1f, 0.92f, 0.016f, 1f);
    [SerializeField] private Color _colorEmpty = Color.gray;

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

    // Time the particles need after the explosion, before the ball goes back to the pool
    private const float ParticlesDuration = 1f;

    // Look of a click
    private const float ShakeDuration = 0.3f;
    private const float ShakeSpeed = 28f;
    private const float ClickPunch = 0.35f;
    private const float WhiteningSpeed = 5f;

    [Header("Live Data")]
    [SerializeField] private float _currentEnergy;

    private BallEntity _me;
    private float _shownEnergy;

    // Colors of the ball when it is calm
    private Color _calmInner;
    private Color _calmOuter;

    // Part of the way to the explosion that shows: the ball is white at 1
    private float _overload;
    private float _shake;
    private float _nextCalmTime;
    private float _explosionEnd;

    public Vector2 Position => transform.position;
    public float ConnectionRadius => 3f;
    public float PhysicalRadius => _me != null ? _me.Renderer.Radius : 0.5f;
    public bool IsBeingDragged => _me != null && _me.IsBeingDragged;
    public bool IsDemanding => true;

    public float MaxStorage => _maxStorage;
    public float CurrentEnergy { get => _currentEnergy; set => _currentEnergy = value; }
    public float LastTransfer { get; set; }
    public EnergyNetwork CurrentNetwork { get; set; }

    public float InputTransferSpeed => _inputTransferSpeed;
    public float OutputTransferSpeed => _outputTransferSpeed;
    public float ConsumptionPerAction => 0f; // Batteries do not consume energy for actions
    public float ProductionPerTick => 0f; // Batteries do not produce energy

    /// <summary>
    /// Fills the battery. Called each time the ball leaves the pool.
    /// </summary>
    public override void Initialize(BallEntity ball)
    {
        _me = ball;
        _currentEnergy = _maxStorage;
        _shownEnergy = _maxStorage;

        _calmInner = ball.Renderer.ColorInner;
        _calmOuter = ball.Renderer.ColorOuter;
        _overload = 0f;
        _shake = 0f;
        _explosionEnd = 0f;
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

        DOTween.Kill(ball); // Animation of the last click
        ball.transform.localScale = Vector3.one;
        ball.transform.DOPunchScale(Vector3.one * (ClickPunch * progress), ShakeDuration, 8, 0.6f).SetTarget(ball);

        // The lightning strikes where the mouse is, and the ball leaves the other way, or anywhere if that is right in its middle
        Vector2 center = ball.transform.position;
        Vector2 mouse = GameInputManager.Instance == null ? center : GameInputManager.Instance.GetCursorWorldPosition();
        Vector2 click = Vector2.ClampMagnitude(mouse - center, ball.ColliderRadius);
        Vector2 away = click.magnitude > 0.02f ? -click.normalized : UnityEngine.Random.insideUnitCircle.normalized;

        ElectricBursts.Emit(center + click, ball.ColliderRadius, _clickBurst * progress);
        ball.Passport.ApplyExternalForce(away * (_clickKick * progress * ball.Weight), PhysicsPriority.Behavior, ForceMode2D.Impulse);
    }

    private float GetClickProgress() => (float)_me.CurrentClickCount / _me.Data.clicksRequiredForDuplication;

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

    /// <summary>
    /// Too many clicks: the battery overloads, then explodes.
    /// </summary>
    public override void OnDuplicate(BallEntity ball)
    {
        DOTween.Kill(ball); // Animation of the last click
        ball.Lock();
        _explosionEnd = Time.time + _fuseDuration + ParticlesDuration;

        // The ball owns this tween: it ends with it
        ball.transform.DOScale(1.35f, _fuseDuration).SetEase(Ease.InBack).OnComplete(() => Explode(ball));
    }

    private void Explode(BallEntity ball)
    {
        Vector2 center = ball.transform.position;

        // The cables that used this ball are cut now, not when its particles are gone
        EnergyManager.Instance?.UnregisterNode(this);

        Shockwaves.Emit(center, _blastWave, ball.Data.color);
        ElectricBursts.Emit(center, ball.ColliderRadius, 1f);
        ball.PlayDuplicationParticles();
        ball.transform.localScale = Vector3.zero;

        foreach (Collider2D other in Physics2D.OverlapCircleAll(center, _blastRadius))
        {
            if (!other.TryGetComponent(out BallPhysicsPassport passport)) continue;

            Vector2 away = (Vector2)other.transform.position - center;
            float force = _blastForce * (1f - Mathf.Clamp01(away.magnitude / _blastRadius));
            passport.ApplyImpulse(away.normalized * force, PhysicsPriority.Behavior);
        }

        DOVirtual.DelayedCall(ParticlesDuration, () => BallPoolManager.Instance.ReleaseBall(ball), false).SetTarget(ball);
    }

    private void Update()
    {
        CalmDown();

        // A ball that never gave nor received energy keeps the color of its data
        float energy = PowerTickManager.Smooth(_currentEnergy, LastTransfer);
        bool hasNewEnergy = energy != _shownEnergy;
        if (hasNewEnergy)
        {
            // Smooth transition from empty (gray) to full (yellow)
            _shownEnergy = energy;
            _calmInner = _calmOuter = Color.Lerp(_colorEmpty, _colorFull, energy / _maxStorage);
        }

        float target = Time.time < _explosionEnd ? 1f : GetClickProgress();
        bool isOverloaded = _overload > 0f || target > 0f;
        if (isOverloaded) ShowOverload(target);
        if (!hasNewEnergy && !isOverloaded) return;

        _me.Renderer.ColorInner = Color.Lerp(_calmInner, Color.white, _overload);
        _me.Renderer.ColorOuter = Color.Lerp(_calmOuter, Color.white, _overload);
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
