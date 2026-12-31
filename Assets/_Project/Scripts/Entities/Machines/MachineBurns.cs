using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// The burns that fire balls leave on a machine. Each one smokes at its place. With too many of them, the machine burns down.
/// They cool down one by one, then this component leaves.
/// </summary>
public class MachineBurns : MonoBehaviour
{
    /// <summary>
    /// Contacts that destroy a machine.
    /// </summary>
    public const int MaxBurns = 5;

    // Two contacts closer than that are one: a ball can bounce between two parts of the same machine
    private const float ContactPeriod = 0.4f;
    private const float CoolDuration = 12f;

    // The more burns, the more it smokes, then the flames come
    private const float SmokePeriod = 0.45f;
    private const int FlameStart = 3;

    private const int HitFlames = 5;
    private const int EndFlames = 14;
    private const float HitPunch = 0.06f;
    private const float HitDuration = 0.25f;
    private const float EndWave = 0.9f;
    private const float EndShake = 0.8f;
    private const float EndShakeDuration = 0.35f;
    private static readonly Color FireColor = new Color(1f, 0.45f, 0.04f);

    private readonly List<Vector2> _places = new List<Vector2>(); // From the machine
    private MachineEntity _machine;
    private float _lastContact = float.NegativeInfinity;
    private float _coolTime;
    private float _smokeTime;

    /// <summary>
    /// Burns that are still hot.
    /// </summary>
    public int Count => _places.Count;

    /// <summary>
    /// Burns a machine at a place of the world.
    /// </summary>
    public static void Add(MachineEntity machine, Vector2 place)
    {
        if (!machine.TryGetComponent(out MachineBurns burns))
        {
            burns = machine.gameObject.AddComponent<MachineBurns>();
            burns._machine = machine;
        }
        burns.Burn(place);
    }

    private void Burn(Vector2 place)
    {
        if (Time.time - _lastContact < ContactPeriod) return;

        _lastContact = Time.time;
        _coolTime = Time.time + CoolDuration;
        _places.Add(transform.InverseTransformPoint(place));
        Vector2 outward = (place - (Vector2)transform.position).normalized;
        BallParticles.EmitFlames(place, outward, HitFlames);
        if (Count >= MaxBurns)
        {
            BurnDown();
            return;
        }

        // Not on the transform itself: the wheel stops its tweens when it turns a machine
        DOTween.Complete(this);
        transform.DOPunchScale(Vector3.one * HitPunch, HitDuration, 8).SetTarget(this).SetLink(gameObject);
    }

    private void BurnDown()
    {
        enabled = false;
        DOTween.Complete(this);
        foreach (Vector2 burn in _places)
        {
            Vector2 place = transform.TransformPoint(burn);
            BallParticles.EmitFlames(place, (place - (Vector2)transform.position).normalized, EndFlames / MaxBurns + 1);
        }
        BallParticles.EmitFlames(transform.position, Vector2.up, EndFlames);
        BallParticles.EmitSmoke(transform.position, Vector2.up, EndFlames);
        Shockwaves.Emit(transform.position, EndWave, FireColor);
        CameraShake.Shake(EndShake * CameraController.Proximity, EndShakeDuration);
        if (_machine.IsBeingDragged && GameInputManager.Instance != null) GameInputManager.Instance.ForceDrop(_machine);
        Trash.Remove(_machine);
    }

    private void Update()
    {
        if (Time.time >= _coolTime)
        {
            _places.RemoveAt(0);
            _coolTime = Time.time + CoolDuration;
            if (Count == 0)
            {
                enabled = false;
                Destroy(this);
                return;
            }
        }

        if (Time.time < _smokeTime) return;

        _smokeTime = Time.time + SmokePeriod / Count;
        Vector2 place = transform.TransformPoint(_places[Random.Range(0, Count)]);
        if (!CameraController.IsInView(place, 1f)) return;

        BallParticles.EmitSmoke(place, Vector2.up, 1);
        if (Count >= FlameStart) BallParticles.EmitFlames(place, Vector2.up, 1);
    }
}
