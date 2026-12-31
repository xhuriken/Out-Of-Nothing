using DG.Tweening;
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
    private EntityLook _last; // Under the new one until it is born

    private void Awake()
    {
        _renderer = GetComponent<CanvasRenderer>();
        _dust = GetComponentInParent<MenuPanel>(true).Dust;
    }

    /// <summary>
    /// Shows an item in place of the last one. Where the player can see it, the new one is born over the last.
    /// </summary>
    /// <param name="isHint">In grey, for what the player only heard of.</param>
    public void Show(ItemData item, bool isHint = false)
    {
        RemoveLast();
        _last = _look;

        int layer = GetComponentInParent<Canvas>(true).sortingLayerID;
        _look = EntityLook.Create(item.previewPrefab, transform);
        _look.Fit(_size, layer, Order);
        if (isHint) _look.TurnIntoGhost();

        // Each look also has a ground, just behind it
        if (_last != null) _last.Sort(layer, Order - 2);
        if (isActiveAndEnabled) Appear(0f);
        else RemoveLast();
    }

    /// <summary>
    /// Plays the birth of what it shows, if there is something.
    /// </summary>
    public void Appear(float delay)
    {
        if (_look != null) _look.Appear(BirthDuration, delay).OnComplete(RemoveLast);
    }

    private void RemoveLast()
    {
        if (_last != null) Destroy(_last.gameObject);
        _last = null;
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
