using System;
using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Test tool, only in the editor and in development builds. A key opens a panel with every ball and every machine:
/// the player drags them into the game, and changes the points, the zone and the black hole.
/// The panel is built by code the first time it opens, so it costs nothing before.
/// Sits on a child of the GameInputManager, which gives it to every scene.
/// </summary>
public class CreativeMode : MonoBehaviour
{
    /// <summary>
    /// One thing of the panel. It has either a ball or a prefab.
    /// </summary>
    [Serializable]
    private struct Item
    {
        public string name;
        public BallDataSO ball;
        public GameObject prefab;
        public GameObject icon;
        [Tooltip("Size of the icon. 0 keeps the size of its prefab.")]
        public float iconScale;
        public bool isMachine;

        // Only for the test spawners, which the panel makes from the balls
        [NonSerialized] public BallDataSO spawnedBall;
    }

    private class Slot
    {
        public RectTransform Rect;
        public Transform Icon;
        public Item Item;
    }

    private class Button
    {
        public RectTransform Rect;
        public Action Press;
    }

    [SerializeField]
    [Tooltip("Place of the key on a QWERTY keyboard.")]
    private Key _toggleKey = Key.T;
    [SerializeField] private Item[] _items;
    [SerializeField] private GameObject _blackHolePrefab;
    [SerializeField]
    [Tooltip("Machine recolored for each ball. These spawners need no energy.")]
    private RedMaterialisatorMachine _spawnerPrefab;
    [SerializeField] private GameObject _spawnerIcon;

    [Header("Look")]
    [SerializeField]
    [Tooltip("The panel uses the same camera distance and sorting layer.")]
    private Canvas _referenceCanvas;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Color _panelColor = new Color(0f, 0f, 0f, 0.9f);
    [SerializeField] private Color _accentColor = new Color(1f, 0.55f, 0.05f);

    [Header("Steps")]
    [SerializeField]
    [Tooltip("The zone grows by this factor.")]
    private float _zoneStep = 1.1f;
    [SerializeField] private float _minZoneWidth = 12f;
    [SerializeField] private float _blackHoleStep = 0.25f;

    // Layout, for a screen 1080 high
    private const float ScreenHeight = 1080f;
    private const float PanelWidth = 470f;
    private const float Margin = 30f;
    private const float CellSize = 68f;
    private const int Columns = 6;
    private const float RowHeight = 78f;
    private const float ButtonRadius = 22f;

    // Above the other canvases. The icons keep their own order, on top of the panel
    private const int PanelOrder = 300;
    private const int IconOrder = 400;

    private const float SlideDuration = 0.25f;
    private const float HoverDuration = 0.2f;
    private const float HoverScale = 1.15f;
    private const float RepeatDelay = 0.35f;
    private const float RepeatInterval = 0.07f;
    private const float ZoneDuration = 0.25f;

    // Room left between a machine and the wall that pushes it back
    private const float WallMargin = 1.5f;

    private static CreativeMode _instance;

    private readonly List<Slot> _slots = new List<Slot>();
    private readonly List<Button> _buttons = new List<Button>();
    private Camera _camera;
    private RectTransform _panel;
    private TMP_Text _itemName;
    private TMP_Text _pointsText;
    private TMP_Text _zoneText;
    private TMP_Text _blackHoleText;
    private bool _isOpen;

    private RectTransform _hovered;
    private Slot _picked; // Its icon follows the mouse until it leaves the panel
    private IDraggable _held; // In the hand of the player, out of the panel
    private Button _pressed;
    private float _nextRepeat;

    /// <summary>
    /// True when the mouse is on the panel: the game under it must not react.
    /// </summary>
    public static bool IsPointerOnPanel => _instance != null && _instance._isOpen && _instance.IsPointerOn(_instance._panel);

    private static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

    private void Awake()
    {
        if (!Debug.isDebugBuild)
        {
            gameObject.SetActive(false);
            return;
        }

        _instance = this;
        _camera = Camera.main;
    }

    private void OnDestroy()
    {
        if (_panel != null) _panel.DOKill();
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        if (Mouse.current == null || Keyboard.current == null) return;

        bool isMenuOpen = MenuController.Instance != null && MenuController.Instance.IsOpen;
        if (isMenuOpen && _isOpen) SetOpen(false);
        else if (!isMenuOpen && Keyboard.current[_toggleKey].wasPressedThisFrame) SetOpen(!_isOpen);

        if (_held != null) UpdateHeld();
        if (!_isOpen) return;

        UpdateHover();
        if (Mouse.current.leftButton.wasPressedThisFrame) Press();
        if (_picked != null) UpdatePicked();
        if (_pressed != null) UpdatePressed();
        ShowValues();
    }

    private void SetOpen(bool isOpen)
    {
        if (_panel == null) Build();

        _isOpen = isOpen;
        _pressed = null;
        PutBackIcon();
        _panel.DOKill();
        _panel.DOAnchorPosX(isOpen ? 0f : -PanelWidth, SlideDuration).SetEase(isOpen ? Ease.OutCubic : Ease.InCubic);
    }

    #region Mouse

    private bool IsPointerOn(RectTransform rect)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rect, MousePosition, _camera);
    }

    private void UpdateHover()
    {
        if (_picked != null) return;

        Slot slot = _slots.Find(candidate => IsPointerOn(candidate.Rect));
        RectTransform hovered = slot != null ? slot.Rect : _buttons.Find(candidate => IsPointerOn(candidate.Rect))?.Rect;
        if (hovered == _hovered) return;

        SetHoverScale(_hovered, 1f);
        SetHoverScale(hovered, HoverScale);
        _hovered = hovered;
        _itemName.text = slot != null ? slot.Item.name : string.Empty;
    }

    private static void SetHoverScale(RectTransform target, float scale)
    {
        if (target == null) return;

        target.DOKill();
        target.DOScale(scale, HoverDuration).SetEase(Ease.OutBack);
    }

    private void Press()
    {
        _picked = _slots.Find(slot => IsPointerOn(slot.Rect));
        _pressed = _buttons.Find(button => IsPointerOn(button.Rect));
        if (_pressed == null) return;

        _pressed.Press();
        _nextRepeat = Time.unscaledTime + RepeatDelay;
    }

    /// <summary>
    /// A button held down repeats.
    /// </summary>
    private void UpdatePressed()
    {
        if (!Mouse.current.leftButton.isPressed || !IsPointerOn(_pressed.Rect))
        {
            _pressed = null;
        }
        else if (Time.unscaledTime >= _nextRepeat)
        {
            _nextRepeat = Time.unscaledTime + RepeatInterval;
            _pressed.Press();
        }
    }

    /// <summary>
    /// The icon follows the mouse. Out of the panel, the real object takes its place.
    /// </summary>
    private void UpdatePicked()
    {
        if (!Mouse.current.leftButton.isPressed)
        {
            PutBackIcon();
            return;
        }

        if (IsPointerOn(_panel))
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(_panel, MousePosition, _camera, out Vector3 position);
            _picked.Icon.position = position;
            return;
        }

        Item item = _picked.Item;
        PutBackIcon();
        IDraggable target = Spawn(item, GameInputManager.Instance.GetCursorWorldPosition());
        if (target != null && GameInputManager.Instance.Hold(target)) _held = target;
    }

    private void PutBackIcon()
    {
        if (_picked == null) return;

        _picked.Icon.DOLocalMove(Vector3.zero, HoverDuration).SetEase(Ease.OutBack);
        _picked = null;
    }

    /// <summary>
    /// Drops the object when the button is released. Dropped on the panel, it disappears.
    /// </summary>
    private void UpdateHeld()
    {
        // A machine or a wall can take it from the hand
        if (GameInputManager.Instance.CurrentDraggedObject != _held)
        {
            _held = null;
            return;
        }

        if (Mouse.current.leftButton.isPressed) return;

        IDraggable target = _held;
        _held = null;
        GameInputManager.Instance.ForceDrop(target);
        if (IsPointerOnPanel) Remove(target);
    }

    #endregion

    #region World

    /// <summary>
    /// Empties the zone. Only the black hole and the First Ball stay.
    /// </summary>
    private void ResetBoard()
    {
        if (_held != null) GameInputManager.Instance.ForceDrop(_held);
        _held = null;

        // They give their balls and their Suns back, which go with the others
        if (Pulsar.Current != null) DestroyImmediate(Pulsar.Current.gameObject);
        if (Quasar.Current != null) DestroyImmediate(Quasar.Current.gameObject);
        foreach (SunScreen screen in FindObjectsByType<SunScreen>(FindObjectsSortMode.None)) Destroy(screen.gameObject);
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            // It could hold the First Ball
            machine.ReleaseCapturedBall();
            Remove(machine);
        }

        // A copy: the list changes while the balls leave
        foreach (BallEntity ball in new List<BallEntity>(BallSystem.Balls))
        {
            if (!(ball.Behavior is FirstBallBehavior)) Remove(ball);
        }

        Shop shop = FindAnyObjectByType<Shop>();
        if (shop == null) return;

        // The visuals of the shop are next to it, under the same parent
        GameObject whole = shop.transform.parent != null ? shop.transform.parent.gameObject : shop.gameObject;
        whole.SetActive(false);
        Destroy(whole);
    }

    private static IDraggable Spawn(Item item, Vector2 position)
    {
        if (item.ball != null) return BallPoolManager.Instance.SpawnBall(item.ball, position);

        // There is only one shop: the panel brings it back
        if (item.prefab.GetComponentInChildren<Shop>(true) != null)
        {
            Shop shop = FindAnyObjectByType<Shop>();
            if (shop != null)
            {
                shop.transform.position = position;
                return shop;
            }
        }

        GameObject copy = Instantiate(item.prefab, position, Quaternion.identity);
        if (item.spawnedBall != null) copy.GetComponent<RedMaterialisatorMachine>().SetTestBall(item.spawnedBall);
        return copy.GetComponentInChildren<IDraggable>();
    }

    private static void Remove(IDraggable target)
    {
        if (target is BallEntity ball)
        {
            BallPoolManager.Instance.ReleaseBall(ball);
        }
        else if (target is MachineEntity machine)
        {
            machine.gameObject.SetActive(false);
            Destroy(machine.gameObject);
        }
    }

    /// <summary>
    /// Adds or removes points. The step follows the size of the number, so every amount is a few clicks away.
    /// </summary>
    private static void ChangePoints(int sign)
    {
        IncrementManager manager = IncrementManager.Instance;
        if (manager == null) return;

        // From 100, the step is 100 up and 10 down
        double size = Math.Max(10d, sign > 0 ? manager.Points : manager.Points - 1d);
        double step = Math.Pow(10d, Math.Floor(Math.Log10(size)));
        manager.SetPoints(Math.Max(0d, manager.Points + sign * step));
    }

    private void ChangeZone(int sign)
    {
        GameZone zone = GameZone.Instance;
        if (zone == null || (sign < 0 && zone.TargetSize.x / _zoneStep < _minZoneWidth)) return;

        zone.ExpandScale(sign > 0 ? _zoneStep : 1f / _zoneStep, ZoneDuration);
        if (sign < 0) BringMachinesBack(zone.TargetSize);
    }

    /// <summary>
    /// The walls push the balls, but nothing moves a machine.
    /// </summary>
    private static void BringMachinesBack(Vector3 zoneSize)
    {
        Vector2 limit = new Vector2(zoneSize.x, zoneSize.y) * 0.5f - Vector2.one * (zoneSize.z + WallMargin);
        foreach (MachineEntity machine in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None)) BringBack(machine, limit);
        BringBack(FindAnyObjectByType<Shop>(), limit);
        BringBack(FindAnyObjectByType<BlackHole>(), limit);
    }

    private static void BringBack(Component target, Vector2 limit)
    {
        if (target == null) return;

        Vector3 position = target.transform.position;
        Vector3 inside = new Vector3(Mathf.Clamp(position.x, -limit.x, limit.x), Mathf.Clamp(position.y, -limit.y, limit.y), position.z);
        if (inside != position) target.transform.position = inside;
    }

    /// <summary>
    /// Changes the size of the black hole. It appears in the upper half of the zone if there is none.
    /// </summary>
    private void ChangeBlackHole(int sign)
    {
        BlackHole blackHole = FindAnyObjectByType<BlackHole>();
        if (blackHole == null)
        {
            if (sign < 0) return;

            float height = GameZone.Instance != null ? GameZone.Instance.MaxY * 0.5f : 0f;
            Instantiate(_blackHolePrefab, new Vector3(0f, height), Quaternion.identity);
            return;
        }

        if (!blackHole.IsImploding) blackHole.GRadius = Mathf.Max(blackHole.StartRadius, blackHole.GRadius + sign * _blackHoleStep);
    }

    private void ShowValues()
    {
        if (IncrementManager.Instance != null) _pointsText.text = ShortNumber.Format(IncrementManager.Instance.Points);

        if (GameZone.Instance != null)
        {
            Vector3 size = GameZone.Instance.TargetSize;
            _zoneText.SetText("{0:0} x {1:0}", size.x, size.y);
        }

        BlackHole blackHole = FindAnyObjectByType<BlackHole>();
        if (blackHole != null) _blackHoleText.SetText("{0:2}", blackHole.GRadius);
        else _blackHoleText.text = "-";
    }

    #endregion

    #region Panel

    private void Build()
    {
        Canvas canvas = new GameObject("Creative Canvas", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = _camera;
        canvas.planeDistance = _referenceCanvas.planeDistance;
        canvas.sortingLayerID = _referenceCanvas.sortingLayerID;
        canvas.sortingOrder = PanelOrder;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, ScreenHeight);
        scaler.matchWidthOrHeight = 1f;

        _panel = AddImage("Panel", canvas.transform, _panelColor);
        _panel.anchorMin = Vector2.zero;
        _panel.anchorMax = Vector2.up;
        _panel.pivot = new Vector2(0f, 0.5f);
        _panel.sizeDelta = new Vector2(PanelWidth, 0f);
        _panel.anchoredPosition = new Vector2(-PanelWidth, 0f);

        float y = 60f;
        AddText("Creative", 60f, Margin, y, TextAlignmentOptions.Left);
        AddDisc(_panel, new Vector2(PanelWidth - Margin - 25f, -y), DiscType.Disc, 25f, _accentColor);

        AddTextButton("Reset board", new Vector2(PanelWidth - Margin - 150f, -y), new Vector2(170f, 44f), ResetBoard);

        y = AddSlots("Balls", Array.FindAll(_items, item => !item.isMachine), y + 65f);
        y = AddSlots("Machines", Array.FindAll(_items, item => item.isMachine), y + 25f);
        y = AddSlots("Test spawners", GetSpawners(), y + 25f);

        y += 45f;
        _pointsText = AddRow("Points", y, ChangePoints);
        _zoneText = AddRow("Zone", y + RowHeight, ChangeZone);
        _blackHoleText = AddRow("Black hole", y + RowHeight * 2f, ChangeBlackHole);

        _itemName = AddText(string.Empty, 30f, 0f, ScreenHeight - 40f, TextAlignmentOptions.Center);
    }

    /// <summary>
    /// Makes one spawner for each ball of the pool.
    /// </summary>
    private Item[] GetSpawners()
    {
        Item[] balls = Array.FindAll(_items, item => item.ball != null);
        return Array.ConvertAll(balls, item => new Item
        {
            name = item.name + " spawner",
            prefab = _spawnerPrefab.gameObject,
            icon = _spawnerIcon,
            isMachine = true,
            spawnedBall = item.ball
        });
    }

    /// <summary>
    /// Adds a title and the grid under it.
    /// </summary>
    /// <returns>Height of the bottom of the grid.</returns>
    private float AddSlots(string title, Item[] items, float y)
    {
        AddText(title, 30f, Margin, y, TextAlignmentOptions.Left);
        y += 25f;

        int count = 0;
        foreach (Item item in items)
        {
            float x = Margin + (count % Columns + 0.5f) * CellSize;
            RectTransform rect = AddRect("Slot " + item.name, _panel, new Vector2(x, -(y + (count / Columns + 0.5f) * CellSize)), Vector2.one * CellSize);
            _slots.Add(new Slot { Rect = rect, Icon = AddIcon(item, rect), Item = item });
            count++;
        }
        return y + Mathf.Ceil((float)count / Columns) * CellSize;
    }

    private Transform AddIcon(Item item, RectTransform slot)
    {
        Transform icon = Instantiate(item.icon, slot, false).transform;
        icon.localPosition = Vector3.zero;
        if (item.iconScale > 0f) icon.localScale = new Vector3(item.iconScale, item.iconScale, 1f);

        if (item.spawnedBall != null) RedMaterialisatorMachine.Recolor(icon, _spawnerPrefab.BallColor, item.spawnedBall.color);
        foreach (Renderer part in icon.GetComponentsInChildren<Renderer>(true)) PutOnPanel(part, part.sortingOrder);
        return icon;
    }

    private void PutOnPanel(Renderer target, int order)
    {
        target.sortingLayerID = _referenceCanvas.sortingLayerID;
        target.sortingOrder = IconOrder + order;
    }

    /// <summary>
    /// Adds a value with a button on each side.
    /// </summary>
    private TMP_Text AddRow(string title, float y, Action<int> change)
    {
        AddText(title, 30f, Margin, y, TextAlignmentOptions.Left);
        AddButton(new Vector2(PanelWidth - Margin - 210f, -y), false, () => change(-1));
        AddButton(new Vector2(PanelWidth - Margin - ButtonRadius, -y), true, () => change(1));

        TMP_Text value = AddText("-", 26f, 0f, y, TextAlignmentOptions.Center);
        value.rectTransform.sizeDelta = new Vector2(140f, 40f);
        value.rectTransform.anchoredPosition = new Vector2(PanelWidth - Margin - 116f, -y);
        return value;
    }

    private void AddButton(Vector2 position, bool isPlus, Action press)
    {
        RectTransform rect = AddRect(isPlus ? "Plus" : "Minus", _panel, position, Vector2.one * ButtonRadius * 2.4f);
        AddDisc(rect, Vector2.zero, DiscType.Ring, ButtonRadius, Color.white);
        AddImage("Bar", rect, Color.white).sizeDelta = new Vector2(18f, 3f);
        if (isPlus) AddImage("Bar", rect, Color.white).sizeDelta = new Vector2(3f, 18f);
        _buttons.Add(new Button { Rect = rect, Press = press });
    }

    /// <summary>
    /// Adds a button with a word in a colored frame.
    /// </summary>
    private void AddTextButton(string content, Vector2 position, Vector2 size, Action press)
    {
        const float frame = 3f;
        RectTransform rect = AddRect(content, _panel, position, size);
        AddImage("Frame", rect, _accentColor).sizeDelta = size;
        AddImage("Inside", rect, Color.black).sizeDelta = size - Vector2.one * frame * 2f;

        TMP_Text text = AddText(content, 24f, 0f, 0f, TextAlignmentOptions.Center);
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.one * 0.5f;
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.rectTransform.sizeDelta = size;
        _buttons.Add(new Button { Rect = rect, Press = press });
    }

    private void AddDisc(RectTransform parent, Vector2 position, DiscType type, float radius, Color color)
    {
        Disc disc = AddRect("Disc", parent, position, Vector2.one * radius * 2f).gameObject.AddComponent<Disc>();
        disc.Type = type;
        disc.Radius = radius;
        disc.Thickness = 3f;
        disc.Color = color;
        PutOnPanel(disc.GetComponent<Renderer>(), 0);
    }

    private TMP_Text AddText(string content, float size, float x, float y, TextAlignmentOptions alignment)
    {
        RectTransform rect = AddRect("Text", _panel, new Vector2(PanelWidth * 0.5f, -y), new Vector2(PanelWidth - x * 2f, size * 1.4f));
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = _font;
        text.fontSize = size;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.text = content;
        return text;
    }

    private RectTransform AddImage(string objectName, Transform parent, Color color)
    {
        RectTransform rect = AddRect(objectName, parent, Vector2.zero, Vector2.zero);
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    /// <summary>
    /// Adds an object to the panel, placed from its top left corner, or to the center of another parent.
    /// </summary>
    private RectTransform AddRect(string objectName, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = parent == _panel ? Vector2.up : Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    #endregion
}
