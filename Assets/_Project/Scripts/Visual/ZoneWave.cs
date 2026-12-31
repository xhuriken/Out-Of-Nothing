using UnityEngine;

/// <summary>
/// The wave a white ball sends when it makes the zone larger. It runs over the ground, lights its hills and bends the picture.
/// Each part of the walls gives way when the wave reaches it, then swings around its new place: the shaders do it, see ElasticGround.hlsl.
/// Before that, the ground lights up around the ball, a bit more with each click.
/// Only the picture moves like this: GameZone makes the real walls larger. Sits on a child of the ZONE prefab, and sleeps when there is nothing to show.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ZoneWave : MonoBehaviour
{
    [Header("Wave")]
    [Tooltip("Seconds the wave needs to reach the farthest corner, in a zone of any size.")]
    [SerializeField, Min(0.1f)] private float _travelTime = 1f;
    [Tooltip("Seconds the walls need to come to rest once the wave is gone.")]
    [SerializeField, Min(0f)] private float _restTime = 1.9f;

    [Header("Clicks")]
    [Tooltip("Speed of the light on the ground when it follows a new click.")]
    [SerializeField] private float _heatSpeed = 14f;
    [Tooltip("Speed at which the flash of a click goes away.")]
    [SerializeField] private float _kickFade = 7f;

    private static readonly int WaveId = Shader.PropertyToID("_ZoneWave");
    private static readonly int SizesId = Shader.PropertyToID("_ZoneWaveSizes");
    private static readonly int HeatId = Shader.PropertyToID("_GroundHeat");
    private static readonly int KickId = Shader.PropertyToID("_GroundKick");

    private static ZoneWave _instance;

    private Renderer _bend;
    private Vector2 _center;
    private float _speed; // 0 when there is no wave
    private float _age;

    // The ball that warms the ground: the last one that got a click
    private BallEntity _ball;
    private Vector2 _heatPlace;
    private float _heat;
    private float _kick;

    private void Awake()
    {
        _instance = this;
        _bend = GetComponent<Renderer>();
        Sleep();
    }

    // The shaders keep what they got last, even once the game is stopped
    private void OnDestroy() => Sleep();

    /// <summary>
    /// Lights the ground around a ball that just got a click. The light follows the ball, and goes away with it.
    /// </summary>
    public static void Warm(BallEntity ball)
    {
        if (_instance == null) return;

        _instance._ball = ball;
        _instance._kick = 1f;
        _instance.enabled = true;
    }

    /// <summary>
    /// Sends the wave.
    /// </summary>
    /// <param name="center">Where it starts.</param>
    /// <param name="from">Half of the size of the zone before it grows.</param>
    /// <param name="to">Half of its size once it is larger.</param>
    public static void Run(Vector2 center, Vector2 from, Vector2 to)
    {
        if (_instance != null) _instance.Begin(center, from, to);
    }

    /// <summary>
    /// Stops the wave at once: the walls are drawn where they are.
    /// </summary>
    public static void Stop()
    {
        if (_instance != null) _instance.Sleep();
    }

    private void Begin(Vector2 center, Vector2 from, Vector2 to)
    {
        _center = center;
        _age = 0f;
        _speed = (new Vector2(Mathf.Abs(center.x), Mathf.Abs(center.y)) + to).magnitude / _travelTime;
        _ball = null;
        _heat = 0f;
        _kick = 0f;
        Shader.SetGlobalVector(SizesId, new Vector4(from.x, from.y, to.x, to.y));
        enabled = true;
        Send();
    }

    private void Sleep()
    {
        _speed = 0f;
        _ball = null;
        _heat = 0f;
        _kick = 0f;
        enabled = false;
        Send();
    }

    private void Update()
    {
        // A ball that is eaten or deleted goes back to the pool, where it loses its clicks
        bool isWarm = _ball != null && _ball.isActiveAndEnabled && _ball.CurrentClickCount > 0;
        if (isWarm) _heatPlace = _ball.transform.position;
        float target = isWarm ? (float)_ball.CurrentClickCount / _ball.Data.clicksRequiredForDuplication : 0f;

        _heat = Mathf.Lerp(_heat, target, 1f - Mathf.Exp(-Time.deltaTime * _heatSpeed));
        _kick *= Mathf.Exp(-Time.deltaTime * _kickFade);

        _age += Time.deltaTime;
        if (_age > _travelTime + _restTime) _speed = 0f;

        if (_speed == 0f && !isWarm && _heat < 0.001f) Sleep();
        else Send();
    }

    private void Send()
    {
        _bend.enabled = _speed > 0f && _age < _travelTime * 1.5f;
        Shader.SetGlobalVector(WaveId, new Vector4(_center.x, _center.y, _speed, _age));
        Shader.SetGlobalVector(HeatId, new Vector4(_heatPlace.x, _heatPlace.y, _heat, 0f));
        Shader.SetGlobalFloat(KickId, _kick * _heat);
    }
}
