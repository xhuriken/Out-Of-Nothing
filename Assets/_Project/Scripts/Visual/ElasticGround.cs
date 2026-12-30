using UnityEngine;

/// <summary>
/// The ground and the walls of the zone are one elastic sheet: the heavy bodies pull it (see GroundWeight), and each impact on a wall makes it swing.
/// The beams of the beacons run in it too (see GroundBeam).
/// Only the picture bends: the balls still bounce on a straight wall. The shaders do it themselves, see ElasticGround.hlsl.
/// Sits on a child of the BallPoolManager.
/// </summary>
public class ElasticGround : MonoBehaviour
{
    [Header("Impacts on the walls")]
    [Tooltip("How far a wall goes for each unit of force (weight x speed). A normal ball hits at 15 or so, a brown one above 100.")]
    [SerializeField] private float _give = 0.006f;
    [Tooltip("A wall never goes farther than this.")]
    [SerializeField] private float _maxDepth = 0.7f;
    [Tooltip("Length of wall that moves on each side of the lightest impact.")]
    [SerializeField] private float _minRadius = 1f;
    [Tooltip("Length added for the hardest one.")]
    [SerializeField] private float _extraRadius = 2f;
    [Tooltip("Times the wall swings in one second.")]
    [SerializeField] private float _frequency = 4f;
    [Tooltip("Seconds the wall needs to come back to rest.")]
    [SerializeField] private float _duration = 0.6f;

    // Same number as in ElasticGround.hlsl
    private const int Capacity = 16;
    private const int BeamCapacity = 16;

    private struct Shock
    {
        public Vector2 Center;
        public Vector2 Push;
        public float StartTime;
    }

    private static readonly int WeightPlacesId = Shader.PropertyToID("_WeightPlaces");
    private static readonly int WeightShapesId = Shader.PropertyToID("_WeightShapes");
    private static readonly int WeightLightsId = Shader.PropertyToID("_WeightLights");
    private static readonly int BeamPlacesId = Shader.PropertyToID("_GroundBeamPlaces");
    private static readonly int BeamShapesId = Shader.PropertyToID("_GroundBeamShapes");
    private static readonly int BeamLightsId = Shader.PropertyToID("_GroundBeamLights");
    private static readonly int BeamCutsId = Shader.PropertyToID("_GroundBeamCuts");
    private static readonly int ShockPlacesId = Shader.PropertyToID("_ShockPlaces");
    private static readonly int ShockRadiiId = Shader.PropertyToID("_ShockRadii");

    private static ElasticGround _instance;

    private readonly Shock[] _shocks = new Shock[Capacity];
    private readonly Vector4[] _shockPlaces = new Vector4[Capacity];
    private readonly float[] _shockRadii = new float[Capacity];
    private readonly Vector4[] _weightPlaces = new Vector4[Capacity];
    private readonly Vector4[] _weightShapes = new Vector4[Capacity];
    private readonly Vector4[] _weightLights = new Vector4[Capacity];
    private readonly Vector4[] _beamPlaces = new Vector4[BeamCapacity];
    private readonly Vector4[] _beamShapes = new Vector4[BeamCapacity];
    private readonly Vector4[] _beamLights = new Vector4[BeamCapacity];
    private readonly Vector4[] _beamCuts = new Vector4[BeamCapacity];
    private bool _isFlat;

    private void Awake()
    {
        _instance = this;
    }

    private void OnDisable()
    {
        // The shaders keep what they got last, even once the game is stopped
        System.Array.Clear(_shockRadii, 0, Capacity);
        System.Array.Clear(_weightShapes, 0, Capacity);
        System.Array.Clear(_beamShapes, 0, BeamCapacity);
        Send();
    }

    /// <summary>
    /// Pushes a wall. A light ball barely moves it, a heavy one bends it for good.
    /// </summary>
    /// <param name="point">Place of the impact.</param>
    /// <param name="force">Velocity of the ball towards the wall x its weight.</param>
    public static void Push(Vector2 point, Vector2 force)
    {
        if (_instance != null) _instance.Add(point, Vector2.ClampMagnitude(force * _instance._give, _instance._maxDepth));
    }

    private void Add(Vector2 center, Vector2 push)
    {
        if (!CameraController.ShowsMotion || !CameraController.IsInView(center, _minRadius + _extraRadius)) return;

        // Take the place of the weakest swing: a small impact never stops a big one
        int weakest = 0;
        for (int i = 1; i < Capacity; i++)
        {
            if (GetStrength(_shocks[i]) < GetStrength(_shocks[weakest])) weakest = i;
        }
        if (GetStrength(_shocks[weakest]) < push.magnitude) _shocks[weakest] = new Shock { Center = center, Push = push, StartTime = Time.time };
    }

    /// <summary>
    /// How far a swing still goes, 0 once it is over.
    /// </summary>
    private float GetStrength(in Shock shock)
    {
        float left = Mathf.Clamp01(1f - (Time.time - shock.StartTime) / _duration);
        return shock.Push.magnitude * left * left;
    }

    private void LateUpdate()
    {
        bool isFlat = WriteShocks() + WriteWeights() + WriteBeams() == 0;
        if (!isFlat || !_isFlat) Send();
        _isFlat = isFlat;
    }

    private int WriteShocks()
    {
        int count = 0;
        for (int i = 0; i < Capacity; i++)
        {
            Shock shock = _shocks[i];
            float strength = GetStrength(shock);
            _shockRadii[i] = 0f;
            if (strength == 0f) continue;

            // It starts straight and goes away with the ball, then swings around its place
            Vector2 push = shock.Push.normalized * (strength * Mathf.Sin((Time.time - shock.StartTime) * _frequency * 2f * Mathf.PI));
            _shockPlaces[i] = new Vector4(shock.Center.x, shock.Center.y, push.x, push.y);
            _shockRadii[i] = _minRadius + _extraRadius * shock.Push.magnitude / _maxDepth;
            count++;
        }
        return count;
    }

    private int WriteWeights()
    {
        int count = 0;
        foreach (GroundWeight weight in GroundWeight.All)
        {
            if (count == Capacity) break;
            if (weight.Write(out _weightPlaces[count], out _weightShapes[count], out _weightLights[count])) count++;
        }
        for (int i = count; i < Capacity; i++) _weightShapes[i] = Vector4.zero;
        return count;
    }

    private int WriteBeams()
    {
        int count = 0;
        foreach (GroundBeam beam in GroundBeam.All)
        {
            for (int i = 0; i < beam.SegmentCount && count < BeamCapacity; i++)
            {
                if (beam.Write(i, out _beamPlaces[count], out _beamShapes[count], out _beamLights[count], out _beamCuts[count])) count++;
            }
        }
        for (int i = count; i < BeamCapacity; i++) _beamShapes[i] = Vector4.zero;
        return count;
    }

    private void Send()
    {
        Shader.SetGlobalVectorArray(ShockPlacesId, _shockPlaces);
        Shader.SetGlobalFloatArray(ShockRadiiId, _shockRadii);
        Shader.SetGlobalVectorArray(WeightPlacesId, _weightPlaces);
        Shader.SetGlobalVectorArray(WeightShapesId, _weightShapes);
        Shader.SetGlobalVectorArray(WeightLightsId, _weightLights);
        Shader.SetGlobalVectorArray(BeamPlacesId, _beamPlaces);
        Shader.SetGlobalVectorArray(BeamShapesId, _beamShapes);
        Shader.SetGlobalVectorArray(BeamLightsId, _beamLights);
        Shader.SetGlobalVectorArray(BeamCutsId, _beamCuts);
    }
}
