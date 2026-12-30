using System.Collections;
using UnityEngine;

/// <summary>
/// A piece of the Sun that the black hole did not eat. It got cold and hard: it stops the ray of the quasar, and the balls too.
/// It comes with a quasar and goes to dust with it, so it cannot be crafted and is not saved.
/// It is a crescent: from the front it protects a lot, from the side the ray goes around it.
/// </summary>
public class ShieldMachine : MachineEntity
{
    [Header("Shield")]
    [SerializeField]
    [Tooltip("Radius of the arc, half of its angle in radians, half of its thickness, half of the size of the quad.")]
    private Vector4 _shape = new Vector4(3.4f, 0.9f, 0.4f, 3.2f);
    [SerializeField] private MeshRenderer _renderer;

    private const float EmergeDuration = 1.3f;
    private const float CoolingDuration = 3f;
    private const float HitDuration = 0.2f;
    private const float EndThickness = 0.06f;
    private const float Bounciness = 0.7f;

    // The ray can touch the very end of the crescent
    private const float AngleTolerance = 1.05f;

    private static readonly int ShapeId = Shader.PropertyToID("_Shape");
    private static readonly int HeatId = Shader.PropertyToID("_Heat");
    private static readonly int HitId = Shader.PropertyToID("_Hit");
    private static readonly int GhostId = Shader.PropertyToID("_Ghost");

    private MaterialPropertyBlock _properties;
    private MeshRenderer _ghost;
    private bool _isArriving;
    private float _heat;
    private float _hitTime = float.NegativeInfinity;

    public override bool IsDemanding => false;

    // Center of the circle of the arc, in local space. The middle of the crescent is the center of the object
    private Vector2 ArcCenter => new Vector2(0f, _shape.x);

    protected override void Awake()
    {
        base.Awake();
        _properties = new MaterialPropertyBlock();
    }

    public override bool OnDragStart()
    {
        return !_isArriving && base.OnDragStart();
    }

    /// <summary>
    /// Leaves the fire and goes to its place, turning on itself. The player can take it once it is there.
    /// </summary>
    /// <param name="angle">Its rotation at the end, in degrees.</param>
    public void Emerge(Vector2 start, Vector2 end, float angle)
    {
        StartCoroutine(MoveOut(start, end, angle));
    }

    private IEnumerator MoveOut(Vector2 start, Vector2 end, float angle)
    {
        _isArriving = true;
        _heat = 1f;
        PhysicsCollider.enabled = false;
        for (float time = 0f; time < EmergeDuration; time += Time.deltaTime)
        {
            // Fast at first, then it slows down
            float left = 1f - time / EmergeDuration;
            float part = 1f - left * left * left;
            transform.SetPositionAndRotation(Vector2.Lerp(start, end, part), Quaternion.Euler(0f, 0f, angle + 540f * (1f - part)));
            transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, part);
            yield return null;
        }
        transform.SetPositionAndRotation(end, Quaternion.Euler(0f, 0f, angle));
        transform.localScale = Vector3.one;
        PhysicsCollider.enabled = true;
        _isArriving = false;
    }

    /// <summary>
    /// Finds where a beam hits the shield. A beam that sees it from the side goes around it.
    /// </summary>
    /// <param name="halfWidth">Half of the width of the beam.</param>
    public bool FindHit(Vector2 start, Vector2 direction, float halfWidth, out float distance)
    {
        distance = 0f;
        if (_isArriving) return false;

        Vector2 way = Quaternion.Inverse(transform.rotation) * direction;
        float halfLength = _shape.x * Mathf.Sin(_shape.y);
        if (halfLength * Mathf.Abs(way.y) < halfWidth) return false;

        Vector2 offset = ToLocal(start) - ArcCenter;
        float along = Vector2.Dot(offset, way);
        float root = along * along - offset.sqrMagnitude + _shape.x * _shape.x;
        if (root < 0f) return false;

        root = Mathf.Sqrt(root);
        for (int side = -1; side <= 1; side += 2)
        {
            distance = -along + side * root;
            if (distance > 0f && GetAlong(offset + way * distance) <= AngleTolerance) return true;
        }
        return false;
    }

    /// <summary>
    /// Sends back a ball that physics does not move.
    /// </summary>
    /// <returns>True if it touched the shield.</returns>
    public bool Bounce(float ballRadius, ref Vector2 position, ref Vector2 velocity)
    {
        if (_isArriving) return false;

        Vector2 offset = ToLocal(position) - ArcCenter;
        float along = GetAlong(offset);
        if (along > 1f) return false;

        float across = offset.magnitude - _shape.x;
        float room = _shape.z * (1f - along * along) + EndThickness + ballRadius;
        if (Mathf.Abs(across) >= room) return false;

        float side = across >= 0f ? 1f : -1f;
        Vector2 normal = transform.rotation * offset.normalized * side;
        position += normal * (room - Mathf.Abs(across));
        if (Vector2.Dot(velocity, normal) < 0f) velocity = Vector2.Reflect(velocity, normal) * Bounciness;
        return true;
    }

    /// <summary>
    /// The cracks shine for a moment. Called at each frame by the ray on it.
    /// </summary>
    public void LightUp()
    {
        _hitTime = Time.time;
    }

    /// <summary>
    /// Draws its outline in yellow dashes at another place, to show the player where it can go.
    /// </summary>
    /// <param name="strength">0 to hide it.</param>
    public void ShowGhost(Vector2 place, float angle, float strength)
    {
        if (_ghost == null)
        {
            _ghost = Instantiate(_renderer);
            _ghost.transform.localScale = _renderer.transform.lossyScale;
        }
        _ghost.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, 0f, angle));
        _ghost.enabled = strength > 0f;
        _properties.SetVector(ShapeId, _shape);
        _properties.SetFloat(GhostId, strength);
        _ghost.SetPropertyBlock(_properties);
        _properties.SetFloat(GhostId, 0f);
    }

    protected override void OnDisable()
    {
        if (_ghost != null) Destroy(_ghost.gameObject);
        base.OnDisable();
    }

    /// <summary>
    /// Goes to dust.
    /// </summary>
    public void Crumble(SparkShower sparks)
    {
        if (IsBeingDragged) GameInputManager.Instance?.ForceDrop(this);
        for (int i = -4; i <= 4; i++)
        {
            float angle = i / 4f * _shape.y;
            Vector2 place = ArcCenter + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * _shape.x;
            sparks.Burst(transform.TransformPoint(place), Vector2.zero, 3.5f, 6, 0.1f);
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // Without the scale: the black hole changes it while it pulls the machine
    private Vector2 ToLocal(Vector2 place) => Quaternion.Inverse(transform.rotation) * (place - (Vector2)transform.position);

    /// <summary>
    /// Place along the arc: 0 in the middle, 1 at the ends.
    /// </summary>
    private float GetAlong(Vector2 offset) => Mathf.Abs(Mathf.Atan2(offset.x, -offset.y)) / _shape.y;

    private void Update()
    {
        _heat = Mathf.MoveTowards(_heat, 0f, Time.deltaTime / CoolingDuration);
        _properties.SetVector(ShapeId, _shape);
        _properties.SetFloat(HeatId, _heat);
        _properties.SetFloat(HitId, 1f - Mathf.Clamp01((Time.time - _hitTime) / HitDuration));
        _renderer.SetPropertyBlock(_properties);
    }
}
