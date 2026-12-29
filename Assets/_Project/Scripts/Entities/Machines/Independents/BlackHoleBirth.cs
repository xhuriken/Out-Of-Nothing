using UnityEngine;

/// <summary>
/// The birth of the black hole. A ring of shadow swims under the ground, from the edges of the screen to one place. The ground slowly splits there
/// on a tiny black point, which grows while the ground starts to feel it, until the hole has its normal shape.
/// Only on for the birth: to switch it off, at any moment, ends it cleanly.
/// </summary>
[RequireComponent(typeof(BlackHoleVisuals))]
[RequireComponent(typeof(BlackHolePhysics))]
public class BlackHoleBirth : MonoBehaviour
{
    [Header("Shadow")]
    [Tooltip("Seconds the shadow needs to reach the center.")]
    [SerializeField, Min(0.01f)] private float _swimDuration = 3f;
    [Tooltip("How dark the ground gets under it.")]
    [SerializeField, Range(0f, 1f)] private float _shadowDepth = 1f;
    [Tooltip("Width of the shadow when it leaves the edges, for each unit of its radius.")]
    [SerializeField] private float _shadowWidth = 0.22f;
    [Tooltip("Its width once it is in the center.")]
    [SerializeField] private float _lastShadowWidth = 0.6f;

    [Header("Point")]
    [Tooltip("Seconds the ground needs to split.")]
    [SerializeField, Min(0.01f)] private float _splitDuration = 1.1f;
    [Tooltip("Size of the black point, for a hole of 1.")]
    [SerializeField, Range(0f, 1f)] private float _pointSize = 0.16f;

    [Header("Growth")]
    [Tooltip("Seconds the point needs to become a normal hole.")]
    [SerializeField, Min(0.01f)] private float _growDuration = 3f;

    // Part of the growth after which the ground starts to feel the hole, and after which the inside of the hole shows
    private const float GroundStart = 0.15f;
    private const float InsideStart = 0.35f;

    private BlackHoleVisuals _visuals;
    private BlackHolePhysics _physics;
    private float _groundPull;
    private float _groundLight;
    private float _startRadius;
    private float _age;

    private void Awake()
    {
        _visuals = GetComponent<BlackHoleVisuals>();
        _physics = GetComponent<BlackHolePhysics>();
        _groundPull = _visuals.Ground.Pull;
        _groundLight = _visuals.Ground.LightStrength;
    }

    private void OnEnable()
    {
        _age = 0f;
        _startRadius = GetDistanceToEdges();
        Show();
    }

    /// <summary>
    /// Gives the ground, the disc and the attraction their normal values back, whatever stopped the birth.
    /// </summary>
    private void OnDisable()
    {
        ElasticGround.ShowShadow(Vector2.zero, 0f, 0f, 0f);
        _visuals.BackgroundDisc.transform.localScale = Vector3.one;
        _visuals.Ground.Pull = _groundPull;
        _visuals.Ground.LightStrength = _groundLight;
        _physics.Reach = 1f;
    }

    private void Update()
    {
        _age += Time.deltaTime;
        Show();
        if (_age >= _swimDuration + _splitDuration + _growDuration) enabled = false;
    }

    /// <summary>
    /// Draws the birth at its age. At its end, every value is exactly the one of a normal hole.
    /// </summary>
    private void Show()
    {
        float swim = GetPart(0f, _swimDuration);
        float split = GetPart(_swimDuration, _splitDuration);
        float grow = GetPart(_swimDuration + _splitDuration, _growDuration);

        // The shadow comes in slowly, and goes away under the point
        float radius = _startRadius * (1f - Smooth(swim));
        float depth = _shadowDepth * Smooth(swim * 4f) * (1f - Smooth(grow * 2f));
        ElasticGround.ShowShadow(transform.position, radius, _lastShadowWidth + _shadowWidth * radius, depth);

        // A crack first, then a round point
        _visuals.BackgroundDisc.transform.localScale = new Vector3(Smooth(split), 1f, 1f);
        float opening = split == 0f ? 0f : Mathf.Lerp(_pointSize, 1f, Smooth(grow));

        float ground = Smooth(Mathf.InverseLerp(GroundStart, 1f, grow));
        _visuals.Open(opening, opening * Smooth(Mathf.InverseLerp(InsideStart, 1f, grow)), ground);
        _visuals.Ground.Pull = _groundPull * ground;
        _visuals.Ground.LightStrength = _groundLight * ground;
        _physics.Reach = ground;
    }

    /// <summary>
    /// Gets the distance to the farthest corner of the screen: the shadow comes from outside.
    /// </summary>
    private float GetDistanceToEdges()
    {
        Camera view = Camera.main;
        if (view == null) return 0f;

        float halfDiagonal = view.orthographicSize * new Vector2(view.aspect, 1f).magnitude;
        return halfDiagonal + Vector2.Distance(view.transform.position, transform.position);
    }

    /// <summary>
    /// Gets how much of an act is done, from 0 to 1.
    /// </summary>
    private float GetPart(float start, float duration) => Mathf.Clamp01((_age - start) / duration);

    private static float Smooth(float part) => Mathf.SmoothStep(0f, 1f, part);
}
