using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A soft light inside the dust: around it, the smoke takes its color and shows its veins. It is never wider than its rectangle, stays out of the look it surrounds,
/// and only draws on the dust. It is drawn by UIPowderLight.shader. The color of the graphic is the color of the light.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PowderLight : Graphic
{
    [Tooltip("0 for no light.")]
    [SerializeField, Range(0f, 1f)] private float _strength;
    [Tooltip("The light goes down and up by itself, for what waits for the player.")]
    [SerializeField] private bool _isBreathing;

    private const float BreathFade = 0.4f;

    // Radius of the corners of a machine, from half of its smallest side
    private const float MachineCorner = 0.5f;

    private static readonly Vector4 NoCore = new Vector4(0f, 0f, -10000f, -10000f);
    private static readonly List<PowderLight> _around = new List<PowderLight>(); // The ones that surround a look

    private EntityLook _look;
    private Vector4 _core = NoCore; // Center and half size of the look
    private float _breath; // From 0 to 1, so it never stops in the middle of a breath
    private Tween _breathing;

    /// <summary>
    /// How much the light shows, from 0 to 1.
    /// </summary>
    public float Strength
    {
        get => _strength;
        set
        {
            if (_strength == value) return;

            _strength = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Whether the light goes down and up by itself. Only for something new.
    /// </summary>
    public bool IsBreathing
    {
        get => _isBreathing;
        set
        {
            if (_isBreathing == value) return;

            _isBreathing = value;
            _breathing?.Kill();
            _breathing = DOVirtual.Float(_breath, value ? 1f : 0f, BreathFade, SetBreath).SetUpdate(true).SetLink(gameObject);
        }
    }

    /// <summary>
    /// Keeps the inside of a ball or of a machine clean: the light stays around it, wherever it goes.
    /// </summary>
    public void Surround(EntityLook look)
    {
        _look = look;
        if (isActiveAndEnabled && !_around.Contains(this)) _around.Add(this);
    }

    /// <summary>
    /// Finds the brightest looks: the smoke of the dust stays out of them.
    /// </summary>
    /// <param name="spots">Center and radius on the reference screen, then how much the smoke leaves. 0 for the ones that are not used.</param>
    /// <param name="scale">From the pixels to the reference screen.</param>
    public static void FindSpots(Vector4[] spots, float scale, PowderLook look)
    {
        Array.Clear(spots, 0, spots.Length);
        _around.Sort((a, b) => b._strength.CompareTo(a._strength));
        for (int i = 0; i < spots.Length && i < _around.Count && _around[i]._strength > 0f; i++)
        {
            PowderLight light = _around[i];
            if (light._look == null) continue;

            Camera camera = light.canvas.worldCamera;
            Transform body = light._look.transform;
            Vector3 center = body.position;
            float half = Mathf.Max(light._look.Size.x, light._look.Size.y) * body.lossyScale.x * 0.5f;
            Vector2 place = RectTransformUtility.WorldToScreenPoint(camera, center);
            Vector2 side = RectTransformUtility.WorldToScreenPoint(camera, center + body.right * half);
            spots[i] = new Vector4(place.x * scale, place.y * scale, Mathf.Max(Vector2.Distance(place, side) * scale * look.clearingSize, 1f), Mathf.Clamp01(light._strength * look.clearing));
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (_look != null && !_around.Contains(this)) _around.Add(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        _around.Remove(this);
    }

    private void LateUpdate()
    {
        if (_strength <= 0f) return;

        Vector4 core = NoCore;
        if (_look != null)
        {
            core = (Vector2)rectTransform.InverseTransformPoint(_look.transform.position) - GetPixelAdjustedRect().center;
            Vector2 half = _look.Size * (_look.transform.lossyScale.x / rectTransform.lossyScale.x * 0.5f);
            core.z = half.x;
            core.w = half.y;
        }
        if (core == _core) return;

        _core = core;
        SetVerticesDirty();
    }

    private void SetBreath(float breath)
    {
        _breath = breath;
        SetVerticesDirty();
    }

    protected override void Awake()
    {
        base.Awake();
        _breath = _isBreathing ? 1f : 0f;
    }

    /// <summary>
    /// Fades to another light, from what it shows now.
    /// </summary>
    public void Glow(Color light, float strength, float duration)
    {
        DOTween.Kill(this);
        if (_strength <= 0f && strength <= 0f) return;

        // A light that was off has no color to leave, and one that goes off keeps its own
        if (_strength <= 0f) color = light;
        else if (strength <= 0f) light = color;
        Color from = color;
        float start = _strength;
        DOVirtual.Float(0f, 1f, duration, progress =>
        {
            color = Color.Lerp(from, light, progress);
            Strength = Mathf.Lerp(start, strength, progress);
        }).SetEase(Ease.OutQuad).SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_strength <= 0f) return;

        Rect rect = GetPixelAdjustedRect();
        Vector2 half = rect.size * 0.5f;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        float corner = Mathf.Min(_core.z, _core.w) * (_look != null && !_look.IsRound ? MachineCorner : 1f);
        vertex.uv1 = new Vector4(_strength, _breath, Mathf.Max(corner, 0f), 0f);
        vertex.uv2 = _core;
        OutlineGraphic.AddQuad(mesh, vertex, rect.center, -half, half, half);
    }
}
