using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

/// <summary>
/// The only place of the journal that shows an item: a small copy of the zone with its walls, seen through a hole in the mist. Both take the shape of what they show.
/// With a recipe, its balls are already selected and turn around the machine they make. Without one, the item is there alone.
/// The player can move the balls inside the walls, and nothing more. Released, they go back to their places. A page of the doc plays its scene there instead.
/// Everything is under the mist. For another page the hole shuts to one side and opens from the other, as if the mist crossed it with the page.
/// For another item it shuts to its middle, and opens again. What it shows changes when nothing of it is seen.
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

    [Tooltip("Holds the balls, under the mist. One unit in it is one unit of the game.")]
    [SerializeField] private SortingGroup _table;
    [Tooltip("The ground in the walls.")]
    [SerializeField] private Renderer _ground;
    [Tooltip("The walls and what is around them, drawn like the ones of the real zone.")]
    [SerializeField] private Renderer _outside;
    [SerializeField] private PowderGraphic _mist;
    [Tooltip("Plays the scenes of the pages, in the table.")]
    [SerializeField] private DemoPlayer _demo;
    [Tooltip("What the game shows on a selected ball.")]
    [SerializeField] private GameObject _haloPrefab;
    [SerializeField] private LineRenderer _linePrefab;

    private const float TravelDuration = 0.45f;
    private const float JitterSize = 0.03f;
    private const float JitterTime = 0.05f;
    private const float GrabReach = 0.6f;
    private const float HeldScale = 1.25f;
    private const float FollowSpeed = 28f;

    // Room that a recipe takes, from the ring of balls
    private const float Room = 1.35f;

    // Part of this room that a large machine takes: everything gets smaller with it, so it fits and keeps its real proportions
    private const float CraftFill = 0.9f;

    // The same for an item alone, and the smallest room around it: a ball stays small
    private const float AloneFill = 0.6f;
    private const float MinRadius = 1.8f;

    // The largest size of one unit of the game, in the units of the menu
    private const float MaxZoom = 170f;

    // The walls and their surroundings are the ones of a zone seen from far, whatever the zoom is. In the units of the menu
    private const float ZoneUnit = 20f;
    private const float WallThickness = 5f;
    private const float Corner = 30f;

    // What is around the walls goes on this far under the mist
    private const float Surroundings = 340f;

    // The shader of the ground fades from this part of its radius: the corners of the ground are there
    private const float GroundFade = 0.7f;

    // Orders in the table
    private const int BallOrder = 2;
    private const int HaloOrder = 3;
    private const int ItemOrder = 5;

    private static readonly int GroundSizeId = Shader.PropertyToID("_HaloSize");
    private static readonly int GroundShapeId = Shader.PropertyToID("_HaloShape");
    private static readonly int GroundLightId = Shader.PropertyToID("_HaloLight");
    private static readonly int ZoneHalfSizeId = Shader.PropertyToID("_ZoneHalfSize");
    private static readonly int WallThicknessId = Shader.PropertyToID("_WallThickness");
    private static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
    private static readonly int CopySizeId = Shader.PropertyToID("_CopySize");

    private readonly List<Ball> _balls = new List<Ball>();
    private EntityLook _ghost;
    private Ball _held;
    private Vector2 _hand;
    private float _angle;
    private float _nextJitter;
    private Vector2 _view = Vector2.one; // Half of the place that the scene needs, in units of the game
    private bool _isWaiting; // For the mist to be all around
    private Action _next; // Puts the next scene in the hole
    private float _orbitRadius;
    private float _orbitSpeed;

    private MaterialPropertyBlock _block;
    private Mesh _groundMesh;
    private Vector3[] _groundCorners;
    private readonly Vector2[] _groundPlaces = new Vector2[4];
    private (Vector2 half, float zoom, bool hasWalls) _laid;

    // Half of the largest room there is for a scene
    private Vector2 Inside => ((RectTransform)transform).rect.size * 0.5f - Vector2.one * _mist.Look.windowRoom;

    private Vector2 Center => _mist.GetPlace(transform.position);

    // Half of what the mist leaves clear
    private Vector2 Half => _view * Zoom + Vector2.one * _mist.Look.windowRoom;

    private PowderContour Window => PowderContour.Box(Center, Half, _mist.Look.windowRoundness);

    // Size of one unit of the game
    private float Zoom => Mathf.Min(MaxZoom, Inside.x / _view.x, Inside.y / _view.y);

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
    /// Shows an item, in grey if it is only a hint, with the balls of its recipe around it.
    /// </summary>
    /// <param name="recipe">Null when the player cannot craft it.</param>
    /// <param name="step">The way the page goes: 1 for down, -1 for up, 0 when it is another item.</param>
    public void Show(ItemData item, CraftRecipeSO recipe, int step) => Change(step, () =>
    {
        EntityLook look = EntityLook.Create(item.previewPrefab, _table.transform);
        look.Sort(_table.sortingLayerID, ItemOrder);
        if (recipe == null)
        {
            _orbitRadius = 0f;
            float radius = Mathf.Max(MinRadius, look.Reach / AloneFill);
            _view = Vector2.one * radius;
            if (WishManager.GetKnowledge(item) != Knowledge.Known) look.TurnIntoGhost();
            _balls.Add(new Ball { Body = look.transform, Radius = Mathf.Min(look.Reach, radius * AloneFill) });
        }
        else
        {
            CraftingManager crafting = CraftingManager.Instance;
            _orbitRadius = crafting.OrbitRadius;
            _orbitSpeed = crafting.OrbitSpeed;
            _view = Vector2.one * Mathf.Max(_orbitRadius * Room, look.Reach / CraftFill);
            look.TurnIntoGhost();
            _ghost = look;
            foreach (CraftRecipeSO.BallRequirement need in recipe.requirements)
            {
                for (int i = 0; i < need.count; i++) _balls.Add(CreateBall(need.ballData));
            }
        }
        SpreadBalls();
    });

    /// <summary>
    /// Plays the scene of a page.
    /// </summary>
    /// <param name="step">The way the page goes: 1 for down, -1 for up, 0 when it is another item.</param>
    public void Play(ItemData item, DocPage page, int step) => Change(step, () =>
    {
        _demo.Play(item, page, _table.sortingLayerID, ItemOrder);
        _view = _demo.View;
    });

    /// <summary>
    /// Shuts the hole.
    /// </summary>
    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        Release();
        if (_isWaiting) gameObject.SetActive(false);
        else _mist.Move(PowderBody.Hole, PowderContour.Shut(Center, _mist.Look.Inside), _mist.Look.windowClosing).OnComplete(() => gameObject.SetActive(false));
    }

    /// <summary>
    /// Opens the hole on a scene. If it is already open, it shuts for a moment to change it. The player never waits for it: the last scene asked for is the one that comes.
    /// </summary>
    private void Change(int step, Action next)
    {
        _next = next;
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            _isWaiting = true;
        }
        if (_isWaiting)
        {
            PutNext();
            return;
        }

        PowderLook look = _mist.Look;
        PowderContour shut = PowderContour.Shut(Center, look.Inside);
        PowderFlip flip = step < 0 ? PowderFlip.Upside : PowderFlip.None;
        if (step != 0)
        {
            shut = Window.Flatten(Center.y + step * Half.y, look.Inside);
            _mist.Blow(Vector2.up * (look.parallax * step));
        }
        _mist.Move(PowderBody.Hole, shut, step == 0 ? look.windowClosing : look.notchClosing, flip).OnComplete(() =>
        {
            PutNext();
            if (step != 0) _mist.Put(PowderBody.Hole, Window.Flatten(Center.y - step * Half.y, look.Inside));
            _mist.Move(PowderBody.Hole, Window, step == 0 ? look.windowOpening : look.notchOpening, flip);
        });
    }

    private void PutNext()
    {
        Clear();
        _next();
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
        Clear();
    }

    /// <summary>
    /// Gives its size to the zone: a piece of ground at the scale of the balls, with no body to bend it, and the walls around it.
    /// </summary>
    /// <param name="half">Half of what the walls leave, in the units of the menu.</param>
    /// <param name="zoom">Size of one unit of the game.</param>
    /// <param name="hasWalls">Without them, the ground goes on under the mist.</param>
    private void LayZone(Vector2 half, float zoom, bool hasWalls)
    {
        if (_laid == (half, zoom, hasWalls)) return;

        _laid = (half, zoom, hasWalls);
        if (!hasWalls) half += Vector2.one * (_mist.Look.windowRoom + _mist.Look.edgeThickness);

        // The shader draws a round piece. This one is a rectangle in this circle
        for (int i = 0; i < _groundPlaces.Length; i++) _groundPlaces[i] = Vector2.one * 0.5f + half.normalized * GroundFade * _groundCorners[i];
        _groundMesh.SetUVs(0, _groundPlaces);
        _ground.transform.localScale = half * 2f;
        _block.Clear();
        _block.SetFloat(GroundSizeId, half.magnitude / (GroundFade * zoom));
        _block.SetVector(GroundShapeId, new Vector4(0.001f, 0f, 0.001f, 0f));
        _block.SetVector(GroundLightId, Vector4.zero);
        _ground.SetPropertyBlock(_block);
        if (!hasWalls) return;

        // OutsideZone writes in the same block
        Vector2 copy = (half + Vector2.one * Surroundings) * 2f;
        _outside.transform.localScale = copy;
        _outside.GetPropertyBlock(_block);
        _block.SetVector(CopySizeId, copy / ZoneUnit);
        _block.SetVector(ZoneHalfSizeId, half / ZoneUnit);
        _block.SetFloat(CornerRadiusId, Corner / ZoneUnit);
        _block.SetFloat(WallThicknessId, WallThickness / ZoneUnit);
        _outside.SetPropertyBlock(_block);
    }

    private Ball CreateBall(BallDataSO data)
    {
        EntityLook look = EntityLook.Create(data.prefab.gameObject, _table.transform);
        look.Sort(_table.sortingLayerID, BallOrder);
        SortingGroup halo = Instantiate(_haloPrefab, look.transform).AddComponent<SortingGroup>();
        halo.sortingLayerID = _table.sortingLayerID;
        halo.sortingOrder = HaloOrder;

        LineRenderer line = Instantiate(_linePrefab, _table.transform);
        line.gameObject.SetActive(true);

        // A recipe can wait for a ball that the player never had
        if (!WishManager.IsKnown(data)) look.TurnIntoGhost();
        return new Ball { Data = data, Body = look.transform, Line = line, Jitter = new Vector3[line.positionCount], Radius = data.radius };
    }

    private void Clear()
    {
        _demo.Stop();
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
        if (_isWaiting) return; // The balls leave the middle when the hole opens

        if (_held == null) Turn();
        else Follow();

        foreach (Ball ball in _balls)
        {
            Vector2 way = _view - Vector2.one * ball.Radius;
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
        if (!_mist.HasSheet)
        {
            // All the mist has gone before the hole could shut
            gameObject.SetActive(false);
            return;
        }
        if (_isWaiting && _mist.IsWide)
        {
            _isWaiting = false;
            _mist.Move(PowderBody.Hole, Window, _mist.Look.windowOpening);
        }

        // The screen can change its size, and the sliders the room around the scene
        else if (!_isWaiting && !_mist.IsMoving(PowderBody.Hole)) _mist.Put(PowderBody.Hole, Window);
        bool hasWalls = _mist.Look.walls;
        _ground.enabled = !_isWaiting;
        _outside.enabled = !_isWaiting && hasWalls;

        float zoom = Zoom;
        Vector2 half = _view * zoom;
        _table.transform.localScale = _isWaiting ? Vector3.zero : Vector3.one * zoom;
        LayZone(half, zoom, hasWalls);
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
