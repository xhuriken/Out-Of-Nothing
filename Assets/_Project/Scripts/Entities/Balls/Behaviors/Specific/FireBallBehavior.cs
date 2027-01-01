using System;
using UnityEngine;

/// <summary>
/// The fire ball: any ball that stayed long enough next to a lit Sun (see SunMachine). It burns forever.
/// It burns the balls it touches, and the machines after some contacts or when it stays against them (see MachineBurns).
/// The player puts it on a machine like a green ball: the machine strikes one more time in each measure (see BeatMachine).
/// Its look is in FireLook.
/// </summary>
[Serializable]
public class FireBallBehavior : BallBehavior
{
    // Under it, the ball does not hit the machine: it leans on it, which burns more slowly
    private const float MinMachineSpeed = 1.5f;
    private const float LeanPeriod = 1.5f; // Time for one burn
    private const float LeanCheckPeriod = 0.25f;

    private const int FlameCount = 6;
    private const int SmokeCount = 3;

    private static readonly Collider2D[] _touched = new Collider2D[8];

    private MachineEntity _leaned; // The machine it stays against
    private float _leanTime;
    private float _nextCheck;

    public override void Initialize(BallEntity ball)
    {
        base.Initialize(ball);
        _leaned = null;
        _leanTime = 0f;
    }

    /// <summary>
    /// Burns the machine it stays against. The physics says nothing about a ball that sleeps, so it looks by itself, a few times per second.
    /// </summary>
    public override void ExecuteFixedUpdate(BallEntity ball, float fixedDeltaTime)
    {
        if (Time.time < _nextCheck) return;

        _nextCheck = Time.time + LeanCheckPeriod;
        MachineEntity machine = FindTouchedMachine(ball);
        if (machine == null || machine != _leaned)
        {
            _leaned = machine;
            _leanTime = 0f;
            return;
        }

        _leanTime += LeanCheckPeriod;
        if (_leanTime < LeanPeriod) return;

        _leanTime = 0f;
        MachineBurns.Add(machine, machine.PhysicsCollider != null ? machine.PhysicsCollider.ClosestPoint(ball.Rb.position) : ball.Rb.position);
    }

    private MachineEntity FindTouchedMachine(BallEntity ball)
    {
        int count = ball.Rb.GetContacts(_touched);
        MachineEntity found = null;
        for (int i = 0; i < count; i++)
        {
            MachineEntity machine = _touched[i].GetComponentInParent<MachineEntity>();
            if (machine == null || !Trash.CanTake(machine)) continue;
            if (machine == _leaned) return machine;

            found = machine;
        }
        return found;
    }

    public override bool CanBeCut => false;

    // It burns what it touches: it must not cross the factory
    public override bool CanRoll => false;

    /// <summary>
    /// It never splits: only the Sun makes one.
    /// </summary>
    public override void OnDuplicate(BallEntity ball) { }

    public override void OnBallCollisionEnter(BallEntity ball, Collision2D collision)
    {
        if (ball.IsProcessing) return;

        if (collision.gameObject.TryGetComponent(out BallEntity other))
        {
            if (CanBurn(other)) Burn(other);
            return;
        }

        // The player can carry it to a machine without a risk
        if (ball.IsBeingDragged) return;

        // In a slow collision, the relative velocity is the one after the hit
        float speed = Mathf.Max(collision.relativeVelocity.magnitude, ball.Passport.TrueVelocity.magnitude);
        if (speed < MinMachineSpeed) return;

        MachineEntity machine = collision.collider.GetComponentInParent<MachineEntity>();
        if (machine != null && Trash.CanTake(machine)) MachineBurns.Add(machine, collision.GetContact(0).point);
    }

    /// <summary>
    /// The balls that a Sun cooks are already in its heat. In a craft, the balls are held.
    /// </summary>
    private static bool CanBurn(BallEntity other)
    {
        return !(other.Behavior is FireBallBehavior) && Trash.CanTake(other) && !SunMachine.IsCooking(other);
    }

    private static void Burn(BallEntity other)
    {
        if (other.IsBeingDragged && GameInputManager.Instance != null) GameInputManager.Instance.ForceDrop(other);
        Vector2 place = other.transform.position;
        BallParticles.EmitFlames(place, Vector2.up, FlameCount);
        BallParticles.EmitSmoke(place, Vector2.up, SmokeCount);
        Trash.Remove(other);
    }
}
