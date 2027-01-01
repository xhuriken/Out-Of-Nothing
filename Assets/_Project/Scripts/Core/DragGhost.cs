using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// What the player holds, as a ghost: it goes through the balls and the machines, and nothing takes it on its way. Only the walls of the zone stop it.
/// It is pale as long as it lasts. If a machine is let go over another one, everything goes back to the last place where they all had room.
/// </summary>
public class DragGhost
{
    private const float Paleness = 0.35f;
    private const float ReturnDuration = 0.18f;

    // A large selection does not look for room before each physics step: it would cost more than all the rest
    private const float LookPeriod = 0.02f;
    private const float LookPeriodPerMachine = 0.001f;
    private const float LongestLookPeriod = 0.25f;

    private static readonly int GhostId = Shader.PropertyToID("_Ghost");

    /// <summary>
    /// A shape that is pale for now. Its machine can still change its color: what it writes is the new full alpha.
    /// </summary>
    private class Pale
    {
        public ShapeRenderer Shape;
        public float Alpha;
        public float OuterAlpha;
        public float Shown = -1f;
        public float ShownOuter = -1f;
    }

    private class Held
    {
        public IDraggable Target;
        public Rigidbody2D Body;
        public MachineEntity Machine; // Null for a ball
        public Vector3 FreePlace;
        public readonly List<Pale> Shapes = new List<Pale>();
        public readonly List<MeshRenderer> Screens = new List<MeshRenderer>(); // A shader draws the whole body
        public readonly List<MeshRenderer> Gauges = new List<MeshRenderer>();
    }

    private readonly List<Held> _held = new List<Held>();
    private MaterialPropertyBlock _block; // Unity refuses to create it with the component that owns this ghost
    private bool _hadRoom;
    private float _nextLook;

    public bool IsActive => _held.Count > 0;

    public bool Has(IDraggable target) => _held.Exists(held => held.Target == target);

    private static LayerMask Ignored => ~LayerMask.GetMask("Zone");

    /// <summary>
    /// Turns something in the hand of the player into a ghost.
    /// </summary>
    public void Add(IDraggable target, Rigidbody2D body)
    {
        Component thing = (Component)target;
        Held held = new Held { Target = target, Body = body, Machine = target as MachineEntity };
        foreach (ShapeRenderer shape in thing.GetComponentsInChildren<ShapeRenderer>(true)) held.Shapes.Add(new Pale { Shape = shape });
        foreach (MeshRenderer screen in thing.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (screen.TryGetComponent(out BeatGauge _)) held.Gauges.Add(screen);
            else if (screen.sharedMaterial != null && screen.sharedMaterial.HasProperty(GhostId)) held.Screens.Add(screen);
        }
        foreach (MeshRenderer gauge in held.Gauges) gauge.forceRenderingOff = true;
        _hadRoom = false;
        _held.Add(held);
    }

    /// <summary>
    /// Keeps everything free of physics, and remembers the last place with enough room. Call it before each physics step.
    /// </summary>
    public void Step()
    {
        if (!IsActive) return;

        // Some balls and some machines also change these layers by themselves
        foreach (Held held in _held) held.Body.excludeLayers = Ignored;
        if (Time.time < _nextLook) return;

        _nextLook = Time.time + Mathf.Min(LookPeriod + LookPeriodPerMachine * _held.Count, LongestLookPeriod);
        if (!HasRoom()) return;

        _hadRoom = true;
        foreach (Held held in _held) held.FreePlace = held.Body.position;
    }

    /// <summary>
    /// Shows the ghosts. Call it after the machines chose their colors.
    /// </summary>
    public void Show()
    {
        foreach (Held held in _held)
        {
            foreach (Pale pale in held.Shapes) Fade(pale);
            foreach (MeshRenderer screen in held.Screens) SetGhost(screen, 1f);
        }
    }

    /// <summary>
    /// One thing is solid again, where it is.
    /// </summary>
    public void Remove(IDraggable target)
    {
        int index = _held.FindIndex(held => held.Target == target);
        if (index < 0) return;

        Held last = _held[index];
        _held.RemoveAt(index);
        if (last.Body != null) last.Body.excludeLayers = 0;
        foreach (Pale pale in last.Shapes) Restore(pale);
        foreach (MeshRenderer screen in last.Screens) SetGhost(screen, 0f);
        foreach (MeshRenderer gauge in last.Gauges)
        {
            if (gauge != null) gauge.forceRenderingOff = false;
        }
    }

    /// <summary>
    /// The player lets everything go. Call it once the drag is over.
    /// </summary>
    public void Drop()
    {
        bool goesBack = _hadRoom && !HasRoom();
        for (int i = _held.Count - 1; i >= 0; i--)
        {
            Held held = _held[i];
            Remove(held.Target);

            if (!goesBack || held.Body == null) continue;

            // The cables of a factory go back with it
            held.Body.linearVelocity = Vector2.zero;
            held.Body.transform.DOMove(held.FreePlace, ReturnDuration).SetEase(Ease.OutQuad).SetLink(held.Body.gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    private bool HasRoom() => _held.TrueForAll(held => held.Machine == null || held.Machine.HasRoom);

    private static void Fade(Pale pale)
    {
        if (pale.Shape == null) return;

        if (pale.Shape is Disc { ColorMode: Disc.DiscColorMode.Radial } ball)
        {
            Color inner = ball.ColorInner;
            Color outer = ball.ColorOuter;
            if (Fade(ref inner, ref pale.Alpha, ref pale.Shown)) ball.ColorInner = inner;
            if (Fade(ref outer, ref pale.OuterAlpha, ref pale.ShownOuter)) ball.ColorOuter = outer;
            return;
        }

        Color color = pale.Shape.Color;
        if (Fade(ref color, ref pale.Alpha, ref pale.Shown)) pale.Shape.Color = color;
    }

    /// <returns>False if the color is already pale: a new color is expensive, and a factory has thousands of shapes.</returns>
    private static bool Fade(ref Color color, ref float alpha, ref float shown)
    {
        if (color.a == shown) return false;

        alpha = color.a;
        color.a = shown = alpha * Paleness;
        return true;
    }

    private static void Restore(Pale pale)
    {
        if (pale.Shape == null || pale.Shown < 0f) return;

        if (pale.Shape is Disc { ColorMode: Disc.DiscColorMode.Radial } ball)
        {
            ball.ColorInner = Restore(ball.ColorInner, pale.Alpha, pale.Shown);
            ball.ColorOuter = Restore(ball.ColorOuter, pale.OuterAlpha, pale.ShownOuter);
        }
        else pale.Shape.Color = Restore(pale.Shape.Color, pale.Alpha, pale.Shown);
    }

    private static Color Restore(Color color, float alpha, float shown)
    {
        if (color.a == shown) color.a = alpha;
        return color;
    }

    private void SetGhost(MeshRenderer screen, float amount)
    {
        if (screen == null) return;

        _block ??= new MaterialPropertyBlock();
        screen.GetPropertyBlock(_block);
        _block.SetFloat(GhostId, amount);
        screen.SetPropertyBlock(_block);
    }
}
