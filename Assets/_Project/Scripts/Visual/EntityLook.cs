using System;
using System.Collections.Generic;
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

    // Parts that go farther, like the field of a pinball, would make the rest of an icon too small
    private const float IconReach = 3f;

    // The ground shows up to this many times the size of the body. Farther, it would cover the neighbours
    private const float GroundReach = 1.7f;

    private static readonly int RadiusId = Shader.PropertyToID("_BlackHoleRadius");
    private static readonly int FadeId = Shader.PropertyToID("_Fade");
    private static readonly int TilingId = Shader.PropertyToID("_NoiseTiling");

    private static readonly Dictionary<GameObject, EntityLook> _templates = new Dictionary<GameObject, EntityLook>();
    private static Transform _workshop;
    private static MaterialPropertyBlock _block;

    // Filled once in the template. Its copies receive them
    [SerializeField, HideInInspector] private SortingGroup _body;
    [SerializeField, HideInInspector] private Renderer _ground;
    [SerializeField, HideInInspector] private Bounds _bounds;
    [SerializeField, HideInInspector] private ShapeRenderer[] _shapes;
    [SerializeField, HideInInspector] private BeatGauge[] _gauges;
    [SerializeField, HideInInspector] private TMP_Text[] _texts;
    [SerializeField, HideInInspector] private List<GameObject> _farParts = new List<GameObject>();
    [SerializeField, HideInInspector] private List<Glow> _glows = new List<Glow>();

    private EntityLook _template;
    private float _shownScale;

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
            _block.SetFloat(RadiusId, glow.Radius * scale);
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
        if (body.TryGetComponent(out BlackHole hole)) hole.GetComponent<BlackHoleVisuals>().UpdateVisuals(hole.StartRadius);
        Shop shop = body.GetComponentInChildren<Shop>(true);
        if (shop != null) shop.UpdateVisualsAndCollider();

        // What is switched off in the prefab does not show at rest, nor what throws particles
        foreach (Transform part in body.GetComponentsInChildren<Transform>(true))
        {
            if (part != null && (!part.gameObject.activeSelf || part.TryGetComponent(out ParticleSystem _))) DestroyImmediate(part.gameObject);
        }

        _shapes = body.GetComponentsInChildren<ShapeRenderer>(true);
        _gauges = body.GetComponentsInChildren<BeatGauge>(true);
        _texts = body.GetComponentsInChildren<TMP_Text>(true);
        Measure();
        foreach (SpriteRenderer sprite in body.GetComponentsInChildren<SpriteRenderer>(true)) AddGlow(sprite);
        GroundWeight weight = body.GetComponentInChildren<GroundWeight>(true);
        if (weight != null) AddGround(weight);

        RemoveLogic(body);
        _body = body.AddComponent<SortingGroup>();
        enabled = _glows.Count > 0 || _texts.Length > 0;
    }

    private void Measure()
    {
        bool isEmpty = true;
        foreach (ShapeRenderer shape in _shapes)
        {
            Bounds bounds = shape.GetWorldBounds();
            if (Mathf.Max(-bounds.min.x, -bounds.min.y, bounds.max.x, bounds.max.y) > IconReach)
            {
                _farParts.Add(shape.gameObject);
                continue;
            }

            if (isEmpty) _bounds = bounds;
            else _bounds.Encapsulate(bounds);
            isEmpty = false;
        }

        // Some parts have a depth, which does not count
        _bounds = new Bounds((Vector2)_bounds.center, (Vector2)_bounds.size);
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
