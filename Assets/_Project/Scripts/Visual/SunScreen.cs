using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws the big moments of a Sun over the whole view: the circle of danger, the ignition and the explosion.
/// It also throws the balls of the explosion: always the same number, so the game stays fast and nobody can make a factory of it.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class SunScreen : MonoBehaviour
{
    [SerializeField]
    [Tooltip("The colors that fly out of the explosion.")]
    private BallDataSO[] _balls;
    [SerializeField]
    [Tooltip("Balls of each color.")]
    private int _count = 15;
    [SerializeField]
    [Tooltip("Speed of the slowest and of the fastest ball. They slow down quickly: a ball goes about a third of its speed far.")]
    private Vector2 _speed = new Vector2(30f, 110f);
    [SerializeField, Range(0f, 1f)]
    [Tooltip("Strength of the white flashes. Lower it for the players who do not stand them.")]
    private float _flash = 1f;

    // The balls come out during this time, not all in one frame
    private const float ThrowDuration = 0.2f;

    // They pass the common speed limit for this long
    private const float BoostDuration = 1.2f;
    private const float BurstDuration = 6f;

    // The picture can shake: the quad is a bit larger than the view
    private const float ViewMargin = 1.2f;

    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int LightId = Shader.PropertyToID("_Light");
    private static readonly int DangerId = Shader.PropertyToID("_Danger");
    private static readonly int ChargeId = Shader.PropertyToID("_Charge");
    private static readonly int DarkId = Shader.PropertyToID("_Dark");
    private static readonly int IgnitionId = Shader.PropertyToID("_Ignition");
    private static readonly int BurstId = Shader.PropertyToID("_Burst");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _properties;
    private Camera _camera;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _renderer.enabled = false;
        _properties = new MaterialPropertyBlock();
        _camera = Camera.main;
    }

    /// <summary>
    /// Shows the state of the Sun. It costs nothing when there is nothing to show.
    /// </summary>
    /// <param name="ignition">Time since the ignition, under 0 without one.</param>
    public void Show(Vector2 center, float radius, float blastRadius, Color light, float danger, float charge, float dark, float ignition)
    {
        _renderer.enabled = danger > 0f || charge > 0f || dark > 0f || ignition >= 0f;
        if (!_renderer.enabled) return;

        _properties.SetFloat(RadiusId, radius);
        _properties.SetFloat(ChargeId, charge);
        _properties.SetFloat(DarkId, dark);
        _properties.SetFloat(IgnitionId, ignition);
        _properties.SetFloat(BurstId, -1f);

        // The shader works with the colors of the screen, not with linear ones
        _properties.SetVector(LightId, light);
        Draw(center, blastRadius, danger);
    }

    /// <summary>
    /// Destroys everything around and throws the balls, then goes away by itself.
    /// </summary>
    public void Burst(Vector2 center, float radius)
    {
        StartCoroutine(PlayBurst(center, radius));
    }

    private IEnumerator PlayBurst(Vector2 center, float radius)
    {
        Pulverize(center, radius);

        _renderer.enabled = true;
        _properties.SetFloat(ChargeId, 0f);
        _properties.SetFloat(DarkId, 0f);
        _properties.SetFloat(IgnitionId, -1f);
        int thrown = 0;
        int count = _count * _balls.Length;
        for (float time = 0f; time < BurstDuration; time += Time.deltaTime)
        {
            _properties.SetFloat(BurstId, time);
            Draw(center, radius, 0f);
            for (; thrown < count && thrown <= time / ThrowDuration * count; thrown++) ThrowBall(center, _balls[thrown % _balls.Length]);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void Draw(Vector2 center, float blastRadius, float danger)
    {
        if (_camera != null)
        {
            float height = _camera.orthographicSize * 2f * ViewMargin;
            transform.position = (Vector2)_camera.transform.position;
            transform.localScale = new Vector3(height * _camera.aspect, height, 1f);
        }
        _properties.SetVector(CenterId, center);
        _properties.SetVector(DangerId, new Vector4(blastRadius, danger, 0f, 0f));
        _properties.SetFloat(FlashId, _flash);
        _renderer.SetPropertyBlock(_properties);
    }

    /// <summary>
    /// Destroys the machines and the balls in a circle, and sets off the other Suns. The First Ball and the balls that nothing can move stay.
    /// </summary>
    private static void Pulverize(Vector2 center, float radius)
    {
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            float distance = Vector2.Distance(machine.transform.position, center);
            if (machine is SunMachine sun)
            {
                // Its edge is enough, and it goes off in its turn
                if (distance - sun.Radius <= radius) sun.SetOff(Mathf.Clamp01(distance / radius));
                continue;
            }
            if (distance > radius) continue;

            Crush(machine);
        }

        // A copy: the list changes while the balls leave
        foreach (BallEntity ball in new List<BallEntity>(BallSystem.Balls))
        {
            if (ball.Behavior is FirstBallBehavior || ball.IsUnmovable || Vector2.Distance(ball.transform.position, center) > radius) continue;

            if (ball.IsBeingDragged) GameInputManager.Instance?.ForceDrop(ball);
            BallPoolManager.Instance.ReleaseBall(ball);
        }
    }

    /// <summary>
    /// Destroys a machine. Its ball stays.
    /// </summary>
    public static void Crush(MachineEntity machine)
    {
        machine.ReleaseCapturedBall();
        if (machine.IsBeingDragged) GameInputManager.Instance?.ForceDrop(machine);
        machine.gameObject.SetActive(false);
        Destroy(machine.gameObject);
    }

    private void ThrowBall(Vector2 center, BallDataSO data)
    {
        Vector2 direction = Random.insideUnitCircle.normalized;
        if (direction == Vector2.zero) direction = Vector2.right;

        BallEntity ball = BallPoolManager.Instance.SpawnBall(data, center + direction * Random.Range(0.5f, 2f));
        if (ball == null) return;

        // Nothing slows a brown ball: it would hit the walls at full speed for ever
        float speed = Random.Range(_speed.x, _speed.y);
        if (ball.Rb.linearDamping == 0f) speed = Mathf.Min(speed, BallSystem.MaxBallSpeed);
        ball.Throw(direction * speed, BoostDuration);
    }
}
