using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Two lit Suns too close to each other. They melt together, turn faster and faster, then burst: balls fly everywhere, and a tiny star stays, the pulsar.
/// It is a rhythm game: the player clicks when the yellow circle touches the star. Each good click sends a ring that splits balls,
/// and gives the points of each ball it passes over, without eating it. The ring goes farther with each good click in a row. At the end only one Sun is left, cold: the lasers must light it again.
/// A Sun creates it, and it goes away by itself. See PulsarScreen for the picture.
/// </summary>
public class Pulsar : MonoBehaviour
{
    [Header("Burst")]
    [SerializeField]
    [Tooltip("The balls that fly out of the Suns.")]
    private BallDataSO[] _balls;
    [SerializeField]
    [Tooltip("Balls of each color.")]
    private int _count = 14;
    [SerializeField]
    [Tooltip("Speed of the slowest and of the fastest ball. A ball goes about a third of its speed far.")]
    private Vector2 _speed = new Vector2(16f, 60f);

    [Header("Rhythm")]
    [SerializeField] private int _beatCount = 32;
    [SerializeField]
    [Tooltip("Time between the first two beats, then the shortest time between two beats, in seconds.")]
    private Vector2 _beatTime = new Vector2(1.05f, 0.42f);
    [SerializeField, Range(0.8f, 1f)]
    [Tooltip("Each time between two beats is the last one times this.")]
    private float _acceleration = 0.968f;
    [SerializeField]
    [Tooltip("Largest error of a perfect click, then of a good one, in seconds.")]
    private Vector2 _tolerance = new Vector2(0.07f, 0.15f);

    [Header("Rings")]
    [SerializeField]
    [Tooltip("How far the first ring goes, then what each good click in a row adds.")]
    private Vector2 _reach = new Vector2(7f, 1.1f);
    [SerializeField]
    [Tooltip("How many times its normal points a ball gives each time a ring touches it. The black hole still gives its points after that.")]
    private float _pointFactor = 0.5f;
    [SerializeField, Range(0f, 1f)]
    [Tooltip("Chance for a ball to split when a ring touches it.")]
    private float _splitChance = 0.32f;
    [SerializeField]
    [Tooltip("The most balls that one ring can split, then the most balls of a whole pulsar. It keeps the game fast.")]
    private Vector2Int _maxSplits = new Vector2Int(20, 260);

    [Header("Parts")]
    [SerializeField] private PulsarScreen _screen;
    [SerializeField] private SparkShower _sparks;
    [SerializeField] private BeatSounds _sounds;

    /// <summary>
    /// A ring on its way. It touches each ball once.
    /// </summary>
    private class Ring
    {
        public float Time;
        public float Reach;
        public bool IsGood;
        public int Splits;
        public readonly HashSet<BallEntity> Touched = new HashSet<BallEntity>();
    }

    private const string Title = "PULSAR";

    // Radius of a Sun in its own units: the picture is made for this size
    private const float UnitRadius = 1.5f;

    // The sequences, in seconds
    private const float ApproachDuration = 2.6f;
    private const float DanceDuration = 5.4f;
    private const float ContactDuration = 0.35f;
    private const float MergeDuration = 1.6f;
    private const float FallDuration = 0.8f;
    private const float SilenceDuration = 0.9f;
    private const float ThrowDuration = 0.25f;
    private const float BoostDuration = 1.2f;
    private const float FirstBeat = 3.2f;
    private const float FirstBeatWithTitle = 8.5f;

    // The first time, the star plays these beats alone: the player sees what to do without a word
    private const int ShownBeatCount = 3;

    // Time a word of Nothing stays
    private const float WordDuration = 0.8f;
    private const float TitleDelay = 1f;
    private const float RingDuration = 0.55f;
    private const float RingFade = 0.85f;
    private const float EndDelay = 1f;
    private const int LastBeatCount = 3;
    private const float InhaleDuration = 0.9f;
    private const float HoldDuration = 0.45f;
    private const float CrustDuration = 1.8f;
    private const float EchoDelay = 0.5f;
    private const float ShockDuration = 2f;
    private const float ResultDuration = 3f;

    private const float ViewSize = 16f;
    private const float CloseViewSize = 10.5f;
    private const float BurstViewSize = 22f;

    // The dance drags the balls around, and the burst throws them away
    private const float WindRadius = 17f;
    private const float CalmRadius = 3.5f;
    private const float WindSpeed = 34f;
    private const float WindPull = 16f;
    private const float BlowSpeed = 55f;

    // What is left shows this heat when it comes back: just under its ignition, then it gets cold by itself
    private const float EndHeat = 0.34f;
    private const float StarRadius = 0.8f;
    private const float MissReach = 3.5f;

    // The circle of a beat shows this long before it, and falls at this speed
    private const float CircleTime = 1f;
    private const float CircleSpeed = 6f;

    // A click this early is for the next beat. Before, it does nothing
    private const float EarliestClick = 0.32f;

    private readonly List<Ring> _rings = new List<Ring>();
    private readonly List<BallEntity> _reached = new List<BallEntity>();
    private readonly List<float> _beats = new List<float>();

    private SunMachine _first;
    private SunMachine _second;
    private RhythmText _text;
    private bool _hasLocked;
    private bool _isOver;
    private Vector2 _center;
    private float _unit;

    // The two Suns, in units
    private Vector2 _share; // Part of the distance on the side of each Sun
    private Vector2 _radius;
    private float _distance;
    private float _angle;
    private float _spin;
    private float _melt;
    private float _heat;
    private float _arms;
    private float _waves;
    private float _fall;
    private float _wind;
    private float _dimming;

    private float _dark;
    private float _birth = -1f;
    private bool _hasBodies = true;
    private float _strength;
    private float _starSize = 1f;
    private float _ember; // The star turns red
    private float _shockTime = float.NegativeInfinity;
    private float _shockForce = 1f;
    private float _hitTime = float.NegativeInfinity;
    private float _missTime = float.NegativeInfinity;

    private int _beat;
    private int _heartBeat;
    private int _shownBeats;

    /// <summary>
    /// The one of the scene, or null.
    /// </summary>
    public static Pulsar Current { get; private set; }

    /// <summary>
    /// True while the clicks of the player are for the rhythm game, and for nothing else.
    /// </summary>
    public static bool TakesInput => Current != null && Current._birth >= 0f && Current._strength > 0f;

    /// <summary>
    /// True from the start of the fusion to its result: the world cannot be saved meanwhile.
    /// </summary>
    public static bool IsRunning => Current != null && !Current._isOver;

    /// <summary>
    /// True once the player saw the title. It only shows the first time.
    /// </summary>
    public static bool HasShownTitle { get; set; }

    /// <summary>
    /// Good clicks in a row.
    /// </summary>
    public int Chain { get; private set; }

    /// <summary>
    /// Balls made by the rings.
    /// </summary>
    public int Splits { get; private set; }

    /// <summary>
    /// Good clicks, and missed beats.
    /// </summary>
    public int Hits { get; private set; }
    public int Misses { get; private set; }

    /// <summary>
    /// Points given by the rings.
    /// </summary>
    public double Score { get; private set; }

    /// <summary>
    /// Seconds before the next beat, negative just after it. Infinite when there is none.
    /// </summary>
    public float TimeToBeat => _beat < _beats.Count ? _beats[_beat] - _birth : float.PositiveInfinity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        HasShownTitle = false;
    }

    /// <summary>
    /// Starts with two lit Suns.
    /// </summary>
    /// <param name="first">The one that stays at the end.</param>
    public void Begin(SunMachine first, SunMachine second)
    {
        // Loaded again, the two Suns melt again
        SaveManager.Instance?.SaveForEvent(false);
        Current = this;
        _first = first;
        _second = second;
        _unit = (first.Radius + second.Radius) * 0.5f / UnitRadius;
        _radius = new Vector2(first.Radius, second.Radius) / _unit;
        _heat = (first.ShownHeat + second.ShownHeat) * 0.5f;

        // They turn around the center of their weight
        Vector2 start = first.transform.position;
        Vector2 offset = (Vector2)second.transform.position - start;
        _share = new Vector2(_radius.y, _radius.x) / (_radius.x + _radius.y);
        _center = start + offset * _share.x;
        _distance = offset.magnitude / _unit;
        _angle = Mathf.Atan2(-offset.y, -offset.x);

        first.BeginEaten();
        second.BeginEaten();
        if (CameraController.Instance != null)
        {
            CameraController.Instance.LockOn(_center, ViewSize, ApproachDuration);
            _hasLocked = true;
        }
        StartCoroutine(Live());
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        if (_hasLocked && CameraController.Instance != null) CameraController.Instance.Unlock();
        _hasLocked = false;

        // Stopped before its end
        if (_first != null) _first.ComeBack(_first.transform.position, 0f);
        if (_second != null) _second.ComeBack(_second.transform.position, 0f);
    }

    // The balls around turn with the Suns. The cables stay: a whole factory would fall apart
    private void FixedUpdate()
    {
        if (_wind <= 0f) return;

        foreach (BallEntity ball in BallSystem.Balls)
        {
            Vector2 offset = _center - (Vector2)ball.transform.position;
            float distance = offset.magnitude;
            if (distance > WindRadius || !CanFly(ball)) continue;

            Vector2 inside = offset / Mathf.Max(distance, 0.1f);
            float strength = _wind * (1f - 0.7f * distance / WindRadius);
            Vector2 wind = -Vector2.Perpendicular(inside) * WindSpeed + inside * (distance > CalmRadius ? WindPull : -WindSpeed);
            ball.Rb.AddForce(wind * (strength * ball.Rb.mass));
        }
    }

    private void Update()
    {
        if (TakesInput) ReadInput();
        MoveRings();
    }

    // After the coroutines, so the picture is the one of this frame
    private void LateUpdate()
    {
        Show();
    }

    /// <summary>
    /// A flash, rings and a deep sound.
    /// </summary>
    private void Shock(float force, float shake)
    {
        _shockTime = Time.time;
        _shockForce = force;
        _sounds.PlayBoom(force);
        CameraShake.Shake(shake, 0.6f + 0.5f * force);
    }

    private void MoveView(float size, float duration)
    {
        if (_hasLocked && CameraController.Instance != null) CameraController.Instance.LockOn(_center, size, duration);
    }

    #region Fusion

    private IEnumerator Live()
    {
        yield return Dance();
        yield return Burst();
        yield return Play();
        yield return CoolDown();
        Destroy(gameObject);
    }

    /// <summary>
    /// They reach for each other, turn faster and faster with their arms of fire, and become one blue body.
    /// </summary>
    private IEnumerator Dance()
    {
        float startDistance = _distance;
        float startHeat = _heat;
        float touching = _radius.x + _radius.y;
        for (float time = 0f; time < ApproachDuration; time += Time.deltaTime)
        {
            float part = Mathf.SmoothStep(0f, 1f, time / ApproachDuration);
            _melt = 1.8f * part;
            _distance = Mathf.Lerp(startDistance, touching * 1.12f, part);
            _spin = 0.7f * part;
            _arms = 0.25f * part;
            _dimming = 0.4f * part;
            _wind = 0.2f * part;
            _sounds.SetHum(0.3f * part, 1f);
            Turn();
            ThrowSparks(12f * part);
            yield return null;
        }

        MoveView(CloseViewSize, DanceDuration);
        for (float time = 0f; time < DanceDuration; time += Time.deltaTime)
        {
            // Slow for a long time, then very fast: like a coin that ends its turn
            float part = time / DanceDuration;
            float rush = part * part * part;
            _distance = Mathf.Lerp(touching * 1.12f, touching * 0.62f, Mathf.Lerp(part * part, rush, 0.5f));
            _spin = 0.7f + 10f * rush;
            _arms = 0.25f + 0.75f * Mathf.SmoothStep(0f, 1f, part);
            _waves = part;
            _dimming = 0.4f + 0.45f * part;
            _wind = 0.2f + 0.8f * part;
            _sounds.SetHum(0.3f + 0.6f * part, 1f + 2.4f * rush);
            _heat = Mathf.Lerp(startHeat, 0.69f, part);
            Turn();
            ThrowSparks(12f + 130f * part * part);
            CameraShake.Shake(0.45f * rush, 0.2f);
            yield return null;
        }

        // They touch. Everything stops for an instant, then it goes on twice as fast
        Shock(1f, 1.7f);
        _sounds.SetHum(0f, 1f);
        _sparks.Burst(_center, Vector2.Perpendicular(GetDirection()) * 14f, 16f, 70, 0.14f);
        _sparks.Burst(_center, -Vector2.Perpendicular(GetDirection()) * 14f, 16f, 70, 0.14f);
        _heat = 0.74f;
        yield return new WaitForSeconds(ContactDuration);

        Vector2 radius = _radius;
        for (float time = 0f; time < MergeDuration; time += Time.deltaTime)
        {
            float part = time / MergeDuration;
            float swelling = 1f + 0.55f * part * part + 0.07f * part * Mathf.Sin(time * time * 45f);
            _distance = Mathf.Lerp(touching * 0.62f, 0f, Mathf.SmoothStep(0f, 1f, part * 1.25f));
            _radius = radius * swelling;
            _spin = 14f + 9f * part;
            _sounds.SetHum(1f, 3.4f + 2.6f * part * part);
            _melt = 1.8f - 0.8f * part;
            _arms = 1f - 0.55f * part;
            _heat = Mathf.Lerp(0.74f, 0.98f, part);
            Turn();
            ThrowSparks(200f);
            CameraShake.Shake(0.5f + 0.4f * part, 0.2f);
            yield return null;
        }

        // It falls on itself
        radius = _radius;
        float arms = _arms;
        for (float time = 0f; time < FallDuration; time += Time.deltaTime)
        {
            float part = time / FallDuration;
            float left = 1f - part * part * part;
            _radius = radius * Mathf.Max(left, 0.04f);
            _melt = Mathf.Max(left, 0.04f);
            _arms = arms * left;
            _waves = left;
            _fall = Mathf.Sqrt(part);
            _spin = 23f;
            _dimming = 0.85f + 0.15f * part;
            _sounds.SetHum(left, 6f - 4.5f * part);
            Turn();
            CameraShake.Shake(0.9f * part, 0.2f);
            yield return null;
        }
    }

    private void Turn()
    {
        _angle += _spin * Time.deltaTime;
    }

    private Vector2 GetDirection() => new Vector2(Mathf.Cos(_angle), Mathf.Sin(_angle));

    /// <summary>
    /// Sparks leave the far side of the two Suns, in the way they turn.
    /// </summary>
    private void ThrowSparks(float rate)
    {
        _sparks.Center = _center;
        _sparks.Pull = 14f * _unit * _unit * _unit;
        float count = rate * Time.deltaTime;
        for (int left = (int)count + (Random.value < count % 1f ? 1 : 0); left > 0; left--)
        {
            bool isFirst = Random.value < 0.5f;
            float angle = _angle + (isFirst ? 0f : Mathf.PI) + Random.Range(-0.6f, 0.6f);
            float distance = _distance * (isFirst ? _share.x : _share.y) + (isFirst ? _radius.x : _radius.y);
            Vector2 away = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 velocity = Vector2.Perpendicular(away) * Random.Range(2f, 4f + _spin * 0.7f) + away * Random.Range(1.5f, 4f);
            _sparks.Emit(_center + away * (distance * _unit), velocity * _unit, Random.Range(0.7f, 1.8f), Random.Range(0.03f, 0.08f) * _unit);
        }
    }

    /// <summary>
    /// The silence, then the Suns give all their balls at once. One of them is gone for good.
    /// </summary>
    private IEnumerator Burst()
    {
        _dark = 1f;
        _hasBodies = false;
        _arms = _waves = _fall = _wind = 0f;
        _sounds.SetHum(0f, 1f);
        yield return new WaitForSeconds(SilenceDuration);

        _dark = 0f;
        _birth = 0f;
        _strength = 1f;
        _dimming = 0f;
        _sounds.PlayBoom(1.2f);
        CameraShake.Shake(2.4f, 1.8f);
        MoveView(BurstViewSize, 0.3f);
        BlowBalls();
        _sparks.Pull = 0f;
        _sparks.Burst(_center, Vector2.zero, 34f, 260, 0.2f);
        if (_second != null) Destroy(_second.gameObject);
        _second = null;

        int count = _count * _balls.Length;
        for (int thrown = 0; thrown < count;)
        {
            for (; thrown < count && thrown <= _birth / ThrowDuration * count; thrown++) ThrowBall(_balls[thrown % _balls.Length]);
            yield return null;
            _birth += Time.deltaTime;
        }

        // The echo, while the view comes back
        while (_birth < EchoDelay)
        {
            yield return null;
            _birth += Time.deltaTime;
        }
        _sounds.PlayBoom(0.6f);
        CameraShake.Shake(1.3f, 0.9f);
        MoveView(ViewSize, 2f);
    }

    /// <summary>
    /// The burst throws the balls that were turning around.
    /// </summary>
    private void BlowBalls()
    {
        foreach (BallEntity ball in new List<BallEntity>(BallSystem.Balls))
        {
            Vector2 offset = (Vector2)ball.transform.position - _center;
            if (offset.magnitude > WindRadius || !CanFly(ball)) continue;

            float speed = BlowSpeed * (1f - 0.6f * offset.magnitude / WindRadius);
            if (ball.Rb.linearDamping == 0f) speed = Mathf.Min(speed, BallSystem.MaxBallSpeed * 0.5f);
            ball.Throw(offset.normalized * speed, BoostDuration);
        }
    }

    private static bool CanFly(BallEntity ball) => CanSplit(ball) && !(ball.Behavior is YellowBallBehavior);

    private void ThrowBall(BallDataSO data)
    {
        float angle = Random.Range(0f, 2f * Mathf.PI);
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        BallEntity ball = BallPoolManager.Instance.SpawnBall(data, _center + direction * Random.Range(0.8f, 2f));
        if (ball == null) return;

        // Nothing slows a brown ball: it would hit the walls at full speed for ever
        float speed = Random.Range(_speed.x, _speed.y);
        if (ball.Rb.linearDamping == 0f) speed = Mathf.Min(speed, BallSystem.MaxBallSpeed * 0.5f);
        ball.Throw(direction * speed, BoostDuration);
    }

    #endregion

    #region Rhythm

    private IEnumerator Play()
    {
        bool hasTitle = !HasShownTitle;
        _shownBeats = hasTitle ? ShownBeatCount : 0;
        _text = RhythmText.Create(transform);
        float beat = hasTitle ? FirstBeatWithTitle : FirstBeat;
        float interval = _beatTime.x;
        for (int i = 0; i < _beatCount; i++)
        {
            _beats.Add(beat);
            beat += interval;
            interval = Mathf.Max(_beatTime.y, interval * _acceleration);
        }

        float end = _beats[_beatCount - 1] + EndDelay;
        while (_birth < end)
        {
            if (hasTitle && _birth > TitleDelay)
            {
                hasTitle = false;
                HasShownTitle = true;
                MegaStructureTitle.Show(Title, force => CameraShake.Shake(0.55f * force, 0.35f));
            }
            if (Score > 0d) _text.ShowScore("+" + ShortNumber.Format(Score));

            if (_heartBeat < _beats.Count && _birth >= _beats[_heartBeat])
            {
                _heartBeat++;
                _sounds.PlayHeart();
            }
            if (_beat < _shownBeats && TimeToBeat <= 0f) Judge(true, string.Empty);
            if (TimeToBeat < -_tolerance.y) Judge(false, "Missed...");
            yield return null;
            _birth += Time.deltaTime;
        }
    }

    private void ReadInput()
    {
        bool isPressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        isPressed |= Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool isMenuOpen = MenuController.Instance != null && MenuController.Instance.IsOpen;
        if (isPressed && !isMenuOpen) Tap();
    }

    /// <summary>
    /// The player clicks. It counts for the next beat, unless it is still far.
    /// </summary>
    public void Tap()
    {
        float time = TimeToBeat;
        if (time > EarliestClick) return;

        float error = Mathf.Abs(time);
        if (error <= _tolerance.x) Judge(true, "Perfect...");
        else if (error <= _tolerance.y) Judge(true, "Good...");
        else if (_beat >= _shownBeats) Judge(false, time > 0f ? "Too early..." : "Too late...");
    }

    /// <summary>
    /// Nothing is hungry: a long chain makes it talk.
    /// </summary>
    /// <returns>Null when it has nothing more to say.</returns>
    private static string GetPraise(int chain)
    {
        return chain switch
        {
            10 => "More...",
            20 => "Yes... more...",
            30 => "Everything...",
            _ => null
        };
    }

    private void Judge(bool isGood, string word)
    {
        _beat++;
        Chain = isGood ? Chain + 1 : 0;
        _text.ShowChain(Chain);
        if (word != string.Empty) MonologueManager.Instance?.Say(GetPraise(Chain) ?? word, WordDuration);
        if (isGood)
        {
            _hitTime = Time.time;
            Hits++;
            _sounds.PlayGood(Chain);
            CameraShake.Shake(Mathf.Min(0.18f + 0.02f * Chain, 0.5f), 0.2f);
        }
        else
        {
            _missTime = Time.time;
            Misses++;
            _sounds.PlayMiss();
        }
        if (_rings.Count == PulsarScreen.MaxRings) _rings.RemoveAt(0);
        _rings.Add(new Ring { Time = Time.time, IsGood = isGood, Reach = isGood ? _reach.x + _reach.y * (Chain - 1) : MissReach });
    }

    private void MoveRings()
    {
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            Ring ring = _rings[i];
            if (Time.time - ring.Time > RingFade) _rings.RemoveAt(i);
            else if (ring.IsGood) TouchBalls(ring);
        }
    }

    /// <summary>
    /// Fast at first, then the ring slows down.
    /// </summary>
    private static float GetRadius(Ring ring)
    {
        float left = 1f - Mathf.Clamp01((Time.time - ring.Time) / RingDuration);
        return ring.Reach * (1f - left * left);
    }

    /// <summary>
    /// Every ball that the ring passes over jumps, and some of them split.
    /// </summary>
    private void TouchBalls(Ring ring)
    {
        float radius = GetRadius(ring);
        _reached.Clear();
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (((Vector2)ball.transform.position - _center).sqrMagnitude <= radius * radius && CanSplit(ball) && ring.Touched.Add(ball)) _reached.Add(ball);
        }

        double points = 0d;
        foreach (BallEntity ball in _reached)
        {
            points += (ball.Behavior != null ? ball.Behavior.GetPointValue(ball) : ball.Data.pointValue) * _pointFactor;
            if (Random.value < _splitChance && ring.Splits < _maxSplits.x && Splits < _maxSplits.y)
            {
                ring.Splits++;
                Splits++;
                ball.PerformDefaultDuplicate();
            }
            else
            {
                ball.PerformDefaultClick();
            }
        }
        if (points == 0d) return;

        points *= Heritage.Appetite;
        Score += points;
        IncrementManager.Instance?.AddPoints(points);
    }

    /// <summary>
    /// The balls that have only one life, the monsters and what the machines hold are left alone.
    /// </summary>
    private static bool CanSplit(BallEntity ball)
    {
        BallBehavior behavior = ball.Behavior;
        return !ball.IsProcessing && !ball.IsDuplicating && !ball.IsBeingDragged && !ball.IsUnmovable && !ball.IsAttracted && ball.Pinball == null
            && !(behavior is FirstBallBehavior || behavior is BlackBallBehavior || behavior is BallShitBehavior || behavior is WhiteBallBehavior || behavior is FireBallBehavior);
    }

    /// <summary>
    /// The star is tired: three last beats, each one weaker. It falls on itself, holds its breath, then a crust of stone closes around it.
    /// </summary>
    private IEnumerator CoolDown()
    {
        _text.ShowChain(0);
        _text.ShowScore(string.Empty);
        _birth = -1f;
        MoveView(CloseViewSize, 3.5f);
        for (int i = 0; i < LastBeatCount; i++)
        {
            float tired = (i + 1f) / LastBeatCount;
            float duration = 0.6f + 0.25f * i;
            _hitTime = Time.time;
            _sounds.PlayHeart(1f - 0.25f * i);
            CameraShake.Shake(0.35f - 0.08f * i, 0.25f);
            _rings.Add(new Ring { Time = Time.time, Reach = 6f - 1.5f * i });
            float ember = _ember;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                _ember = Mathf.Lerp(ember, tired, time / duration);
                _starSize = 1f - 0.2f * _ember;
                _strength = 1f - 0.35f * _ember;
                _dimming = 0.6f * _ember;
                yield return null;
            }
        }

        // The light around comes back to it
        for (float time = 0f; time < InhaleDuration; time += Time.deltaTime)
        {
            float part = time / InhaleDuration;
            _hasBodies = true;
            _distance = 0f;
            _melt = 0.01f;
            _heat = 0.6f + 0.35f * part;
            _radius = Vector2.one * Mathf.Lerp(StarRadius * 0.8f, 0.12f, part * part);
            _strength = 0.65f * (1f - part);
            _fall = Mathf.Sqrt(part);
            _dimming = 0.6f + 0.4f * part;
            _sounds.SetHum(0.8f * part, 1f + 2f * part);
            CameraShake.Shake(0.4f * part, 0.2f);
            yield return null;
        }
        _strength = 0f;
        _fall = 0f;
        _sounds.SetHum(0f, 1f);
        yield return new WaitForSeconds(HoldDuration);

        Shock(0.75f, 1.5f);
        _sparks.Center = _center;
        _sparks.Pull = 0f;
        _sparks.Burst(_center, Vector2.zero, 15f, 140, 0.15f);
        float size = _first != null ? _first.GetRadius(EndHeat) / _unit : 1f;
        for (float time = 0f; time < CrustDuration; time += Time.deltaTime)
        {
            // It lands heavily: too large, too small, then still
            float part = time / CrustDuration;
            _radius = Vector2.one * (size * (1f - Mathf.Exp(-time * 16f)) * (1f + 0.45f * Mathf.Exp(-time * 4f) * Mathf.Cos(time * 15f)));
            _heat = Mathf.Lerp(0.98f, EndHeat, 1f - (1f - part) * (1f - part));
            _dimming = 1f - part;
            if (Random.value < 18f * (1f - part) * Time.deltaTime) _sparks.Burst(_center + Random.insideUnitCircle * size * _unit, Vector2.zero, 5f, 5, 0.09f);
            yield return null;
        }
        _dimming = 0f;
        _hasBodies = false;
        if (_first != null) _first.ComeBack(_center, EndHeat);
        _first = null;
        _isOver = true;
        SaveManager.Instance?.SaveForEvent(true);
        if (Score > 0d) MegaStructureTitle.Show("+" + ShortNumber.Format(Score), force => CameraShake.Shake(0.4f * force, 0.25f));
        yield return new WaitForSeconds(ResultDuration);
    }

    #endregion

    private void Show()
    {
        Vector2 direction = GetDirection() * _distance;

        // The bodies throb each time they pass in front of each other
        float throb = 1f + 0.07f * _waves * Mathf.Pow(Mathf.Abs(Mathf.Cos(_angle)), 6f);
        Vector2 first = direction * _share.x;
        Vector2 second = -direction * _share.y;
        _screen.Suns = new Vector4(first.x, first.y, second.x, second.y);
        _screen.Body = new Vector4(_radius.x * throb, _radius.y * throb, _melt, _heat);
        _screen.Dance = new Vector4(_arms, _angle, _waves, _fall);
        _screen.Phase = new Vector4(_dark, _birth, _hasBodies ? 1f : 0f, Time.time - _shockTime < ShockDuration ? Time.time - _shockTime : -1f);
        _screen.Force = _shockForce;
        _screen.Dimming = _dimming;

        float beat = Mathf.Exp(-(Time.time - _hitTime) * 6f);
        float miss = Mathf.Exp(-(Time.time - _missTime) * 5f);
        _screen.Star = new Vector4(StarRadius * _starSize, beat * (1f - 0.5f * _ember), Mathf.Max(miss, _ember * 0.9f), _strength);

        // The two next circles. They touch the star right on the beat
        Vector4 circles = Vector4.zero;
        for (int i = 0; i < 2 && _beat + i < _beats.Count; i++)
        {
            float time = _beats[_beat + i] - _birth;
            if (time > CircleTime) continue;

            circles[i] = StarRadius + Mathf.Max(time, 0f) * CircleSpeed;
            circles[i + 2] = (1f - time / CircleTime) * (i == 0 ? 1.3f : 0.4f);
        }
        _screen.Beats = circles;

        for (int i = 0; i < PulsarScreen.MaxRings; i++)
        {
            _screen.Rings[i] = Vector4.zero;
            if (i >= _rings.Count) continue;

            Ring ring = _rings[i];
            float left = 1f - (Time.time - ring.Time) / RingFade;
            _screen.Rings[i] = new Vector4(GetRadius(ring) / _unit, Mathf.Clamp01(left), ring.IsGood ? 1f : 0f, 0f);
        }
        _screen.Draw(_center, _unit);
    }
}
