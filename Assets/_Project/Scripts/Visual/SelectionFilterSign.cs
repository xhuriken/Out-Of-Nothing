using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The sign of the filter of the Multi Selector, in the bottom right corner: a ball and a machine. What the filter leaves out is gray.
/// It only shows while there is a Multi Selector. It also gives the beat to the look of the whole selection.
/// </summary>
[RequireComponent(typeof(Image))]
public class SelectionFilterSign : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;

    private const float ChangeSpeed = 14f;
    private const float PopSize = 0.35f;
    private const float PopDuration = 0.3f;

    private static readonly int BallsId = Shader.PropertyToID("_Balls");
    private static readonly int MachinesId = Shader.PropertyToID("_Machines");
    private static readonly int BeatId = Shader.PropertyToID("_SelectionBeat");

    private Material _material;
    private SelectionFilter _filter;
    private float _balls = 1f;
    private float _machines = 1f;
    private float _changeTime = Mathf.NegativeInfinity;

    private void Awake()
    {
        Image image = GetComponent<Image>();
        _material = new Material(image.material);
        image.material = _material;
        _canvas.enabled = false;
    }

    private void OnDestroy()
    {
        Destroy(_material);
    }

    public void SetCamera(Camera camera) => _canvas.worldCamera = camera;

    /// <summary>
    /// Shows the filter, or nothing without a Multi Selector.
    /// </summary>
    public void Show(bool isVisible, SelectionFilter filter)
    {
        if (_canvas.enabled != isVisible)
        {
            _canvas.enabled = isVisible;
            _changeTime = Time.unscaledTime;
        }
        if (_filter == filter) return;

        _filter = filter;
        _changeTime = Time.unscaledTime;
    }

    private void Update()
    {
        if (!_canvas.enabled) return;

        float step = 1f - Mathf.Exp(-ChangeSpeed * Time.unscaledDeltaTime);
        _balls = Mathf.Lerp(_balls, _filter == SelectionFilter.Machines ? 0f : 1f, step);
        _machines = Mathf.Lerp(_machines, _filter == SelectionFilter.Balls ? 0f : 1f, step);
        _material.SetFloat(BallsId, _balls);
        _material.SetFloat(MachinesId, _machines);

        float pop = 1f - Mathf.Clamp01((Time.unscaledTime - _changeTime) / PopDuration);
        transform.localScale = Vector3.one * (1f + PopSize * pop * pop);
        Shader.SetGlobalFloat(BeatId, PowerTickManager.Instance == null ? 1f : (float)(PowerTickManager.Instance.BeatTime % 1d));
    }
}
