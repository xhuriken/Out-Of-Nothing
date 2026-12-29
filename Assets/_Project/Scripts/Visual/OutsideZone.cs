using UnityEngine;

/// <summary>
/// Animates what is around the zone. A new ring leaves the walls on a tick of the factory, always after the same number of ticks.
/// The ground glitters when the black hole eats: a few grains for one meal, more and more of them while the meals go on.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class OutsideZone : MonoBehaviour
{
    private static readonly int RingsId = Shader.PropertyToID("_Rings");
    private static readonly int GlitterId = Shader.PropertyToID("_Glitter");

    [Tooltip("Ticks between two rings. 16 ticks are one bar of the music.")]
    [SerializeField, Min(1)] private int _ticksPerRing = 32;

    [Tooltip("Part of the grains still asleep that one meal of the black hole wakes up. It never reaches all of them, however many meals there are.")]
    [SerializeField, Range(0f, 1f)] private float _glitterPerMeal = 0.16f;

    [Tooltip("Seconds for the glitter to lose two thirds of its strength.")]
    [SerializeField, Min(0.01f)] private float _glitterFade = 1.5f;

    [Tooltip("Seconds for the glitter to follow a new meal.")]
    [SerializeField, Min(0.01f)] private float _glitterRise = 0.15f;

    private Renderer _renderer;
    private MaterialPropertyBlock _properties;
    private float _excitement;
    private float _glitter;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _properties = new MaterialPropertyBlock();
    }

    private void OnEnable() => BlackHole.OnEntityEaten += WakeGrains;

    private void OnDisable() => BlackHole.OnEntityEaten -= WakeGrains;

    private void WakeGrains() => _excitement += (1f - _excitement) * _glitterPerMeal;

    private void Update()
    {
        _excitement *= Mathf.Exp(-Time.deltaTime / _glitterFade);
        _glitter = Mathf.Lerp(_glitter, _excitement, 1f - Mathf.Exp(-Time.deltaTime / _glitterRise));

        // The zone writes its size in the same block
        _renderer.GetPropertyBlock(_properties);
        _properties.SetVector(RingsId, GetRings());
        _properties.SetFloat(GlitterId, _glitter);
        _renderer.SetPropertyBlock(_properties);
    }

    /// <summary>
    /// Counts the rings from the ticks: x = age of the last one (0 = it leaves the walls now, 1 = the next one does), y = how many left before it.
    /// They are apart because a single number would lose its precision in a long game.
    /// </summary>
    private Vector2 GetRings()
    {
        PowerTickManager ticks = PowerTickManager.Instance;
        if (ticks == null) return Vector2.zero;

        // The ticks follow the physics: the time since its last step makes the rings smooth
        float progress = ticks.TickProgress + (Time.time - Time.fixedTime) / ticks.TickRate;
        return new Vector2((ticks.CurrentTickCount % _ticksPerRing + progress) / _ticksPerRing, ticks.CurrentTickCount / _ticksPerRing);
    }
}
