using UnityEngine;

/// <summary>
/// One prey of a black ball, from the moment a tentacle holds it until a mouth swallows it.
/// The prey is a ball or a machine. A machine that leaves before the ball pulls it is safe.
/// </summary>
public class BlackBallMeal
{
    // Parts of the meal: the tentacle turns around the prey, pulls it to the mouth, then the mouth closes on it
    private const float BallHoldPart = 0.3f;
    private const float MachineHoldPart = 0.45f;
    private const float PullEnd = 0.8f;
    private const float SwallowEnd = 0.92f;

    // The prey disappears this far from the center, in parts of the radius of the black ball
    private const float ThroatDistance = 0.45f;

    // A machine gets smaller and turns while the black ball pulls it
    private const float PulledMachineScale = 0.6f;
    private const float PulledMachineTurn = 50f;
    private const float Tremble = 0.06f;

    private readonly Transform _transform;
    private readonly Rigidbody2D _machineBody;
    private readonly float _radius;
    private readonly float _duration;
    private readonly float _holdPart;
    private float _part; // From 0 to 1
    private bool _isPulled;
    private Vector2 _offset; // From the center of the black ball
    private float _startDistance;
    private Quaternion _startRotation;

    /// <summary>
    /// The prey if it is a ball.
    /// </summary>
    public BallEntity Ball { get; }

    /// <summary>
    /// The prey if it is a machine.
    /// </summary>
    public MachineEntity Machine { get; }

    /// <summary>
    /// True once the prey is gone. The mouth still closes after that.
    /// </summary>
    public bool IsSwallowed { get; private set; }

    public bool IsOver => _part >= 1f;

    /// <summary>
    /// Holds a ball: from now on, only the meal moves it.
    /// </summary>
    public BlackBallMeal(BallEntity ball, float duration)
    {
        Ball = ball;
        _transform = ball.transform;
        _radius = ball.Collider.radius;
        _duration = duration;
        _holdPart = BallHoldPart;
        ball.Lock();
    }

    /// <summary>
    /// Holds a machine. It still works until the ball pulls it.
    /// </summary>
    public BlackBallMeal(MachineEntity machine, float duration)
    {
        Machine = machine;
        _transform = machine.transform;
        _machineBody = machine.GetComponent<Rigidbody2D>();
        _radius = machine.PhysicalRadius;
        _duration = duration;
        _holdPart = MachineHoldPart;
    }

    /// <summary>
    /// True if the prey was taken away.
    /// </summary>
    /// <param name="maxGap">How far from the body a machine can be before the tentacles let it go.</param>
    public bool IsLost(Vector2 center, float bodyRadius, float maxGap)
    {
        if (IsSwallowed) return false;
        if (_transform == null || !_transform.gameObject.activeInHierarchy) return true;
        if (Ball != null) return !Ball.IsProcessing;
        if (_isPulled) return false;

        return Machine.IsBeingDragged || Machine.IsAttracted || Vector2.Distance(center, _transform.position) > bodyRadius + _radius + maxGap;
    }

    /// <summary>
    /// Moves the prey.
    /// </summary>
    /// <returns>True when the mouth closes on the prey: the black ball gets it now.</returns>
    public bool Advance(Vector2 center, float bodyRadius, float deltaTime)
    {
        _part = Mathf.Min(_part + deltaTime / _duration, 1f);
        if (IsSwallowed) return false;

        if (_part < _holdPart)
        {
            _offset = (Vector2)_transform.position - center;
            return false;
        }

        if (!_isPulled) StartPull(center);
        float pull = Mathf.InverseLerp(_holdPart, PullEnd, _part);
        float swallow = Mathf.InverseLerp(PullEnd, SwallowEnd, _part);

        // Slow at first, then faster and faster
        float distance = Mathf.Lerp(_startDistance, bodyRadius, pull * pull);
        distance = Mathf.Lerp(distance, bodyRadius * ThroatDistance, swallow);
        _offset = _offset.normalized * distance;

        float scale = 1f - swallow;
        Vector2 place = center + _offset;
        if (Machine != null)
        {
            scale *= Mathf.Lerp(1f, PulledMachineScale, pull);
            place += Random.insideUnitCircle * (Tremble * (1f - swallow));
            _transform.rotation = _startRotation * Quaternion.Euler(0f, 0f, PulledMachineTurn * pull * pull);
        }
        _transform.position = place;
        _transform.localScale = Vector3.one * scale;

        IsSwallowed = swallow >= 1f;
        return IsSwallowed;
    }

    /// <summary>
    /// Draws the tentacle and the mouth.
    /// </summary>
    public void Show(BlackBallLook look)
    {
        float reach = _part < PullEnd ? _part / _holdPart : 1f - Mathf.InverseLerp(PullEnd, SwallowEnd, _part);
        float open = _part < SwallowEnd ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_holdPart, PullEnd - 0.1f, _part)) : 1f - Mathf.InverseLerp(SwallowEnd, 1f, _part);
        float scale = Machine != null ? Mathf.Lerp(1f, PulledMachineScale, Mathf.InverseLerp(_holdPart, PullEnd, _part)) : 1f;
        look.AddGrab(_offset, _radius * scale, Mathf.Clamp01(reach), open);
    }

    /// <summary>
    /// Lets the prey go, as it was.
    /// </summary>
    public void Cancel()
    {
        if (IsSwallowed || _transform == null) return;

        if (Ball != null)
        {
            // A ball that already left the game is not ours anymore
            if (Ball.isActiveAndEnabled && Ball.IsProcessing) Ball.Free();
        }
        else if (_isPulled)
        {
            _transform.localScale = Vector3.one;
            _transform.rotation = _startRotation;
            if (_machineBody != null) _machineBody.simulated = true;
            Machine.IsAttracted = false;
        }
    }

    private void StartPull(Vector2 center)
    {
        _isPulled = true;
        _offset = (Vector2)_transform.position - center;
        if (_offset == Vector2.zero) _offset = Vector2.right * 0.01f;
        _startDistance = _offset.magnitude;
        _startRotation = _transform.rotation;
        if (Machine == null) return;

        // It lets its ball go, and nothing touches it anymore
        Machine.IsAttracted = true;
        if (_machineBody != null) _machineBody.simulated = false;
    }
}
