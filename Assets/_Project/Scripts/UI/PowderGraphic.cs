using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// A part of the mist that has its own contour. The hole is what the last one leaves clear.
/// </summary>
public enum PowderBody { Left, Right, Sheet, Hole }

/// <summary>
/// Hides what is written on a part of the mist, in grains. The mist itself does not change.
/// </summary>
public class PowderCover
{
    public readonly RectTransform Area;
    public readonly Vector2 Way;

    /// <summary>
    /// 0 when all shows, 1 when nothing does.
    /// </summary>
    public float Amount;

    /// <param name="way">Where what it hides goes: the other side leaves first and comes back last. Zero to dissolve everywhere at once.</param>
    public PowderCover(RectTransform area, Vector2 way)
    {
        Area = area;
        Way = way;
    }
}

/// <summary>
/// The only mist of the menus, over the whole screen. The panels give it contours, and it moves its points from one to the next: so a menu that opens, a page that turns and
/// a window that shuts are all the same mist that changes its shape. PowderField.shader draws this shape in a small texture, and UIPowder.shader draws the mist from it.
/// The color of the graphic is the light of the smoke.
/// </summary>
[DefaultExecutionOrder(100)] // After everything that moves in a frame
[RequireComponent(typeof(CanvasRenderer))]
public class PowderGraphic : Graphic
{
    [SerializeField] private PowderLook _look;
    [SerializeField] private Material _field;
    [Tooltip("The same mist over the texts and the icons, for when they dissolve.")]
    [SerializeField] private Graphic _veil;

    private const float ScreenHeight = 1080f;
    private const int FieldHeight = 180;
    private const int CoverCount = 4;

    private const float GatherDuration = 0.25f;

    // The most a tint changes the light of the smoke: the mist stays a mist
    private const float TintPart = 0.55f;

    // The opening of the smoke runs after the pointer, and closes behind it
    private const float PointerSpeed = 14f;
    private const float WakeSpeed = 2.4f;

    // The wind goes down by itself
    private const float WindFade = 3.2f;

    // The edges are all agitated from this speed of the contours, in units per second. They calm down slower than they start
    private const float StirSpeed = 900f;
    private const float StirRise = 14f;
    private const float StirFall = 3f;

    // A contour that changes its mind slows down for this long, instead of a sudden stop. A very fast one does not go too far
    private const float SlowDuration = 0.2f;
    private const float MaxSpeed = 4000f;

    // Two parts of the mist melt into each other when they are near. The sheet stays this far in the strip, so nothing shows when it leaves it or goes back in it
    private const float MeltRoom = 80f;

    // Part of the way of the contours that the smoke takes
    private const float SmokePush = 0.6f;

    private static readonly Vector4 Nowhere = new Vector4(-100000f, -100000f, 0f, 0f);

    private static readonly int FieldId = Shader.PropertyToID("_PowderField");
    private static readonly int SizeId = Shader.PropertyToID("_PowderSize");
    private static readonly int PointsId = Shader.PropertyToID("_PowderPoints");
    private static readonly int BodiesId = Shader.PropertyToID("_PowderBodies");
    private static readonly int CoversId = Shader.PropertyToID("_PowderCovers");
    private static readonly int CoverAmountsId = Shader.PropertyToID("_PowderCoverAmounts");
    private static readonly int CoverWaysId = Shader.PropertyToID("_PowderCoverWays");
    private static readonly int FlowId = Shader.PropertyToID("_PowderFlow");
    private static readonly int EdgeId = Shader.PropertyToID("_PowderEdge");
    private static readonly int SmokeId = Shader.PropertyToID("_PowderSmoke");
    private static readonly int CloudsId = Shader.PropertyToID("_PowderClouds");
    private static readonly int ClockId = Shader.PropertyToID("_PowderClock");
    private static readonly int MotesId = Shader.PropertyToID("_PowderMotes");
    private static readonly int RiseId = Shader.PropertyToID("_PowderRise");
    private static readonly int LightId = Shader.PropertyToID("_PowderLight");
    private static readonly int GrainId = Shader.PropertyToID("_PowderGrain");
    private static readonly int LookId = Shader.PropertyToID("_PowderLook");
    private static readonly int PointerId = Shader.PropertyToID("_PowderPointer");
    private static readonly int SpotsId = Shader.PropertyToID("_PowderSpots");
    private static readonly int WindId = Shader.PropertyToID("_PowderWind");

    private class Body
    {
        public PowderContour Shape;
        public bool IsThere;
        public PowderShape Owner; // The panel that it is behind
        public Tween Motion;
        public readonly Vector2[] Speeds = new Vector2[PowderContour.Count];
        public float SwellSpeed;

        private PowderContour _last;
        private bool _isNew = true; // It has no last contour to come from

        public bool IsMoving => Motion.IsActive() && !Motion.IsComplete();

        public void Halt()
        {
            Array.Clear(Speeds, 0, Speeds.Length);
            SwellSpeed = 0f;
        }

        /// <summary>
        /// Gives a contour that does not come from the last one.
        /// </summary>
        public void Jump(PowderContour shape)
        {
            Shape = shape;
            _isNew = true;
            Halt();
        }

        /// <summary>
        /// Reads the speed of the points in this frame.
        /// </summary>
        /// <returns>The fastest one.</returns>
        public float Measure(float delta)
        {
            float fastest = 0f;
            if (delta > 0f && !_isNew)
            {
                for (int i = 0; i < Speeds.Length; i++)
                {
                    Speeds[i] = Vector2.ClampMagnitude((Shape.Points[i] - _last.Points[i]) / delta, MaxSpeed);
                    fastest = Mathf.Max(fastest, Speeds[i].magnitude);
                }
                SwellSpeed = Mathf.Clamp((Shape.Swell - _last.Swell) / delta, -MaxSpeed, MaxSpeed);
            }
            _last = Shape;
            _isNew = false;
            return IsThere ? fastest : 0f;
        }
    }

    private readonly Body[] _bodies = { new Body(), new Body(), new Body(), new Body() };
    private readonly List<PowderCover> _covers = new List<PowderCover>();
    private readonly Vector4[] _points = new Vector4[4 * PowderContour.Count];
    private readonly Vector4[] _coverAreas = new Vector4[CoverCount];
    private readonly Vector4[] _coverWays = new Vector4[CoverCount];
    private readonly Vector4[] _spots = new Vector4[4];

    private RenderTexture _texture;
    private RenderTexture _lastTexture; // The push of the smoke goes on from it
    private float _left; // Part of the mist that has dissolved
    private float _stir;
    private Vector4 _clock;
    private Vector2 _pointer;
    private Vector2 _wake;
    private Vector2 _blown;
    private Vector2 _wind;
    private Color _tint;
    private float _tintStrength;
    private Tween _tinting;
    private Tween _dissolving;

    public PowderLook Look => _look;

    /// <summary>
    /// True once the mist covers the whole screen, with no hole.
    /// </summary>
    public bool IsWide => GetBody(PowderBody.Sheet) is { IsThere: true, IsMoving: false } && !GetBody(PowderBody.Hole).IsMoving && _left == 0f;

    /// <summary>
    /// True while the mist is over the whole screen, or on its way.
    /// </summary>
    public bool HasSheet => GetBody(PowderBody.Sheet).IsThere;

    /// <summary>
    /// Light of the smoke, with a bit of the color of what the menu shows.
    /// </summary>
    public Color Light => Color.Lerp(color, _tint * color.maxColorComponent, _tintStrength * TintPart);

    private Vector2 Size => rectTransform.rect.size;

    // While the mist dissolves, each place loses this much depth: the deepest one has nothing left
    private float DissolveDepth => Size.y * 0.5f + _look.Inside + _look.Outside;

    private Body GetBody(PowderBody body) => _bodies[(int)body];

    /// <summary>
    /// Gives a place on the reference screen, from its lower left corner.
    /// </summary>
    public Vector2 GetPlace(Vector3 world) => (Vector2)rectTransform.InverseTransformPoint(world) - rectTransform.rect.min;

    /// <summary>
    /// Sends a place that is out of the screen farther, so the edges of the mist never wave in the screen there.
    /// </summary>
    public Vector2 Overflow(Vector2 place)
    {
        Vector2 way = new Vector2(place.x < 0f ? -1f : place.x > Size.x ? 1f : 0f, place.y < 0f ? -1f : place.y > Size.y ? 1f : 0f);
        return place + way * _look.Inside;
    }

    /// <summary>
    /// How deep a place is in the mist, negative out of it. The waves of the edges do not count.
    /// </summary>
    /// <param name="world">World position.</param>
    public float GetDepth(Vector3 world)
    {
        Vector2 place = GetPlace(world);
        float depth = Mathf.Max(GetDepth(PowderBody.Left, place), GetDepth(PowderBody.Right, place), Mathf.Min(GetDepth(PowderBody.Sheet, place), -GetDepth(PowderBody.Hole, place)));
        return depth - _left * DissolveDepth;
    }

    private float GetDepth(PowderBody id, Vector2 place)
    {
        Body body = GetBody(id);
        return body.IsThere ? -body.Shape.GetDistance(place) : -10000f;
    }

    #region Shapes

    /// <summary>
    /// Brings the mist behind a panel. If it is already behind another one, it goes back a bit and returns: what is written changes meanwhile.
    /// </summary>
    public void Come(PowderShape shape)
    {
        Body body = GetBody(shape.Side);
        PowderContour goal = shape.GetContour();
        bool isSwap = body.IsThere && body.Owner != null && body.Owner != shape;
        if (!body.IsThere) Put(shape.Side, Hide(shape, goal));
        body.Owner = shape;
        Move(shape.Side, goal, isSwap ? _look.panelSwapping : _look.panelOpening, GetFlip(shape));
    }

    /// <summary>
    /// Sends the mist of a panel out of the screen, unless another panel took it.
    /// </summary>
    public void Leave(PowderShape shape)
    {
        if (GetBody(shape.Side).Owner != shape) return;

        GetBody(shape.Side).Owner = null;
        Move(shape.Side, Hide(shape, shape.GetContour()), _look.panelClosing, GetFlip(shape)).OnComplete(() => Remove(shape.Side));
    }

    /// <summary>
    /// Sends the mist over the whole screen.
    /// </summary>
    /// <param name="center">Where the window will open, as a world position.</param>
    public void Widen(Vector3 center)
    {
        PowderContour full = GetFull();
        if (GetBody(PowderBody.Sheet).IsThere)
        {
            Move(PowderBody.Sheet, full, _look.pageFromStrip);
            return;
        }

        PowderContour shut = PowderContour.Shut(GetPlace(center), _look.Inside);
        if (_look.comesFromSides)
        {
            Put(PowderBody.Sheet, full);
            Put(PowderBody.Hole, full);
            Move(PowderBody.Hole, shut, _look.pageFromSides);
            return;
        }
        Put(PowderBody.Sheet, GetBody(PowderBody.Left).Shape.Shrink(MeltRoom));
        Put(PowderBody.Hole, shut);
        Move(PowderBody.Sheet, full, _look.pageFromStrip);
    }

    /// <summary>
    /// Takes back the mist that went over the whole screen.
    /// </summary>
    /// <param name="center">The middle of the window, as a world position.</param>
    /// <param name="delay">Until the window is shut.</param>
    public Tween Fold(Vector3 center, float delay) => Fold(GetPlace(center), delay);

    private Tween Fold(Vector2 center, float delay)
    {
        PowderShape strip = GetBody(PowderBody.Left).Owner;
        bool isToCenter = _look.leavesByCenter || strip == null;
        PowderContour goal = isToCenter ? PowderContour.Shut(center, _look.Outside) : strip.GetContour().Shrink(MeltRoom);

        // A sheet that still comes has no window to wait for: it turns back at once
        if (IsMoving(PowderBody.Sheet)) delay = 0f;
        return Move(PowderBody.Sheet, goal, isToCenter ? _look.pageToCenter : _look.pageToStrip).SetDelay(delay).OnComplete(() =>
        {
            Remove(PowderBody.Sheet);
            Remove(PowderBody.Hole);
        });
    }

    /// <summary>
    /// Dissolves all the mist: it leaves from its edges and by holes that grow everywhere.
    /// </summary>
    public void Dissolve()
    {
        _dissolving?.Kill();
        _dissolving = DOTween.To(() => _left, value => _left = value, 1f, _look.dissolveDuration * (1f - _left)).SetEase(_look.dissolveSpeed).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            for (int i = 0; i < _bodies.Length; i++) Remove((PowderBody)i);
            _left = 0f;
        });
    }

    /// <summary>
    /// Brings back a mist that dissolves, before the panels say which shape it takes.
    /// </summary>
    public void Gather()
    {
        if (_left == 0f) return;

        _dissolving?.Kill();
        _dissolving = DOTween.To(() => _left, value => _left = value, 0f, GatherDuration).SetEase(Ease.OutSine).SetUpdate(true).SetLink(gameObject);
        if (HasSheet) Fold(GetBody(PowderBody.Hole).Shape.Points[0], 0f);
    }

    /// <summary>
    /// Moves the points of a contour from where they are. What already moves turns without a jolt.
    /// </summary>
    /// <param name="motion">One of the motions of the look, that says how they go.</param>
    public Tween Move(PowderBody id, PowderContour goal, PowderMotion motion, PowderFlip flip = PowderFlip.None)
    {
        Remember(id, goal, motion, flip);
        return Move(GetBody(id), goal, motion, flip);
    }

    private Tween Move(Body body, PowderContour goal, PowderMotion motion, PowderFlip flip)
    {
        body.Motion?.Kill();
        PowderContour from = body.Shape;
        Vector2[] speeds = (Vector2[])body.Speeds.Clone();
        float swellSpeed = body.SwellSpeed;
        float duration = _look.GetDuration(motion);
        float slowing = Mathf.Min(duration, SlowDuration);
        body.Motion = DOVirtual.Float(0f, 1f, duration, progress =>
        {
            float slowed = Mathf.Clamp01(progress * duration / slowing);
            body.Shape = motion.Blend(from, goal, progress, _look.disorder, flip).Push(speeds, swellSpeed, slowing * slowed * (1f - slowed) * (1f - slowed));
            if (progress >= 1f) body.Halt();
        }).SetEase(Ease.Linear).SetUpdate(true).SetLink(gameObject);
        return body.Motion;
    }

    private static PowderFlip GetFlip(PowderShape shape) => shape.Side == PowderBody.Right ? PowderFlip.Sideways : PowderFlip.None;

    public bool IsMoving(PowderBody id) => GetBody(id).IsMoving;

    /// <summary>
    /// Gives its contour to a part of the mist at once.
    /// </summary>
    public void Put(PowderBody id, PowderContour shape)
    {
        Body body = GetBody(id);
        body.Motion?.Kill();
        body.Jump(shape);
        body.IsThere = true;
    }

    /// <summary>
    /// Takes a part of the mist away at once.
    /// </summary>
    public void Remove(PowderBody id)
    {
        Body body = GetBody(id);
        body.Motion?.Kill();
        body.IsThere = false;
        body.Owner = null;
    }

    private PowderContour GetFull() => PowderContour.Box(Size * 0.5f, Size * 0.5f + Vector2.one * _look.Inside, 0f);

    // From its place to past its side of the screen
    private PowderContour Hide(PowderShape shape, PowderContour contour)
    {
        float left = float.MaxValue;
        float right = float.MinValue;
        foreach (Vector2 point in contour.Points)
        {
            left = Mathf.Min(left, point.x);
            right = Mathf.Max(right, point.x);
        }
        float room = _look.Outside;
        return contour.Shift(Vector2.right * (shape.Side == PowderBody.Left ? -right - room : Size.x - left + room));
    }

    #endregion

    #region Replay

    // What a motion found when it last played. Only the editor uses it
    private readonly Dictionary<PowderMotion, Action> _past = new Dictionary<PowderMotion, Action>();
    private Body[] _replayed; // Drawn in place of the others

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    private void Remember(PowderBody id, PowderContour goal, PowderMotion motion, PowderFlip flip)
    {
        Body[] before = Copy(_bodies);
        _past[motion] = () =>
        {
            Body[] replayed = Copy(before);
            _replayed = replayed;
            Move(replayed[(int)id], goal, motion, flip).OnComplete(() =>
            {
                if (_replayed == replayed) _replayed = null;
            });
        };

        static Body[] Copy(Body[] bodies) => Array.ConvertAll(bodies, body => new Body { Shape = body.Shape, IsThere = body.IsThere });
    }

    /// <summary>
    /// Shows a motion again as it last played, to set it in the editor. The menu itself does not change.
    /// </summary>
    /// <returns>False if it never played.</returns>
    public bool Replay(PowderMotion motion)
    {
        if (!_past.TryGetValue(motion, out Action play)) return false;

        play();
        return true;
    }

    #endregion

    #region Texts and smoke

    /// <summary>
    /// Adds something that can hide a part of what is written.
    /// </summary>
    /// <param name="way">Where what it hides goes. Zero to dissolve everywhere at once.</param>
    public PowderCover AddCover(RectTransform area, Vector2 way)
    {
        PowderCover cover = new PowderCover(area, way);
        _covers.Add(cover);
        return cover;
    }

    /// <summary>
    /// Gives a bit of color to the smoke, for what the menu shows now.
    /// </summary>
    /// <param name="strength">0 for no color, 1 for all the color that the mist can take. It stays dark in every case.</param>
    public void Tint(Color light, float strength, float duration)
    {
        _tinting?.Kill();

        // Without a tint there is no color to leave, nor to reach
        Color from = _tintStrength > 0f ? _tint : light;
        if (strength <= 0f) light = from;
        float start = _tintStrength;
        _tinting = DOVirtual.Float(0f, 1f, duration, progress =>
        {
            _tint = Color.Lerp(from, light, progress);
            _tintStrength = Mathf.Lerp(start, strength, progress);
        }).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>
    /// A gust pushes the smoke, and dies.
    /// </summary>
    /// <param name="way">How far it goes, on the reference screen.</param>
    public void Blow(Vector2 way) => _wind += way * WindFade;

    #endregion

    #region Drawing

    protected override void OnEnable()
    {
        base.OnEnable();
        foreach (Body body in _bodies) body.Shape = PowderContour.Shut(Vector2.zero, 0f);
        if (_look != null) Draw();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_texture == null) return;

        _texture.Release();
        _lastTexture.Release();
    }

    private void LateUpdate()
    {
        if (Application.isPlaying) Draw();
    }

    private void Draw()
    {
        float delta = Application.isPlaying ? Time.unscaledDeltaTime : 0f;
        _clock += new Vector4(_look.smokeSpeed, _look.smokePoolSpeed, 1f, _look.edgeWaveSpeed) * delta;
        Stir(delta);
        SetLook();
        MoveSmoke(delta);

        // A menu that is shut costs nothing
        bool isShown = Array.Exists(_replayed ?? _bodies, body => body.IsThere);
        if (canvasRenderer.cull == isShown)
        {
            // The canvas only sees the change with a new mesh
            canvasRenderer.cull = !isShown;
            SetVerticesDirty();
            if (isShown) FreeSmoke();
        }
        if (_veil != null) _veil.enabled = isShown && _covers.Exists(cover => cover.Amount > 0f);
        if (!isShown) return;

        foreach (Body body in _bodies)
        {
            // The screen can change its size
            if (body.Owner != null && !body.IsMoving) body.Shape = body.Owner.GetContour();
        }
        DrawField(delta);
    }

    /// <summary>
    /// The edges get agitated with the speed of the contours, then calm down.
    /// </summary>
    private void Stir(float delta)
    {
        float fastest = 0f;
        foreach (Body body in _bodies) fastest = Mathf.Max(fastest, body.Measure(delta));
        if (_replayed != null)
        {
            foreach (Body body in _replayed) fastest = Mathf.Max(fastest, body.Measure(delta));
        }
        float goal = _dissolving.IsActive() ? 1f : Mathf.Clamp01(fastest / StirSpeed);
        _stir = Mathf.Lerp(_stir, goal, 1f - Mathf.Exp(-(goal > _stir ? StirRise : StirFall) * delta));
    }

    private void SetLook()
    {
        float agitation = 1f + _look.agitation * _stir;
        Shader.SetGlobalVector(SizeId, new Vector4(Size.x, Size.y, 1f / Size.x, 1f / Size.y));
        Shader.SetGlobalVector(EdgeId, new Vector4(_look.edgeWaves * agitation, _look.edgeWaveSize, _left, _look.dissolveSize));
        Shader.SetGlobalVector(SmokeId, new Vector4(_look.smokePresence, _look.smokeDensity, _look.smokeRandomness, _look.smokeContrast));
        Shader.SetGlobalVector(CloudsId, new Vector4(_look.smokeSize, _look.smokePoolSize, DissolveDepth));
        Shader.SetGlobalVector(ClockId, _clock);
        Shader.SetGlobalVector(MotesId, new Vector4(_look.motes, _look.moteLight, _look.mousePush, _look.lights));
        Shader.SetGlobalVector(RiseId, new Vector4(_look.smokeDepth.x, Mathf.Max(_look.smokeDepth.y, _look.smokeDepth.x + 1f)));
        Shader.SetGlobalVector(LightId, Light.linear);
        Shader.SetGlobalVector(GrainId, new Vector4(_look.edgeThickness, _look.grainSpeed, _look.grainSize, _look.grainDensity));
        Shader.SetGlobalVector(LookId, new Vector4(_look.opacity, _look.veil, _look.agitation * _stir, _look.eatenGrains));
    }

    private void DrawField(float delta)
    {
        int width = Mathf.Max(1, Mathf.RoundToInt(FieldHeight * Size.x / Size.y));
        if (_texture == null || _texture.width != width)
        {
            if (_texture != null)
            {
                _texture.Release();
                _lastTexture.Release();
            }
            _texture = CreateField(width);
            _lastTexture = CreateField(width);
            FreeSmoke();
        }
        (_texture, _lastTexture) = (_lastTexture, _texture);
        _field.SetVector(FlowId, new Vector4(_look.smokePush * SmokePush * delta, Mathf.Exp(-delta / _look.smokePushFade)));

        Vector4 swells = Vector4.zero;
        Body[] bodies = _replayed ?? _bodies;
        for (int i = 0; i < bodies.Length; i++)
        {
            // A part that is not there is far out of the screen
            swells[i] = bodies[i].IsThere ? bodies[i].Shape.Swell : -10000f;
            for (int k = 0; k < PowderContour.Count; k++)
            {
                Vector2 place = bodies[i].Shape.Points[k];
                Vector2 speed = bodies[i].Speeds[k];
                _points[i * PowderContour.Count + k] = bodies[i].IsThere ? new Vector4(place.x, place.y, speed.x, speed.y) : Nowhere;
            }
        }
        _field.SetVectorArray(PointsId, _points);
        _field.SetVector(BodiesId, swells);

        Vector4 amounts = Vector4.zero;
        for (int i = 0; i < _covers.Count && i < CoverCount; i++)
        {
            Rect area = _covers[i].Area.rect;
            Vector2 from = GetPlace(_covers[i].Area.TransformPoint(area.min));
            Vector2 to = GetPlace(_covers[i].Area.TransformPoint(area.max));
            _coverAreas[i] = new Vector4(from.x, from.y, to.x, to.y);
            _coverWays[i] = _covers[i].Way;
            amounts[i] = _covers[i].Amount;
        }
        _field.SetVectorArray(CoversId, _coverAreas);
        _field.SetVectorArray(CoverWaysId, _coverWays);
        _field.SetVector(CoverAmountsId, amounts);

        RenderTexture before = RenderTexture.active;
        Graphics.Blit(_lastTexture, _texture, _field);
        RenderTexture.active = before;
        Shader.SetGlobalTexture(FieldId, _texture);
    }

    // xy: the shape, zw: how far the mist pushed its smoke
    private static RenderTexture CreateField(int width) => new RenderTexture(width, FieldHeight, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
    {
        name = "Powder Field", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
    };

    // Nothing pushes the smoke of a menu that comes
    private void FreeSmoke()
    {
        if (_texture == null) return;

        RenderTexture before = RenderTexture.active;
        RenderTexture.active = _texture;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = before;
    }

    /// <summary>
    /// The smoke opens under the pointer and around what is lit, and goes with the wind.
    /// </summary>
    private void MoveSmoke(float delta)
    {
        float scale = ScreenHeight / Screen.height;
        if (Application.isPlaying && Mouse.current != null)
        {
            _pointer = Vector2.Lerp(_pointer, Mouse.current.position.ReadValue() * scale, 1f - Mathf.Exp(-PointerSpeed * delta));
            _wake = Vector2.Lerp(_wake, _pointer, 1f - Mathf.Exp(-WakeSpeed * delta));
        }
        Shader.SetGlobalVector(PointerId, new Vector4(_pointer.x, _pointer.y, _wake.x, _wake.y));

        PowderLight.FindSpots(_spots, scale, _look);
        Shader.SetGlobalVectorArray(SpotsId, _spots);

        _blown += _wind * delta;
        _wind *= Mathf.Exp(-WindFade * delta);
        Shader.SetGlobalVector(WindId, _blown);
    }

    #endregion
}
