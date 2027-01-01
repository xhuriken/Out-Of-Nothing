using System;
using UnityEngine;
using TMPro;
using DG.Tweening;
using Shapes;
using Random = UnityEngine.Random;

/// <summary>
/// Represents an individual purchasable ball slot within the Shop interface.
/// Handles visual spawn/hide transitions and price indicator animations.
/// It is an empty ring with runes until Nothing gives its ball. The reward of the wish in progress is there in grey, with its price.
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
    private Transform _body; // Holds the look and the ring
    private EntityLook _look; // The real ball, as it is in the game
    private Disc _emptyRing;
    private Func<Color, Color> _tint;
    private bool _isInteractive = false;
    private bool _isHiding = false;
    private float _lastFlashTime = -1f;
    private Color _priceColor = Color.white;
    private Knowledge _state; // What the slot shows
    private bool _isHovered;
    private float _warmth; // 0 for the grey ball of a hint, 1 for its colors
    private float _light = 1f;
    private float _flash;
    private double _shownPrice;

    // Over the black disc of the slot
    private const int LookOrder = 2;

    private static readonly Color EmptyColor = new Color(0.14f, 0.14f, 0.15f);
    private static readonly Color RuneColor = new Color(0.28f, 0.28f, 0.3f);

    // The grey of EntityLook.TurnIntoGhost
    private const float GhostLight = 0.62f;
    private const float GhostContrast = 1.4f;

    // From one state to the next while the shop is open
    private const float BirthDuration = 0.5f;
    private const float WarmDuration = 0.6f;

    // A new ball breathes as fast as the lights of the menus, see UIPowderLight.shader
    private const float BreathSpeed = 2.1f;
    private const float BreathLow = 0.7f;
    private const float LightSpeed = 5f;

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
    /// Gets whether this slot is locked. It sells nothing until a wish of Nothing opens it.
    /// </summary>
    public bool IsLocked => !WishManager.IsSold(_identity.BallData);

    /// <summary>
    /// Gets whether this slot opened and the player did not point at it since. Its ball breathes.
    /// </summary>
    public bool IsNew => WishManager.IsNewInShop(_identity.BallData);

    private Color RestPriceColor => _state == Knowledge.Known ? _priceColor : _state == Knowledge.Hinted ? Color.gray : RuneColor;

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
        
        if (_priceText != null)
        {
            _priceColor = _priceText.color;
            _priceText.textWrappingMode = TextWrappingModes.NoWrap; // "3.20K" on one line
        }

        _body = new GameObject("Body").transform;
        _body.SetParent(transform, false);
        _look = EntityLook.Create(_identity.BallData.prefab.gameObject, _body);
        _look.Sort(0, LookOrder);
        _tint = GetColor;

        // Every ball has this ring: it tells nothing of the one that will come
        Disc rim = _identity.BallData.prefab.Renderer;
        _emptyRing = new GameObject("Empty Ring").AddComponent<Disc>();
        _emptyRing.transform.SetParent(_body, false);
        _emptyRing.Type = DiscType.Ring;
        _emptyRing.Radius = rim.Radius;
        _emptyRing.Thickness = rim.Thickness;
        _emptyRing.Color = EmptyColor;
        _emptyRing.SortingOrder = LookOrder;

        ResetBody();
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Shows the ball and its price, or an empty ring with runes as long as nobody spoke of this ball.
    /// </summary>
    private void Show(Knowledge state)
    {
        _state = state;
        _shownPrice = Price;
        _look.gameObject.SetActive(state != Knowledge.Hidden);
        _emptyRing.gameObject.SetActive(state == Knowledge.Hidden);
        if (_priceText != null && state != Knowledge.Hidden) _priceText.text = ShortNumber.Format(_shownPrice);
    }

    /// <summary>
    /// Nothing asks for something, or gives the ball, while the shop is open: the ball is born in the empty ring, or its colors come back.
    /// </summary>
    private void Change(Knowledge state)
    {
        bool isBorn = _state == Knowledge.Hidden;
        Show(state);
        float warmth = state == Knowledge.Known ? 1f : 0f;
        string colorId = "slot_color_" + GetInstanceID();
        DOTween.Kill(colorId);
        if (isBorn)
        {
            _warmth = warmth;
            Paint();
            _look.Appear(BirthDuration);
        }
        else
        {
            DOVirtual.Float(_warmth, warmth, WarmDuration, value =>
            {
                _warmth = value;
                Paint();
            }).SetEase(Ease.InOutSine).SetId(colorId).SetLink(gameObject);
        }

        if (_priceText == null) return;

        _priceText.DOKill();
        _priceText.DOColor(RestPriceColor, WarmDuration).SetLink(gameObject);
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

        // The price always points outwards
        if (_priceText != null)
        {
            _priceText.transform.localPosition = direction * _priceTextOffset;
        }

        // Spawn from center with zero scale and local position at zero
        transform.localPosition = Vector3.zero;
        transform.localScale = Vector3.zero;
        
        // Ensure child visual scale and colors are reset to defaults
        ResetBody();
        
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
        // Its light and its colors go on while it leaves: the next opening starts again from the state of the slot
        SetHovered(false);
        _isInteractive = false;

        string moveId = "slot_move_" + GetInstanceID();
        DOTween.Kill(moveId);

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
        _body.localPosition = Vector3.zero;
        _body.DOShakePosition(0.4f, 0.15f, 30).SetId(shakeId);

        // Shake and color the price text
        if (_priceText != null)
        {
            _priceText.transform.DOShakePosition(0.4f, 0.15f, 30).SetId(shakeId);

            _priceText.DOKill();
            _priceText.color = Color.red;
            _priceText.DOColor(RestPriceColor, 0.5f).SetDelay(0.2f);
        }

        // Red HDR glow that fades to the normal colors
        DOVirtual.Float(1f, 0f, 0.5f, flash =>
        {
            _flash = flash;
            Paint();
        }).SetEase(Ease.OutQuad).SetId(shakeId);
    }

    /// <summary>
    /// Scales up/down and brightens/resets the slot visuals based on hover state.
    /// Tweens are directed at the body to prevent interrupting parent slot movement.
    /// Unity built-in mouse messages are not used: GameInputManager calls this from its custom cursor and action radius.
    /// </summary>
    public void SetHovered(bool hovered)
    {
        if (_isHiding) return; // Do not apply hover changes while retracting/hiding
        if (hovered && _shop != null && _shop.IsBeingDragged) return;

        _isHovered = hovered;
        if (hovered) WishManager.MarkSeenInShop(_identity.BallData);

        string hoverId = "slot_hover_" + GetInstanceID();
        DOTween.Kill(hoverId);
        _body.DOScale(hovered ? _hoverScaleMultiplier : 1f, 0.2f).SetEase(Ease.OutQuad).SetId(hoverId);
    }

    /// <summary>
    /// Shows the state of the slot at rest, at once.
    /// </summary>
    private void ResetBody()
    {
        DOTween.Kill("slot_color_" + GetInstanceID());
        _body.localPosition = Vector3.zero;
        _body.localScale = Vector3.one;
        _isHovered = false;
        _flash = 0f;
        _light = 1f;
        Show(WishManager.GetSlotKnowledge(_identity.BallData));
        _warmth = _state == Knowledge.Known ? 1f : 0f;
        Paint();
        if (_priceText == null) return;

        _priceText.DOKill();
        _priceText.color = RestPriceColor;
    }

    private void Paint()
    {
        _look.Paint(_tint);
        _emptyRing.Color = Color.Lerp(EmptyColor, FlashColor, _flash);
    }

    /// <summary>
    /// Gives a color of the ball as the slot shows it now: grey or real, with the light of the mouse, and red when it says no.
    /// </summary>
    private Color GetColor(Color color)
    {
        float grey = GhostLight * Mathf.Clamp01(GhostContrast * color.maxColorComponent);
        Color shown = Color.Lerp(new Color(grey, grey, grey), color, _warmth) * _light;
        shown.a = color.a;
        return Color.Lerp(shown, FlashColor, _flash);
    }

    /// <summary>
    /// The ball is brighter under the mouse. A new one breathes until the player points at it.
    /// </summary>
    private void UpdateLight()
    {
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * BreathSpeed);
        float light = _isHovered ? _hoverGlowMultiplier : IsNew ? Mathf.Lerp(BreathLow, _hoverGlowMultiplier, breath) : 1f;
        if (_light == light) return;

        _light = Mathf.MoveTowards(_light, light, LightSpeed * Time.deltaTime);
        Paint();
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
    /// Follows the journey while the shop is open, and cycles the runes of an empty slot at a periodic interval.
    /// </summary>
    private void Update()
    {
        Knowledge state = WishManager.GetSlotKnowledge(_identity.BallData);
        if (state != _state) Change(state);
        else if (Price != _shownPrice) Show(state); // A white ball can come or leave while the shop is open
        UpdateLight();
        if (_state != Knowledge.Hidden || _priceText == null || Time.time < _nextRuneChangeTime) return;

        ShowRandomRunes();
        _nextRuneChangeTime = Time.time + RuneChangeInterval;
    }
}
