using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A real ball in the menus: the look, the elastic motion and the drops of the ones of the game. The title and the buttons of the column have one.
/// </summary>
public class RealBall : MonoBehaviour
{
    [SerializeField] private ItemData _item;
    [SerializeField] private ItemIcon _icon;
    [Tooltip("Under the ball and over the menu. One unit in it is one unit of the game.")]
    [SerializeField] private ParticleSystem _click;
    [Tooltip("What the game shows on a selected ball. Only for a ball that can be selected.")]
    [SerializeField] private GameObject _haloPrefab;

    private const float BirthDelay = 0.05f;
    private const float SunkScale = 0.9f;

    // Just over the ball
    private const int HaloOrder = 201;

    private Transform _halo;

    protected BallDataSO Data { get; private set; }

    /// <summary>
    /// Radius of the ball in the game, with its ring.
    /// </summary>
    protected float Rim { get; private set; }

    public Color Accent => Data.color;

    private void Awake()
    {
        BallEntity ball = _item.previewPrefab.GetComponent<BallEntity>();
        Data = ball.Data;
        Rim = Data.radius + ball.Renderer.Thickness / 2f;
        _icon.Show(_item);
    }

    private void OnEnable()
    {
        _icon.Appear(BirthDelay);
    }

    /// <summary>
    /// Reacts to a click like in the game.
    /// </summary>
    public void Click()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOScale(SunkScale, Data.clickCooldown).From().SetEase(Ease.InOutElastic).SetUpdate(true).SetLink(gameObject);
        BallParticles.ThrowClick(_click, Vector2.zero, Rim, Data.color);
    }

    /// <summary>
    /// Shows the ball selected, like the game does for a craft, or not.
    /// </summary>
    public void Select(bool isSelected, float duration)
    {
        if (_halo == null)
        {
            if (!isSelected) return;

            // Inside the icon, which shrinks when the dust leaves
            SortingGroup halo = Instantiate(_haloPrefab, _icon.transform).AddComponent<SortingGroup>();
            halo.sortingLayerID = GetComponentInParent<Canvas>(true).sortingLayerID;
            halo.sortingOrder = HaloOrder;
            _halo = halo.transform;
            _halo.localScale = Vector3.zero;
        }

        _halo.DOKill();
        _halo.DOScale(isSelected ? _click.transform.localScale.x : 0f, duration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(_halo.gameObject);
    }
}
