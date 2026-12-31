using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

/// <summary>
/// Unmakes a world: each thing stretches like a thread, and the Nightmare Ball pulls it, from the farthest thing to the closest one.
/// A camera first takes a picture of each thing as it is. Then the thing leaves, its picture takes its place, and a shader stretches it.
/// All of them are one mesh that never changes, so a large factory costs one draw.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class NightmareThreads : MonoBehaviour
{
    /// <summary>
    /// A machine, a ball or the shop.
    /// </summary>
    private class Thing
    {
        public GameObject Body;
        public Vector2 Center;
        public float Half; // Of the square around it
        public float Start;
        public float Pull; // Time to swallow it
        public Picture Picture;
        public readonly List<GameObject> Held = new List<GameObject>(); // The balls that a machine holds leave with it
    }

    /// <summary>
    /// A place in the texture. The balls of one kind share the same one.
    /// </summary>
    private class Picture
    {
        public Thing Model;
        public Rect Cell; // In pixels
    }

    private const string SortingLayer = "BlackHole";
    private const int SortingOrder = 15;

    // The first thing leaves once the view shows the whole world. However many there are, they all leave in the same time:
    // slowly at first, then faster and faster, as the eye gets stronger
    private const float FirstStart = 1.8f;
    private const float StartSpread = 5f;
    private const float StartPower = 0.55f;
    private const float FirstPull = 2.1f;
    private const float LastPull = 0.95f;
    private const float MealDuration = 0.25f;

    // Pictures
    private const int TextureSize = 4096;
    private const float MaxPixelsPerUnit = 64f;
    private const float MaxFill = 0.6f;
    private const int Gap = 6; // Pixels between two pictures
    private const int PictureLayer = 31; // Nothing of the game uses it
    private const float MaxPart = 24f; // A larger part is a light on the ground, not the thing
    private const float Margin = 0.1f;
    private const float CameraDepth = 100f;

    // Points of the mesh of one thing, along the thread and across it
    private const int MachineLength = 48;
    private const int MachineWidth = 8;
    private const int BallLength = 24;
    private const int BallWidth = 4;

    private static readonly int ClockId = Shader.PropertyToID("_Clock");
    private static readonly int EyeId = Shader.PropertyToID("_Eye");
    private static readonly int TextureId = Shader.PropertyToID("_MainTex");

    private readonly List<Thing> _things = new List<Thing>();
    private readonly List<Picture> _pictures = new List<Picture>();
    private MeshRenderer _renderer;
    private MaterialPropertyBlock _properties;
    private RenderTexture _texture;
    private Camera _camera;
    private Mesh _mesh;
    private int _taken;

    /// <summary>
    /// Time at which the last thing is gone.
    /// </summary>
    public float Duration { get; private set; }

    /// <summary>
    /// True once every picture is taken. The first thing cannot leave before.
    /// </summary>
    public bool IsReady => _taken >= _pictures.Count;

    /// <summary>
    /// Last moment at which nothing moves yet.
    /// </summary>
    public static float WaitTime => FirstStart - 0.01f;

    /// <summary>
    /// How far the end of the world is, from 0 when the first thing leaves to 1 when the last one is gone.
    /// </summary>
    public float GetProgress(float time) => Mathf.InverseLerp(FirstStart, Duration, time);

    /// <summary>
    /// Finds all that is in the world. Then Prepare() takes the pictures.
    /// </summary>
    public static NightmareThreads Create(Material material, Vector2 eye)
    {
        NightmareThreads threads = new GameObject("Threads").AddComponent<NightmareThreads>();
        threads._renderer = threads.GetComponent<MeshRenderer>();
        threads._renderer.sharedMaterial = material;
        threads._renderer.sortingLayerName = SortingLayer;
        threads._renderer.sortingOrder = SortingOrder;
        threads._properties = new MaterialPropertyBlock();
        threads.FindThings();
        threads.Order(eye);
        threads.PlacePictures();
        threads.BuildMesh(eye);

        threads._properties.SetVector(EyeId, eye);
        if (threads._texture != null) threads._properties.SetTexture(TextureId, threads._texture);
        return threads;
    }

    private void OnDestroy()
    {
        Destroy(_mesh);
        if (_texture == null) return;

        if (_camera != null) _camera.targetTexture = null;
        _texture.Release();
        Destroy(_texture);
    }

    #region World
    private void FindThings()
    {
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None)) Add(machine.gameObject);
        foreach (Shop shop in FindObjectsByType<Shop>(FindObjectsSortMode.None)) Add(shop.transform.root.gameObject);
        int machineCount = _things.Count;

        var models = new Dictionary<(BallDataSO, int), Picture>();
        foreach (BallEntity ball in FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            if (ball.IsUnmovable) continue;

            Thing holder = ball.IsProcessing ? FindHolder(ball.transform.position, machineCount) : null;
            if (holder != null)
            {
                holder.Held.Add(ball.gameObject);
                continue;
            }

            Thing thing = Add(ball.gameObject);
            if (thing == null) continue;

            // The balls of one kind and one size look the same
            var kind = (ball.Data, Mathf.RoundToInt(thing.Half * 20f));
            if (models.TryGetValue(kind, out Picture picture))
            {
                _pictures.Remove(thing.Picture);
                thing.Picture = picture;
            }
            else models.Add(kind, thing.Picture);
        }
    }

    private Thing Add(GameObject body)
    {
        Bounds bounds = default;
        bool isEmpty = true;
        foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled || part is ParticleSystemRenderer || part.bounds.size.x > MaxPart) continue;

            if (isEmpty) bounds = part.bounds;
            else bounds.Encapsulate(part.bounds);
            isEmpty = false;
        }
        if (isEmpty) return null;

        Thing thing = new Thing { Body = body, Center = bounds.center, Half = Mathf.Max(bounds.extents.x, bounds.extents.y) + Margin };
        thing.Picture = new Picture { Model = thing };
        _things.Add(thing);
        _pictures.Add(thing.Picture);
        return thing;
    }

    /// <summary>
    /// Finds the machine a held ball is in.
    /// </summary>
    private Thing FindHolder(Vector2 place, int machineCount)
    {
        Thing holder = null;
        for (int i = 0; i < machineCount; i++)
        {
            Vector2 offset = _things[i].Center - place;
            if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) > _things[i].Half) continue;
            if (holder == null || _things[i].Half < holder.Half) holder = _things[i];
        }
        return holder;
    }

    private void Order(Vector2 eye)
    {
        _things.Sort((a, b) => (b.Center - eye).sqrMagnitude.CompareTo((a.Center - eye).sqrMagnitude));
        Duration = FirstStart;
        for (int i = 0; i < _things.Count; i++)
        {
            float part = i / Mathf.Max(1f, _things.Count - 1f);
            Thing thing = _things[i];
            thing.Start = FirstStart + StartSpread * Mathf.Pow(part, StartPower);
            thing.Pull = Mathf.Lerp(FirstPull, LastPull, part);
            Duration = Mathf.Max(Duration, thing.Start + thing.Pull);
        }
    }
    #endregion

    #region Pictures
    /// <summary>
    /// Gives each picture its place in the texture, with the same scale for all.
    /// </summary>
    private void PlacePictures()
    {
        if (_pictures.Count == 0) return;

        _pictures.Sort((a, b) => b.Model.Half.CompareTo(a.Model.Half));
        float area = 0f;
        foreach (Picture picture in _pictures) area += 4f * picture.Model.Half * picture.Model.Half;
        float scale = Mathf.Min(MaxPixelsPerUnit, TextureSize * Mathf.Sqrt(MaxFill / area));
        while (!TryPlace(scale)) scale *= 0.85f;

        _texture = new RenderTexture(TextureSize, TextureSize, 0, RenderTextureFormat.ARGB32)
        {
            name = "Nightmare Things",
            useMipMap = true,
            autoGenerateMips = false,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8 // A thread is squeezed in one direction only
        };
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = _texture;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = active;

        // It adds each picture next to the others
        _camera = new GameObject("Picture Camera").AddComponent<Camera>();
        _camera.transform.SetParent(transform, false);
        _camera.enabled = false;
        _camera.orthographic = true;
        _camera.clearFlags = CameraClearFlags.Nothing;
        _camera.cullingMask = 1 << PictureLayer;
        _camera.allowHDR = false;
        _camera.allowMSAA = false;
        _camera.nearClipPlane = 0.1f;
        _camera.farClipPlane = CameraDepth * 2f;
        _camera.targetTexture = _texture;
    }

    /// <summary>
    /// Fills the texture line by line, from the largest picture to the smallest one.
    /// </summary>
    private bool TryPlace(float pixelsPerUnit)
    {
        int x = Gap;
        int y = Gap;
        int height = 0;
        foreach (Picture picture in _pictures)
        {
            int side = Mathf.CeilToInt(picture.Model.Half * 2f * pixelsPerUnit);
            if (x + side + Gap > TextureSize)
            {
                x = Gap;
                y += height + Gap;
                height = 0;
            }
            if (x + side + Gap > TextureSize || y + side + Gap > TextureSize) return false;

            picture.Cell = new Rect(x, y, side, side);
            x += side + Gap;
            height = Mathf.Max(height, side);
        }
        return true;
    }

    /// <summary>
    /// Takes pictures until the time is spent. The time of the game is stopped, so the things do not change meanwhile.
    /// </summary>
    /// <param name="maxSeconds">Real time it can take in this frame.</param>
    public void Prepare(float maxSeconds)
    {
        if (IsReady) return;

        Stopwatch watch = Stopwatch.StartNew();
        while (!IsReady && watch.Elapsed.TotalSeconds < maxSeconds) TakePicture(_pictures[_taken++]);
        if (IsReady) _texture.GenerateMips();
    }

    private void TakePicture(Picture picture)
    {
        Thing model = picture.Model;
        if (model.Body == null) return;

        // Alone on its layer, so that nothing else is in the picture
        var layers = new List<(GameObject part, int layer)>();
        Isolate(model.Body, layers);
        foreach (GameObject ball in model.Held) Isolate(ball, layers);

        _camera.transform.position = new Vector3(model.Center.x, model.Center.y, -CameraDepth);
        _camera.orthographicSize = model.Half;
        _camera.rect = new Rect(picture.Cell.position / TextureSize, picture.Cell.size / TextureSize);
        _camera.aspect = 1f;
        _camera.Render();

        foreach (var (part, layer) in layers) part.layer = layer;
    }

    private static void Isolate(GameObject body, List<(GameObject, int)> layers)
    {
        if (body == null) return;

        foreach (Transform part in body.GetComponentsInChildren<Transform>())
        {
            layers.Add((part.gameObject, part.gameObject.layer));
            part.gameObject.layer = PictureLayer;
        }
    }
    #endregion

    /// <summary>
    /// Puts a grid on each thing, turned to the eye. The shader moves its points.
    /// </summary>
    private void BuildMesh(Vector2 eye)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector4> frames = new List<Vector4>();
        List<Vector4> pulls = new List<Vector4>();
        List<int> triangles = new List<int>();
        foreach (Thing thing in _things)
        {
            bool isBall = thing.Body.TryGetComponent(out BallEntity _);
            int length = isBall ? BallLength : MachineLength;
            int width = isBall ? BallWidth : MachineWidth;
            Vector2 away = thing.Center - eye;
            away = away.sqrMagnitude < 0.01f ? Vector2.right : away.normalized;
            Vector2 side = new Vector2(-away.y, away.x);

            // Turned, it must be larger to cover the whole square
            float half = thing.Half * (Mathf.Abs(away.x) + Mathf.Abs(away.y));
            Rect cell = thing.Picture.Cell;
            int first = vertices.Count;
            for (int i = 0; i <= length; i++)
            {
                for (int j = 0; j <= width; j++)
                {
                    float far = i / (float)length;
                    Vector2 offset = away * ((far * 2f - 1f) * half) + side * ((j / (float)width * 2f - 1f) * half);
                    Vector2 frame = offset / (2f * thing.Half) + Vector2.one * 0.5f;
                    vertices.Add(thing.Center + offset);
                    frames.Add(new Vector4((cell.x + frame.x * cell.width) / TextureSize, (cell.y + frame.y * cell.height) / TextureSize, frame.x, frame.y));
                    pulls.Add(new Vector4(thing.Start, far, Mathf.Atan2(away.y, away.x), thing.Pull));
                    if (i == length || j == width) continue;

                    int corner = first + i * (width + 1) + j;
                    triangles.Add(corner);
                    triangles.Add(corner + 1);
                    triangles.Add(corner + width + 1);
                    triangles.Add(corner + width + 1);
                    triangles.Add(corner + 1);
                    triangles.Add(corner + width + 2);
                }
            }
        }

        _mesh = new Mesh { name = "Threads", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        _mesh.SetVertices(vertices);
        _mesh.SetUVs(0, frames);
        _mesh.SetUVs(1, pulls);
        _mesh.SetTriangles(triangles, 0);
        _mesh.bounds = new Bounds(eye, Vector3.one * 10000f);
        GetComponent<MeshFilter>().sharedMesh = _mesh;
    }

    /// <summary>
    /// Draws the threads.
    /// </summary>
    /// <param name="time">Time since the end began.</param>
    /// <param name="hunger">How hard the eye just swallowed something, from 0 to 1.</param>
    /// <returns>The part of the world that is gone.</returns>
    public float Show(float time, out float hunger)
    {
        hunger = 0f;
        int gone = 0;
        foreach (Thing thing in _things)
        {
            float age = time - thing.Start;
            if (age < 0f) break; // They leave in this order

            // Its picture takes its place
            if (thing.Body != null && thing.Body.activeSelf) Hide(thing);

            float swallowed = age - thing.Pull;
            if (swallowed >= 0f) gone++;
            if (swallowed >= 0f) hunger = Mathf.Max(hunger, 1f - swallowed / MealDuration);
        }

        _properties.SetFloat(ClockId, time);
        _renderer.SetPropertyBlock(_properties);
        return _things.Count == 0 ? 1f : gone / (float)_things.Count;
    }

    private static void Hide(Thing thing)
    {
        foreach (GameObject ball in thing.Held)
        {
            if (ball != null) ball.SetActive(false);
        }
        thing.Body.SetActive(false);
    }
}
