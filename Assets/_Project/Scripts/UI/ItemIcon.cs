using UnityEngine;

/// <summary>
/// The place of a menu where the real ball or the real machine shows. A look is made of meshes, which fade neither with a canvas group nor with the grains:
/// it grows when the dust comes under it, and shrinks when the dust leaves.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class ItemIcon : MonoBehaviour
{
    [Tooltip("Biggest side of the ball or of the machine.")]
    [SerializeField] private float _size = 64f;

    private const float BirthDuration = 0.28f;

    // Over the graphics of the menus, which are in the same sorting layer
    private const int Order = 200;

    private CanvasRenderer _renderer;
    private PowderGraphic _dust;
    private EntityLook _look;

    private void Awake()
    {
        _renderer = GetComponent<CanvasRenderer>();
        _dust = GetComponentInParent<MenuPanel>(true).Dust;
    }

    /// <summary>
    /// Shows an item in place of the last one.
    /// </summary>
    public void Show(ItemData item)
    {
        if (_look != null) Destroy(_look.gameObject);

        _look = EntityLook.Create(item.previewPrefab, transform);
        _look.Fit(_size, GetComponentInParent<Canvas>(true).sortingLayerID, Order);
    }

    /// <summary>
    /// Plays the birth of what it shows, if there is something.
    /// </summary>
    public void Appear(float delay)
    {
        if (_look != null) _look.Appear(BirthDuration, delay);
    }

    /// <summary>
    /// The most vivid color of what it shows.
    /// </summary>
    public Color Accent => _look.Accent;

    private void LateUpdate()
    {
        transform.localScale = Vector3.one * (_renderer.GetInheritedAlpha() * _dust.GetCover(transform.position));
    }
}
