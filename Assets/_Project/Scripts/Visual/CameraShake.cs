using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// Shakes the picture when something hits hard, and bends its colors for a moment. The closer the camera, the stronger, and nothing from the normal view.
/// Only the picture moves: the camera stays in place, so the zoom, the drag and the aim of the mouse never feel it.
/// Sits on a child of the BallPoolManager, with the volume that holds the effects. Costs nothing when nothing shakes.
/// </summary>
[RequireComponent(typeof(PostProcessVolume))]
public class CameraShake : MonoBehaviour
{
    [Tooltip("How far the picture moves at force 1, as a part of half the height of the screen.")]
    [SerializeField] private float _reach = 0.04f;
    [Tooltip("Moves back and forth in one second.")]
    [SerializeField] private float _frequency = 10f;
    [Tooltip("Time a shock takes to fade out.")]
    [SerializeField] private float _shockDuration = 0.4f;

    // Part of random move in a shock that pushes in one direction
    private const float Roughness = 0.3f;

    private static CameraShake _instance;

    private PostProcessVolume _volume;
    private Vector2 _direction;
    private float _startForce;
    private float _startTime;
    private float _duration = 1f;

    // Works in real time, so it also plays when the game is paused
    private float Age => Time.unscaledTime - _startTime;

    // Force left in the running shake, 0 when nothing shakes
    private float Force
    {
        get
        {
            float left = Mathf.Clamp01(1f - Age / _duration);
            return _startForce * left * left;
        }
    }

    private void Awake()
    {
        _instance = this;
        _volume = GetComponent<PostProcessVolume>();
        _volume.weight = 0f;
        enabled = false;
    }

    private void OnEnable()
    {
        Camera.onPreCull += MovePicture;
        Camera.onPostRender += ReleasePicture;
    }

    private void OnDisable()
    {
        Camera.onPreCull -= MovePicture;
        Camera.onPostRender -= ReleasePicture;
    }

    /// <summary>
    /// Shakes the camera for an impact in the view. It fades with the zoom, and is gone in the normal view.
    /// </summary>
    /// <param name="strength">Strength of the impact, 1 for the hardest one of a normal ball. The camera shakes above it, fully at 2.</param>
    /// <param name="direction">Where the impact pushes, none for an explosion.</param>
    public static void Shock(float strength, Vector2 direction)
    {
        // Normal balls hit all the time: in a big factory the camera would never rest
        if (_instance != null) _instance.Begin(Mathf.Clamp01(strength - 1f) * CameraController.Proximity, _instance._shockDuration, direction);
    }

    /// <summary>
    /// Shakes the camera in every direction, the same at every zoom.
    /// </summary>
    /// <param name="force">1 for the strongest shock seen from the closest zoom.</param>
    /// <param name="duration">Time to fade out, in real seconds.</param>
    public static void Shake(float force, float duration)
    {
        if (_instance != null) _instance.Begin(force, duration, Vector2.zero);
    }

    private void Begin(float force, float duration, Vector2 direction)
    {
        force *= GameSettings.Get(SettingId.ScreenShake);

        // Only the strongest one counts: many shocks at once do not add up
        if (force <= Force) return;

        _startForce = force;
        _startTime = Time.unscaledTime;
        _duration = duration;
        _direction = direction;
        enabled = true;
    }

    private void Update()
    {
        float force = Force;
        _volume.weight = Mathf.Clamp01(force);
        if (force == 0f) enabled = false;
    }

    private void MovePicture(Camera camera)
    {
        if (!camera.CompareTag("MainCamera")) return;

        Vector2 offset = GetSway() * (Force * _reach * camera.orthographicSize);
        camera.worldToCameraMatrix *= Matrix4x4.Translate(offset);
    }

    private void ReleasePicture(Camera camera)
    {
        if (camera.CompareTag("MainCamera")) camera.ResetWorldToCameraMatrix();
    }

    /// <summary>
    /// Gets where the picture is pushed now, about 1 at most. A shock first pushes in its own direction, then swings.
    /// </summary>
    private Vector2 GetSway()
    {
        float swings = Age * _frequency;
        Vector2 noise = new Vector2(Mathf.PerlinNoise(swings * 2f, 0.5f), Mathf.PerlinNoise(0.5f, swings * 2f)) * 2f - Vector2.one;
        if (_direction == Vector2.zero) return noise;

        return _direction * Mathf.Sin(swings * 2f * Mathf.PI) + noise * Roughness;
    }
}
