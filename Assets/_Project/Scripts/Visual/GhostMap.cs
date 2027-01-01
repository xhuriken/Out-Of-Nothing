using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws the trips of the ghosts in a small picture of the view that the ground reads (ElasticGround.hlsl): it costs the same for one trip and for a hundred.
/// GhostMap.shader draws it: one square for each part of a way, for each knot and for each ball.
/// </summary>
[DefaultExecutionOrder(110)] // The camera is at its final place of the frame
public class GhostMap : MonoBehaviour
{
    private struct Part
    {
        public Vector4 Place; // xy: start, zw: end
        public Vector4 Shape; // x: seconds since the ball was at the start, y: at the end, z: strength, w: its kind
        public Vector4 Color; // a: how much the past of the way shows
    }

    private const int PartSize = 3 * 4 * sizeof(float);
    private const float WayKind = 0f;
    private const float KnotKind = 1f;
    private const float BallKind = 2f;

    private const string MaterialName = "GhostMap";

    // Pixels of the screen for one pixel of the map. CameraShake moves the picture after it is drawn
    private const int PixelSize = 3;
    private const float Margin = 1.1f;
    private const float Reach = 1.5f;

    // From far, the ways and the balls get larger: they never get thinner than the pixels of the map
    private const float SharpPixel = 0.12f;
    private const float KnotlessScale = 2.5f;

    private static readonly int OnId = Shader.PropertyToID("_GhostOn");
    private static readonly int AreaId = Shader.PropertyToID("_GhostArea");
    private static readonly int ScaleId = Shader.PropertyToID("_GhostScale");
    private static readonly int MapId = Shader.PropertyToID("_GhostMap");
    private static readonly int TintsId = Shader.PropertyToID("_GhostTints");
    private static readonly int PartsId = Shader.PropertyToID("_GhostParts");

    private readonly List<Part> _parts = new List<Part>();
    private readonly RenderBuffer[] _targets = new RenderBuffer[2];
    private RenderTexture _map;
    private RenderTexture _tints;
    private GraphicsBuffer _buffer;
    private Material _material;
    private Camera _camera;
    private float _scale = 1f;

    /// <summary>
    /// Forgets every part. Without a new one, the ground is as usual.
    /// </summary>
    public void Clear()
    {
        _parts.Clear();
        Shader.SetGlobalFloat(OnId, 0f);
    }

    public void AddWay(Vector2 start, Vector2 end, float sinceStart, float sinceEnd, float strength, float memory)
    {
        if (!CameraController.IsInView((start + end) * 0.5f, Vector2.Distance(start, end) * 0.5f + Reach)) return;
        _parts.Add(new Part { Place = new Vector4(start.x, start.y, end.x, end.y), Shape = new Vector4(sinceStart, sinceEnd, strength, WayKind), Color = new Vector4(0f, 0f, 0f, memory) });
    }

    public void AddKnot(Vector2 place, float since, float strength)
    {
        if (_scale > KnotlessScale || !CameraController.IsInView(place, Reach)) return;
        _parts.Add(new Part { Place = new Vector4(place.x, place.y, place.x, place.y), Shape = new Vector4(since, since, strength, KnotKind) });
    }

    public void AddBall(Vector2 place, float strength, Color color)
    {
        if (!CameraController.IsInView(place, Reach * _scale)) return;
        Color light = color.linear;
        _parts.Add(new Part { Place = new Vector4(place.x, place.y, place.x, place.y), Shape = new Vector4(0f, 0f, strength, BallKind), Color = new Vector4(light.r, light.g, light.b, 0f) });
    }

    private void OnDisable()
    {
        Clear();
        Release();
        _buffer?.Release();
        _buffer = null;
    }

    private void LateUpdate()
    {
        if (_camera == null) _camera = Camera.main;
        if (_parts.Count == 0 || _camera == null) return;

        Fit();
        if (_buffer == null || _buffer.count < _parts.Count)
        {
            _buffer?.Release();
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.NextPowerOfTwo(Mathf.Max(64, _parts.Count)), PartSize);
        }
        _buffer.SetData(_parts);

        Vector2 halfSize = new Vector2(_camera.aspect, 1f) * (_camera.orthographicSize * Margin);
        Vector2 corner = (Vector2)_camera.transform.position - halfSize;
        _scale = Mathf.Max(1f, 2f * halfSize.y / _map.height / SharpPixel);
        Shader.SetGlobalVector(AreaId, new Vector4(corner.x, corner.y, 0.5f / halfSize.x, 0.5f / halfSize.y));
        Shader.SetGlobalFloat(ScaleId, _scale);
        Shader.SetGlobalFloat(OnId, 1f);
        Shader.SetGlobalBuffer(PartsId, _buffer);

        if (_material == null) _material = Resources.Load<Material>(MaterialName);
        RenderTexture active = RenderTexture.active;
        Graphics.SetRenderTarget(_targets, _map.depthBuffer);
        GL.Clear(false, true, Color.clear);
        _material.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Triangles, 6, _parts.Count);
        RenderTexture.active = active;
    }

    private void Fit()
    {
        int width = Mathf.CeilToInt(_camera.pixelWidth * Margin / PixelSize);
        int height = Mathf.CeilToInt(_camera.pixelHeight * Margin / PixelSize);
        if (_map != null && _map.width == width && _map.height == height) return;

        Release();
        _map = Create("Ghost Ways", width, height);
        _tints = Create("Ghost Tints", width, height);
        _targets[0] = _map.colorBuffer;
        _targets[1] = _tints.colorBuffer;
        Shader.SetGlobalTexture(MapId, _map);
        Shader.SetGlobalTexture(TintsId, _tints);
    }

    private static RenderTexture Create(string name, int width, int height)
    {
        var map = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        map.Create();
        return map;
    }

    private void Release()
    {
        if (_map == null) return;

        Destroy(_map);
        Destroy(_tints);
        _map = null;
        _tints = null;
    }
}
