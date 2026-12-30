using System.Collections.Generic;
using Shapes;
using UnityEngine;

/// <summary>
/// The green ball inside a machine: a pearl on its gauge. Its place says on which beat the machine strikes.
/// At rest only the small pearl shows. When the player looks at the machine, it grows and shows its three other places.
/// A click on a place moves it there. The player can also slide it around the gauge, or pull it out: it is a ball again.
/// </summary>
public class BeatPearl : MonoBehaviour, IDraggable
{
    [SerializeField]
    [Tooltip("Ball the pearl turns into when the player pulls it out.")]
    private BallDataSO _ball;
    [SerializeField]
    [Tooltip("The pearl itself, drawn like the ball, at the size of the ball.")]
    private Transform _body;
    [SerializeField]
    [Tooltip("Black disc that cuts the gauge around the pearl.")]
    private Disc _halo;
    [SerializeField]
    [Tooltip("The places on the gauge, from beat 1 to beat 4.")]
    private Disc[] _places;

    // Size of the pearl, compared to the ball
    private const float RestSize = 0.3f;
    private const float RevealedSize = 0.56f;
    private const float StrikeGrowth = 0.35f;
    private const float StrikeDuration = 0.6f;

    // The halo is a bit larger than the ball, whatever its size
    private const float BallRadius = 0.36f;
    private const float HaloWidth = 0.06f;

    private const float PlaceRadius = 0.07f;
    private const float ChosenPlaceRadius = 0.16f;

    private const float EnterDuration = 0.35f;
    private const float ShownBeatsAfterEnter = 3f;

    // How fast things follow, per second
    private const float RevealSpeed = 12f;
    private const float SlideSpeed = 14f;
    private const float PullSpeed = 18f;

    // The pearl holds on to its place and stretches, until the hand is too far. It is more than the distance from which a machine takes a dropped ball
    private const float PullDistance = 1.7f;
    private const float PullStretch = 0.3f;

    // Under this part of its full size, the player can not touch it
    private const float TouchableReveal = 0.4f;
    private const float PlaceClickRadius = 0.35f;
    private const float LookRadius = 4f;

    private static readonly List<BeatPearl> _pearls = new List<BeatPearl>();

    private BeatMachine _machine;
    private BeatGauge _gauge;
    private bool _isDragged;
    private float _reveal;
    private float _shownBeat;
    private Vector3 _pull;
    private Vector3 _enterStart;
    private float _enterTime = Mathf.NegativeInfinity;

    private bool HasEntered => Time.time - _enterTime > ShownBeatsAfterEnter * PowerTickManager.Instance.BeatDuration;

    private void OnEnable()
    {
        _pearls.Add(this);
    }

    private void OnDisable()
    {
        _pearls.Remove(this);
        _isDragged = false;
        _reveal = 0f;
    }

    public void Setup(BeatMachine machine, BeatGauge gauge)
    {
        _machine = machine;
        _gauge = gauge;
        _shownBeat = machine.PlayedBeat;
        Show();
    }

    /// <summary>
    /// The machine just took a green ball: the pearl goes to its place from where the ball was.
    /// </summary>
    public void Enter(Vector3 start)
    {
        _shownBeat = _machine.PlayedBeat;
        _enterStart = start;
        _enterTime = Time.time;
        Show();
    }

    #region Look

    private void LateUpdate()
    {
        if (_isDragged) Follow(GameInputManager.Instance.GetCursorWorldPosition());

        bool isRevealed = _machine.ShowsPlaces || _isDragged || !HasEntered;
        _reveal = Mathf.Lerp(_reveal, isRevealed ? 1f : 0f, GetStep(RevealSpeed));
        if (!isRevealed && _reveal < 0.01f)
        {
            _reveal = 0f;
            if (_machine.PearlBeat == 0) gameObject.SetActive(false);
        }
        if (!CameraController.IsInView(_machine.transform.position, LookRadius)) return;

        // The short way around the gauge
        float way = Mathf.Repeat(_machine.PlayedBeat - _shownBeat + PowerTickManager.BeatsPerMeasure / 2f, PowerTickManager.BeatsPerMeasure) - PowerTickManager.BeatsPerMeasure / 2f;
        _shownBeat += way * GetStep(SlideSpeed);
        if (!_isDragged) _pull = Vector3.Lerp(_pull, Vector3.zero, GetStep(PullSpeed));
        Show();
    }

    private static float GetStep(float speed) => 1f - Mathf.Exp(-speed * Time.deltaTime);

    private void Show()
    {
        bool hasPearl = _machine.PearlBeat > 0;
        _body.gameObject.SetActive(hasPearl);
        if (hasPearl) ShowBody();

        int chosen = _machine.Visitor != null && !hasPearl ? _gauge.GetNearestBeat(_machine.Visitor.transform.position) : 0;
        for (int i = 0; i < _places.Length; i++)
        {
            Disc place = _places[i];
            int beat = i + 1;
            place.transform.position = _gauge.GetPlace(beat);

            // The pearl hides its own place
            float radius = beat == chosen ? ChosenPlaceRadius : PlaceRadius;
            place.Radius = beat == _machine.PearlBeat ? 0f : Mathf.Lerp(place.Radius, radius * _reveal, GetStep(RevealSpeed * 2f));
        }
    }

    private void ShowBody()
    {
        Vector3 place = _gauge.GetPlace(_shownBeat) + _pull;
        float entered = Mathf.SmoothStep(0f, 1f, (Time.time - _enterTime) / EnterDuration);
        _body.position = Vector3.Lerp(_enterStart, place, entered);

        float left = 1f - Mathf.Clamp01(_machine.BeatsSinceStrike * PowerTickManager.Instance.BeatDuration / StrikeDuration);
        float size = Mathf.Lerp(RestSize, RevealedSize, _reveal) * (1f + StrikeGrowth * left * left);
        size = Mathf.Lerp(1f, size, entered);
        _halo.Radius = BallRadius + HaloWidth / size;

        // It gets longer on the side of the hand
        float stretch = _pull.magnitude;
        _body.rotation = stretch > 0.001f ? Quaternion.LookRotation(Vector3.forward, _pull) : Quaternion.identity;
        _body.localScale = new Vector3(size / (1f + stretch), size * (1f + stretch), 1f);
    }

    #endregion

    #region Hand

    /// <summary>
    /// Finds the pearl under the cursor, if the player can see it well enough to take it.
    /// </summary>
    public static BeatPearl FindAt(Vector2 cursor, float radius)
    {
        BeatPearl nearest = null;
        foreach (BeatPearl pearl in _pearls)
        {
            if (pearl._reveal < TouchableReveal || pearl._machine.PearlBeat == 0) continue;

            float distance = Vector2.Distance(cursor, pearl._body.position);
            if (distance >= radius) continue;

            nearest = pearl;
            radius = distance;
        }
        return nearest;
    }

    /// <summary>
    /// Moves a pearl to the free place under the cursor.
    /// </summary>
    /// <returns>False if there is no such place.</returns>
    public static bool MoveTo(Vector2 cursor)
    {
        foreach (BeatPearl pearl in _pearls)
        {
            if (pearl._reveal < TouchableReveal || pearl._machine.PearlBeat == 0) continue;
            if (pearl._gauge.GetDistance(cursor) > PlaceClickRadius) continue;

            int beat = pearl._gauge.GetNearestBeat(cursor);
            if (beat == pearl._machine.PearlBeat) continue;

            pearl._machine.PearlBeat = beat;
            return true;
        }
        return false;
    }

    /// <summary>
    /// The pearl takes the place that is the nearest to the hand, and stretches to it.
    /// </summary>
    private void Follow(Vector2 hand)
    {
        _machine.PearlBeat = _gauge.GetNearestBeat(hand);
        Vector3 pull = hand - (Vector2)_gauge.GetPlace(_machine.PearlBeat);
        _pull = Vector3.Lerp(_pull, pull * PullStretch, GetStep(PullSpeed));
        if (pull.magnitude > PullDistance) Leave();
    }

    /// <summary>
    /// The pearl is a ball again, in the hand of the player. The machine goes back to the first beat.
    /// </summary>
    private void Leave()
    {
        BallEntity ball = BallPoolManager.Instance.SpawnBall(_ball, _body.position);
        _machine.PearlBeat = 0;
        _pull = Vector3.zero;
        GameInputManager.Instance.Hold(ball);
    }

    public bool OnDragStart()
    {
        _isDragged = true;
        return true;
    }

    /// <summary>
    /// The pearl is no body of the physics: it follows the hand in LateUpdate, held by its machine.
    /// </summary>
    public void OnDragUpdate(Vector2 velocity) { }

    public void OnDragEnd()
    {
        _isDragged = false;
    }

    public void OnDragRotate(float scrollDelta) { }

    #endregion
}
