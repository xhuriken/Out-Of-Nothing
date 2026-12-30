using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The ball in the title of the menu. It is a real one: same look, same clicks, and the last click duplicates it. Its twin leaves into the zone.
/// </summary>
public class MenuBall : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private ItemData _item;
    [SerializeField] private ItemIcon _icon;
    [Header("Copies of the particles of the balls, over the menu")]
    [SerializeField] private ParticleSystem _click;
    [SerializeField] private int _clickCount = 3;
    [SerializeField] private ParticleSystem _split;
    [SerializeField] private int _splitCount = 6;

    private const float BirthDelay = 0.05f;
    private const float SunkScale = 0.9f;
    private const float TwinSpeed = 6f;
    private const float TwinSpread = 50f;

    private BallDataSO _data;
    private int _clicks;
    private float _lastClickTime = float.NegativeInfinity;

    private void Awake()
    {
        _data = _item.previewPrefab.GetComponent<BallEntity>().Data;
        _icon.Show(_item);
    }

    private void OnEnable()
    {
        _icon.Appear(BirthDelay);
    }

    public void OnPointerDown(PointerEventData click)
    {
        if (click.button != PointerEventData.InputButton.Left || Time.unscaledTime - _lastClickTime < _data.clickCooldown) return;

        _lastClickTime = Time.unscaledTime;
        GameCursor.Instance?.PlayClickAnimation();
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOScale(SunkScale, _data.clickCooldown).From().SetEase(Ease.InOutElastic).SetUpdate(true).SetLink(gameObject);
        Emit(_click, _clickCount);

        _clicks++;
        if (_clicks < _data.clicksRequiredForDuplication) return;

        _clicks = 0;
        Emit(_split, _splitCount);
        SendTwin();
    }

    /// <summary>
    /// The twin leaves the title to the right, where the menu does not hide the zone.
    /// </summary>
    private void SendTwin()
    {
        BallEntity twin = BallPoolManager.Instance.SpawnBall(_data, GameZone.Instance.Clamp(transform.position, _data.radius));
        Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-TwinSpread, TwinSpread)) * Vector3.right;
        twin.Passport.ApplyImpulse(direction * (TwinSpeed * twin.Rb.mass), PhysicsPriority.Behavior);
    }

    private void Emit(ParticleSystem particles, int count)
    {
        particles.Emit(new ParticleSystem.EmitParams { startColor = _data.color }, count);
    }
}
