using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

/// <summary>
/// The only place of the journal that shows an item: a window on a small copy of the zone, seen through a hole in the dust.
/// With a recipe, its balls are already selected and turn around the machine they make. Without one, the item is there alone.
/// The player can move the balls inside the walls, and nothing more. Released, they go back to their places. A page of the doc plays its scene there instead.
/// It opens like a machine is born, as a line that strikes then gets its height. From an item to the next it stays open, and only what is inside changes.
/// </summary>
public class JournalViewer : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    private class Ball
    {
        public BallDataSO Data; // Null for an item alone
        public Transform Body;
        public LineRenderer Line; // To the next ball of the ring
        public Vector3[] Jitter;
        public float Radius;
        public Vector2 Place;
        public Vector2 From;
        public float Progress;
        public int Slot;
    }

    [Tooltip("Holds the balls, over the dust. One unit in it is one unit of the game.")]
    [SerializeField] private SortingGroup _table;
    [Tooltip("The ground in the walls, which touch the sides of this rectangle.")]
    [SerializeField] private Renderer _ground;
    [Tooltip("The walls and what is around them, drawn like the ones of the real zone.")]
    [SerializeField] private Renderer _outside;
    [SerializeField] private PowderGraphic _dust;
    [Tooltip("The dust of the grid. It comes over the bottom of the window.")]
    [SerializeField] private PowderGraphic _lowerDust;
    [Tooltip("Plays the scenes of the pages, in the table.")]
    [SerializeField] private DemoPlayer _demo;
    [Tooltip("What the game shows on a selected ball.")]
    [SerializeField] private GameObject _haloPrefab;
    [SerializeField] private LineRenderer _linePrefab;

    private const float OpenDuration = 0.5f;
    private const float CloseDuration = 0.18f;
    private const float ZoomDuration = 0.36f;
    private const float TintDuration = 0.4f;

    // It strikes as a line, then opens. Both numbers are parts of the whole
    private const float StrikePart = 0.35f;
    private const float StrikeHeight = 0.03f;

    // The line does not wait for all the dust: this part of the window, from its middle, is enough. The rest comes while it strikes
    private const float StrikeCover = 0.4f;

    // An item leaves faster than the next one comes
    private const float ComeDuration = 0.28f;
    private const float LeaveDuration = 0.13f;
    private const float TravelDuration = 0.45f;
    private const float JitterSize = 0.03f;
    private const float JitterTime = 0.05f;
    private const float GrabReach = 0.6f;
    private const float HeldScale = 1.25f;
    private const float FollowSpeed = 28f;

    // Height of the window, from the ring of balls. In the game the circle is much larger, and the balls would be tiny here
    private const float Room = 1.35f;

    // Part of the window a large machine takes: everything gets smaller with it, so it fits and keeps its real proportions
    private const float CraftFill = 0.9f;

    // The same for an item alone, and the smallest window around it: a ball stays small
    private const float AloneFill = 0.6f;
    private const float MinRadius = 1.8f;

    // The walls and their surroundings are the ones of a zone seen from far, whatever the zoom is. In the units of the menu
    private const float ZoneUnit = 20f;
    private const float WallThickness = 5f;
    private const float Corner = 30f;

    // The dust starts at this distance of the walls, and what is around them goes under it
    private const float Clearing = 44f;
    private const float Surroundings = 115f;

    // How much of the color of the item the walls and the lines around them take
    private const float WallTint = 0.25f;

    // The shader of the ground fades from this part of its radius: the corners of the window are there
    private const float GroundFade = 0.7f;

    // Orders in the table
    private const int BallOrder = 2;
    private const int HaloOrder = 3;
    private const int ItemOrder = 5;

    private static readonly int ZoneHalfSizeId = Shader.PropertyToID("_ZoneHalfSize");
    private static readonly int WallThicknessId = Shader.PropertyToID("_WallThickness");
    private static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
    private static readonly int CopySizeId = Shader.PropertyToID("_CopySize");
    private static readonly int WallColorId = Shader.PropertyToID("_WallColor");
    private static readonly int LineColorId = Shader.PropertyToID("_Color");
    private static readonly int GroundSizeId = Shader.PropertyToID("_HaloSize");
    private static readonly int GroundShapeId = Shader.PropertyToID("_HaloShape");
    private static readonly int GroundLightId = Shader.PropertyToID("_HaloLight");

    private readonly List<Ball> _balls = new List<Ball>();
    private EntityLook _ghost;
    private Ball _held;
    private Vector2 _hand;
    private float _angle;
    private float _nextJitter;
    private float _radius = 1f; // Half of the height that the window must show, in units of the game
    private float _shownRadius = 1f;
    private float _progress; // Of the opening, from 0 to 1
    private bool _isWaiting; // For the dust to be all around
    private float _orbitRadius;
    private float _orbitSpeed;

    private MaterialPropertyBlock _block;
    private Mesh _groundMesh;
    private Vector3[] _groundCorners;
    private readonly Vector2[] _groundPlaces = new Vector2[4];
    private Color _accent = Color.gray;
    private (Vector2 size, float zoom, Color accent) _laid;

    private Vector2 Half => ((RectTransform)transform).rect.size * 0.5f;

    // Half of what the walls leave
    private Vector2 Inside => Half - Vector2.one * WallThickness;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _groundMesh = _ground.GetComponent<MeshFilter>().mesh;
        _groundCorners = _groundMesh.vertices;
    }

    private void OnDestroy()
    {
        Destroy(_groundMesh);
    }

    /// <summary>
    /// Shows an item, in grey if it is only a hint. The balls of its recipe fly to their places around it: the ones that are already there only change place.
    /// </summary>
    /// <param name="recipe">Null when the player cannot craft it.</param>
    /// <param name="accent">The walls take a bit of it.</param>
    public void Show(ItemData item, CraftRecipeSO recipe, Color accent)
    {
        Release();
        _demo.Stop();
        List<Ball> old = new List<Ball>(_balls);
        _balls.Clear();
        if (_ghost != null) Leave(_ghost.transform);
        _ghost = null;

        EntityLook look = EntityLook.Create(item.previewPrefab, _table.transform);
        look.Sort(_table.sortingLayerID, ItemOrder);
        look.Appear(ComeDuration);
        if (recipe == null)
        {
            _orbitRadius = 0f;
            _radius = Mathf.Max(MinRadius, look.Reach / AloneFill);
            if (WishManager.GetKnowledge(item) != Knowledge.Known) look.TurnIntoGhost();
            _balls.Add(new Ball { Body = look.transform, Radius = Mathf.Min(look.Reach, _radius * AloneFill) });
        }
        else
        {
            CraftingManager crafting = CraftingManager.Instance;
            _orbitRadius = crafting.OrbitRadius;
            _orbitSpeed = crafting.OrbitSpeed;
            _radius = Mathf.Max(_orbitRadius * Room, look.Reach / CraftFill);
            look.TurnIntoGhost();
            _ghost = look;
            foreach (CraftRecipeSO.BallRequirement need in recipe.requirements)
            {
                for (int i = 0; i < need.count; i++)
                {
                    Ball ball = old.Find(other => other.Data == need.ballData);
                    if (ball == null) ball = CreateBall(need.ballData);
                    else old.Remove(ball);
                    _balls.Add(ball);
                }
            }
        }

        foreach (Ball ball in old) Leave(ball);
        SpreadBalls();
        Open();
        Zoom();

        // A page that plays its scene must not stop this one
        DOTween.Kill(_outside);
        DOTween.To(() => _accent, value => _accent = value, accent, TintDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetTarget(_outside).SetLink(gameObject);
    }

    /// <summary>
    /// Plays the scene of a page, once the item and its balls are gone.
    /// </summary>
    public void Play(ItemData item, DocPage page)
    {
        Release();
        bool isEmpty = _balls.Count == 0;
        foreach (Ball ball in _balls) Leave(ball);
        _balls.Clear();
        if (_ghost != null) Leave(_ghost.transform);
        _ghost = null;

        Open();
        if (isEmpty) Begin();
        else Animate(DOVirtual.DelayedCall(LeaveDuration, Begin));

        void Begin()
        {
            _demo.Play(item, page, _table.sortingLayerID, ItemOrder);
            _radius = Mathf.Max(_demo.View.y, _demo.View.x * Inside.y / Inside.x);
            Zoom();
        }
    }

    /// <summary>
    /// Shuts like it opened, until there is nothing left.
    /// </summary>
    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        Release();
        _isWaiting = false;
        DOTween.Kill(this);
        Animate(DOTween.To(() => _progress, value => _progress = value, 0f, CloseDuration).SetEase(Ease.InQuad).OnComplete(() => gameObject.SetActive(false)));
    }

    /// <summary>
    /// Opens the window if it is not. What was moving in it stops where it is.
    /// </summary>
    private void Open()
    {
        DOTween.Kill(this);
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            _isWaiting = true;
        }
        else if (!_isWaiting) Grow();
    }

    private void Grow()
    {
        _isWaiting = false;
        if (_progress < 1f) Animate(DOTween.To(() => _progress, value => _progress = value, 1f, OpenDuration * (1f - _progress)).SetEase(Ease.Linear));
    }

    /// <summary>
    /// Glides to the size of what comes. Nobody sees it in a window that is still shut.
    /// </summary>
    private void Zoom()
    {
        if (_progress > 0f) Animate(DOTween.To(() => _shownRadius, value => _shownRadius = value, _radius, ZoomDuration).SetEase(Ease.InOutCubic));
        else _shownRadius = _radius;
    }

    /// <summary>
    /// How much of its width and of its height the window has.
    /// </summary>
    private Vector2 GetOpening()
    {
        if (_progress <= 0f) return Vector2.zero;

        return new Vector2(
            DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01(_progress / StrikePart), Ease.OutCubic),
            DOVirtual.EasedValue(StrikeHeight, 1f, Mathf.InverseLerp(StrikePart, 1f, _progress), Ease.OutCubic));
    }

    public void OnInitializePotentialDrag(PointerEventData click)
    {
        click.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData click)
    {
        _hand = GetPlace(click);
        float nearest = GrabReach;
        foreach (Ball ball in _balls)
        {
            float distance = Vector2.Distance(ball.Place, _hand) - ball.Radius;
            if (distance > nearest) continue;

            nearest = distance;
            _held = ball;
        }

        if (_held != null) Scale(_held, HeldScale);
    }

    public void OnDrag(PointerEventData click)
    {
        _hand = GetPlace(click);
    }

    public void OnPointerUp(PointerEventData click)
    {
        Release();
    }

    private void OnDisable()
    {
        DOTween.Kill(this);
        Clear();
        _demo.Stop();
        _progress = 0f;
        _dust.SetHole(default, default, default);
        _lowerDust.SetHole(default, default, default);
    }

    /// <summary>
    /// Gives its size to the zone: a piece of ground at the scale of the balls, with no body to bend it, and the walls around it.
    /// </summary>
    /// <param name="half">Half of the size of the window now, in the units of the menu.</param>
    /// <param name="zoom">Size of one unit of the game.</param>
    private void LayWindow(Vector2 half, float zoom)
    {
        if (_laid == (half, zoom, _accent)) return;

        _laid = (half, zoom, _accent);
        _ground.enabled = _outside.enabled = half.x > 0f;

        // The shader draws a round piece. The window is a rectangle in this circle
        for (int i = 0; i < _groundPlaces.Length; i++) _groundPlaces[i] = Vector2.one * 0.5f + half.normalized * GroundFade * _groundCorners[i];
        _groundMesh.SetUVs(0, _groundPlaces);
        _ground.transform.localScale = half * 2f;
        _block.Clear();
        _block.SetFloat(GroundSizeId, half.magnitude / (GroundFade * zoom));
        _block.SetVector(GroundShapeId, new Vector4(0.001f, 0f, 0.001f, 0f));
        _block.SetVector(GroundLightId, Vector4.zero);
        _ground.SetPropertyBlock(_block);

        // OutsideZone writes in the same block
        Vector2 copy = (half + Vector2.one * Surroundings) * 2f;
        Material material = _outside.sharedMaterial;
        _outside.transform.localScale = copy;
        _outside.GetPropertyBlock(_block);
        _block.SetVector(CopySizeId, copy / ZoneUnit);
        _block.SetVector(ZoneHalfSizeId, half / ZoneUnit);
        _block.SetFloat(CornerRadiusId, Mathf.Min(Corner, half.y) / ZoneUnit);
        _block.SetFloat(WallThicknessId, WallThickness / ZoneUnit);
        _block.SetColor(WallColorId, Tint(material.GetColor(WallColorId)));
        _block.SetColor(LineColorId, Tint(material.GetColor(LineColorId)));
        _outside.SetPropertyBlock(_block);
    }

    /// <summary>
    /// Gives a bit of the color of the item, with the light of the first color.
    /// </summary>
    private Color Tint(Color color)
    {
        return Color.Lerp(color, _accent * color.maxColorComponent, WallTint);
    }

    private Ball CreateBall(BallDataSO data)
    {
        EntityLook look = EntityLook.Create(data.prefab.gameObject, _table.transform);
        look.Sort(_table.sortingLayerID, BallOrder);
        look.Appear(ComeDuration);
        SortingGroup halo = Instantiate(_haloPrefab, look.transform).AddComponent<SortingGroup>();
        halo.sortingLayerID = _table.sortingLayerID;
        halo.sortingOrder = HaloOrder;
        halo.transform.DOScale(0f, ComeDuration).From().SetEase(Ease.OutCubic).SetUpdate(true).SetLink(halo.gameObject);

        LineRenderer line = Instantiate(_linePrefab, _table.transform);
        line.gameObject.SetActive(true);

        // A recipe can wait for a ball that the player never had
        if (!WishManager.IsKnown(data)) look.TurnIntoGhost();
        return new Ball { Data = data, Body = look.transform, Line = line, Jitter = new Vector3[line.positionCount], Radius = data.radius };
    }

    private static void Leave(Ball ball)
    {
        Leave(ball.Body);
        if (ball.Line != null) Destroy(ball.Line.gameObject);
    }

    private static void Leave(Transform body)
    {
        body.DOKill();
        body.DOScale(0f, LeaveDuration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(body.gameObject).OnComplete(() => Destroy(body.gameObject));
    }

    private void Animate(Tween tween)
    {
        tween.SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    private void Clear()
    {
        _held = null;
        _ghost = null;
        _balls.Clear();
        foreach (Transform part in _table.transform)
        {
            if (part != _linePrefab.transform && part != _demo.transform) Destroy(part.gameObject);
        }
    }

    private void Release()
    {
        if (_held == null) return;

        Scale(_held, 1f);
        _held = null;
        SpreadBalls();
    }

    /// <summary>
    /// Sends every ball to the nearest place of the ring.
    /// </summary>
    private void SpreadBalls()
    {
        Vector2[] places = new Vector2[_balls.Count];
        Vector2[] slots = new Vector2[_balls.Count];
        for (int i = 0; i < _balls.Count; i++)
        {
            places[i] = _balls[i].Place;
            slots[i] = GetSlot(i);
        }

        int[] shared = CraftSlots.Assign(places, slots, Vector2.zero);
        for (int i = 0; i < _balls.Count; i++)
        {
            _balls[i].Slot = shared[i];
            _balls[i].From = _balls[i].Place;
            _balls[i].Progress = 0f;
        }
        _balls.Sort((a, b) => a.Slot.CompareTo(b.Slot));
    }

    private static void Scale(Ball ball, float scale)
    {
        ball.Body.DOKill();
        ball.Body.DOScale(scale, 0.16f).SetEase(Ease.OutBack, 3f).SetUpdate(true).SetLink(ball.Body.gameObject);
    }

    private void Update()
    {
        if (_isWaiting) return; // The balls leave the middle when the window opens

        if (_held == null) Turn();
        else Follow();

        // Nothing goes through the walls
        Vector2 room = Inside * (_shownRadius / Inside.y);
        foreach (Ball ball in _balls)
        {
            Vector2 way = room - Vector2.one * ball.Radius;
            ball.Place = new Vector2(Mathf.Clamp(ball.Place.x, -way.x, way.x), Mathf.Clamp(ball.Place.y, -way.y, way.y));
            ball.Body.localPosition = ball.Place;
        }
    }

    /// <summary>
    /// The balls turn around the machine, as in the game when a recipe is right. An item alone stays in the middle.
    /// </summary>
    private void Turn()
    {
        _angle += _orbitSpeed * Time.unscaledDeltaTime;
        foreach (Ball ball in _balls)
        {
            ball.Progress = Mathf.Min(1f, ball.Progress + Time.unscaledDeltaTime / TravelDuration);
            ball.Place = Vector2.LerpUnclamped(ball.From, GetSlot(ball.Slot), DOVirtual.EasedValue(0f, 1f, ball.Progress, Ease.OutCubic));
        }
    }

    /// <summary>
    /// The held ball follows the hand and pushes the others.
    /// </summary>
    private void Follow()
    {
        _held.Place = Vector2.Lerp(_held.Place, _hand, 1f - Mathf.Exp(-FollowSpeed * Time.unscaledDeltaTime));

        foreach (Ball ball in _balls)
        {
            foreach (Ball other in _balls)
            {
                Vector2 between = other.Place - ball.Place;
                float room = ball.Radius + other.Radius - between.magnitude;
                if (other != ball && other != _held && room > 0f) other.Place += between.normalized * room;
            }
        }
    }

    private void LateUpdate()
    {
        if (_isWaiting && _dust.GetCover(transform.TransformPoint(0f, -Half.y * StrikeCover, 0f)) == 1f) Grow();

        Vector2 opening = GetOpening();
        float zoom = Inside.y / _shownRadius;
        _table.transform.localScale = Vector3.one * (zoom * opening.y);
        LayWindow(Half * opening, zoom);

        // The hole goes a bit past the walls, but there is none before the line strikes
        Vector2 hole = Half * opening + Vector2.one * Clearing;
        _dust.SetHole(transform.position, hole, Vector2.one * opening.x);
        _lowerDust.SetHole(transform.position, hole, Vector2.one * opening.x);
        if (_ghost == null) return; // Nothing links an item alone

        if (Time.unscaledTime >= _nextJitter)
        {
            _nextJitter = Time.unscaledTime + JitterTime;
            foreach (Ball ball in _balls)
            {
                for (int i = 1; i < ball.Jitter.Length - 1; i++) ball.Jitter[i] = Random.insideUnitCircle * JitterSize;
            }
        }

        for (int i = 0; i < _balls.Count; i++) DrawLine(_balls[i], _balls[(i + 1) % _balls.Count]);
    }

    private void DrawLine(Ball ball, Ball next)
    {
        Vector2 way = next.Place - ball.Place;
        ball.Line.enabled = way.magnitude > ball.Radius + next.Radius;
        if (!ball.Line.enabled) return;

        // The width of a line does not follow its parent
        ball.Line.widthMultiplier = _linePrefab.widthMultiplier * _table.transform.lossyScale.x;
        Vector2 start = ball.Place + way.normalized * ball.Radius;
        Vector2 end = next.Place - way.normalized * next.Radius;
        for (int i = 0; i < ball.Jitter.Length; i++) ball.Line.SetPosition(i, (Vector3)Vector2.Lerp(start, end, i / (ball.Jitter.Length - 1f)) + ball.Jitter[i]);
    }

    private Vector2 GetSlot(int slot)
    {
        float angle = (_angle + slot * 360f / _balls.Count) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _orbitRadius;
    }

    private Vector2 GetPlace(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, click.position, click.pressEventCamera, out Vector3 place);
        return _table.transform.InverseTransformPoint(place);
    }
}
