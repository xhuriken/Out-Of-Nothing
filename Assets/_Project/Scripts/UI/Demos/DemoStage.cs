using System;
using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Something that a scene moves: the look of a ball or of a machine, or a drawing.
/// </summary>
internal class DemoActor
{
    // The balls get smaller at this distance of the walls, so nothing ever goes through them
    private const float EdgeFade = 0.9f;

    public readonly Transform Body;
    public readonly EntityLook Look; // Null for a drawing

    // What a scene changes. Each moment starts again from the values of the beginning
    public Vector2 Place;
    public Vector2 Shape = Vector2.one;
    public float Size;
    public float Turn;

    /// <summary>
    /// Where the last order leaves it: the next one starts there.
    /// </summary>
    public Vector2 End;

    /// <summary>
    /// True for what can touch the walls.
    /// </summary>
    public bool IsWhole;

    private (Vector2 place, float size, float turn) _start;

    public DemoActor(Transform body, EntityLook look, Vector2 place, float size)
    {
        Body = body;
        Look = look;
        Place = End = place;
        Size = size;
    }

    public void Keep()
    {
        _start = (Place, Size, Turn);
    }

    public void Reset()
    {
        (Place, Size, Turn) = _start;
        Shape = Vector2.one;
    }

    public void Show(Vector2 view)
    {
        float size = Size;
        if (!IsWhole) size *= Mathf.SmoothStep(0f, 1f, Mathf.Min(view.x - Mathf.Abs(Place.x), view.y - Mathf.Abs(Place.y)) / EdgeFade);
        bool isShown = size > 0.001f;
        if (Body.gameObject.activeSelf != isShown) Body.gameObject.SetActive(isShown);
        if (!isShown) return;

        Body.localPosition = Place;
        Body.localRotation = Quaternion.Euler(0f, 0f, Turn);
        Body.localScale = new Vector3(size * Shape.x, size * Shape.y, 1f);
    }
}

/// <summary>
/// A part of a machine that a scene moves from its place at rest.
/// </summary>
internal class DemoPart
{
    private readonly Transform _body;
    private readonly Vector3 _place;
    private readonly Quaternion _turn;
    private readonly Vector3 _size;

    public DemoPart(DemoActor machine, string path)
    {
        _body = machine.Look.GetPart<Transform>(path);
        _place = _body.localPosition;
        _turn = _body.localRotation;
        _size = _body.localScale;
    }

    public void Set(Vector2 shift, float size = 1f, float turn = 0f)
    {
        _body.localPosition = _place + (Vector3)shift;
        _body.localScale = new Vector3(_size.x * size, _size.y * size, _size.z);
        _body.localRotation = Quaternion.Euler(0f, 0f, turn) * _turn;
    }
}

/// <summary>
/// The motion of a machine around its strike, the same as in BeatMachine.
/// </summary>
internal readonly struct DemoStrike
{
    private const float SlamDuration = 0.07f;
    private const float HitDuration = 0.12f;
    private const float ReturnDuration = 0.3f;
    private const float PopDuration = 0.3f;
    private const float PopSize = 0.16f;
    private const float WindUpSqueeze = 0.14f;

    public readonly float WindUp;
    public readonly float Hit;
    public readonly float Pop;

    /// <param name="since">Seconds since the strike, negative before.</param>
    /// <param name="windUp">Seconds that the machine takes to get ready.</param>
    public DemoStrike(float since, float windUp)
    {
        float slam = since < 0f ? Mathf.Clamp01(1f + since / SlamDuration) : 0f;
        slam *= slam;
        WindUp = since < 0f ? Mathf.SmoothStep(0f, 1f, 1f + since / windUp) * (1f - slam) : 0f;
        Hit = since < 0f ? slam : 1f - DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01((since - HitDuration) / ReturnDuration), Ease.OutBack);
        Pop = 1f - WindUpSqueeze * WindUp + (since < 0f ? 0f : PopSize * Fall(since, PopDuration));
    }

    /// <summary>
    /// 1 at once, then 0 at the end of the duration, fast at first.
    /// </summary>
    public static float Fall(float since, float duration)
    {
        float left = 1f - Mathf.Clamp01(since / duration);
        return since < 0f ? 0f : left * left;
    }
}

/// <summary>
/// A scene being played: its actors, and all that happens to them. A moment only depends on its time, so the loop never drifts and has no cut.
/// </summary>
internal class DemoStage
{
    private struct Clip
    {
        public float Start;
        public float Duration;
        public Ease Ease;
        public Action<float> Show;
    }

    public const float Beat = 2f / 3f;

    // A ball is thrown at this speed. The machine catches it on the last part of its way, and it slows down to the center
    public const float Speed = 6f;
    private const float CatchReach = 1.2f;
    private const float CatchDuration = 0.4f;

    // A ball that leaves slows down a bit on the ground
    private const float Damping = 0.4f;
    private const float BirthDuration = 0.3f;

    private const float SplitDuration = 0.35f;
    private const float ClickSqueeze = 0.1f;
    private const float ClickDuration = 0.18f;
    private const float WaveDuration = 0.35f;

    // Everything rests before the scene starts again
    private const float MinDuration = 4f;
    private const float Rest = 0.7f;

    private const float AppearDuration = 0.28f;
    
    // Time a gauge takes to show a change
    private const float ChargeStep = 0.15f;

    private readonly List<DemoActor> _actors = new List<DemoActor>();
    private readonly List<Clip> _clips = new List<Clip>();
    private readonly List<Action<float>> _motions = new List<Action<float>>();
    private readonly int _sortingLayerID;
    private readonly int _order;
    private bool _isReady;

    public readonly Transform Root;
    public Vector2 View;
    public float Duration = MinDuration;

    /// <summary>
    /// Seconds since the scene started, all the loops included.
    /// </summary>
    public float Age;

    /// <summary>
    /// Called when the scene must leave, for what does not follow the size of its parent.
    /// </summary>
    public Action Left;

    public DemoStage(Transform parent, int sortingLayerID, int order)
    {
        _sortingLayerID = sortingLayerID;
        _order = order;
        Root = new GameObject("Scene").transform;
        Root.SetParent(parent, false);
        SortingGroup group = Root.gameObject.AddComponent<SortingGroup>();
        group.sortingLayerID = sortingLayerID;
        group.sortingOrder = order;
    }

    /// <summary>
    /// Shows one moment. What already started is played again in its order, on top of the state of the beginning.
    /// </summary>
    public void Show(float time)
    {
        if (!_isReady)
        {
            _isReady = true;
            foreach (DemoActor actor in _actors)
            {
                actor.Keep();
                if (actor.Look != null && actor.Size > 0f) actor.Look.Appear(AppearDuration);
            }
        }

        foreach (DemoActor actor in _actors) actor.Reset();
        foreach (Clip clip in _clips)
        {
            if (clip.Start > time) break;
            clip.Show(DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01((time - clip.Start) / clip.Duration), clip.Ease));
        }
        foreach (Action<float> motion in _motions) motion(time);
        foreach (DemoActor actor in _actors) actor.Show(View);
    }

    /// <summary>
    /// Ends the scene on a beat, after a short rest.
    /// </summary>
    /// <param name="last">When its last motion ends.</param>
    public void EndAfter(float last)
    {
        Duration = Mathf.Max(MinDuration, Mathf.Ceil((last + Rest) / Beat) * Beat);
    }

    #region Actors

    /// <summary>
    /// Adds the look of a prefab. With no size, it waits for its order to come.
    /// </summary>
    public DemoActor Add(GameObject prefab, Vector2 place, float size = 0f)
    {
        EntityLook look = EntityLook.Create(prefab, Root);
        look.Blend(_sortingLayerID, _order);
        return Add(new DemoActor(look.transform, look, place, size));
    }

    public DemoActor Add(BallDataSO ball, Vector2 place = default, float size = 0f) => Add(ball.prefab.gameObject, place, size);

    /// <summary>
    /// Adds a machine. It stays there and can touch the walls.
    /// </summary>
    public DemoActor AddMachine(GameObject prefab, Vector2 place)
    {
        DemoActor machine = Add(prefab, place, 1f);
        machine.IsWhole = true;
        return machine;
    }

    /// <summary>
    /// Adds a disc or a ring, hidden until something gives it a size.
    /// </summary>
    public DemoActor AddDisc(out Disc disc, Color color, float radius, float thickness, int order)
    {
        disc = new GameObject("Disc").AddComponent<Disc>();
        disc.Type = thickness > 0f ? DiscType.Ring : DiscType.Disc;
        disc.Radius = radius;
        if (thickness > 0f) disc.Thickness = thickness;
        return AddShape(disc, color, order);
    }

    public DemoActor AddShape(ShapeRenderer shape, Color color, int order)
    {
        shape.transform.SetParent(Root, false);
        shape.Color = color;
        shape.SortingOrder = order;
        return Add(new DemoActor(shape.transform, null, Vector2.zero, 0f) { IsWhole = true });
    }

    /// <summary>
    /// Adds a flat piece with a material of the game, hidden until something gives it a size.
    /// </summary>
    public DemoActor AddQuad(out MeshRenderer renderer, Material material, Vector2 size, int order)
    {
        Transform body = new GameObject(material.name).transform;
        body.SetParent(Root, false);
        renderer = new GameObject("Quad").AddComponent<MeshRenderer>();
        renderer.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        renderer.transform.SetParent(body, false);
        renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
        renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        return Add(new DemoActor(body, null, Vector2.zero, 0f) { IsWhole = true });
    }

    private DemoActor Add(DemoActor actor)
    {
        _actors.Add(actor);
        return actor;
    }

    #endregion

    #region Orders

    /// <summary>
    /// Plays a motion. Its last state stays until another one changes it.
    /// </summary>
    /// <param name="show">Receives the progress, from 0 to 1.</param>
    /// <returns>When it ends.</returns>
    public float Play(float start, float duration, Action<float> show, Ease ease = Ease.Linear)
    {
        // Two motions that start together keep their order
        int place = _clips.FindIndex(clip => clip.Start > start);
        _clips.Insert(place < 0 ? _clips.Count : place, new Clip { Start = start, Duration = duration, Ease = ease, Show = show });
        return start + duration;
    }

    /// <summary>
    /// Adds a motion that lasts all the scene. It receives the time.
    /// </summary>
    public void Always(Action<float> show)
    {
        _motions.Add(show);
    }

    /// <summary>
    /// Finds where the way from a place reaches a wall.
    /// </summary>
    public Vector2 GetEdge(Vector2 place, Vector2 direction)
    {
        float x = direction.x == 0f ? float.PositiveInfinity : (View.x - place.x * Mathf.Sign(direction.x)) / Mathf.Abs(direction.x);
        float y = direction.y == 0f ? float.PositiveInfinity : (View.y - place.y * Mathf.Sign(direction.y)) / Mathf.Abs(direction.y);
        return place + direction * Mathf.Min(x, y);
    }

    /// <summary>
    /// A ball comes from an edge, thrown, and stops where the machine holds it.
    /// </summary>
    public float Come(DemoActor ball, float start, Vector2 direction, Vector2 hold)
    {
        direction.Normalize();
        Vector2 from = GetEdge(hold, -direction);
        Vector2 caught = hold - direction * CatchReach;
        float arrival = Play(start, Vector2.Distance(from, caught) / Speed, progress =>
        {
            ball.Size = 1f;
            ball.Place = Vector2.Lerp(from, caught, progress);
        });
        ball.End = hold;
        return Play(arrival, CatchDuration, progress => ball.Place = Vector2.Lerp(caught, hold, progress), Ease.OutQuad);
    }

    /// <summary>
    /// A ball leaves through an edge.
    /// </summary>
    public float Leave(DemoActor ball, float start, Vector2 direction)
    {
        Vector2 from = ball.End;
        Vector2 to = GetEdge(from, direction.normalized);
        ball.End = to;
        return Play(start, Vector2.Distance(from, to) / Speed, progress =>
        {
            ball.Size = 1f;
            ball.Place = Vector2.Lerp(from, to, progress * (1f + Damping - Damping * progress));
        });
    }

    /// <summary>
    /// A ball opens like a cell at a place.
    /// </summary>
    public float GiveBirth(DemoActor ball, float start, Vector2 place, float duration = BirthDuration)
    {
        ball.End = place;
        return Play(start, duration, progress =>
        {
            ball.Size = 1f;
            ball.Place = place;
            ball.Look.ShowBirth(progress);
        });
    }

    /// <summary>
    /// Shows a ball as a Clicker leaves it: with a slit in its ring.
    /// </summary>
    /// <param name="angle">Where the slit is, in degrees.</param>
    public static void Cut(DemoActor ball, float angle)
    {
        foreach (Disc ring in ball.Look.GetComponentsInChildren<Disc>(true))
        {
            if (ring.Type == DiscType.Ring) BallCut.ShowSlit(ring, angle * Mathf.Deg2Rad);
        }
    }

    /// <summary>
    /// A ball is born in the machine and leaves at once.
    /// </summary>
    public float Send(DemoActor ball, float start, Vector2 place, Vector2 direction)
    {
        GiveBirth(ball, start, place);
        return Leave(ball, start, direction);
    }

    public float Shrink(DemoActor actor, float start, float duration = 0.25f)
    {
        return Play(start, duration, progress => actor.Size = 1f - progress, Ease.InQuad);
    }

    public void Squeeze(DemoActor ball, float start)
    {
        Play(start, ClickDuration, progress => ball.Size = 1f - ClickSqueeze * (1f - progress), Ease.OutQuad);
    }

    /// <summary>
    /// A ball stretches until it splits.
    /// </summary>
    public float Split(DemoActor ball, float start, Vector2 direction, float duration = SplitDuration)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float end = Play(start, duration, progress =>
        {
            ball.Turn = angle;
            ball.Shape = new Vector2(1f + 0.4f * progress, 1f - 0.4f * progress);
        }, Ease.InQuad);
        Play(end, 0.01f, progress => ball.Size = 0f);
        return end;
    }

    /// <summary>
    /// A ring opens and fades.
    /// </summary>
    public void Wave(float start, Vector2 place, float radius, Color color)
    {
        DemoActor wave = AddDisc(out Disc ring, color, radius, 0.08f, -1);
        wave.Place = place;
        Play(start, WaveDuration, progress =>
        {
            wave.Size = 1f;
            ring.Radius = radius * progress;
            color.a = 0.6f * (1f - progress);
            ring.Color = color;
            if (progress == 1f) wave.Size = 0f;
        }, Ease.OutQuad);
    }

    /// <summary>
    /// Moves a machine around each of its strikes.
    /// </summary>
    public void Strike(Action<DemoStrike> show, float windUp, params float[] times)
    {
        Always(time =>
        {
            float since = -Duration;
            foreach (float strike in times)
            {
                if (time < strike - windUp) break;
                since = time - strike;
            }
            show(new DemoStrike(since < -windUp ? windUp + 10f : since, windUp));
        });
    }

    /// <summary>
    /// Empties the gauge at each strike. The energy comes back beat after beat, until the next one.
    /// </summary>
    public void Drain(DemoActor machine, params float[] times)
    {
        Always(time => machine.Look.ShowCharge(GetCharge(time, times)));
    }

    /// <summary>
    /// Finds how full a gauge is when some strikes empty it.
    /// </summary>
    public float GetCharge(float time, params float[] times)
    {
        // Before the first strike, it still fills after the last one of the loop before
        float last = times[times.Length - 1] - Duration;
        float next = times[0];
        for (int i = 0; i < times.Length && time >= times[i]; i++)
        {
            last = times[i];
            next = i + 1 < times.Length ? times[i + 1] : Duration + times[0];
        }

        int beats = Mathf.Clamp(Mathf.FloorToInt((next - last) / Beat) - 1, 1, 4);
        float charge = 1f - Mathf.Clamp01((time - last) / ChargeStep);
        for (int i = 1; i <= beats; i++) charge += Mathf.Clamp01((time - last - i * Beat) / ChargeStep) / beats;
        return charge;
    }

    #endregion
}
