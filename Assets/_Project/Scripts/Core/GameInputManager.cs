using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Centralized input manager to handle clicks and prevent spam.
/// </summary>
public class GameInputManager : MonoBehaviour
{
    public static GameInputManager Instance { get; private set; }

    [SerializeField]
    private LayerMask _ballLayerMask;

    [Header("Cursor Settings")]
    [SerializeField]
    [Tooltip("The action/interaction radius for the custom cursor (in world units).")]
    private float _cursorActionRadius = 0.5f;

    [Header("Drag Settings")]
    [SerializeField]
    [Tooltip("How hard a dragged object is pulled to the mouse: the speed it gets for each unit of distance. At 50 it is on the mouse at each physics step, lower is smoother.")]
    private float _dragPull = 30f;

    [SerializeField]
    [Tooltip("Top speed of a dragged object when it touches something, in the normal view. It grows with the view. Nothing limits the speed while the way is free.")]
    private float _maxTouchSpeed = 60f;

    [Header("Multi-Selection Settings")]
    [SerializeField]
    [Tooltip("Canvas that shows the selection box. Only active while the player draws the box.")]
    private Canvas _selectionBoxCanvas;

    [SerializeField] private SelectionBoxLook _selectionBox;
    [SerializeField] private SelectionFilterSign _filterSign;
    [SerializeField]
    [Tooltip("Drawn around each selected object.")]
    private Material _highlightMaterial;

    [SerializeField]
    [Tooltip("Changes what the box takes: everything, the balls or the machines. Place of the key on a QWERTY keyboard.")]
    private Key _filterKey = Key.C;

    [Header("Keyboard")]
    [SerializeField]
    [Tooltip("Turns the machine under the mouse, or what the player holds.")]
    private Key _turnKey = Key.R;

    [SerializeField]
    [Tooltip("Brings the view back to the center. Place of the key on a QWERTY keyboard: it is A on an AZERTY one.")]
    private Key _centerKey = Key.Q;

    [SerializeField]
    [Tooltip("Shows the whole zone, then dives where the mouse is.")]
    private Key _wholeZoneKey = Key.E;

    private Camera _mainCamera;
    private Vector2 _lastMouseScreenPosition;

    // What the player looks at, for the machines: the place of the mouse in this frame, and everything with Alt
    private Vector2 _examinedPlace;
    private bool _canExamine;
    private bool _examinesAll;
    private BallShop _hoveredBallShop;

    // The drawing in the hand of the player. Null without one
    private BlueprintGhost _blueprint;

    // Control is held, and the cursor is a trash
    private bool _isTrashing;

    private bool _isSelecting;
    private Vector2 _selectionStartMousePos;
    private SelectionFilter _filter;
    private readonly List<BallEntity> _magnetBalls = new List<BallEntity>();

    // A ball on a machine is thrown away before the machine only from this close
    private const float TrashPearlRadius = 0.3f;

    // As long as the key is held: time before the second turn, then between two turns, in seconds
    private const float TurnDelay = 0.3f;
    private const float TurnPeriod = 0.09f;
    private float _nextTurn;

    // How fast the dragged balls come to the hand when they stick together, in units per second
    private const float MagnetSpeed = 12f;

    // Objects in the selection and objects in the player's hand. An object that is disabled or destroyed leaves both lists by itself.
    private readonly Dictionary<IDraggable, (SelectionHighlight highlight, HeldObjectWatcher watcher)> _selectedObjects = new Dictionary<IDraggable, (SelectionHighlight, HeldObjectWatcher)>();
    private readonly List<(IDraggable target, Rigidbody2D body, Vector2 offset, HeldObjectWatcher watcher)> _draggedObjects = new List<(IDraggable, Rigidbody2D, Vector2, HeldObjectWatcher)>();

    // Reused by the physics queries and the selection box, which run each frame
    private readonly List<Collider2D> _overlapResults = new List<Collider2D>();
    private readonly List<RaycastHit2D> _wayResults = new List<RaycastHit2D>();
    private readonly HashSet<IDraggable> _objectsInBox = new HashSet<IDraggable>();
    private readonly List<IDraggable> _objectsToDeselect = new List<IDraggable>();

    /// <summary>
    /// Raised when the player takes something, once for each object of a selection.
    /// </summary>
    public static event System.Action<IDraggable> Taken;

    /// <summary>
    /// The player has just closed a selection box, with this number of objects in it.
    /// </summary>
    public static event System.Action<int> Selected;

    /// <summary>
    /// The player has just chosen another filter for the Multi Selector.
    /// </summary>
    public static event System.Action<SelectionFilter> FilterChanged;

    /// <summary>
    /// Gets the object that is dragged alone, or null when nothing or a whole selection is dragged.
    /// </summary>
    public IDraggable CurrentDraggedObject => _draggedObjects.Count == 1 ? _draggedObjects[0].target : null;

    /// <summary>
    /// True while the menu, a rhythm game or the end of the world has the hands of the player.
    /// </summary>
    private static bool IsLocked => (MenuController.Instance != null && MenuController.Instance.IsOpen) || Pulsar.TakesInput || NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning;

    /// <summary>
    /// Gets the interaction radius around the cursor, in world units.
    /// </summary>
    public float CursorActionRadius => _cursorActionRadius;

    /// <summary>
    /// Gets the position of the real mouse on the screen, in pixels.
    /// Without a connected mouse, it is the last known position.
    /// </summary>
    private Vector2 MouseScreenPosition
    {
        get
        {
            if (Mouse.current != null)
            {
                Vector2 position = Mouse.current.position.ReadValue();
                if (!float.IsNaN(position.x) && !float.IsNaN(position.y))
                {
                    _lastMouseScreenPosition = position;
                }
            }
            return _lastMouseScreenPosition;
        }
    }

    private void Awake()
    { 
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _mainCamera = Camera.main; // TODO: STOP USING CAMERA.MAIN, CACHE THAT IN A SINGLETON OR PASS IT VIA INSPECTOR
        _selectionBoxCanvas.worldCamera = _mainCamera;
        _filterSign.SetCamera(_mainCamera);
    }

    private void Update()
    {
        _canExamine = !IsLocked && !CreativeMode.IsPointerOnPanel;
        _examinesAll = !IsLocked && Keyboard.current != null && Keyboard.current.altKey.isPressed;
        _examinedPlace = GetCursorWorldPosition();
        UpdateTrash();

        if (IsLocked)
        {
            ReleaseEverything();
            if (NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning) _filterSign.Show(false, _filter);
            return;
        }

        if (!MultiSelectorMachine.IsAnyActive)
        {
            ClearSelection();
        }
        UpdateFilter();
        UpdateView();
        UpdateTurn();

        UpdateHoverState();

        if (_isSelecting)
        {
            UpdateSelectionBox();
        }
    }

    private void FixedUpdate()
    {
        if (_filter == SelectionFilter.Balls && !_isSelecting && _selectedObjects.Count > 1) PullSelectionTogether();

        // Aims again before each physics step: with several steps in a slow frame, an old speed would carry the object past the mouse
        Vector2 cursorPos = GetCursorWorldPosition();
        foreach (var (target, body, offset, _) in _draggedObjects)
        {
            target.OnDragUpdate(GetDragVelocity(body, cursorPos + offset));
        }
    }

    private void OnDisable()
    {
        ClearHoveredSlot();
        ReleaseEverything();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // The release of the button is not seen while the player is in another window
        if (!hasFocus)
        {
            EndSelectionBox();
            ForceDrop();
        }
    }

    public void OnClick(InputAction.CallbackContext context)
    {
        if (IsLocked) return;
        if (_isSelecting || _draggedObjects.Count > 1 || CreativeMode.IsPointerOnPanel) return;

        if (context.performed)
        {
            // If crafting is active, route the click ONLY to the crafting system
            if (CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting)
            {
                GameCursor.Instance?.PlayClickAnimation();
                CraftingManager.Instance.OnClickSelection();
                return;
            }

            if (_blueprint != null)
            {
                GameCursor.Instance?.PlayClickAnimation();
                if (_blueprint.TryBuild()) _blueprint = null;
                return;
            }

            if (_draggedObjects.Count == 0)
            {
                GameCursor.Instance?.PlayClickAnimation();
                if (_isTrashing) ThrowAway();
                else HandleClick();
            }
        }
    }

    /// <summary>
    /// Handles the Drag input action. Starts or ends the drag of one object or of the selection, or the selection box with Shift.
    /// </summary>
    public void OnDrag(InputAction.CallbackContext context)
    {
        if (IsLocked) return;

        // Allow dragging even in crafting mode
        if (context.performed)
        {
            if (CreativeMode.IsPointerOnPanel) return;

            // The other button puts the drawing back
            if (_blueprint != null)
            {
                DropBlueprint();
                return;
            }

            bool isShiftPressed = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            if (isShiftPressed && MultiSelectorMachine.IsAnyActive)
            {
                StartSelectionBox();
            }
            else
            {
                StartDragUnderCursor();
            }
        }
        else if (context.canceled)
        {
            EndSelectionBox();
            ForceDrop();
        }
    }

    /// <summary>
    /// Handles the Scroll input action. Rotates the currently dragged object or zooms the camera.
    /// </summary>
    public void OnScroll(InputAction.CallbackContext context)
    {
        if (IsLocked) return;
        if (CreativeMode.IsPointerOnPanel) return;

        if (context.performed)
        {
            float scrollValue = 0f;
            if (context.valueType == typeof(Vector2))
            {
                scrollValue = context.ReadValue<Vector2>().y;
            }
            else
            {
                scrollValue = context.ReadValue<float>();
            }

            // With an empty hand, scroll zooms the camera
            if (!TurnHeldThing(scrollValue)) CameraController.Instance?.AdjustZoom(scrollValue, GetCursorWorldPosition());
        }
    }

    /// <summary>
    /// Turns the drawing or the object in the hand of the player.
    /// </summary>
    /// <param name="side">Above 0 to turn counterclockwise.</param>
    /// <returns>False if the player does not hold one.</returns>
    private bool TurnHeldThing(float side)
    {
        if (_blueprint != null) _blueprint.Turn(side);
        else if (CurrentDraggedObject != null) CurrentDraggedObject.OnDragRotate(side);
        else return false;

        return true;
    }

    /// <summary>
    /// The key turns what the player holds, or the machine under the mouse without taking it. Held, it goes on.
    /// </summary>
    private void UpdateTurn()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[_turnKey].isPressed) return;

        bool isFirst = keyboard[_turnKey].wasPressedThisFrame;
        if (!isFirst && Time.time < _nextTurn) return;

        _nextTurn = Time.time + (isFirst ? TurnDelay : TurnPeriod);
        bool isCrafting = CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting;
        if (isCrafting || TurnHeldThing(-1f) || _draggedObjects.Count > 0 || !_canExamine) return;

        MachineEntity machine = FindClosestTarget<MachineEntity>(_examinedPlace, _cursorActionRadius, ~0);
        if (machine != null) machine.TurnInPlace(-1f);
    }

    /// <summary>
    /// Moves the view with the keyboard. The keys are places on the keyboard: WASD is ZQSD on an AZERTY one.
    /// </summary>
    private void UpdateView()
    {
        Keyboard keyboard = Keyboard.current;
        CameraController view = CameraController.Instance;
        if (keyboard == null || view == null) return;

        Vector2 direction = Vector2.zero;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction.x++;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction.x--;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) direction.y++;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) direction.y--;
        view.Slide(direction.normalized);

        if (keyboard[_centerKey].wasPressedThisFrame) view.ShowCenter();
        else if (keyboard[_wholeZoneKey].wasPressedThisFrame) view.ToggleWholeZone(_examinedPlace);
    }

    public void OnCraft(InputAction.CallbackContext context)
    {
        if (IsLocked) return;

        if (context.performed)
        {
            // Toggle mode: if it was hold, now it's toggle.
            // We only care about performed for toggle.
            bool newState = !(CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting);
            CraftingManager.Instance?.OnCraftInput(newState);
        }
    }

    public void OnCodex(InputAction.CallbackContext context)
    {
        if (IsLocked) return;

        if (context.performed)
        {
            //Open Condex UI
        }
    }

    /// <summary>
    /// Scans around the custom cursor to detect clickable entities (slots, balls, shop, or machines).
    /// </summary>
    private void HandleClick()
    {
        Vector2 cursorPos = GetCursorWorldPosition();

        // 1. Check for BallShop slot click first (only registers if slot is fully interactive/spawned)
        BallShop ballShop = FindClosestTarget<BallShop>(cursorPos, _cursorActionRadius, ~0);
        if (ballShop != null && ballShop.ParentShop != null)
        {
            if (ballShop.IsInteractive)
            {
                ballShop.ParentShop.OnBallSelected(ballShop);
                return;
            }
        }

        // 2. Check for a timer, then for a free place of a pearl: it slides there
        if (BeatPearl.ClickTimer(cursorPos) || BeatPearl.MoveTo(cursorPos)) return;

        // 3. Check for BallEntity click
        BallEntity ball = FindClosestTarget<BallEntity>(cursorPos, _cursorActionRadius, _ballLayerMask);
        if (ball != null)
        {
            ball.ReceiveClick();
            return;
        }

        // 4. Check for the machine of the blueprints
        BlueprintMachine plan = FindClosestTarget<BlueprintMachine>(cursorPos, _cursorActionRadius, ~0);
        if (plan != null)
        {
            UseBlueprint(plan);
            return;
        }

        // 5. Check for Shop click to toggle its interface
        Shop shop = FindClosestTarget<Shop>(cursorPos, _cursorActionRadius, ~0);
        if (shop != null)
        {
            shop.ToggleShopActiveState();
            return;
        }

        // 6. A machine turns off, or on again
        MachineEntity machine = FindClosestTarget<MachineEntity>(cursorPos, _cursorActionRadius, ~0);
        if (machine != null)
        {
            if (machine.HasSwitch) Switch(machine, !machine.IsOn);
            return;
        }

        // 7. Nothing feels it
        BlackHole hole = FindAnyObjectByType<BlackHole>();
        if (hole != null) hole.Poke(cursorPos);
    }

    /// <summary>
    /// Turns a machine on or off. When it is in the selection, every selected machine follows it.
    /// </summary>
    private void Switch(MachineEntity machine, bool isOn)
    {
        machine.IsOn = isOn;
        if (!_selectedObjects.ContainsKey(machine)) return;

        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            // Without its Multi Selector, the selection would be lost
            if (selected is MachineEntity { HasSwitch: true } other && !(other is MultiSelectorMachine)) other.IsOn = isOn;
        }
    }

    #region Helpers
    /// <summary>
    /// Tells if the player looks at a place: the mouse is near it, or Alt is held.
    /// </summary>
    public bool IsExamining(Vector2 place, float radius)
    {
        return _examinesAll || _canExamine && (_examinedPlace - place).sqrMagnitude < radius * radius;
    }

    /// <summary>
    /// Returns the world position of the real mouse, where the player points.
    /// The drawn cursor follows it with a small delay, so its own position is only good for visuals.
    /// </summary>
    public Vector2 GetCursorWorldPosition()
    {
        return _mainCamera.ScreenToWorldPoint(MouseScreenPosition);
    }

    /// <summary>
    /// Scans a circular area around the center and returns the closest active component of type T.
    /// </summary>
    public T FindClosestTarget<T>(Vector2 center, float radius, LayerMask mask) where T : class
    {
        Physics2D.OverlapCircle(center, radius, CreateFilter(mask), _overlapResults);

        T closestComponent = null;
        float closestDist = float.MaxValue;

        foreach (var col in _overlapResults)
        {
            // Exclude proxy colliders from being targets (since they only forward collision events)
            if (col.TryGetComponent(out MachineColliderProxy _)) continue;

            T comp = col.GetComponentInParent<T>();
            if (comp != null)
            {
                // Check active state
                if (comp is MonoBehaviour mb && (!mb.gameObject.activeInHierarchy || !mb.enabled))
                {
                    continue;
                }

                // Exclude BallShop slots that are actively hiding/retracting
                if (comp is BallShop bs && bs.IsHiding)
                {
                    continue;
                }

                float dist = Vector2.Distance(center, col.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestComponent = comp;
                }
            }
        }
        return closestComponent;
    }

    /// <summary>
    /// Filter by layer that finds triggers as the project settings say, like the other physics queries.
    /// </summary>
    private static ContactFilter2D CreateFilter(LayerMask mask)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
        filter.SetLayerMask(mask);
        return filter;
    }

    /// <summary>
    /// Scans for the closest BallShop slot under the custom cursor and updates its hover state.
    /// </summary>
    private void UpdateHoverState()
    {
        if (_draggedObjects.Count > 0)
        {
            ClearHoveredSlot();
            return;
        }

        Vector2 cursorPos = GetCursorWorldPosition();
        
        // Find closest BallShop slot within the cursor action radius
        BallShop closestBallShop = FindClosestTarget<BallShop>(cursorPos, _cursorActionRadius, ~0);

        if (closestBallShop != _hoveredBallShop)
        {
            ClearHoveredSlot();
            _hoveredBallShop = closestBallShop;

            if (_hoveredBallShop != null)
            {
                _hoveredBallShop.SetHovered(true);
            }
        }
    }

    /// <summary>
    /// Clears the currently tracked hovered BallShop slot and resets its hover visual.
    /// Called when a successful purchase retracts the slots.
    /// </summary>
    public void ClearHoveredSlot()
    {
        if (_hoveredBallShop != null)
        {
            _hoveredBallShop.SetHovered(false);
            _hoveredBallShop = null;
        }
    }
    #endregion

    #region Blueprint
    /// <summary>
    /// With a selection, the machine scans it. Without one, it gives its drawing to the hand.
    /// </summary>
    private void UseBlueprint(BlueprintMachine plan)
    {
        if (_selectedObjects.Count > 0)
        {
            if (plan.Scan(_selectedObjects.Keys)) ClearSelection();
        }
        else if (plan.Drawing.IsEmpty) plan.Refuse();
        else _blueprint = BlueprintGhost.Create(plan);
    }

    private void DropBlueprint()
    {
        if (_blueprint != null) Destroy(_blueprint.gameObject);
        _blueprint = null;
    }
    #endregion

    #region Trash
    /// <summary>
    /// The cursor is a trash as long as Control is held with an empty hand. Its lid opens over what it can take.
    /// </summary>
    private void UpdateTrash()
    {
        bool isCrafting = CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting;
        if (isCrafting) DropBlueprint();
        bool isControlPressed = Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;
        _isTrashing = isControlPressed && !isCrafting && _blueprint == null && !IsLocked && !_isSelecting && _draggedObjects.Count == 0 && !CreativeMode.IsPointerOnPanel;

        GameCursor cursor = GameCursor.Instance;
        if (cursor == null) return;

        cursor.SetMode(isCrafting ? CursorMode.Craft : _isTrashing ? CursorMode.Trash : CursorMode.Normal);
        cursor.SetTrashOpen(_isTrashing && (BeatPearl.IsAt(_examinedPlace, TrashPearlRadius) || FindTrash(_examinedPlace) != null));
    }

    /// <summary>
    /// Finds what a click with the trash removes: what a drag would take there. Null if it must stay.
    /// </summary>
    private IDraggable FindTrash(Vector2 place)
    {
        IDraggable target = FindClosestTarget<IDraggable>(place, _cursorActionRadius, ~0);
        if (Trash.CanTake(target)) return target;

        // A ball inside a machine: the machine
        target = target is BallEntity { IsProcessing: true } ? FindClosestTarget<MachineEntity>(place, _cursorActionRadius, ~0) : null;
        return Trash.CanTake(target) ? target : null;
    }

    /// <summary>
    /// Throws away what is under the cursor, with the whole selection if it is part of it.
    /// </summary>
    private void ThrowAway()
    {
        Vector2 place = GetCursorWorldPosition();
        IDraggable target = BeatPearl.TakeAt(place, TrashPearlRadius);
        target ??= FindTrash(place);
        if (target == null) return;

        if (!_selectedObjects.ContainsKey(target))
        {
            Trash.Throw(target);
            return;
        }

        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            if (Trash.CanTake(selected)) Trash.Throw(selected);
        }
    }
    #endregion

    #region Drag Logic
    /// <summary>
    /// Drags the object under the cursor, with the whole selection if it is part of it.
    /// </summary>
    private void StartDragUnderCursor()
    {
        Vector2 cursorPos = GetCursorWorldPosition();

        // A pearl is a part of its machine, without collider: it comes out as a ball
        IDraggable target = BeatPearl.TakeAt(cursorPos, _cursorActionRadius);
        target ??= FindClosestTarget<IDraggable>(cursorPos, _cursorActionRadius, ~0);

        if (target != null && _selectedObjects.ContainsKey(target))
        {
            foreach (IDraggable selected in _selectedObjects.Keys)
            {
                StartDrag(selected, (Vector2)((Component)selected).transform.position - cursorPos);
            }
            return;
        }

        // Empty space or an object out of the selection: deselect all
        ClearSelection();
        if (target != null && StartDrag(target, Vector2.zero))
        {
            GameCursor.Instance?.SetDragAnimation(true);
        }
    }

    /// <summary>
    /// Puts one object in the player's hand, in place of what it holds.
    /// </summary>
    /// <returns>False if the object refuses.</returns>
    public bool Hold(IDraggable target)
    {
        ReleaseEverything();
        if (!StartDrag(target, Vector2.zero)) return false;

        GameCursor.Instance?.SetDragAnimation(true);
        return true;
    }

    /// <summary>
    /// Puts an object in the player's hand, if it accepts.
    /// </summary>
    private bool StartDrag(IDraggable target, Vector2 offset)
    {
        Taken?.Invoke(target);
        if (!target.OnDragStart()) return false;

        Component component = (Component)target;
        _draggedObjects.Add((target, component.GetComponent<Rigidbody2D>(), offset, HeldObjectWatcher.Watch(component, () => ForceDrop(target))));
        return true;
    }

    /// <summary>
    /// Speed that brings a dragged object to the hand. Nothing slows it down on a free way.
    /// It stops short of what it meets, then touches it slowly enough to push it and not to throw it away.
    /// </summary>
    private Vector2 GetDragVelocity(Rigidbody2D body, Vector2 hand)
    {
        Vector2 velocity = (hand - body.position) * _dragPull;
        float touchSpeed = _maxTouchSpeed * Mathf.Max(1f, CameraController.ViewScale);
        float speed = velocity.magnitude;
        if (speed <= touchSpeed) return velocity;

        float freeSpeed = GetFreeDistance(body, velocity, speed * Time.fixedDeltaTime) / Time.fixedDeltaTime;
        return velocity * (Mathf.Min(speed, Mathf.Max(touchSpeed, freeSpeed)) / speed);
    }

    /// <summary>
    /// Distance a dragged object can move before it touches something the player does not hold. At most the given distance.
    /// </summary>
    private float GetFreeDistance(Rigidbody2D body, Vector2 direction, float distance)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(body.gameObject.layer) & ~body.excludeLayers);
        body.Cast(direction, filter, _wayResults, distance);

        foreach (RaycastHit2D hit in _wayResults)
        {
            if (hit.distance < distance && !IsDragged(hit.rigidbody)) distance = hit.distance;
        }
        return distance;
    }

    private bool IsDragged(Rigidbody2D body)
    {
        foreach (var dragged in _draggedObjects)
        {
            if (dragged.body == body) return true;
        }
        return false;
    }

    /// <summary>
    /// Ends the drag of an object, or of every dragged object when none is given.
    /// Does nothing for an object that is not dragged.
    /// Can be called externally by machines claiming a ball.
    /// </summary>
    public void ForceDrop(IDraggable specificObject = null)
    {
        if (_draggedObjects.Count == 0) return;

        for (int i = _draggedObjects.Count - 1; i >= 0; i--)
        {
            var (target, _, _, watcher) = _draggedObjects[i];
            if (specificObject != null && target != specificObject) continue;

            _draggedObjects.RemoveAt(i);
            watcher.StopWatching();
            target.OnDragEnd();
        }

        if (_draggedObjects.Count == 0)
        {
            GameCursor.Instance?.SetDragAnimation(false);
        }
    }

    /// <summary>
    /// Lets go of everything the player holds: dragged objects, selection box and selection.
    /// </summary>
    private void ReleaseEverything()
    {
        DropBlueprint();
        ForceDrop();
        ClearSelection();
    }
    #endregion

    #region Multi-Selection Logic
    private void StartSelectionBox()
    {
        _isSelecting = true;
        _selectionStartMousePos = MouseScreenPosition;
        _selectionBox.Open();
    }

    /// <summary>
    /// Fits the box between its start corner and the mouse, and selects the objects inside.
    /// </summary>
    private void UpdateSelectionBox()
    {
        Vector2 minCorner = Vector2.Min(_selectionStartMousePos, MouseScreenPosition);
        Vector2 maxCorner = Vector2.Max(_selectionStartMousePos, MouseScreenPosition);

        bool startsRight = _selectionStartMousePos.x > MouseScreenPosition.x;
        bool startsUp = _selectionStartMousePos.y > MouseScreenPosition.y;
        _selectionBox.Fit(_mainCamera.ScreenToViewportPoint(minCorner), _mainCamera.ScreenToViewportPoint(maxCorner), startsRight, startsUp);

        SelectObjectsBetween(_mainCamera.ScreenToWorldPoint(minCorner), _mainCamera.ScreenToWorldPoint(maxCorner));
    }

    private void EndSelectionBox()
    {
        if (!_isSelecting) return;

        _isSelecting = false;
        _selectionBox.Close();
        Selected?.Invoke(_selectedObjects.Count);
    }

    /// <summary>
    /// The key goes to the next filter. What it does not take leaves the selection.
    /// </summary>
    private void UpdateFilter()
    {
        bool isCrafting = CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting;
        if (MultiSelectorMachine.IsAnyActive && !isCrafting && Keyboard.current != null && Keyboard.current[_filterKey].wasPressedThisFrame)
        {
            _filter = _filter.GetNext();
            foreach (IDraggable selected in _selectedObjects.Keys)
            {
                if (!_filter.Takes(selected)) _objectsToDeselect.Add(selected);
            }
            DeselectListedObjects();
            FilterChanged?.Invoke(_filter);
        }
        _filterSign.Show(MultiSelectorMachine.IsAnyActive, _filter);
    }

    /// <summary>
    /// With the filter of the balls, the selected ones stick together: around their middle, or around the hand.
    /// </summary>
    private void PullSelectionTogether()
    {
        _magnetBalls.Clear();
        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            // What a machine or the black hole holds stays with it
            if (selected is BallEntity ball && !ball.IsProcessing && !ball.IsAttracted && !ball.IsDuplicating) _magnetBalls.Add(ball);
        }
        if (_magnetBalls.Count < 2) return;

        if (_draggedObjects.Count == 0)
        {
            SelectionMagnet.Gather(_magnetBalls);
            return;
        }

        float reach = SelectionMagnet.GetReach(_magnetBalls);
        for (int i = 0; i < _draggedObjects.Count; i++)
        {
            var (target, body, offset, watcher) = _draggedObjects[i];
            float distance = offset.magnitude;
            if (distance > reach) _draggedObjects[i] = (target, body, offset / distance * Mathf.MoveTowards(distance, reach, MagnetSpeed * Time.fixedDeltaTime), watcher);
        }
    }

    /// <summary>
    /// Makes the selection match the objects in a world area.
    /// </summary>
    private void SelectObjectsBetween(Vector2 minCorner, Vector2 maxCorner)
    {
        Physics2D.OverlapArea(minCorner, maxCorner, CreateFilter(~0), _overlapResults);

        _objectsInBox.Clear();
        foreach (var col in _overlapResults)
        {
            // Skip proxy colliders
            if (col.TryGetComponent(out MachineColliderProxy _)) continue;

            IDraggable draggable = col.GetComponentInParent<IDraggable>();
            if (draggable == null || !((MonoBehaviour)draggable).isActiveAndEnabled) continue;

            if (!_filter.Takes(draggable)) continue;

            // Exclude NightmareBall
            if (draggable is BallEntity ball && ball.Behavior is NightmareBall) continue;

            _objectsInBox.Add(draggable);
        }

        // Remove things no longer in selection
        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            if (!_objectsInBox.Contains(selected)) _objectsToDeselect.Add(selected);
        }
        DeselectListedObjects();

        // Add new things
        foreach (IDraggable draggable in _objectsInBox)
        {
            if (!_selectedObjects.ContainsKey(draggable)) Select(draggable);
        }
    }

    private void Select(IDraggable target)
    {
        Component component = (Component)target;
        SelectionHighlight highlight = component.gameObject.AddComponent<SelectionHighlight>();
        highlight.Setup(_highlightMaterial);
        _selectedObjects.Add(target, (highlight, HeldObjectWatcher.Watch(component, () => Deselect(target))));
    }

    /// <summary>
    /// Takes an object out of the selection. If it is dragged with the selection, its drag ends too.
    /// </summary>
    private void Deselect(IDraggable target)
    {
        ForceDrop(target);

        _selectedObjects.Remove(target, out var selected);
        selected.watcher.StopWatching();
        Destroy(selected.highlight);
    }

    private void DeselectListedObjects()
    {
        foreach (IDraggable target in _objectsToDeselect)
        {
            Deselect(target);
        }
        _objectsToDeselect.Clear();
    }

    /// <summary>
    /// Closes the selection box and deselects every object. The ones being dragged are dropped.
    /// </summary>
    public void ClearSelection()
    {
        EndSelectionBox();
        _objectsToDeselect.AddRange(_selectedObjects.Keys);
        DeselectListedObjects();
    }
    #endregion
}
