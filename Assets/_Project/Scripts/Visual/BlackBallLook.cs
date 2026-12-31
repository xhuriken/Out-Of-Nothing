using UnityEngine;

/// <summary>
/// Look of a black ball, from a small round ball to a monster. BlackBall.shader draws it on one quad.
/// It changes slowly after each meal, and its flesh shakes at each bite.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class BlackBallLook : MonoBehaviour
{
    [SerializeField]
    [Tooltip("How fast it gets its new size and its new shape.")]
    private float _growthSpeed = 4f;
    [SerializeField]
    [Tooltip("How fast the eyes turn.")]
    private float _eyeSpeed = 8f;
    [SerializeField]
    [Tooltip("Time the flesh shakes after a bite, in seconds.")]
    private float _biteDuration = 0.6f;

    [SerializeField]
    [Tooltip("Time of the effect of a click, in seconds.")]
    private float _pokeDuration = 0.7f;

    // Half of the quad in parts of the radius: it leaves room for the tentacles. It gets larger to reach a prey
    private const float Reach = 2.2f;
    private const float GrabMargin = 0.3f;

    // How fast it becomes a ghost, per second. A ghost is drawn over the machines
    private const float GhostSpeed = 5f;
    private const int GhostOrder = 90;

    // Same number as in BlackBall.shader
    private const int MaxGrabs = 8;

    private static readonly int EvolutionId = Shader.PropertyToID("_Evolution");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private static readonly int BiteId = Shader.PropertyToID("_Bite");
    private static readonly int HungerId = Shader.PropertyToID("_Hunger");
    private static readonly int DeathId = Shader.PropertyToID("_Death");
    private static readonly int RageId = Shader.PropertyToID("_Rage");
    private static readonly int ReachId = Shader.PropertyToID("_Reach");
    private static readonly int GrabsId = Shader.PropertyToID("_Grabs");
    private static readonly int MouthsId = Shader.PropertyToID("_Mouths");
    private static readonly int GhostId = Shader.PropertyToID("_Ghost");
    private static readonly int LookId = Shader.PropertyToID("_Look");
    private static readonly int PokeId = Shader.PropertyToID("_Poke");

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _properties;
    private float _radius;
    private float _evolution;
    private float _shownRadius;
    private float _shownEvolution;
    private float _bite;
    private float _seed;
    private float _shownRage;
    private float _shownHunger;
    private float _shownGhost;
    private int _order;
    private readonly Vector4[] _grabs = new Vector4[MaxGrabs];
    private readonly float[] _mouths = new float[MaxGrabs];
    private int _grabCount;
    private float _reach = Reach;
    private Vector2 _look;
    private Vector3 _poke = Vector3.forward; // xy: place of the click, z: its age, 1 when it is over

    /// <summary>
    /// Where the eyes look, with a length of 1 at most.
    /// </summary>
    public Vector2 Target { get; set; }

    /// <summary>
    /// Turns the eyes and the veins red, from 0 to 1.
    /// </summary>
    public float Rage { get; set; }

    /// <summary>
    /// Makes it gray, thin and tired, from 0 to 1.
    /// </summary>
    public float Hunger { get; set; }

    /// <summary>
    /// Makes it see-through, from 0 to 1: only its outline, its eyes and its veins stay.
    /// </summary>
    public float Ghost { get; set; }

    /// <summary>
    /// Closes its eyes for good, from 0 to 1.
    /// </summary>
    public float Death { get; set; }

    /// <summary>
    /// Starts again as a new ball: another seed gives it other tentacles and other eyes.
    /// </summary>
    public void ResetLook()
    {
        _seed = Random.Range(0f, 100f);
        _bite = 0f;
        _poke = Vector3.forward;
        _look = Vector2.zero;
        Target = Vector2.zero;
        _shownRadius = _radius;
        _shownEvolution = _evolution;
        _shownRage = Rage;
        _shownHunger = Hunger;
        _shownGhost = Ghost;
    }

    /// <summary>
    /// Gives the size and the shape to reach.
    /// </summary>
    /// <param name="evolution">0 for a young ball, 1 for the last stage.</param>
    public void SetGrowth(float radius, float evolution)
    {
        _radius = radius;
        _evolution = evolution;
    }

    /// <summary>
    /// Shakes the flesh.
    /// </summary>
    public void Bite()
    {
        _bite = 1f;
    }

    /// <summary>
    /// Reacts to a click: a dent, a wave of light on the skin and a blink.
    /// </summary>
    /// <param name="offset">Place of the click from the center of the ball.</param>
    public void Poke(Vector2 offset)
    {
        _poke = _shownRadius > 0f ? Vector2.ClampMagnitude(offset / _shownRadius, 1f) : Vector2.zero;
    }

    /// <summary>
    /// Forgets the preys of the last frame.
    /// </summary>
    public void ClearGrabs()
    {
        _grabCount = 0;
        _reach = Reach;
    }

    /// <summary>
    /// Draws a tentacle around a prey for this frame, and a mouth on the body in front of it.
    /// </summary>
    /// <param name="offset">Place of the prey from the center of the ball.</param>
    /// <param name="reach">0 for no tentacle, 0.5 when it touches the prey, 1 when it is all around.</param>
    /// <param name="open">From 0 for no mouth to 1.</param>
    public void AddGrab(Vector2 offset, float radius, float reach, float open)
    {
        if (_grabCount == MaxGrabs || _shownRadius <= 0f) return;

        offset /= _shownRadius;
        radius /= _shownRadius;
        _grabs[_grabCount] = new Vector4(offset.x, offset.y, radius, reach);
        _mouths[_grabCount] = open;
        _grabCount++;
        _reach = Mathf.Max(_reach, offset.magnitude + radius + GrabMargin);
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        float growth = 1f - Mathf.Exp(-_growthSpeed * deltaTime);
        _shownRadius = Mathf.Lerp(_shownRadius, _radius, growth);
        _shownEvolution = Mathf.Lerp(_shownEvolution, _evolution, growth);
        _shownRage = Mathf.Lerp(_shownRage, Rage, growth);
        _shownHunger = Mathf.Lerp(_shownHunger, Hunger, growth);
        _shownGhost = Mathf.MoveTowards(_shownGhost, Ghost, GhostSpeed * deltaTime);
        _look = Vector2.Lerp(_look, Target, 1f - Mathf.Exp(-_eyeSpeed * deltaTime));
        _bite = Mathf.MoveTowards(_bite, 0f, deltaTime / _biteDuration);
        _poke.z = Mathf.MoveTowards(_poke.z, 1f, deltaTime / _pokeDuration);
        if (!CameraController.IsInView(transform.position, _shownRadius * _reach)) return;

        if (_renderer == null)
        {
            _renderer = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
            _order = _renderer.sortingOrder;
        }
        _renderer.sortingOrder = _shownGhost > 0f ? GhostOrder : _order;
        transform.localScale = Vector3.one * (_shownRadius * _reach * 2f);
        for (int i = _grabCount; i < MaxGrabs; i++)
        {
            _grabs[i] = Vector4.zero;
            _mouths[i] = 0f;
        }
        _properties.SetFloat(EvolutionId, _shownEvolution);
        _properties.SetFloat(RadiusId, _shownRadius);
        _properties.SetFloat(SeedId, _seed);
        _properties.SetFloat(BiteId, _bite);
        _properties.SetFloat(RageId, _shownRage);
        _properties.SetFloat(HungerId, _shownHunger);
        _properties.SetFloat(DeathId, Death);
        _properties.SetFloat(GhostId, _shownGhost);
        _properties.SetFloat(ReachId, _reach);
        _properties.SetVectorArray(GrabsId, _grabs);
        _properties.SetFloatArray(MouthsId, _mouths);
        _properties.SetVector(LookId, _look);
        _properties.SetVector(PokeId, _poke);
        _renderer.SetPropertyBlock(_properties);
    }
}
