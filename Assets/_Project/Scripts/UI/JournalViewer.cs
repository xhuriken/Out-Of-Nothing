using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

/// <summary>
/// The only place of the journal that shows an item: a small round copy of the zone, seen through a hole in the dust.
/// With a recipe, its balls are already selected and turn around the machine they make. Without one, the item is there alone.
/// The player can move the balls inside the walls, and nothing more. Released, they go back to their places.
/// It grows and shrinks by itself: the dust and the texts around it have their own motion. From an item to the next it stays open, and only what is inside changes.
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
    [Tooltip("Holds the ground, under the dust. Its walls touch the sides of this rectangle.")]
    [SerializeField] private Transform _zone;
    [SerializeField] private Renderer _ground;
    [Tooltip("The walls and what is around them, drawn like the ones of the real zone.")]
    [SerializeField] private Renderer _outside;
    [SerializeField] private PowderGraphic _dust;
    [Tooltip("What the game shows on a selected ball.")]
    [SerializeField] private GameObject _haloPrefab;
    [SerializeField] private LineRenderer _linePrefab;

    private const float OpenDuration = 0.34f;
    private const float CloseDuration = 0.16f;
    private const float ZoomDuration = 0.3f;

    // An item leaves faster than the next one comes
    private const float ComeDuration = 0.28f;
    private const float LeaveDuration = 0.13f;
    private const float TravelDuration = 0.45f;
    private const float JitterSize = 0.03f;
    private const float JitterTime = 0.05f;
    private const float GrabReach = 0.6f;
    private const float HeldScale = 1.25f;
    private const float FollowSpeed = 28f;

    // Size of the circle, from the ring of balls. In the game it is much larger, and the balls would be tiny here
    private const float Room = 1.35f;

    // Part of the circle a large machine takes: everything gets smaller with it, so it fits and keeps its real proportions
    private const float CraftFill = 0.9f;

    // The same for an item alone, and the smallest circle around it: a ball stays small
    private const float AloneFill = 0.6f;
    private const float MinRadius = 1.8f;

    // The walls and their surroundings are the ones of a zone of this size, seen from far
    private const float ZoneRadius = 10f;
    private const float WallThickness = 0.25f;

    // The dust starts at this many times the radius, and what is around the walls goes under it
    private const float Clearing = 1.55f;
    private const float OutsideSize = 2f * ZoneRadius * 2.2f;

    // The shader of the ground fades from this part of its radius
    private const float GroundFade = 0.7f;

    // Orders in the table
    private const int BallOrder = 2;
    private const int HaloOrder = 3;
    private const int ItemOrder = 5;

    private static readonly int ZoneHalfSizeId = Shader.PropertyToID("_ZoneHalfSize");
    private static readonly int WallThicknessId = Shader.PropertyToID("_WallThickness");
    private static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
    private static readonly int CopySizeId = Shader.PropertyToID("_CopySize");
    private static readonly int GroundSizeId = Shader.PropertyToID("_HaloSize");
    private static readonly int GroundShapeId = Shader.PropertyToID("_HaloShape");
    private static readonly int GroundLightId = Shader.PropertyToID("_HaloLight");

    private readonly List<Ball> _balls = new List<Ball>();
    private EntityLook _ghost;
    private Ball _held;
    private Vector2 _hand;
    private float _angle;
    private float _nextJitter;
    private float _radius = 1f;
    private float _shownRadius;
    private float _openness;
    private bool _isWaiting; // For the dust to be all around
    private float _orbitRadius;
    private float _orbitSpeed;

    private void Awake()
    {
        // With corners as large as itself, the zone is round. OutsideZone writes in the same block
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetVector(ZoneHalfSizeId, Vector2.one * ZoneRadius);
        block.SetFloat(CornerRadiusId, ZoneRadius);
        block.SetFloat(WallThicknessId, WallThickness);
        block.SetFloat(CopySizeId, OutsideSize);
        _outside.SetPropertyBlock(block);
    }

    /// <summary>
    /// Shows an item. The balls of its recipe fly to their places around it: the ones that are already there only change place.
    /// </summary>
    /// <param name="recipe">Null when the player cannot craft it.</param>
    public void Show(ItemData item, CraftRecipeSO recipe)
    {
        Release();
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

        foreach (Ball ball in old)
        {
            Leave(ball.Body);
            if (ball.Line != null) Destroy(ball.Line.gameObject);
        }
        SpreadBalls();
        Open();
    }

    /// <summary>
    /// Shrinks until there is nothing left.
    /// </summary>
    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        Release();
        _isWaiting = false;
        DOTween.Kill(this);
        Animate(DOTween.To(() => _openness, value => _openness = value, 0f, CloseDuration).SetEase(Ease.InQuad).OnComplete(() => gameObject.SetActive(false)));
    }

    /// <summary>
    /// Opens the circle, or only changes its scale if it is already there.
    /// </summary>
    private void Open()
    {
        DOTween.Kill(this);
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            _isWaiting = true;
            _shownRadius = _radius;
            LayGround();
            LateUpdate();
            return;
        }

        if (!_isWaiting) Grow();
        Animate(DOTween.To(() => _shownRadius, value => _shownRadius = value, _radius, ZoomDuration).SetEase(Ease.OutCubic).OnUpdate(LayGround));
    }

    private void Grow()
    {
        _isWaiting = false;
        if (_openness < 1f) Animate(DOTween.To(() => _openness, value => _openness = value, 1f, OpenDuration).SetEase(Ease.OutExpo));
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
        _openness = 0f;
        _dust.SetHole(default, default, default);
    }

    /// <summary>
    /// Gives its size to the zone: a piece of ground at the scale of the balls, with no body to bend it, and the walls around it.
    /// </summary>
    private void LayGround()
    {
        float groundRadius = _shownRadius / GroundFade;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetFloat(GroundSizeId, groundRadius);
        block.SetVector(GroundShapeId, new Vector4(0.001f, 0f, 0.001f, 0f));
        block.SetVector(GroundLightId, Vector4.zero);
        _ground.SetPropertyBlock(block);
        _ground.transform.localScale = Vector3.one * (2f * groundRadius);
        _outside.transform.localScale = Vector3.one * (OutsideSize * _shownRadius / ZoneRadius);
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
        return new Ball { Data = data, Body = look.transform, Line = line, Jitter = new Vector3[line.positionCount], Radius = data.radius };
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
            if (part != _linePrefab.transform) Destroy(part.gameObject);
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
        if (_isWaiting) return; // The balls leave the middle when the circle opens

        if (_held == null) Turn();
        else Follow();

        for (int i = 0; i < _balls.Count; i++)
        {
            _balls[i].Place = Vector2.ClampMagnitude(_balls[i].Place, _shownRadius - WallThickness * _shownRadius / ZoneRadius - _balls[i].Radius);
            _balls[i].Body.localPosition = _balls[i].Place;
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
        float radius = ((RectTransform)transform).rect.width * 0.5f;
        if (_isWaiting && _dust.GetCover(transform.TransformPoint(0f, -radius, 0f)) == 1f) Grow();
        _table.transform.localScale = Vector3.one * (radius / _shownRadius * _openness);
        _zone.localScale = _table.transform.localScale;
        _dust.SetHole(transform.position, Vector2.one * (radius * Clearing), Vector2.one * _openness);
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
