using UnityEngine;
using TMPro;
using DG.Tweening;

/// <summary>
/// Represents an individual purchasable ball slot within the Shop interface.
/// Handles visual spawn/hide transitions and price indicator animations.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BallShop : MonoBehaviour
{
    [System.Serializable]
    public class BallIdentityData
    {
        [Tooltip("The price in points required to purchase this ball.")]
        public double Price;

        [Tooltip("What the price is multiplied by for each white ball in the game, and for each one that already made the zone larger. 1 for a price that does not move.")]
        [Min(1f)] public float PriceGrowth = 1f;

        [Tooltip("The data configuration asset for this ball type.")]
        public BallDataSO BallData;
    }

    [Header("Identity")]
    [SerializeField]
    private BallIdentityData _identity;

    [Header("UI References")]
    [SerializeField]
    [Tooltip("Text element displaying the price of this ball.")]
    private TMP_Text _priceText;

    [Header("Hover & Offset Settings")]
    [SerializeField]
    [Tooltip("Offset distance for price text relative to slot center.")]
    private float _priceTextOffset = 0.5f;

    [SerializeField]
    [Tooltip("Scale multiplier applied on mouse hover.")]
    private float _hoverScaleMultiplier = 1.15f;

    [SerializeField]
    [Tooltip("Color glow brightness multiplier applied on mouse hover.")]
    private float _hoverGlowMultiplier = 1.5f;

    private Vector3 _localSpawnTargetPosition;
    private Shop _shop;
    private EntityLook _look; // The real ball, as it is in the game
    private bool _isInteractive = false;
    private bool _isHiding = false;
    private float _lastFlashTime = -1f;
    private Color _priceColor = Color.white;
    private bool _wasLocked;
    private double _shownPrice;

    // Over the black disc of the slot
    private const int LookOrder = 2;

    private const float OpenPunch = 0.4f;
    private const float OpenDuration = 0.5f;

    // Bright enough to glow
    private static readonly Color FlashColor = new Color(5f, 0f, 0f);

    private float _nextRuneChangeTime = 0f;
    private const float RuneChangeInterval = 0.1f;
    private readonly char[] _runes = new char[3];

    /// <summary>
    /// Gets the parent Shop coordinator linked to this slot.
    /// </summary>
    public Shop ParentShop => _shop;

    /// <summary>
    /// Gets whether this slot is currently interactive (fully spawned and not hidden/animating).
    /// </summary>
    public bool IsInteractive => _isInteractive;

    /// <summary>
    /// Gets whether this slot is currently in its retract/hide animation.
    /// </summary>
    public bool IsHiding => _isHiding;

    /// <summary>
    /// Gets whether this slot is locked. It shows runes, is grey and sells nothing until a wish of Nothing opens it.
    /// </summary>
    public bool IsLocked => !WishManager.IsSold(_identity.BallData);

    private Color RestPriceColor => IsLocked ? Color.gray : _priceColor;

    /// <summary>
    /// Gets the price of the ball now, in points.
    /// </summary>
    public double Price => _identity.PriceGrowth > 1f ? _identity.Price * System.Math.Pow(_identity.PriceGrowth, WhiteBallBehavior.CountAll()) : _identity.Price;

    /// <summary>
    /// Gets the identity configuration for this shop slot.
    /// </summary>
    public BallIdentityData identity => _identity;

    /// <summary>
    /// Gets the local target position this slot is animated to during shop activation.
    /// </summary>
    public Vector3 localSpawnTargetPosition => _localSpawnTargetPosition;

    /// <summary>
    /// Links this slot with the parent Shop coordinator and caches default visual states.
    /// </summary>
    public void Initialize(Shop shop)
    {
        _shop = shop;
        _isInteractive = false;
        _isHiding = false;
        
        if (_priceText != null) _priceColor = _priceText.color;
        ShowPrice();

        _look = EntityLook.Create(_identity.BallData.prefab.gameObject, transform);
        _look.Sort(0, LookOrder);

        gameObject.SetActive(false);
    }

    /// <summary>
    /// Shows the price, or runes as long as the slot is locked.
    /// </summary>
    private void ShowPrice()
    {
        _wasLocked = IsLocked;
        _shownPrice = Price;
        if (_priceText == null) return;

        _priceText.text = _wasLocked ? "???" : ShortNumber.Format(_shownPrice);
        _priceText.color = RestPriceColor;
    }

    /// <summary>
    /// Nothing gives the ball while the shop is open: its color and its price come in place of the runes.
    /// </summary>
    private void Open()
    {
        ShowPrice();
        string shakeId = "slot_shake_" + GetInstanceID();
        DOTween.Kill(shakeId);
        ResetLook();
        _look.transform.DOPunchScale(Vector3.one * OpenPunch, OpenDuration, 6).SetId(shakeId);
    }

    /// <summary>
    /// Animates the slot into the local target position on the outer radius of the shop.
    /// Positions the price text to always point outwards.
    /// </summary>
    public void SpawnWithMoveAndScale(Vector3 localTargetPos, Vector3 direction, float duration)
    {
        _localSpawnTargetPosition = localTargetPos;
        _isInteractive = false;
        _isHiding = false;
        gameObject.SetActive(true);

        // Kill active tweens of the spawner/hider, hover, and shake/color IDs to prevent conflicts
        string moveId = "slot_move_" + GetInstanceID();
        string hoverId = "slot_hover_" + GetInstanceID();
        string shakeId = "slot_shake_" + GetInstanceID();
        DOTween.Kill(moveId);
        DOTween.Kill(hoverId);
        DOTween.Kill(shakeId);

        // Reset price text color and position to clean defaults
        if (_priceText != null)
        {
            _priceText.DOKill();
            ShowPrice();
            _priceText.transform.localPosition = direction * _priceTextOffset;
        }

        // Spawn from center with zero scale and local position at zero
        transform.localPosition = Vector3.zero;
        transform.localScale = Vector3.zero;
        
        // Ensure child visual scale and colors are reset to defaults
        ResetLook();
        
        transform.DOLocalMove(localTargetPos, duration).SetEase(Ease.OutBack).SetId(moveId);
        transform.DOScale(Vector3.one, duration).SetEase(Ease.OutBack).SetId(moveId);

        // Make the slot interactive when it is almost at the end of the spawn animation (60% duration)
        DOVirtual.DelayedCall(duration * 0.6f, () =>
        {
            if (this != null && !_isHiding)
            {
                _isInteractive = true;
            }
        }).SetId(moveId);
    }

    /// <summary>
    /// Animates the slot back towards the center of the shop (local zero) and deactivates it.
    /// </summary>
    public void HideWithMoveAndScale(Vector3 localCenter, float duration)
    {
        _isInteractive = false;

        string moveId = "slot_move_" + GetInstanceID();
        string hoverId = "slot_hover_" + GetInstanceID();
        string shakeId = "slot_shake_" + GetInstanceID();
        DOTween.Kill(moveId);
        DOTween.Kill(hoverId);
        DOTween.Kill(shakeId);

        // Reset price text color to default
        if (_priceText != null)
        {
            _priceText.DOKill();
            _priceText.color = RestPriceColor;
        }

        // Reset hover scale and colors on the child visual
        ResetLook();

        // If not active in hierarchy, clean up state immediately without generating tweens
        if (!gameObject.activeInHierarchy)
        {
            _isHiding = false;
            gameObject.SetActive(false);
            return;
        }

        _isHiding = true;
        transform.DOLocalMove(localCenter, duration).SetEase(Ease.InBack).SetId(moveId);
        transform.DOScale(Vector3.zero, duration).SetEase(Ease.InBack).SetId(moveId)
                 .OnComplete(() =>
                 {
                      _isHiding = false;
                      gameObject.SetActive(false);
                 });
    }

    /// <summary>
    /// Triggers a visual flash and shake feedback when funds are insufficient.
    /// Shakes the child components instead of the main transform to avoid breaking spawn animations.
    /// Animates the ball from a bright red glow.
    /// </summary>
    public void FlashPriceTextRed()
    {
        if (Time.time < _lastFlashTime + 0.4f) return;
        _lastFlashTime = Time.time;

        string shakeId = "slot_shake_" + GetInstanceID();
        DOTween.Kill(shakeId);

        // Shake the ball instead of the main transform
        _look.transform.localPosition = Vector3.zero;
        _look.transform.DOShakePosition(0.4f, 0.15f, 30).SetId(shakeId);

        // Shake and color the price text
        if (_priceText != null)
        {
            _priceText.transform.DOShakePosition(0.4f, 0.15f, 30).SetId(shakeId);

            _priceText.DOKill();
            _priceText.color = Color.red;
            _priceText.DOColor(RestPriceColor, 0.5f).SetDelay(0.2f);
        }

        // Red HDR glow that fades to the normal colors
        DOVirtual.Float(1f, 0f, 0.5f, flash => _look.Paint(color => Color.Lerp(GetRestColor(color), FlashColor, flash))).SetEase(Ease.OutQuad).SetId(shakeId);
    }

    /// <summary>
    /// Scales up/down and brightens/resets the slot visuals based on hover state.
    /// Tweens are directed at the look to prevent interrupting parent slot movement.
    /// Unity built-in mouse messages are not used: GameInputManager calls this from its custom cursor and action radius.
    /// </summary>
    public void SetHovered(bool hovered)
    {
        if (_isHiding) return; // Do not apply hover changes while retracting/hiding

        string hoverId = "slot_hover_" + GetInstanceID();
        Transform targetTransform = _look.transform;

        if (hovered)
        {
            if (_shop != null && _shop.IsBeingDragged) return;
            
            // Tween scale of the look using unique ID
            DOTween.Kill(hoverId);
            targetTransform.DOScale(Vector3.one * _hoverScaleMultiplier, 0.2f).SetEase(Ease.OutQuad).SetId(hoverId);

            _look.Paint(GetHoverColor);
        }
        else
        {
            // Reset scale of the look using unique ID
            DOTween.Kill(hoverId);
            targetTransform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutQuad).SetId(hoverId);

            _look.Paint(GetRestColor);
        }
    }

    private void ResetLook()
    {
        _look.transform.localPosition = Vector3.zero;
        _look.transform.localScale = Vector3.one;
        _look.Paint(GetRestColor);
    }

    /// <summary>
    /// Gives a color of the ball as the slot shows it: a locked ball is grey, with the same shades.
    /// </summary>
    private Color GetRestColor(Color color)
    {
        if (!IsLocked) return color;

        float shade = color.maxColorComponent * 0.5f;
        return new Color(shade, shade, shade, color.a);
    }

    private Color GetHoverColor(Color color)
    {
        Color glow = GetRestColor(color) * _hoverGlowMultiplier;
        glow.a = color.a;
        return glow;
    }

    /// <summary>
    /// Shows 3 random characters from a specific set of runes/symbols.
    /// </summary>
    private void ShowRandomRunes()
    {
        const string glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789#@$&?*!%+=<>";
        for (int i = 0; i < _runes.Length; i++)
        {
            _runes[i] = glyphs[Random.Range(0, glyphs.Length)];
        }
        _priceText.SetCharArray(_runes);
    }

    /// <summary>
    /// Cycles the locked slot's runic text at a periodic interval.
    /// </summary>
    private void Update()
    {
        if (_wasLocked && !IsLocked) Open();
        else if (Price != _shownPrice) ShowPrice(); // A white ball can come or leave while the shop is open
        if (_wasLocked && gameObject.activeInHierarchy && _priceText != null)
        {
            if (Time.time >= _nextRuneChangeTime)
            {
                ShowRandomRunes();
                _nextRuneChangeTime = Time.time + RuneChangeInterval;
            }
        }
    }
}
