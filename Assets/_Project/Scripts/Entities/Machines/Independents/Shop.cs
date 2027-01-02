using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using Shapes;

/// <summary>
/// A draggable, clickable machine that functions as a purchase shop.
/// Expels purchased items physically using forces.
/// Coordinates purchase slots relative to its local coordinates so they follow dragging.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class Shop : MonoBehaviour, IDraggable
{
    [Header("References")]
    [SerializeField]
    [Tooltip("Container holding the individual BallShop child items.")]
    private GameObject _ballShopContainer;

    [SerializeField]
    [Tooltip("Shapes Disc component representing the shop outer ring (Main Disc).")]
    private Disc _discComponent;

    [SerializeField]
    [Tooltip("Shapes Disc component representing the background disc.")]
    private Disc _backgroundDisc;

    [SerializeField]
    [Tooltip("Shader visual sprite renderer.")]
    private SpriteRenderer _shaderRenderer;

    [SerializeField]
    [Tooltip("The repulsion zone: the shop pushes the ground away and lights it.")]
    private GroundWeight _ground;

    [Header("Shop Dimension Settings")]
    [SerializeField]
    [Tooltip("The event horizon radius of the shop (gRadius). Used for visual bounds and repulsion offset.")]
    private float _gRadius = 1f;

    [Header("Visual Offsets")]
    [SerializeField]
    [Tooltip("Offset added to _gRadius for the Main Disc radius.")]
    private float _mainDiscOffset = -0.54f;

    [SerializeField]
    [Tooltip("Offset added to _gRadius for the Background Disc radius.")]
    private float _backgroundOffset = 0f;

    [SerializeField]
    [Tooltip("Offset added to _gRadius for the BlackHoleShader _BlackHoleRadius.")]
    private float _shaderOffset = -0.1f;

    [SerializeField]
    [Tooltip("Offset added to _gRadius for the radius of the ground.")]
    private float _groundOffset = 2.4f;

    [Header("Expel Animation Settings")]
    [SerializeField] private float _spawnDelay = 0.03f;
    [SerializeField] private float _hideDelay = 0.03f;
    [SerializeField] private float _postHideDelay = 0.05f;
    [SerializeField] private float _moveDuration = 0.2f;
    [SerializeField] [Tooltip("Circular distance multiplier relative to GRadius.")] private float _radius = 1.5f;
    [SerializeField] private float _expelForce = 6f;

    [Header("Black Hole Interaction Settings")]

    [SerializeField]
    [Tooltip("The duration (in seconds) the shop stays dynamic and is expelled.")]
    private float _expelDuration = 0.6f;

    [SerializeField]
    [Tooltip("Monologue event for the first contact.")]
    private MonologueEventSO _firstContactMonologue;

    [SerializeField]
    [Tooltip("Monologue event for the second contact.")]
    private MonologueEventSO _secondContactMonologue;

    [SerializeField]
    [Tooltip("Safety margin added to the Black Hole attraction range when expelling the Shop.")]
    private float _blackHoleSafetyMargin = 1.5f;

    // The light of a new ball, on the ground. It breathes as fast as the lights of the menus, see UIPowderLight.shader
    private const float NewsFade = 0.8f;
    private const float NewsTint = 0.8f;
    private const float NewsStrength = 0.8f;
    private const float BreathSpeed = 2.1f;

    private Color _groundLight;
    private float _groundStrength;
    private Color _newsColor;
    private float _news; // How much the light of the new ball shows
    private RainbowColorCycle _cycle;
    private RainbowMood _mood;
    private Color _moodColor;
    private float _moodLight; // How much the light of her mood shows

    // Contacts since Nothing can eat it
    private int _blackHoleContactCount = 0;
    private bool _wasRefused;
    private float _fallSize = 1f;
    private float _attractionScaleFactor = 1f;
    private float _attractionGlitchOffset = 0f;
    private bool _isExpelling = false;
    private float _nextContactTime = 0f;
    private CircleCollider2D _circleCollider;
    private float _baseGRadius;

    private bool _isShopActive = false;
    private bool _isOpening = false;
    private bool _isClosing = false;
    private bool _isBeingDragged = false;
    private bool _wasOpenBeforeDrag = false;
    private Rigidbody2D _rb;
    private MaterialPropertyBlock _propBlock;

    /// <summary>
    /// Reference to the active spawn coroutine.
    /// </summary>
    private Coroutine _spawnCoroutine;

    /// <summary>
    /// Reference to the active hide coroutine.
    /// </summary>
    private Coroutine _hideCoroutine;

    private readonly List<BallShop> _ballShops = new List<BallShop>();

    /// <summary>
    /// Gets or sets the event horizon radius of the shop.
    /// </summary>
    public float GRadius
    {
        get => _gRadius;
        set
        {
            _gRadius = value;
            UpdateVisualsAndCollider();
        }
    }

    /// <summary>
    /// Gets the base event horizon radius of the shop.
    /// </summary>
    public float BaseGRadius => _baseGRadius;

    /// <summary>
    /// Gets the black disc of the shop.
    /// </summary>
    public Disc BackgroundDisc => _backgroundDisc;

    /// <summary>
    /// The radius that the player sees now.
    /// </summary>
    public float ShownRadius => _backgroundDisc.Radius;

    /// <summary>
    /// False while another body shows in its place. See RainbowMood.
    /// </summary>
    public bool IsBodyShown
    {
        set
        {
            _discComponent.enabled = value;
            _backgroundDisc.enabled = value;
            _shaderRenderer.enabled = value;
        }
    }

    /// <summary>
    /// Gives her color and her light on the ground another color.
    /// </summary>
    /// <param name="part">0 for none of it, 1 for all of it.</param>
    /// <param name="strength">How bright the ground gets, 1 for its normal light.</param>
    public void Tint(Color color, float part, float strength = 1f)
    {
        if (_cycle != null) _cycle.Tint(color, part);
        if (part == 0f && _moodLight == 0f) return;

        _moodLight = part;
        _moodColor = color;
        ShowLight(strength);
    }

    /// <summary>
    /// True while she touches the circle of the black hole.
    /// </summary>
    public bool IsNearHole => _mood != null && _mood.IsNearHole;

    /// <summary>
    /// Nothing speaks of her: she turns to him, and looks in if she is out of the view.
    /// </summary>
    public void Listen()
    {
        if (_mood != null) _mood.Listen();
    }

    /// <summary>
    /// Shows what she feels.
    /// </summary>
    public void Feel(Mood mood)
    {
        if (_mood != null) _mood.Feel(mood);
    }

    /// <summary>
    /// Gets whether the player can see what it sells.
    /// </summary>
    public bool IsOpen => _isShopActive;

    /// <summary>
    /// Gets whether the shop is currently in a transition animation.
    /// </summary>
    public bool IsAnimating => _isOpening || _isClosing;

    /// <summary>
    /// Gets whether this object is currently being dragged.
    /// </summary>
    public bool IsBeingDragged => _isBeingDragged;

    /// <summary>
    /// Caches references to critical components.
    /// </summary>
    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _circleCollider = GetComponent<CircleCollider2D>();
        _propBlock = new MaterialPropertyBlock();
        _baseGRadius = _gRadius;
        _groundLight = _ground.Light;
        _groundStrength = _ground.LightStrength;
        _cycle = GetComponent<RainbowColorCycle>();
        if (Application.isPlaying) _mood = gameObject.AddComponent<RainbowMood>();
        UpdateVisualsAndCollider();
    }

    /// <summary>
    /// Initializes slot children and updates visuals to align with GRadius.
    /// </summary>
    private void Start()
    {
        if (Application.isPlaying)
        {
            if (_ballShopContainer != null)
            {
                foreach (Transform child in _ballShopContainer.transform)
                {
                    BallShop bs = child.GetComponent<BallShop>();
                    if (bs != null)
                    {
                        _ballShops.Add(bs);
                        bs.Initialize(this);
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Shop] BallShopContainer is not assigned!");
            }
        }

        UpdateVisualsAndCollider();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        if (_isShopActive) WishManager.MarkShopSeen();
        ShowNews(WishManager.IsShopNew ? _ballShops.FindLast(slot => slot.IsNew) : null);
    }

    /// <summary>
    /// Lights the ground in the color of a new ball, until the player opens the shop.
    /// </summary>
    /// <param name="slot">Null when there is nothing new.</param>
    private void ShowNews(BallShop slot)
    {
        if (slot == null && _news == 0f) return;

        if (slot != null) _newsColor = _news == 0f ? slot.identity.BallData.color : Color.Lerp(_newsColor, slot.identity.BallData.color, Time.deltaTime / NewsFade);
        _news = Mathf.MoveTowards(_news, slot != null ? 1f : 0f, Time.deltaTime / NewsFade);
        ShowLight(1f);
    }

    /// <summary>
    /// Mixes the light of a new ball and the one of her mood.
    /// </summary>
    private void ShowLight(float moodStrength)
    {
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * BreathSpeed);
        Color color = Color.Lerp(_groundLight, _newsColor, NewsTint * _news);
        _ground.Light = Color.Lerp(color, _moodColor, NewsTint * _moodLight);
        _ground.LightStrength = _groundStrength * (1f + NewsStrength * _news * breath) * Mathf.Lerp(1f, moodStrength, _moodLight);
    }

    /// <summary>
    /// Toggles the shop active state (opens or closes it). Click toggles are routed centrally via GameInputManager.
    /// </summary>
    public void ToggleShopActiveState()
    {
        if (IsAnimating || _isBeingDragged || _isExpelling) return;

        if (!_isShopActive)
        {
            ActivateShop();
        }
        else
        {
            HideShop();
        }
    }

    /// <summary>
    /// Syncs GRadius to the Shapes Discs, the shader, the ground, and CircleCollider2D inside Unity editor and at runtime.
    /// Called when the radius or the black hole attraction changes. It also works on a shop that never woke up, like its look in the menus.
    /// </summary>
    public void UpdateVisualsAndCollider()
    {
        float activeRadius = _gRadius * _attractionScaleFactor + _attractionGlitchOffset;

        // 1. Main disc radius
        if (_discComponent != null)
        {
            _discComponent.Radius = Mathf.Max(0.01f, activeRadius + _mainDiscOffset);
        }

        // 2. Background disc radius
        if (_backgroundDisc != null)
        {
            _backgroundDisc.Radius = Mathf.Max(0.01f, activeRadius + _backgroundOffset);
        }

        // 3. Collider radius
        if (_circleCollider == null)
        {
            _circleCollider = GetComponent<CircleCollider2D>();
        }
        if (_circleCollider != null)
        {
            _circleCollider.radius = activeRadius;
        }

        // 4. Shaders Material properties
        if (_propBlock == null)
        {
            _propBlock = new MaterialPropertyBlock();
        }

        if (_shaderRenderer != null)
        {
            _propBlock.Clear();
            _shaderRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetFloat("_BlackHoleRadius", Mathf.Max(0.01f, activeRadius + _shaderOffset));
            _shaderRenderer.SetPropertyBlock(_propBlock);
        }

        // 5. Ground around the shop
        if (_ground != null)
        {
            _ground.Radius = Mathf.Max(0.01f, activeRadius + _groundOffset);
        }
    }

    /// <summary>
    /// Sets the temporary visual scale factor and glitch offset applied by the black hole attraction.
    /// </summary>
    public void SetAttractionVisualState(float scaleFactor, float glitchOffset)
    {
        _attractionScaleFactor = scaleFactor;
        _attractionGlitchOffset = glitchOffset;
        UpdateVisualsAndCollider();

        if (scaleFactor < 1f && _isShopActive && !_isClosing)
        {
            CloseShop(speedMultiplier: 2f);
        }
    }

    /// <summary>
    /// Editor hook to immediately align collider and visuals when altering GRadius.
    /// </summary>
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            _baseGRadius = _gRadius;
        }
        UpdateVisualsAndCollider();
    }

    /// <summary>
    /// Performs purchase transaction, deducting points and starting the ejection flow.
    /// Stops active spawn or hide animations to avoid conflicts during the purchase transition.
    /// </summary>
    public void OnBallSelected(BallShop selectedBall)
    {
        if (_isClosing || selectedBall == null) return;

        // If the slot is locked, play insufficient funds feedback (shake and red flash) and return early.
        if (selectedBall.IsLocked)
        {
            selectedBall.FlashPriceTextRed();
            return;
        }

        if (selectedBall.identity == null) return;

        double price = selectedBall.Price;
        if (IncrementManager.Instance != null && IncrementManager.Instance.Points >= price)
        {
            IncrementManager.Instance.RemovePoints(price);
            
            // Clear hover state in GameInputManager only when purchase is successful
            if (GameInputManager.Instance != null)
            {
                GameInputManager.Instance.ClearHoveredSlot();
            }

            // Stop any active spawn or hide routines to avoid tweening/state conflicts
            if (_spawnCoroutine != null)
            {
                StopCoroutine(_spawnCoroutine);
                _spawnCoroutine = null;
            }
            _isOpening = false;

            if (_hideCoroutine != null)
            {
                StopCoroutine(_hideCoroutine);
                _hideCoroutine = null;
            }
            _isClosing = false;

            StartCoroutine(HideBallShopsAndPurchaseRoutine(selectedBall));
        }
        else
        {
            selectedBall.FlashPriceTextRed();
            Feel(Mood.Refusal);
        }
    }

    #region IDraggable Implementation

    /// <summary>
    /// Initiates dragging by turning on dynamic physics constraints.
    /// </summary>
    public bool OnDragStart()
    {
        if (_isExpelling) return false;
        _isBeingDragged = true;

        _wasOpenBeforeDrag = _isShopActive;
        if (_isShopActive)
        {
            CloseShop(speedMultiplier: 2f);
        }

        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.linearVelocity = Vector2.zero;
        return true;
    }

    /// <summary>
    /// Follows the hand of the player.
    /// </summary>
    public void OnDragUpdate(Vector2 velocity)
    {
        _rb.linearVelocity = velocity;
    }

    /// <summary>
    /// Ends dragging and returns the rigidbody to Kinematic.
    /// </summary>
    public void OnDragEnd()
    {
        _isBeingDragged = false;
        _rb.linearVelocity = Vector2.zero;
        _rb.bodyType = RigidbodyType2D.Kinematic;

        if (_wasOpenBeforeDrag)
        {
            _wasOpenBeforeDrag = false;
            // A drag also ends when the Shop is switched off: it stays closed then
            if (isActiveAndEnabled && !_isExpelling && _attractionScaleFactor >= 1f)
            {
                ActivateShop(speedMultiplier: 2f);
            }
        }
    }

    /// <summary>
    /// Rotation is disabled on the Shop.
    /// </summary>
    public void OnDragRotate(float scrollDelta)
    {
        // Rotation is disabled for the Shop.
    }

    #endregion

    #region Shop GUI Activation

    /// <summary>
    /// Activates the shop, triggering the spawner animation for purchase items.
    /// </summary>
    /// <param name="speedMultiplier">Speed factor for the opening animation.</param>
    private void ActivateShop(float speedMultiplier = 1f)
    {
        if (_isOpening) return;
        _isShopActive = true;

        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
            _hideCoroutine = null;
        }
        _isClosing = false;

        _spawnCoroutine = StartCoroutine(SpawnBallShopsRoutine(speedMultiplier));
    }

    /// <summary>
    /// Closes the shop interface, hiding all items.
    /// </summary>
    /// <param name="speedMultiplier">Speed factor for the closing animation.</param>
    private void HideShop(float speedMultiplier = 1f)
    {
        if (_isClosing) return;

        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = null;
        }
        _isOpening = false;

        _hideCoroutine = StartCoroutine(HideAllBallsRoutine(speedMultiplier));
    }

    /// <summary>
    /// Closes the shop interface, interrupting any opening animation if necessary.
    /// </summary>
    /// <param name="speedMultiplier">Speed factor for the closing animation.</param>
    public void CloseShop(float speedMultiplier = 1f)
    {
        if (!_isShopActive) return;

        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = null;
        }
        _isOpening = false;

        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
            _hideCoroutine = null;
        }
        _isClosing = false;

        _hideCoroutine = StartCoroutine(HideAllBallsRoutine(speedMultiplier));
    }

    /// <summary>
    /// Coroutine animating slots sliding out in a local circular pattern relative to the Shop.
    /// </summary>
    private IEnumerator SpawnBallShopsRoutine(float speedMultiplier = 1f)
    {
        _isOpening = true;
        int count = _ballShops.Count;
        float actualRadius = _gRadius * _radius;
        float moveDuration = _moveDuration / speedMultiplier;
        float spawnDelay = _spawnDelay / speedMultiplier;

        for (int i = 0; i < count; i++)
        {
            BallShop ball = _ballShops[i];
            float angle = -(360f / count) * i + 90f;
            float rad = angle * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            Vector3 localTargetPos = direction * actualRadius;
            ball.SpawnWithMoveAndScale(localTargetPos, direction, moveDuration);
            yield return new WaitForSeconds(spawnDelay);
        }
        
        // Wait for the final ball's deploy tween to finish
        yield return new WaitForSeconds(moveDuration - spawnDelay);
        _isOpening = false;
        _spawnCoroutine = null;
    }

    /// <summary>
    /// Coroutine animating slots sliding back into the shop local center.
    /// </summary>
    private IEnumerator HideAllBallsRoutine(float speedMultiplier = 1f)
    {
        _isClosing = true;
        float moveDuration = _moveDuration / speedMultiplier;
        float hideDelay = _hideDelay / speedMultiplier;

        for (int i = 0; i < _ballShops.Count; i++)
        {
            BallShop ball = _ballShops[i];
            ball.HideWithMoveAndScale(Vector3.zero, moveDuration);
            yield return new WaitForSeconds(hideDelay);
        }
        
        // Wait for the final ball's retract tween to finish
        yield return new WaitForSeconds(moveDuration - hideDelay);
        _isShopActive = false;
        _isClosing = false;
        _hideCoroutine = null;
    }

    /// <summary>
    /// Closes interface and ejects the purchased item outward using physics.
    /// </summary>
    private IEnumerator HideBallShopsAndPurchaseRoutine(BallShop selectedBall)
    {
        _isClosing = true;
        for (int i = 0; i < _ballShops.Count; i++)
        {
            BallShop ballSlot = _ballShops[i];
            ballSlot.HideWithMoveAndScale(Vector3.zero, _moveDuration);
            yield return new WaitForSeconds(_hideDelay);
        }
        
        // Wait for the retract tween to finish before proceeding to spawn
        yield return new WaitForSeconds(_moveDuration - _hideDelay);
        yield return new WaitForSeconds(_postHideDelay);

        // Convert the local slot target direction to world space
        Vector3 direction = transform.TransformDirection(selectedBall.localSpawnTargetPosition.normalized);

        BallDataSO ballData = selectedBall.identity.BallData;
        if (ballData != null && BallPoolManager.Instance != null)
        {
            // Spawn the ball at the center of the shop
            Vector3 spawnPosition = transform.position;

            BallEntity newBall = BallPoolManager.Instance.SpawnBall(ballData, spawnPosition);
            if (newBall != null)
            {
                Feel(Mood.Joy);
                newBall.Appear();

                // Let the ball cross the Shop collider for the time it needs to leave
                newBall.IgnoreCollisionFor(_circleCollider, 0.5f);

                // Make the ball temporarily heavy to push obstacles easily
                newBall.SetTemporaryHeavyMass(2f);

                // Apply physics-based push force scaled by the mass (halved expulsion force)
                if (newBall.Rb != null)
                {
                    newBall.Rb.bodyType = RigidbodyType2D.Dynamic;
                    newBall.Rb.linearVelocity = Vector2.zero; // Clear residual physical velocity
                    newBall.Rb.angularVelocity = 0f;          // Clear rotation velocity
                    newBall.Rb.AddForce(direction * ((_expelForce * 0.5f) * newBall.Rb.mass), ForceMode2D.Impulse);
                }
            }
        }
        _isShopActive = false;
        _isClosing = false;
    }

    #endregion

    #region Black Hole Interaction

    /// <summary>
    /// Handles the shop's interaction when it touches the black hole.
    /// Excludes itself from dragging and triggers a monologue event.
    /// </summary>
    public void HandleBlackHoleCollision(BlackHole blackHole)
    {
        if (_isExpelling || Time.time < _nextContactTime || blackHole == null)
        {
            return;
        }

        _nextContactTime = Time.time + 1f;

        // Force drop dragging to prevent conflict with repulsion physics
        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.ForceDrop(this);
        }

        // Before the end of its wishes, it only spits the shop out
        if (!Heritage.CanBegin)
        {
            if (!_wasRefused) TriggerMonologue(null, "Not that one. Not yet.", 3f);
            _wasRefused = true;
            Feel(Mood.Anger);
            StartCoroutine(Co_ExpelFromBlackHole(blackHole));
            return;
        }

        _blackHoleContactCount++;
        if (_blackHoleContactCount < 3) Feel(Mood.Anger);
        if (_blackHoleContactCount == 1)
        {
            TriggerMonologue(_firstContactMonologue, "Are you sure you want to do that?", 3f);
            StartCoroutine(Co_ExpelFromBlackHole(blackHole));
        }
        else if (_blackHoleContactCount == 2)
        {
            TriggerMonologue(_secondContactMonologue, "<shake>Watch out! You are going to destroy everything!</shake>", 4f);
            StartCoroutine(Co_ExpelFromBlackHole(blackHole));
        }
        else if (_blackHoleContactCount >= 3)
        {
            blackHole.BeginHeritage(this);
        }
    }

    /// <summary>
    /// The black hole has it: nobody can use it anymore, and it only gets smaller until it is gone.
    /// </summary>
    /// <param name="size">1 for its normal size.</param>
    public void ShowFall(float size)
    {
        StopAllCoroutines();
        transform.DOKill();
        _isExpelling = true;
        _circleCollider.enabled = false;
        _rb.simulated = false;
        if (_ballShopContainer != null) _ballShopContainer.SetActive(false);

        GRadius = Mathf.Max(0.01f, _baseGRadius * size);
        _discComponent.Radius = _baseGRadius * size + _mainDiscOffset * size;
        _discComponent.Thickness *= _fallSize <= 0f ? 1f : size / _fallSize;
        _fallSize = Mathf.Max(size, 0.001f);
        _ground.Radius *= size;
        _ground.LightStrength = _groundStrength * size;
    }

    /// <summary>
    /// Triggers a monologue event using either the specified SO or a direct fallback line.
    /// </summary>
    private void TriggerMonologue(MonologueEventSO monologueEvent, string defaultText, float exposureTime)
    {
        if (monologueEvent != null)
        {
            if (MonologueManager.Instance != null)
            {
                MonologueManager.Instance.TriggerMonologue(monologueEvent);
            }
        }
        else
        {
            if (MonologueManager.Instance != null)
            {
                MonologueManager.Instance.TriggerMonologueDirect(defaultText, exposureTime);
            }
            else
            {
                Debug.LogWarning($"[Shop] Monologue: {defaultText}");
            }
        }
    }

    /// <summary>
    /// Coroutine animating the shop getting smoothly expelled away from the black hole using DOTween.
    /// </summary>
    private IEnumerator Co_ExpelFromBlackHole(BlackHole blackHole)
    {
        _isExpelling = true;

        if (blackHole == null)
        {
            _isExpelling = false;
            yield break;
        }

        Vector3 blackHolePos = blackHole.transform.position;

        // Force Kinematic Rigidbody state for smooth DOTween movement
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;

        // Calculate direction away from black hole
        Vector2 direction = (transform.position - blackHolePos);
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.up;
        }
        else
        {
            direction.Normalize();
        }

        // Dynamically compute safe expulsion distance outside black hole attraction range + margin
        float currentDistance = Vector2.Distance(transform.position, blackHolePos);
        float attractRadiusOffset = 2f; // Default fallback
        var bhPhysics = blackHole.GetComponent<BlackHolePhysics>();
        if (bhPhysics != null)
        {
            attractRadiusOffset = bhPhysics.AttractRadiusOffset;
        }

        float safeDistance = blackHole.GRadius + attractRadiusOffset + _blackHoleSafetyMargin; // Attraction range + safety margin
        float expelDistance = Mathf.Max(currentDistance + 4f, safeDistance);

        Vector3 targetPos = blackHolePos + (Vector3)(direction * expelDistance);

        // Clamp target position to GameZone boundaries
        if (GameZone.Instance != null)
        {
            float radius = _gRadius;
            targetPos.x = Mathf.Clamp(targetPos.x, GameZone.Instance.MinX + radius, GameZone.Instance.MaxX - radius);
            targetPos.y = Mathf.Clamp(targetPos.y, GameZone.Instance.MinY + radius, GameZone.Instance.MaxY - radius);
        }

        // Smooth slide using DOMove
        yield return transform.DOMove(targetPos, _expelDuration)
            .SetEase(Ease.OutCubic)
            .WaitForCompletion();

        _isExpelling = false;
    }

    #endregion
}
