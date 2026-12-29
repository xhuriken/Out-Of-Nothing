using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// The yellow ball: a battery and a cable. It takes energy, keeps it and gives it back to its network.
/// Its color shows how full it is. The EnergyManager reads its position, so it keeps its links while it moves.
/// Clicks never duplicate it: they make it explode. The piston makes new ones, from red balls.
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

    [Header("Explosion")]
    [Tooltip("Time between the last click and the explosion.")]
    [SerializeField] private float _fuseDuration = 0.35f;
    [Tooltip("Distance at which the other balls are pushed.")]
    [SerializeField] private float _blastRadius = 3f;
    [Tooltip("Push given to a ball next to the explosion. It gets weaker with the distance.")]
    [SerializeField] private float _blastForce = 16f;
    [Tooltip("Size of the shockwave: 1 for the hardest impact of a normal ball.")]
    [SerializeField] private float _blastWave = 2.2f;

    // Time the particles need after the explosion, before the ball goes back to the pool
    private const float ParticlesDuration = 1f;

    [Header("Live Data")]
    [SerializeField] private float _currentEnergy;

    private BallEntity _me;
    private float _shownEnergy;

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

        // The ball owns these tweens: they end with it
        Color hot = Color.white;
        DOTween.To(() => ball.Renderer.ColorOuter, color => ball.Renderer.ColorOuter = color, hot, _fuseDuration).SetTarget(ball);
        DOTween.To(() => ball.Renderer.ColorInner, color => ball.Renderer.ColorInner = color, hot, _fuseDuration).SetTarget(ball);
        ball.transform.DOShakePosition(_fuseDuration, 0.1f, 40, 90f, false, false);
        ball.transform.DOScale(1.35f, _fuseDuration).SetEase(Ease.InBack).OnComplete(() => Explode(ball));
    }

    private void Explode(BallEntity ball)
    {
        Vector2 center = ball.transform.position;

        // The cables that used this ball are cut now, not when its particles are gone
        EnergyManager.Instance?.UnregisterNode(this);

        Shockwaves.Emit(center, _blastWave, ball.Data.color);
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
        // A ball that never gave nor received energy keeps the color of its data
        float energy = PowerTickManager.Smooth(_currentEnergy, LastTransfer);
        if (energy == _shownEnergy) return;

        // Smooth transition from empty (gray) to full (yellow)
        _shownEnergy = energy;
        _me.Renderer.Color = Color.Lerp(_colorEmpty, _colorFull, energy / _maxStorage);
    }

    public override void OnDrawGizmosBehavior(BallEntity ball)
    {
        // The behavior knows its own color and radius
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 1f);
        Gizmos.DrawWireSphere(ball.transform.position, ConnectionRadius);
    }
}
