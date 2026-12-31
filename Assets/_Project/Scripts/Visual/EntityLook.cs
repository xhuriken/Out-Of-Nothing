using System;
using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The look of a ball or of a machine at rest, without its logic: a copy of its real prefab where only what draws is left.
/// The menus, the slots of the shop and the craft previews all use it, so the prefab is the only place that holds a look.
/// </summary>
public class EntityLook : MonoBehaviour
{
    /// <summary>
    /// A sprite with the shader of the black hole. This shader measures in world units, so it must know the scale of the look.
    /// </summary>
    [Serializable]
    private struct Glow
    {
        public SpriteRenderer Renderer;
        public float Radius;
        public float Fade;
    }

    /// <summary>
    /// How it comes into the game.
    /// </summary>
    private enum Birth { Machine, Ball, Hole, Shop }

    // Parts that go farther, like the field of a pinball, would make the rest of an icon too small
    private const float IconReach = 3f;

    // The ground shows up to this many times the size of the body. Farther, it would cover the neighbours
    private const float GroundReach = 1.7f;

    // Light of the brightest part of a ghost. The shaders that draw a whole body have the same
    private const float GhostLight = 0.62f;
    private const float GhostContrast = 1.4f;

    // A machine strikes as a line, then opens. Both numbers are parts of the whole
    private const float StrikePart = 0.35f;
    private const float StrikeWidth = 0.05f;

    // The black hole cracks the ground, then grows from a point. Its inside shows later. Same shapes as BlackHoleBirth
    private const float CrackPart = 0.25f;
    private const float PointSize = 0.16f;
    private const float InsideStart = 0.35f;

    // Under everything that is drawn in a scene
    private const int GroundOrder = -100;

    private static readonly int RadiusId = Shader.PropertyToID("_BlackHoleRadius");
    private static readonly int FadeId = Shader.PropertyToID("_Fade");
    private static readonly int TilingId = Shader.PropertyToID("_NoiseTiling");
    private static readonly int GhostId = Shader.PropertyToID("_Ghost");
    private static readonly int GroundShapeId = Shader.PropertyToID("_HaloShape");
    private static readonly int GroundLightId = Shader.PropertyToID("_HaloLight");
    private static readonly int GaugeId = Shader.PropertyToID("_Lit");

    private static readonly Dictionary<GameObject, EntityLook> _templates = new Dictionary<GameObject, EntityLook>();
    private static Transform _workshop;
    private static MaterialPropertyBlock _block;

    // Filled once in the template. Its copies receive them
    [SerializeField, HideInInspector] private SortingGroup _body;
    [SerializeField, HideInInspector] private Renderer _ground;
    [SerializeField, HideInInspector] private Bounds _bounds;
    [SerializeField, HideInInspector] private float _reach;
    [SerializeField, HideInInspector] private ShapeRenderer[] _shapes;
    [SerializeField, HideInInspector] private List<MeshRenderer> _screens = new List<MeshRenderer>(); // Squares with a shader that draws the whole body
    [SerializeField, HideInInspector] private BeatGauge[] _gauges;
    [SerializeField, HideInInspector] private TMP_Text[] _texts;
    [SerializeField, HideInInspector] private Color _accent;
    [SerializeField, HideInInspector] private Birth _birth;
    [SerializeField, HideInInspector] private Disc _rim; // Ring of a ball, of the black hole or of the shop
    [SerializeField, HideInInspector] private Transform _hollow; // Black disc of the last two
    [SerializeField, HideInInspector] private List<GameObject> _farParts = new List<GameObject>();
    [SerializeField, HideInInspector] private List<Glow> _glows = new List<Glow>();

    private EntityLook _template;
    private float _shownScale;
    private float _inside = 1f;

    /// <summary>
    /// Gets the most vivid color of its shapes: what the menus put around the look takes it.
    /// </summary>
    public Color Accent => _accent;

    /// <summary>
    /// Gets how far it goes from its center at its real size, with all its parts.
    /// </summary>
    public float Reach => _reach;

    /// <summary>
    /// Gets the width and the height of its body at its real size.
    /// </summary>
    public Vector2 Size => _bounds.size;

    /// <summary>
    /// Gets if its body is a circle, like the one of a ball.
    /// </summary>
    public bool IsRound => _birth != Birth.Machine;

    /// <summary>
    /// Creates the look of a prefab, at its real size.
    /// </summary>
    /// <param name="prefab">The real prefab of a ball or of a machine.</param>
    /// <param name="parent">Can be null.</param>
    public static EntityLook Create(GameObject prefab, Transform parent)
    {
        // The templates leave with their scene
        if (!_templates.TryGetValue(prefab, out EntityLook template) || template == null)
        {
            template = BuildTemplate(prefab);
            _templates[prefab] = template;
        }

        EntityLook look = Instantiate(template, parent, false);
        look.name = template.name;
        look._template = template;
        return look;
    }

    /// <summary>
    /// Makes an icon of the look: centered on its parent, and as big as asked whatever its real size is.
    /// </summary>
    /// <param name="size">Its biggest side, in the units of the parent.</param>
    public void Fit(float size, int sortingLayerID, int order)
    {
        foreach (GameObject part in _farParts) part.SetActive(false);
        _body.transform.localPosition = -_bounds.center;
        transform.localScale = Vector3.one * (size / Mathf.Max(_bounds.size.x, _bounds.size.y));
        Sort(sortingLayerID, order);
    }

    /// <summary>
    /// Gives one place to the whole look among the other things. Its ground goes just behind.
    /// </summary>
    public void Sort(int sortingLayerID, int order)
    {
        _body.sortingLayerID = sortingLayerID;
        _body.sortingOrder = order;
        if (_ground == null) return;

        _ground.sortingLayerID = sortingLayerID;
        _ground.sortingOrder = order - 1;
    }

    /// <summary>
    /// Sorts its parts one by one among the ones of the other looks of the group it is in, like in the game: a ball goes under the hand of the Clicker, and over its back.
    /// </summary>
    /// <param name="sortingLayerID">The one of the group, for the texts: a group does not sort them.</param>
    public void Blend(int sortingLayerID, int order)
    {
        _body.sortingLayerID = sortingLayerID;
        _body.sortingOrder = order;
        _body.enabled = false;
        if (_ground != null) _ground.sortingOrder = GroundOrder;
    }

    /// <summary>
    /// Finds a part of the prefab, to move it or to change it.
    /// </summary>
    /// <param name="path">Its path under the root of the prefab.</param>
    public T GetPart<T>(string path) where T : Component => _body.transform.Find(path).GetComponent<T>();

    /// <summary>
    /// Fills the gauges. They are full at rest.
    /// </summary>
    /// <param name="charge">From 0 to 1.</param>
    /// <param name="shift">See BeatGauge.Shift.</param>
    public void ShowCharge(float charge, float shift = 0f)
    {
        _block ??= new MaterialPropertyBlock();
        foreach (BeatGauge gauge in _gauges)
        {
            if (!gauge.TryGetComponent(out MeshRenderer ring)) continue;

            // A new color draws the gauge again, full
            gauge.Shift = shift;
            gauge.Color = gauge.Color;
            ring.GetPropertyBlock(_block);
            _block.SetVector(GaugeId, new Vector4(0f, charge * gauge.Bars, gauge.Bars));
            ring.SetPropertyBlock(_block);
        }
    }

    /// <summary>
    /// Changes what the shader of the whole body draws, for the machines that have one.
    /// </summary>
    public void Draw(Action<MaterialPropertyBlock> change)
    {
        _block ??= new MaterialPropertyBlock();
        foreach (MeshRenderer screen in _screens)
        {
            screen.GetPropertyBlock(_block);
            change(_block);
            screen.SetPropertyBlock(_block);
        }
    }

    /// <summary>
    /// Changes every color of the shapes, of the gauges and of the texts. It always starts from the colors of the prefab.
    /// </summary>
    public void Paint(Func<Color, Color> change)
    {
        for (int i = 0; i < _shapes.Length; i++)
        {
            ShapeRenderer source = _template._shapes[i];
            _shapes[i].Color = change(source.Color);

            // The balls have a gradient from the inside to the outside
            if (_shapes[i] is Disc { ColorMode: Disc.DiscColorMode.Radial } ball) ball.ColorOuter = change(((Disc)source).ColorOuter);
        }

        for (int i = 0; i < _gauges.Length; i++) _gauges[i].Color = change(_template._gauges[i].Color);
        for (int i = 0; i < _texts.Length; i++) _texts[i].color = change(_template._texts[i].color);
    }

    /// <summary>
    /// Turns the look into the preview of a craft: the same body without its colors. It stays opaque, so nothing shows through its parts.
    /// </summary>
    public void TurnIntoGhost()
    {
        Paint(color =>
        {
            float light = GhostLight * Mathf.Clamp01(GhostContrast * color.maxColorComponent);
            return new Color(light, light, light, color.a);
        });

        // These shaders have their own ghost
        Draw(block => block.SetFloat(GhostId, 1f));
    }

    /// <summary>
    /// Plays its birth, the one of the game but as fast as asked: a ball opens like a cell, the black hole comes out of a crack, the shop springs out.
    /// A machine strikes as a line, then opens.
    /// </summary>
    public Tween Appear(float duration, float delay = 0f)
    {
        DOTween.Kill(this);
        ShowBirth(0f);
        return DOVirtual.Float(0f, 1f, duration, ShowBirth).SetEase(Ease.Linear).SetDelay(delay).SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    /// <summary>
    /// Shows one moment of its birth.
    /// </summary>
    /// <param name="progress">0 for nothing, 1 for the look at rest.</param>
    public void ShowBirth(float progress)
    {
        switch (_birth)
        {
            case Birth.Ball:
                Disc ring = _template._rim;
                _body.transform.localScale = Vector3.one * Smooth(progress);
                BallEntity.ShowBirth(_rim, ring.Radius, ring.Thickness, progress);
                break;

            case Birth.Hole:
                float growth = Smooth(Mathf.InverseLerp(CrackPart, 1f, progress));
                float opening = progress == 0f ? 0f : Mathf.Lerp(PointSize, 1f, growth);
                Open(opening, opening * Smooth(Mathf.InverseLerp(InsideStart, 1f, growth)), growth);
                _hollow.localScale = new Vector3(opening * Smooth(progress / CrackPart), opening, 1f);
                break;

            case Birth.Shop:
                float size = DOVirtual.EasedValue(0f, 1f, progress, Ease.OutElastic);
                Open(size, size, size);
                break;

            default:
                float strike = DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01(progress / StrikePart), Ease.OutCubic);
                float height = DOVirtual.EasedValue(StrikeWidth, 1f, Mathf.InverseLerp(StrikePart, 1f, progress), Ease.OutCubic);
                _body.transform.localScale = new Vector3(strike, height, 1f);
                break;
        }
    }

    /// <summary>
    /// Opens the black hole or the shop.
    /// </summary>
    /// <param name="hollow">Size of the black disc. 1 is its real size, like for the others.</param>
    /// <param name="inside">Size of what shows in it.</param>
    /// <param name="ground">How much the ground feels it.</param>
    private void Open(float hollow, float inside, float ground)
    {
        Disc rim = _template._rim;
        _hollow.localScale = Vector3.one * hollow;
        _rim.Radius = rim.Radius * inside;
        _rim.Thickness = rim.Thickness * inside;
        _inside = inside;
        _shownScale = 0f; // The glow changes too

        // Its light and its shade come with its pull
        Vector4 shape = _ground.sharedMaterial.GetVector(GroundShapeId);
        Vector4 light = _ground.sharedMaterial.GetVector(GroundLightId);
        shape.y *= ground;
        shape.w *= ground;
        light.w *= ground;
        _block ??= new MaterialPropertyBlock();
        _block.Clear();
        _block.SetVector(GroundShapeId, shape);
        _block.SetVector(GroundLightId, light);
        _ground.SetPropertyBlock(_block);
    }

    private static float Smooth(float part) => Mathf.SmoothStep(0f, 1f, part);

    private void Start()
    {
        // A group does not sort the canvases inside it. A nested canvas only accepts its own order once it is active
        foreach (Canvas canvas in GetComponentsInChildren<Canvas>())
        {
            canvas.overrideSorting = true;
            canvas.sortingLayerID = _body.sortingLayerID;
            canvas.sortingOrder = _body.sortingOrder + 1;
        }
    }

    /// <summary>
    /// The menus follow the zoom of the camera, and grow under the mouse. A look without glow nor text has nothing to do: it is disabled.
    /// </summary>
    private void LateUpdate()
    {
        float scale = transform.lossyScale.x;
        if (scale == _shownScale) return;

        _shownScale = scale;
        _block ??= new MaterialPropertyBlock();
        foreach (Glow glow in _glows)
        {
            glow.Renderer.GetPropertyBlock(_block);
            _block.SetFloat(RadiusId, glow.Radius * scale * _inside);
            _block.SetFloat(FadeId, glow.Fade * scale);
            glow.Renderer.SetPropertyBlock(_block);
        }
    }

    #region Template

    private static EntityLook BuildTemplate(GameObject prefab)
    {
        // Nothing wakes up under an inactive parent
        if (_workshop == null)
        {
            _workshop = new GameObject("Entity Looks").transform;
            _workshop.gameObject.SetActive(false);
        }

        EntityLook look = new GameObject(prefab.name + " Look").AddComponent<EntityLook>();
        look.transform.SetParent(_workshop, false);
        GameObject body = Instantiate(prefab, look.transform, false);
        body.transform.localPosition = Vector3.zero;
        look.Build(body);
        return look;
    }

    private void Build(GameObject body)
    {
        // These two size their parts from their radius
        if (body.TryGetComponent(out BlackHoleVisuals hole))
        {
            hole.UpdateVisuals(body.GetComponent<BlackHole>().StartRadius);
            SetBirth(Birth.Hole, hole.GetComponent<Disc>(), hole.BackgroundDisc);
        }
        Shop shop = body.GetComponentInChildren<Shop>(true);
        if (shop != null)
        {
            shop.UpdateVisualsAndCollider();
            SetBirth(Birth.Shop, shop.GetComponent<Disc>(), shop.BackgroundDisc);
        }
        if (body.TryGetComponent(out BallEntity ball)) SetBirth(Birth.Ball, ball.Renderer, null);

        // What is switched off in the prefab does not show at rest, nor what throws particles
        foreach (Transform part in body.GetComponentsInChildren<Transform>(true))
        {
            if (part != null && (!part.gameObject.activeSelf || part.TryGetComponent(out ParticleSystem _))) DestroyImmediate(part.gameObject);
        }

        _shapes = body.GetComponentsInChildren<ShapeRenderer>(true);
        _gauges = body.GetComponentsInChildren<BeatGauge>(true);
        foreach (BeatGauge gauge in _gauges) gauge.LeaveMachine();
        _texts = body.GetComponentsInChildren<TMP_Text>(true);
        foreach (MeshRenderer screen in body.GetComponentsInChildren<MeshRenderer>())
        {
            if (screen.enabled && !screen.TryGetComponent(out ShapeRenderer _) && !screen.TryGetComponent(out TMP_Text _) && screen.GetComponentInParent<BeatGauge>(true) == null) _screens.Add(screen);
        }
        Measure();
        _accent = GetAccent();
        foreach (SpriteRenderer sprite in body.GetComponentsInChildren<SpriteRenderer>(true)) AddGlow(sprite);
        GroundWeight weight = body.GetComponentInChildren<GroundWeight>(true);
        if (weight != null) AddGround(weight);

        RemoveLogic(body);
        _body = body.AddComponent<SortingGroup>();
        enabled = _glows.Count > 0 || _texts.Length > 0;
    }

    private void SetBirth(Birth birth, Disc rim, Disc hollow)
    {
        _birth = birth;
        _rim = rim;
        if (hollow != null) _hollow = hollow.transform;
    }

    private void Measure()
    {
        bool isEmpty = true;
        foreach (ShapeRenderer shape in _shapes)
        {
            Bounds bounds = shape.GetWorldBounds();
            float reach = Mathf.Max(-bounds.min.x, -bounds.min.y, bounds.max.x, bounds.max.y);
            _reach = Mathf.Max(_reach, reach);
            if (reach > IconReach)
            {
                _farParts.Add(shape.gameObject);
                continue;
            }

            if (isEmpty) _bounds = bounds;
            else _bounds.Encapsulate(bounds);
            isEmpty = false;
        }

        // Without any shape, a shader draws it all
        foreach (MeshRenderer screen in _screens)
        {
            if (_shapes.Length > 0) break;

            if (isEmpty) _bounds = screen.bounds;
            else _bounds.Encapsulate(screen.bounds);
            isEmpty = false;
            _reach = Mathf.Max(_bounds.extents.x, _bounds.extents.y);
        }

        // Some parts have a depth, which does not count
        _bounds = new Bounds((Vector2)_bounds.center, (Vector2)_bounds.size);
    }

    private Color GetAccent()
    {
        Color accent = Color.white;
        float strength = 0.2f; // Under it, the look is grey
        foreach (ShapeRenderer shape in _shapes)
        {
            Color.RGBToHSV(shape.Color, out float hue, out float saturation, out float value);
            float vividness = saturation * Mathf.Min(value, 1f) * shape.Color.a;
            if (vividness <= strength) continue;

            strength = vividness;
            accent = Color.HSVToRGB(hue, saturation, 1f);
        }
        return accent;
    }

    /// <summary>
    /// Cuts the sprite of a glow to what it lights: the one of the black hole is a thousand times wider, and would cost the whole screen.
    /// </summary>
    private void AddGlow(SpriteRenderer sprite)
    {
        if (!sprite.sharedMaterial.HasProperty(RadiusId)) return;

        _block ??= new MaterialPropertyBlock();
        sprite.GetPropertyBlock(_block);
        Material material = new Material(sprite.sharedMaterial);
        float radius = _block.HasFloat(RadiusId) ? _block.GetFloat(RadiusId) : material.GetFloat(RadiusId);
        _glows.Add(new Glow { Renderer = sprite, Radius = radius, Fade = material.GetFloat(FadeId) });

        // The noise is stretched over the sprite: it keeps its size
        float cut = 2f * radius / (sprite.sprite.bounds.size.x * sprite.transform.lossyScale.x);
        sprite.transform.localScale *= cut;
        material.SetFloat(TilingId, material.GetFloat(TilingId) * cut);
        sprite.sharedMaterial = material;
    }

    /// <summary>
    /// The real ground is not in the menus: the look brings its own piece, bent and lit by the body.
    /// </summary>
    private void AddGround(GroundWeight weight)
    {
        float size = Mathf.Min(weight.Radius, GroundReach * _bounds.extents.x);
        Color light = weight.Light.linear;
        Material material = new Material(Resources.Load<Material>("GroundHalo"));
        material.SetFloat("_HaloSize", size);
        material.SetVector("_HaloShape", new Vector4(weight.Radius, weight.Pull, weight.LightFade, weight.Shade));
        material.SetVector("_HaloLight", new Vector4(light.r, light.g, light.b, weight.LightStrength));

        GameObject ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer));
        ground.transform.SetParent(transform, false);
        ground.transform.localScale = new Vector3(2f * size, 2f * size, 1f);
        ground.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        _ground = ground.GetComponent<MeshRenderer>();
        _ground.sharedMaterial = material;
    }

    /// <summary>
    /// Keeps only the components that draw. Unity refuses to remove a component that another one requires, so this one goes first.
    /// </summary>
    private static void RemoveLogic(GameObject body)
    {
        List<Component> logic = new List<Component>(body.GetComponentsInChildren<Component>(true));
        logic.RemoveAll(IsVisual);
        while (logic.Count > 0)
        {
            int removed = logic.RemoveAll(component =>
            {
                if (IsRequired(component)) return false;

                DestroyImmediate(component);
                return true;
            });
            if (removed > 0) continue;

            Debug.LogError($"[EntityLook] {body.name}: these components require each other: {string.Join(", ", logic)}");
            return;
        }
    }

    private static bool IsVisual(Component component)
    {
        return component is Transform or MeshFilter or MeshRenderer or SpriteRenderer or ShapeRenderer or RainbowColorCycle or BeatGauge
            or Canvas or CanvasRenderer or TMP_Text;
    }

    private static bool IsRequired(Component component)
    {
        foreach (Component other in component.GetComponents<Component>())
        {
            foreach (RequireComponent rule in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
            {
                if (IsType(rule.m_Type0, component) || IsType(rule.m_Type1, component) || IsType(rule.m_Type2, component)) return true;
            }
        }
        return false;
    }

    private static bool IsType(Type type, Component component) => type != null && type.IsInstanceOfType(component);

    #endregion
}
