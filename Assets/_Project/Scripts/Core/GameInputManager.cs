using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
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

    [SerializeField]
    [Tooltip("Opens the journal on what is under the mouse, then closes it.")]
    private Key _journalKey = Key.F;

    [SerializeField]
    [Tooltip("Shows where the balls will go, or hides it.")]
    private Key _ghostKey = Key.G;

    [SerializeField]
    [Tooltip("Turns the machine under the mouse off, or on again.")]
    private Key _powerKey = Key.V;

    private Camera _mainCamera;
    private Vector2 _lastMouseScreenPosition;

    // What the player looks at, for the machines: the place of the mouse in this frame, and everything with Alt
    private Vector2 _examinedPlace;
    private bool _canExamine;
    private bool _examinesAll;
    private BallShop _hoveredBallShop;

    // The drawing in the hand of the player. Null without one
    private BlueprintGhost _blueprint;

    private readonly DragGhost _ghost = new DragGhost();

    // What goes over the machines because Alt is held
    private Rigidbody2D _crossingBall;
    private MachineEntity _crossingMachine;

    // Control is held, and the cursor is a trash
    private bool _isTrashing;

    // With the new controls, the left button clicks or takes: until the mouse moves, nobody knows which one. This is what was under it
    private bool _isPressing;
    private bool _pressesModules;
    private float _pressTime;
    private Vector2 _pressScreenPosition;
    private Vector2 _pressPlace;
    private Vector2 _pressGrip;
    private IDraggable _pressTarget;
    private BallEntity _pressBall;

    // The left button holds what is in the hand
    private bool _clickHolds;

    // Move of the mouse that turns a click into a drag, in pixels of a 1080p screen. A ball is also taken after this time, in seconds: it can move alone
    private const float DragDistance = 7f;
    private const float HoldTime = 0.18f;
    private const float ClickDistance = 26f;

    // How many times larger or smaller the reach of the mouse gets, to look the same at every zoom
    private const float SmallestReach = 0.6f;
    private const float LargestReach = 4f;

    // The edge of the screen that slides the view: its width for a height of 1, the wait in seconds, and its part of the speed of the keyboard
    private const float EdgeWidth = 0.06f;
    private const float EdgeDelay = 0.2f;
    private const float EdgeSpeed = 0.75f;
    private float _edgeTime;

    // Between two things under the mouse, the one with the closest middle wins
    private const float CenterWeight = 0.01f;

    // Pull of the hand with the new controls, then of the place where things go back
    private const float HandPull = 45f;
    private const float HomePull = 16f;

    // Where each object of the hand was. They all go there when the player changes his mind
    private readonly List<UndoHistory.Home> _homes = new List<UndoHistory.Home>();
    private bool _goesHome;
    private float _homeEnd;
    private const float HomeDuration = 0.5f;
    private const float HomeDistance = 0.02f;

    private readonly UndoHistory _history = new UndoHistory();
    private readonly HoverHint _hint = new HoverHint();
    private readonly GhostBalls _ghostBalls = new GhostBalls();

    private bool _isSelecting;
    private Vector2 _selectionStartMousePos;
    private SelectionFilter _filter;
    private readonly List<BallEntity> _magnetBalls = new List<BallEntity>();
    private readonly MagnetThrow _magnetThrow = new MagnetThrow();

    // A ball on a machine is thrown away before the machine only from this close
    private const float TrashPearlRadius = 0.3f;

    // As long as the key is held: time before the second turn, then between two turns, in seconds
    private const float TurnDelay = 0.3f;
    private const float TurnPeriod = 0.09f;

    // Small wave when a machine turns on, or off
    private const float SwitchWave = 0.35f;
    private static readonly Color SwitchOnColor = new Color(1f, 0.92f, 0.5f);
    private static readonly Color SwitchOffColor = new Color(0.35f, 0.4f, 0.6f);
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
    /// The player lets go of everything he holds, with the speed of the fastest thing. Not when something takes it from his hand.
    /// </summary>
    public static event System.Action<IReadOnlyList<IDraggable>, float> Released;

    /// <summary>
    /// True while the player holds nothing and takes nothing.
    /// </summary>
    public static bool IsHandFree => Instance == null || Instance._draggedObjects.Count == 0 && Instance._blueprint == null && !Instance._isPressing && !Instance._isSelecting;

    /// <summary>
    /// The player has just closed a selection box, with this number of objects in it.
    /// </summary>
    public static event System.Action<int> Selected;

    /// <summary>
    /// The player has just turned several selected machines off or on together.
    /// </summary>
    public static event System.Action SelectionSwitched;

    /// <summary>
    /// How many selected machines the key can turn off.
    /// </summary>
    public int SelectedMachines
    {
        get
        {
            int count = 0;
            foreach (IDraggable selected in _selectedObjects.Keys)
            {
                if (CanSwitchInGroup(selected, out _)) count++;
            }
            return count;
        }
    }

    /// <summary>
    /// The player has just chosen another filter for the Multi Selector.
    /// </summary>
    public static event System.Action<SelectionFilter> FilterChanged;

    /// <summary>
    /// Gets the object that is dragged alone, or null when nothing or a whole selection is dragged.
    /// </summary>
    public IDraggable CurrentDraggedObject => _draggedObjects.Count == 1 && !_goesHome ? _draggedObjects[0].target : null;

    /// <summary>
    /// True while a whole selection is in the hand of the player.
    /// </summary>
    public static bool DragsMany => Instance != null && Instance._draggedObjects.Count > 1;

    /// <summary>
    /// True if there are machines among several dragged objects. They touch each other everywhere: as solid bodies, a few dozens are enough to freeze the game.
    /// </summary>
    private bool DragsFactory => _draggedObjects.Count > 1 && _draggedObjects.Exists(dragged => dragged.target is MachineEntity);

    /// <summary>
    /// True if the player asked for the first controls of the game.
    /// </summary>
    private static bool IsClassic => GameSettings.Get(SettingId.Controls) == GameSettings.ClassicControls;

    /// <summary>
    /// True while the player holds objects or a drawing.
    /// </summary>
    private bool IsHolding => _blueprint != null || _draggedObjects.Count > 0 && !_goesHome;

    private static bool IsCrafting => CraftingManager.Instance != null && CraftingManager.Instance.IsCrafting;

    /// <summary>
    /// True while the menu, a rhythm game or the end of the world has the hands of the player.
    /// </summary>
    private static bool IsLocked => (MenuController.Instance != null && MenuController.Instance.IsOpen) || Pulsar.TakesInput || NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning || RainbowBirth.IsRunning;

    /// <summary>
    /// True while Alt is held: the player puts the modules on the machines, moves them and takes them back. Without it, he cannot do it by mistake.
    /// </summary>
    public static bool HandlesModules => Instance != null && Instance._examinesAll;

    /// <summary>
    /// Gets the interaction radius around the cursor, in world units.
    /// </summary>
    public float CursorActionRadius => IsClassic ? _cursorActionRadius : _cursorActionRadius * Mathf.Clamp(CameraController.ViewScale, SmallestReach, LargestReach);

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

    private static bool IsMenuOpen => MenuController.Instance != null && MenuController.Instance.IsOpen;

    private void Update()
    {
        _canExamine = !IsLocked && !CreativeMode.IsPointerOnPanel;
        _examinesAll = !IsLocked && Keyboard.current != null && Keyboard.current.altKey.isPressed;
        _examinedPlace = GetCursorWorldPosition();
        UpdateTrash();
        UpdateJournal();

        if (IsLocked)
        {
            ReleaseEverything();
            if (NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning || RainbowBirth.IsRunning || IsMenuOpen) _filterSign.Show(false, _filter);
            return;
        }

        if (!MultiSelectorMachine.IsAnyActive)
        {
            ClearSelection();
        }
        UpdateFilter();
        UpdateView();
        UpdateTurn();
        UpdateGhost();
        UpdatePower();
        UpdateUndo();
        UpdatePress();

        UpdateHoverState();

        if (_isSelecting)
        {
            UpdateSelectionBox();
        }
    }

    private void LateUpdate()
    {
        UpdateCrossing();
        _ghost.Show();
        _ghostBalls.Show();
        _hint.Show(FindHinted());
    }

    private void FixedUpdate()
    {
        _ghost.Step();
        if (SticksTogether) PullSelectionTogether();
        else _magnetThrow.Stop();

        // Aims again before each physics step: with several steps in a slow frame, an old speed would carry the object past the mouse
        if (_goesHome && IsHome())
        {
            SettleHome();
            return;
        }

        Vector2 cursorPos = _goesHome ? Vector2.zero : GetCursorWorldPosition();
        foreach (var (target, body, offset, _) in _draggedObjects)
        {
            target.OnDragUpdate(GetDragVelocity(body, cursorPos + offset));
        }
    }

    private void OnDisable()
    {
        _hint.Hide();
        _ghostBalls.Hide();
        ClearHoveredSlot();
        ReleaseEverything();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // The release of the button is not seen while the player is in another window
        if (!hasFocus)
        {
            _isPressing = false;
            EndSelectionBox();
            ForceDrop();
        }
    }

    public void OnClick(InputAction.CallbackContext context)
    {
        if (IsLocked) return;
        if (context.canceled) ReleasePress();
        if (_goesHome || _isPressing || _isSelecting || _draggedObjects.Count > 1 || CreativeMode.IsPointerOnPanel) return;

        if (context.performed)
        {
            if (_blueprint != null && !IsCrafting)
            {
                GameCursor.Instance?.PlayClickAnimation();
                if (_blueprint.TryBuild()) _blueprint = null;
                return;
            }

            // While crafting, a click works even with a ball in the hand
            if (_draggedObjects.Count > 0 && !(IsClassic && IsCrafting)) return;

            GameCursor.Instance?.PlayClickAnimation();
            if (_isTrashing) ThrowAway();
            else
            {
                Press();
                if (IsClassic) Click();
            }
        }
    }

    #region Press
    /// <summary>
    /// Remembers what is under the mouse: a ball can leave before the button does.
    /// </summary>
    private void Press()
    {
        _isPressing = true;
        _pressesModules = HandlesModules;
        _pressTime = Time.time;
        _pressScreenPosition = MouseScreenPosition;
        _pressPlace = GetCursorWorldPosition();
        _pressTarget = FindTaken(_pressPlace);
        _pressGrip = _pressTarget != null ? (Vector2)((Component)_pressTarget).transform.position - _pressPlace : Vector2.zero;

        // Out of the crafts, a click on a ball inside a machine is for the machine
        _pressBall = FindClosestTarget<BallEntity>(_pressPlace, CursorActionRadius, _ballLayerMask);
        if (!IsClassic && !IsCrafting && _pressBall != null && _pressBall.IsProcessing) _pressBall = null;
    }

    /// <summary>
    /// The press becomes a drag once the mouse has moved enough.
    /// </summary>
    private void UpdatePress()
    {
        if (!_isPressing) return;

        bool hasMoved = Vector2.Distance(MouseScreenPosition, _pressScreenPosition) > DragDistance * Screen.height / 1080f;
        if (!hasMoved && (_pressBall == null || Time.time - _pressTime < HoldTime)) return;

        _isPressing = false;
        bool canBox = MultiSelectorMachine.IsAnyActive;
        bool isBoxForced = canBox && Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        IDraggable target = _pressesModules && !isBoxForced ? BeatPearl.TakeAt(_pressPlace, CursorActionRadius) : null;
        if (target != null) _pressGrip = Vector2.zero;
        target ??= _pressTarget;
        if (target == null || isBoxForced)
        {
            ClearSelection();
            if (canBox) StartSelectionBox(_pressScreenPosition);
        }
        else if (IsThere(target))
        {
            Take(target, _pressPlace, _pressGrip);
            _clickHolds = true;
        }
    }

    /// <summary>
    /// The left button goes up: it was a click, or the end of a drag.
    /// </summary>
    private void ReleasePress()
    {
        if (IsClassic) return;

        if (_isPressing) Click();
        else if (_isSelecting) EndSelectionBox();
        else if (_clickHolds)
        {
            // The hand of a player who clicks fast also moves a little
            bool isClick = _pressBall != null && ReferenceEquals(_pressBall, _pressTarget) && Time.time - _pressTime < HoldTime
                && Vector2.Distance(MouseScreenPosition, _pressScreenPosition) < ClickDistance * Screen.height / 1080f;
            ForceDrop();
            if (isClick) Click();
        }
        _clickHolds = false;
    }

    private void Click()
    {
        _isPressing = false;
        if (!(_pressBall is null) && !IsThere(_pressBall)) return;

        if (IsCrafting) CraftingManager.Instance.OnClickSelection(_pressPlace, _pressBall);
        else HandleClick(_pressPlace, _pressBall);
    }

    private static bool IsThere(IDraggable target) => target is MonoBehaviour thing && thing != null && thing.isActiveAndEnabled;

    /// <summary>
    /// Finds what a drag takes at a place. Null if there is nothing.
    /// </summary>
    private IDraggable FindTaken(Vector2 place)
    {
        IDraggable target = FindClosestTarget<IDraggable>(place, CursorActionRadius, ~0);
        if (IsClassic || !(target is BallEntity { IsProcessing: true } ball)) return target;
        if (IsCrafting && CraftingManager.Instance.IsBallSelected(ball)) return target;

        // A ball inside a machine: the machine
        MachineEntity machine = FindClosestTarget<MachineEntity>(place, CursorActionRadius, ~0);
        return machine != null ? machine : target;
    }

    /// <summary>
    /// Finds what the game lights up because a drag would take it now.
    /// </summary>
    private IDraggable FindHinted()
    {
        if (IsClassic || IsLocked || !_canExamine || _isSelecting || _isTrashing || _blueprint != null || _hoveredBallShop != null || IsCrafting || _draggedObjects.Count > 0) return null;

        IDraggable target = _isPressing ? _pressTarget : FindTaken(_examinedPlace);
        if (!IsThere(target) || _selectedObjects.ContainsKey(target)) return null;
        return target is BallEntity ball && (ball.IsUnmovable || ball.IsProcessing || ball.IsDuplicating) ? null : target;
    }
    #endregion

    #region Undo
    /// <summary>
    /// Ctrl and Z take back the last move, the last turn or what the trash took. Z is the letter of the player, wherever it is on his keyboard.
    /// </summary>
    private void UpdateUndo()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.ctrlKey.isPressed || _draggedObjects.Count > 0 || _isPressing || _isSelecting || _blueprint != null || IsCrafting) return;

        KeyControl key = keyboard.FindKeyOnCurrentKeyboardLayout("z") ?? keyboard.zKey;
        if (!key.wasPressedThisFrame) return;

        if (!_history.TryUndo(out List<UndoHistory.Home> homes))
        {
            GameCursor.Instance?.PlayRefusal();
            return;
        }
        if (homes == null) return;

        foreach (UndoHistory.Home home in homes) StartDrag(home.Target, Vector2.zero);
        GoHome(homes);
    }

    /// <summary>
    /// Forgets what the player did: this world is gone.
    /// </summary>
    public void ForgetPast() => _history.Clear();

    /// <summary>
    /// Everything in the hand leaves it, and slides to a place through the rest.
    /// </summary>
    private void GoHome(List<UndoHistory.Home> homes)
    {
        _clickHolds = false;
        if (_draggedObjects.Count == 0) return;

        _goesHome = true;
        _homeEnd = Time.time + HomeDuration;
        for (int i = 0; i < _draggedObjects.Count; i++)
        {
            var (target, body, _, watcher) = _draggedObjects[i];
            UndoHistory.Home home = homes.Find(other => other.Target == target);
            _draggedObjects[i] = (target, body, home.Place, watcher);
            if (target is MachineEntity machine) machine.TurnBack(home.Angle);
            if (!_ghost.Has(target)) _ghost.Add(target, body);
        }
    }

    private bool IsHome() => Time.time > _homeEnd || _draggedObjects.TrueForAll(dragged => Vector2.Distance(dragged.body.position, dragged.offset) < HomeDistance);

    private void SettleHome()
    {
        foreach (var (_, body, place, _) in _draggedObjects)
        {
            body.transform.position = new Vector3(place.x, place.y, body.transform.position.z);
        }
        Physics2D.SyncTransforms();
        ForceDrop();
    }
    #endregion

    /// <summary>
    /// Handles the Drag input action, the right button. With the new controls, it moves the view, or puts back what the player holds.
    /// With the classic ones, it starts or ends the drag of one object or of the selection, or the selection box with Shift.
    /// </summary>
    public void OnDrag(InputAction.CallbackContext context)
    {
        if (IsLocked) return;

        // Allow dragging even in crafting mode
        if (context.performed)
        {
            if (CreativeMode.IsPointerOnPanel || _goesHome) return;

            // The other button puts the drawing back
            if (_blueprint != null)
            {
                DropBlueprint();
                return;
            }

            if (!IsClassic)
            {
                if (_clickHolds && _draggedObjects.Count > 0) GoHome(new List<UndoHistory.Home>(_homes));
                else if (_isSelecting) ClearSelection();
                else if (_isPressing) _isPressing = false;
                else if (_draggedObjects.Count == 0) CameraController.Instance?.Grab();
                return;
            }

            bool isShiftPressed = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            if (isShiftPressed && MultiSelectorMachine.IsAnyActive)
            {
                StartSelectionBox(MouseScreenPosition);
            }
            else
            {
                StartDragUnderCursor();
            }
        }
        else if (context.canceled && IsClassic)
        {
            EndSelectionBox();
            if (!_goesHome) ForceDrop();
        }
    }

    /// <summary>
    /// Handles the Scroll input action. Rotates the currently dragged object, or zooms the camera: always with an empty hand, and with Shift with a full one.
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

            // With an empty hand, scroll zooms the camera. With a full one it needs Shift, which does not make it faster then
            bool isHandZoom = !IsClassic && IsHolding && Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            if (isHandZoom || !TurnHeldThing(scrollValue)) CameraController.Instance?.AdjustZoom(scrollValue, GetCursorWorldPosition(), !isHandZoom);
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

        MachineEntity machine = FindClosestTarget<MachineEntity>(_examinedPlace, CursorActionRadius, ~0);
        if (machine == null) return;

        UndoHistory.Home home = UndoHistory.GetHome(machine);
        if (machine.TurnInPlace(-1f)) _history.AddTurn(home);
    }

    /// <summary>
    /// The key shows where the balls will go, or hides it. It also works with a full hand: the trips change with the machine that moves.
    /// </summary>
    private void UpdateGhost()
    {
        if (!_goesHome && Keyboard.current != null && Keyboard.current[_ghostKey].wasPressedThisFrame) _ghostBalls.Toggle();
    }

    /// <summary>
    /// The key turns off what the player holds or what is under the mouse, or on again. On the empty ground, it is for the whole selection.
    /// </summary>
    private void UpdatePower()
    {
        if (_goesHome || IsCrafting || Keyboard.current == null || !Keyboard.current[_powerKey].wasPressedThisFrame || Keyboard.current.shiftKey.isPressed) return;

        MachineEntity machine = CurrentDraggedObject as MachineEntity;
        if (machine == null && _canExamine && _draggedObjects.Count == 0) machine = FindClosestTarget<MachineEntity>(_examinedPlace, CursorActionRadius, ~0);
        if (machine == null)
        {
            SwitchSelection();
            return;
        }

        if (machine.HasSwitch) Switch(machine, !machine.IsOn);
        else GameCursor.Instance?.PlayRefusal();
    }

    /// <summary>
    /// With Alt, a ball in the hand goes over the machines. With the classic controls, a machine does too: with the others, it always does.
    /// Call it after the machines: one that takes the ball as a module must do it before the ball is solid again.
    /// </summary>
    private void UpdateCrossing()
    {
        bool isCrossing = HandlesModules && _draggedObjects.Count == 1;
        (IDraggable target, Rigidbody2D body) = isCrossing ? (_draggedObjects[0].target, _draggedObjects[0].body) : (null, null);

        Rigidbody2D ball = target is BallEntity ? body : null;
        if (_crossingBall != null && _crossingBall != ball) _crossingBall.excludeLayers = 0;
        _crossingBall = ball;
        if (ball != null) ball.excludeLayers = ~LayerMask.GetMask("Zone");

        MachineEntity machine = IsClassic && !(target is ShieldMachine) ? target as MachineEntity : null;
        if (machine == _crossingMachine) return;

        if (_crossingMachine != null) _ghost.Remove(_crossingMachine);
        _crossingMachine = machine;
        if (machine != null && !_ghost.Has(machine)) _ghost.Add(machine, body);
    }

    /// <summary>
    /// The key opens the journal on what the player holds, or on what is under the mouse. Once the journal is open, it closes it.
    /// </summary>
    private void UpdateJournal()
    {
        MenuController menu = MenuController.Instance;
        if (menu == null || Keyboard.current == null || !Keyboard.current[_journalKey].wasPressedThisFrame) return;

        if (menu.IsJournalOpen) menu.Close();
        else if (_canExamine)
        {
            Component thing = FindExamined();
            if (thing != null) menu.Look(thing);
        }
    }

    /// <summary>
    /// Finds what the player points at: a ball, a machine, the shop or the black hole.
    /// </summary>
    private Component FindExamined()
    {
        if (CurrentDraggedObject is Component held) return held;

        // A ball of the shop is only a picture of the real one
        BallShop slot = FindClosestTarget<BallShop>(_examinedPlace, CursorActionRadius, ~0);
        if (slot != null && slot.identity.BallData != null) return slot.identity.BallData.prefab;

        // A ball inside a machine: the machine
        BallEntity ball = FindClosestTarget<BallEntity>(_examinedPlace, CursorActionRadius, _ballLayerMask);
        if (ball != null && !ball.IsProcessing) return ball;

        MachineEntity machine = FindClosestTarget<MachineEntity>(_examinedPlace, CursorActionRadius, ~0);
        if (machine != null) return machine;
        if (ball != null) return ball;

        Shop shop = FindClosestTarget<Shop>(_examinedPlace, CursorActionRadius, ~0);
        return shop != null ? shop : FindClosestTarget<BlackHole>(_examinedPlace, CursorActionRadius, ~0);
    }

    /// <summary>
    /// Moves the view with the keyboard. The keys are places on the keyboard: WASD is ZQSD on an AZERTY one.
    /// </summary>
    private void UpdateView()
    {
        Keyboard keyboard = Keyboard.current;
        CameraController view = CameraController.Instance;
        if (keyboard == null || view == null) return;

        // With Control, the keys are shortcuts
        if (keyboard.ctrlKey.isPressed)
        {
            view.Slide(Vector2.zero);
            return;
        }

        Vector2 direction = Vector2.zero;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction.x++;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction.x--;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) direction.y++;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) direction.y--;
        view.Slide(Vector2.ClampMagnitude(direction.normalized + GetEdgeSlide(), 1f));

        if (keyboard[_centerKey].wasPressedThisFrame) view.ShowCenter();
        else if (keyboard[_wholeZoneKey].wasPressedThisFrame) view.ToggleWholeZone(_examinedPlace);
    }

    /// <summary>
    /// With something in the hand, the view follows the mouse that stays at the edge of the screen.
    /// </summary>
    /// <returns>Where to go: longer when the mouse is closer to the edge. Zero anywhere else.</returns>
    private Vector2 GetEdgeSlide()
    {
        Vector2 slide = Vector2.zero;
        if (!IsClassic && IsHolding && !CreativeMode.IsPointerOnPanel)
        {
            float width = EdgeWidth * Screen.height;
            Vector2 mouse = MouseScreenPosition;
            slide.x = Mathf.Clamp01((mouse.x - Screen.width + width) / width) - Mathf.Clamp01((width - mouse.x) / width);
            slide.y = Mathf.Clamp01((mouse.y - Screen.height + width) / width) - Mathf.Clamp01((width - mouse.y) / width);
        }

        // What the player takes near the edge does not move the view at once
        _edgeTime = slide == Vector2.zero ? 0f : _edgeTime + Time.deltaTime;
        return _edgeTime < EdgeDelay ? Vector2.zero : slide * EdgeSpeed;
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
    /// Gives a click to what is there: a slot, a ball, the shop or a machine.
    /// </summary>
    /// <param name="ball">The ball the player clicked on, or null.</param>
    private void HandleClick(Vector2 cursorPos, BallEntity ball)
    {
        // 1. Check for BallShop slot click first (only registers if slot is fully interactive/spawned)
        BallShop ballShop = FindClosestTarget<BallShop>(cursorPos, CursorActionRadius, ~0);
        if (ballShop != null && ballShop.ParentShop != null)
        {
            if (ballShop.IsInteractive)
            {
                ballShop.ParentShop.OnBallSelected(ballShop);
                return;
            }
        }

        // 2. Check for a timer, then with Alt for a free place of a pearl: it slides there
        if (BeatPearl.ClickTimer(cursorPos) || HandlesModules && BeatPearl.MoveTo(cursorPos)) return;

        // 3. Check for BallEntity click
        if (ball != null)
        {
            ball.ReceiveClick();
            return;
        }

        // 4. Check for what wants to come out of the ground
        if (RainbowBirth.Click(cursorPos)) return;

        // 5. Check for the machine of the blueprints
        BlueprintMachine plan = FindClosestTarget<BlueprintMachine>(cursorPos, CursorActionRadius, ~0);
        if (plan != null)
        {
            UseBlueprint(plan);
            return;
        }

        // 6. Check for Shop click to toggle its interface
        Shop shop = FindClosestTarget<Shop>(cursorPos, CursorActionRadius, ~0);
        if (shop != null)
        {
            shop.ToggleShopActiveState();
            return;
        }

        // 7. With the classic controls, a machine turns off, or on again. With the others, the button that takes it must not do it by mistake
        MachineEntity machine = FindClosestTarget<MachineEntity>(cursorPos, CursorActionRadius, ~0);
        if (machine != null)
        {
            if (IsClassic && machine.HasSwitch) Switch(machine, !machine.IsOn);
            return;
        }

        // 8. The empty ground lets the selection go, and Nothing feels it
        if (!IsClassic) ClearSelection();
        BlackHole hole = FindAnyObjectByType<BlackHole>();
        if (hole != null) hole.Poke(cursorPos);
    }

    /// <summary>
    /// Turns a machine on or off. When it is in the selection, every selected machine follows it.
    /// </summary>
    private void Switch(MachineEntity machine, bool isOn)
    {
        machine.IsOn = isOn;
        ShowSwitch(machine);
        if (!_selectedObjects.ContainsKey(machine)) return;

        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            if (CanSwitchInGroup(selected, out MachineEntity other)) other.IsOn = isOn;
        }
        if (SelectedMachines > 1) SelectionSwitched?.Invoke();
    }

    /// <summary>
    /// Turns all the selected machines off, or on again if none of them works.
    /// </summary>
    private void SwitchSelection()
    {
        bool isAnyOn = false;
        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            if (CanSwitchInGroup(selected, out MachineEntity machine)) isAnyOn |= machine.IsOn;
        }
        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            if (!CanSwitchInGroup(selected, out MachineEntity machine) || machine.IsOn == !isAnyOn) continue;

            machine.IsOn = !isAnyOn;
            ShowSwitch(machine);
        }
        if (SelectedMachines > 1) SelectionSwitched?.Invoke();
    }

    /// <summary>
    /// Without its Multi Selector, the selection would be lost: it stays on.
    /// </summary>
    private static bool CanSwitchInGroup(IDraggable selected, out MachineEntity machine)
    {
        machine = selected as MachineEntity;
        return machine != null && machine.HasSwitch && !(machine is MultiSelectorMachine);
    }

    private static void ShowSwitch(MachineEntity machine) => Shockwaves.Emit(machine.transform.position, SwitchWave, machine.IsOn ? SwitchOnColor : SwitchOffColor);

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

                // A large machine is as easy to take by its side as by its middle
                float dist = Vector2.Distance(center, col.transform.position);
                if (!IsClassic && !col.isTrigger) dist = Vector2.Distance(center, col.ClosestPoint(center)) + dist * CenterWeight;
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
        BallShop closestBallShop = FindClosestTarget<BallShop>(cursorPos, CursorActionRadius, ~0);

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
        IDraggable target = FindClosestTarget<IDraggable>(place, CursorActionRadius, ~0);
        if (Trash.CanTake(target)) return target;

        // A ball inside a machine: the machine
        target = target is BallEntity { IsProcessing: true } ? FindClosestTarget<MachineEntity>(place, CursorActionRadius, ~0) : null;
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

        List<IDraggable> thrown = new List<IDraggable> { target };
        if (_selectedObjects.ContainsKey(target))
        {
            thrown.Clear();
            foreach (IDraggable selected in _selectedObjects.Keys)
            {
                if (Trash.CanTake(selected)) thrown.Add(selected);
            }
        }
        _history.AddThrow(thrown);
        foreach (IDraggable thing in thrown) Trash.Throw(thing);
    }
    #endregion

    #region Drag Logic
    /// <summary>
    /// Drags the object under the cursor, with the whole selection if it is part of it.
    /// </summary>
    private void StartDragUnderCursor()
    {
        Vector2 cursorPos = GetCursorWorldPosition();

        // A pearl is a part of its machine, without collider: with Alt, it comes out as a ball
        IDraggable target = HandlesModules ? BeatPearl.TakeAt(cursorPos, CursorActionRadius) : null;
        target ??= FindTaken(cursorPos);
        Take(target, cursorPos, Vector2.zero);
    }

    /// <summary>
    /// Takes an object, with the whole selection if it is part of it. Null lets the selection go.
    /// </summary>
    /// <param name="cursorPos">Where the player took it.</param>
    /// <param name="grip">From there to the middle of the object. Zero brings the middle to the hand.</param>
    private void Take(IDraggable target, Vector2 cursorPos, Vector2 grip)
    {
        if (target != null && _selectedObjects.ContainsKey(target))
        {
            foreach (IDraggable selected in _selectedObjects.Keys)
            {
                StartDrag(selected, (Vector2)((Component)selected).transform.position - cursorPos);
            }
            if (DragsFactory)
            {
                foreach (var (dragged, body, _, _) in _draggedObjects) _ghost.Add(dragged, body);
            }
            return;
        }

        // Empty space or an object out of the selection: deselect all
        ClearSelection();
        if (target != null && StartDrag(target, grip))
        {
            GameCursor.Instance?.SetDragAnimation(true);

            // A machine goes over the others. The shield has to stop what it touches
            var (_, body, _, _) = _draggedObjects[_draggedObjects.Count - 1];
            if (!IsClassic && target is MachineEntity && !(target is ShieldMachine)) _ghost.Add(target, body);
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
        UndoHistory.Home home = UndoHistory.GetHome(target);
        Taken?.Invoke(target);
        if (!target.OnDragStart()) return false;

        _homes.Add(home);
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
        Vector2 velocity = (hand - body.position) * (_goesHome ? HomePull : IsClassic ? _dragPull : HandPull);
        if (_ghost.IsActive) return velocity;

        float touchSpeed = _maxTouchSpeed * Mathf.Max(1f, CameraController.ViewScale);
        float speed = velocity.magnitude;
        if (speed <= touchSpeed) return velocity;

        // To look at the way of each ball of a selection costs too much
        if (DragsMany) return velocity * (touchSpeed / speed);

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

        if (specificObject == null && !_goesHome)
        {
            _history.AddMove(_homes);
            if (SticksTogether && DragsMany) _magnetThrow.Launch(_magnetBalls);
            TellRelease();
        }
        for (int i = _draggedObjects.Count - 1; i >= 0; i--)
        {
            var (target, _, _, watcher) = _draggedObjects[i];
            if (specificObject != null && target != specificObject) continue;

            _draggedObjects.RemoveAt(i);
            watcher.StopWatching();
            target.OnDragEnd();
            if (specificObject != null) _ghost.Remove(target);
        }
        if (specificObject == null) _ghost.Drop();

        if (_draggedObjects.Count == 0)
        {
            _homes.Clear();
            _goesHome = false;
            _clickHolds = false;
            GameCursor.Instance?.SetDragAnimation(false);
        }
    }

    private void TellRelease()
    {
        if (Released == null) return;

        float speed = _magnetThrow.Speed;
        var things = new List<IDraggable>(_draggedObjects.Count);
        foreach (var (target, body, _, _) in _draggedObjects)
        {
            things.Add(target);
            speed = Mathf.Max(speed, body.linearVelocity.magnitude);
        }
        Released(things, speed);
    }

    /// <summary>
    /// Lets go of everything the player holds: dragged objects, selection box and selection.
    /// </summary>
    private void ReleaseEverything()
    {
        _isPressing = false;
        DropBlueprint();
        ForceDrop();
        ClearSelection();
    }
    #endregion

    #region Multi-Selection Logic
    private void StartSelectionBox(Vector2 start)
    {
        _isSelecting = true;
        _selectionStartMousePos = start;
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
        _filterSign.Show(MultiSelectorMachine.IsAnyActive && !IsMenuOpen, _filter);
    }

    private bool SticksTogether => _filter == SelectionFilter.Balls && !_isSelecting && !_goesHome && _selectedObjects.Count > 1;

    /// <summary>
    /// With the filter of the balls, the selected ones stick together: around their middle, or around the hand. The player can throw them in one piece.
    /// </summary>
    private void PullSelectionTogether()
    {
        _magnetBalls.Clear();
        foreach (IDraggable selected in _selectedObjects.Keys)
        {
            // What a machine or the black hole holds stays with it
            if (selected is BallEntity ball && !ball.IsProcessing && !ball.IsAttracted && !ball.IsDuplicating) _magnetBalls.Add(ball);
        }
        if (_magnetBalls.Count < 2)
        {
            _magnetThrow.Stop();
            return;
        }

        if (_draggedObjects.Count == 0)
        {
            SelectionMagnet.Gather(_magnetBalls, _magnetThrow.Step(_magnetBalls, Time.fixedDeltaTime));
            return;
        }

        _magnetThrow.Follow(GetCursorWorldPosition(), Time.fixedDeltaTime);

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

            // A part of its machine
            if (draggable is PinballSocket || !_filter.Takes(draggable)) continue;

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
