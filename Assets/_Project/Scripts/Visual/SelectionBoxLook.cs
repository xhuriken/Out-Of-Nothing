using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The box the player draws with the Multi Selector. SelectionBox.shader draws it on one image.
/// </summary>
[RequireComponent(typeof(Image))]
public class SelectionBoxLook : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Turned off once the box has faded.")]
    private Canvas _canvas;

    private const float OpenDuration = 0.08f;
    private const float CloseDuration = 0.18f;

    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int StartId = Shader.PropertyToID("_Start");
    private static readonly int ShownId = Shader.PropertyToID("_Shown");

    private RectTransform _rect;
    private Material _material;
    private bool _isOpen;
    private float _shown;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        Image image = GetComponent<Image>();
        _material = new Material(image.material);
        image.material = _material;
    }

    private void OnDestroy()
    {
        Destroy(_material);
    }

    public void Open()
    {
        _canvas.gameObject.SetActive(true);
        _isOpen = true;
        _shown = 0f;
    }

    /// <summary>
    /// Lets the box fade where it is.
    /// </summary>
    public void Close() => _isOpen = false;

    /// <summary>
    /// Fits the box between two corners of the screen, from 0 to 1.
    /// </summary>
    /// <param name="startsRight">True if the player started from the right side.</param>
    /// <param name="startsUp">True if the player started from the top side.</param>
    public void Fit(Vector2 minCorner, Vector2 maxCorner, bool startsRight, bool startsUp)
    {
        _rect.anchorMin = minCorner;
        _rect.anchorMax = maxCorner;
        _material.SetVector(StartId, new Vector4(startsRight ? 1f : 0f, startsUp ? 1f : 0f));
    }

    private void LateUpdate()
    {
        _shown = Mathf.MoveTowards(_shown, _isOpen ? 1f : 0f, Time.unscaledDeltaTime / (_isOpen ? OpenDuration : CloseDuration));
        _material.SetVector(SizeId, _rect.rect.size);
        _material.SetFloat(ShownId, _shown);
        if (!_isOpen && _shown <= 0f) _canvas.gameObject.SetActive(false);
    }
}
