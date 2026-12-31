using UnityEngine;

/// <summary>
/// The body of Nothing when it plays: it swells, closes like an eye, leans and gets dimmer. Only its look changes: it attracts and eats as before.
/// It gives the real look back as soon as something else needs the hole.
/// </summary>
[RequireComponent(typeof(BlackHole), typeof(BlackHoleVisuals))]
public class HolePose : MonoBehaviour
{
    private const float MoveTime = 0.12f;
    private const float GulpSize = 0.14f;
    private const float GulpFade = 7f;
    private const float GulpSpeed = 24f;
    private const float Nearly = 0.001f;

    private BlackHole _hole;
    private BlackHoleVisuals _visuals;
    private Vector3 _pose = Rest; // Swell, how open it is, tilt in turns
    private Vector3 _target = Rest;
    private Vector3 _speed;
    private float _end;
    private float _gulpTime = Mathf.NegativeInfinity;
    private MaterialPropertyBlock _threads;
    private bool _isChanged;

    private static readonly int _formId = Shader.PropertyToID("_HoleForm");

    private static Vector3 Rest => new Vector3(1f, 1f, 0f);

    /// <summary>
    /// False while something else animates the hole: a quasar, the nightmare, its birth.
    /// </summary>
    public bool CanPose { get; set; }

    private void Awake()
    {
        _hole = GetComponent<BlackHole>();
        _visuals = GetComponent<BlackHoleVisuals>();
        _threads = new MaterialPropertyBlock();
    }

    /// <summary>
    /// Takes a pose, and leaves it after a while.
    /// </summary>
    /// <param name="swell">Its size, 1 for the real one.</param>
    /// <param name="open">1 for a round hole, near 0 for a closed eye.</param>
    /// <param name="tilt">How far it leans, in degrees.</param>
    public void Take(float swell, float open, float tilt, float duration)
    {
        _target = new Vector3(swell, open, tilt / 360f);
        _end = Time.time + duration;
    }

    /// <summary>
    /// It swallows: a short bounce over its pose.
    /// </summary>
    public void Gulp() => _gulpTime = Time.time;

    private void LateUpdate()
    {
        if (!CanPose)
        {
            GiveBack();
            return;
        }

        if (Time.time >= _end) _target = Rest;
        _pose = Vector3.SmoothDamp(_pose, _target, ref _speed, MoveTime);
        float age = Time.time - _gulpTime;
        float gulp = age > 1f ? 0f : GulpSize * Mathf.Exp(-age * GulpFade) * Mathf.Sin(age * GulpSpeed);
        if (gulp == 0f && _target == Rest && (_pose - Rest).sqrMagnitude < Nearly * Nearly)
        {
            GiveBack();
            return;
        }

        _isChanged = true;
        transform.localScale = new Vector3(1f, _pose.y, 1f);
        transform.localRotation = Quaternion.Euler(0f, 0f, _pose.z * 360f);
        _visuals.UpdateVisuals(_hole.GRadius * (_pose.x + gulp));
        ShowForm(GetForm(_pose.y, _pose.z * 360f));
    }

    private void OnDisable() => GiveBack();

    private void GiveBack()
    {
        if (!_isChanged) return;

        _isChanged = false;
        _pose = _target = Rest;
        _speed = Vector3.zero;
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
        _visuals.UpdateVisuals(_hole.GRadius);
        ShowForm(Vector4.zero);
    }

    /// <summary>
    /// Finds how to go back from a hole that closes and leans to a round one. See GroundWeight.Form.
    /// </summary>
    public static Vector4 GetForm(float open, float tilt)
    {
        float cos = Mathf.Cos(tilt * Mathf.Deg2Rad);
        float sin = Mathf.Sin(tilt * Mathf.Deg2Rad);
        open = Mathf.Max(0.01f, open);
        return new Vector4(cos - 1f, sin, -sin / open, cos / open - 1f);
    }

    /// <summary>
    /// The threads and the ground only know distances in the world: the scale of the hole does not reach them.
    /// </summary>
    private void ShowForm(Vector4 form)
    {
        _visuals.Ground.Form = form;
        if (_visuals.ShaderRenderer == null) return;

        _visuals.ShaderRenderer.GetPropertyBlock(_threads);
        _threads.SetVector(_formId, form);
        _visuals.ShaderRenderer.SetPropertyBlock(_threads);
    }
}
