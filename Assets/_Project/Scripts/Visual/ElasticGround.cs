using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The ground and the walls of the zone are one elastic sheet: the heavy bodies pull it (see GroundWeight), and each impact on a wall makes it swing.
/// The beams of the beacons run in it too (see GroundBeam).
/// Only the picture bends: the balls still bounce on a straight wall. The shaders do it themselves, see ElasticGround.hlsl.
/// All the bodies are drawn at once in the ground map, a small picture of the view that the background reads. There is no map when there is no body.
/// Sits on a child of the BallPoolManager.
/// </summary>
[DefaultExecutionOrder(100)] // The bodies and the camera are at their final place of the frame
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

    [Header("Ground map")]
    [Tooltip("Draws the heavy bodies in the map, with GroundMap.shader.")]
    [SerializeField] private Material _mapMaterial;
    [Tooltip("Pixels of the screen for one pixel of the map, on each side. The ground bends softly: it needs only a few.")]
    [SerializeField, Min(1)] private int _mapPixelSize = 4;
    [Tooltip("The material of the background. The icons of the menus show the same ground: they get its values from here (GroundHalo.shader).")]
    [SerializeField] private Material _background;

    // Same number as in ElasticGround.hlsl
    private const int Capacity = 16;
    private const int BeamCapacity = 16;

    // The map is a bit larger than the view: CameraShake moves the picture after it is drawn
    private const float MapMargin = 1.1f;

    private struct Shock
    {
        public Vector2 Center;
        public Vector2 Push;
        public float StartTime;
    }

    private static readonly int BeamPlacesId = Shader.PropertyToID("_GroundBeamPlaces");
    private static readonly int BeamShapesId = Shader.PropertyToID("_GroundBeamShapes");
    private static readonly int BeamLightsId = Shader.PropertyToID("_GroundBeamLights");
    private static readonly int BeamCutsId = Shader.PropertyToID("_GroundBeamCuts");
    private static readonly int ShockPlacesId = Shader.PropertyToID("_ShockPlaces");
    private static readonly int ShockRadiiId = Shader.PropertyToID("_ShockRadii");
    private static readonly int GroundBodiesId = Shader.PropertyToID("_GroundBodies");
    private static readonly int GroundAreaId = Shader.PropertyToID("_GroundArea");
    private static readonly int GroundBendId = Shader.PropertyToID("_GroundBend");
    private static readonly int GroundLightId = Shader.PropertyToID("_GroundLight");
    private static readonly int GroundScrollId = Shader.PropertyToID("_GroundScroll");
    private static readonly int GroundHillsId = Shader.PropertyToID("_GroundHills");

    private static readonly int GroundShadowId = Shader.PropertyToID("_GroundShadow");
    private static readonly int GroundShadowDepthId = Shader.PropertyToID("_GroundShadowDepth");
    private static readonly int GroundRevealId = Shader.PropertyToID("_GroundReveal");

    private static ElasticGround _instance;

    private readonly Shock[] _shocks = new Shock[Capacity];
    private readonly Vector4[] _shockPlaces = new Vector4[Capacity];
    private readonly float[] _shockRadii = new float[Capacity];
    private bool _areWallsStraight;

    private readonly Vector4[] _beamPlaces = new Vector4[BeamCapacity];
    private readonly Vector4[] _beamShapes = new Vector4[BeamCapacity];
    private readonly Vector4[] _beamLights = new Vector4[BeamCapacity];
    private readonly Vector4[] _beamCuts = new Vector4[BeamCapacity];
    private bool _isBeamless;

    private readonly RenderBuffer[] _mapTargets = new RenderBuffer[2];
    private RenderTexture _bendMap;
    private RenderTexture _lightMap;
    private GroundBody[] _bodies = new GroundBody[64];
    private GraphicsBuffer _bodyBuffer;
    private Camera _camera;

    private void Awake()
    {
        _instance = this;

        // Under other names than the material: these ones are for the shaders that copy the background
        Vector4 scroll = _background.GetVector("_scroll_speed");
        Vector4 scrollBack = _background.GetVector("_scroll_speed_1");
        Shader.SetGlobalVector(GroundScrollId, new Vector4(scroll.x, scroll.y, scrollBack.x, scrollBack.y));
        Shader.SetGlobalVector(GroundHillsId, new Vector4(_background.GetFloat("_NoiseTiling"), _background.GetFloat("_intensity")));
    }

    private void OnDisable()
    {
        // The shaders keep what they got last, even once the game is stopped
        System.Array.Clear(_shockRadii, 0, Capacity);
        SendShocks();
        System.Array.Clear(_beamShapes, 0, BeamCapacity);
        SendBeams();
        Shader.SetGlobalVector(GroundAreaId, Vector4.zero);
        ShowShadow(Vector2.zero, 0f, 0f, 0f);
        RevealAll();

        ReleaseMap();
        _bodyBuffer?.Release();
        _bodyBuffer = null;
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

    /// <summary>
    /// Shows a ring of shadow under the ground. It stays until the next call.
    /// </summary>
    /// <param name="width">Distance over which it fades, on each side. 0 for no shadow.</param>
    /// <param name="depth">How dark it is, up to 1.</param>
    public static void ShowShadow(Vector2 center, float radius, float width, float depth)
    {
        Shader.SetGlobalVector(GroundShadowId, new Vector4(center.x, center.y, radius, width));
        Shader.SetGlobalFloat(GroundShadowDepthId, depth);
    }

    /// <summary>
    /// Hides the ground and the walls in the dark, except around a place. It stays until the next call.
    /// </summary>
    /// <param name="reach">How far the ground shows. Under -6, there is nothing.</param>
    public static void Reveal(Vector2 center, float reach) => Shader.SetGlobalVector(GroundRevealId, new Vector4(center.x, center.y, reach, 1f));

    /// <summary>
    /// Shows all the ground.
    /// </summary>
    public static void RevealAll() => Shader.SetGlobalVector(GroundRevealId, Vector4.zero);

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
        bool areWallsStraight = WriteShocks() == 0;
        if (!areWallsStraight || !_areWallsStraight) SendShocks();
        _areWallsStraight = areWallsStraight;

        bool isBeamless = WriteBeams() == 0;
        if (!isBeamless || !_isBeamless) SendBeams();
        _isBeamless = isBeamless;

        DrawMap(WriteBodies());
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

    private void SendBeams()
    {
        Shader.SetGlobalVectorArray(BeamPlacesId, _beamPlaces);
        Shader.SetGlobalVectorArray(BeamShapesId, _beamShapes);
        Shader.SetGlobalVectorArray(BeamLightsId, _beamLights);
        Shader.SetGlobalVectorArray(BeamCutsId, _beamCuts);
    }

    private void SendShocks()
    {
        Shader.SetGlobalVectorArray(ShockPlacesId, _shockPlaces);
        Shader.SetGlobalFloatArray(ShockRadiiId, _shockRadii);
    }

    /// <summary>
    /// Moves the ground of every body, and lists the bodies on the screen.
    /// </summary>
    private int WriteBodies()
    {
        List<GroundWeight> weights = GroundWeight.All;
        if (_bodies.Length < weights.Count) _bodies = new GroundBody[Mathf.NextPowerOfTwo(weights.Count)];

        int count = 0;
        float deltaTime = Time.deltaTime;
        foreach (GroundWeight weight in weights)
        {
            if (weight.Follow(deltaTime, out _bodies[count])) count++;
        }
        return count;
    }

    /// <summary>
    /// Draws the bodies in the map of what the camera sees.
    /// </summary>
    private void DrawMap(int count)
    {
        if (_camera == null) _camera = Camera.main;
        if (count == 0 || _camera == null)
        {
            Shader.SetGlobalVector(GroundAreaId, Vector4.zero);
            return;
        }

        FitMap();
        if (_bodyBuffer == null || _bodyBuffer.count < _bodies.Length)
        {
            _bodyBuffer?.Release();
            _bodyBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _bodies.Length, GroundBody.Size);
        }
        _bodyBuffer.SetData(_bodies, 0, 0, count);
        Shader.SetGlobalBuffer(GroundBodiesId, _bodyBuffer);

        Vector2 halfSize = new Vector2(_camera.aspect, 1f) * (_camera.orthographicSize * MapMargin);
        Vector2 corner = (Vector2)_camera.transform.position - halfSize;
        Shader.SetGlobalVector(GroundAreaId, new Vector4(corner.x, corner.y, 0.5f / halfSize.x, 0.5f / halfSize.y));

        RenderTexture active = RenderTexture.active;
        Graphics.SetRenderTarget(_mapTargets, _bendMap.depthBuffer);
        GL.Clear(false, true, Color.clear);
        _mapMaterial.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Triangles, 6, count);
        RenderTexture.active = active;
    }

    /// <summary>
    /// Gives the map the size of the screen, divided by the size of its pixels.
    /// </summary>
    private void FitMap()
    {
        int width = Mathf.CeilToInt(_camera.pixelWidth * MapMargin / _mapPixelSize);
        int height = Mathf.CeilToInt(_camera.pixelHeight * MapMargin / _mapPixelSize);
        if (_bendMap != null && _bendMap.width == width && _bendMap.height == height) return;

        ReleaseMap();
        _bendMap = CreateMap("Ground Bend", width, height);
        _lightMap = CreateMap("Ground Light", width, height);
        _mapTargets[0] = _bendMap.colorBuffer;
        _mapTargets[1] = _lightMap.colorBuffer;
        Shader.SetGlobalTexture(GroundBendId, _bendMap);
        Shader.SetGlobalTexture(GroundLightId, _lightMap);
    }

    // The offsets have a sign and the piles go far above 1: only float colors can hold them
    private static RenderTexture CreateMap(string name, int width, int height)
    {
        var map = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        map.Create();
        return map;
    }

    private void ReleaseMap()
    {
        if (_bendMap == null) return;

        // Destroying a render texture also frees its memory on the graphics card
        Destroy(_bendMap);
        Destroy(_lightMap);
        _bendMap = null;
        _lightMap = null;
    }
}
