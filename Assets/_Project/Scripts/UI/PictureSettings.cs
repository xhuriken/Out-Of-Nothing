using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// Applies the brightness and the glow chosen by the player, over the effects of the scene, and gives the camera the glow of the game (Glow.shader).
/// Sits on the canvas, so every scene has it.
/// </summary>
public class PictureSettings : MonoBehaviour
{
    [Tooltip("Exposure added at full brightness, and removed at zero.")]
    [SerializeField] private float _exposureRange = 1.5f;
    [Tooltip("Strength of the bloom at full glow: twice the one of the scenes.")]
    [SerializeField] private float _fullGlow = 27f;

    [Tooltip("The resources of the Post Processing package, with the bloom of the game in place of its own.")]
    [SerializeField] private PostProcessResources _resources;

    // Over the volume of the scene, under the shocks of the camera
    private const float Priority = 5f;

    private ColorGrading _grading;
    private Bloom _bloom;
    private PostProcessVolume _brightness;
    private PostProcessVolume _glow;

    private void OnEnable()
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out PostProcessLayer layer)) layer.Init(_resources);

        _grading = ScriptableObject.CreateInstance<ColorGrading>();
        _grading.enabled.Override(true);
        _grading.gradingMode.Override(GradingMode.HighDefinitionRange);
        _grading.postExposure.Override(0f);
        _brightness = PostProcessManager.instance.QuickVolume(gameObject.layer, Priority, _grading);

        // Its weight goes little by little from the light of the scene to no light, or to the full one
        _bloom = ScriptableObject.CreateInstance<Bloom>();
        _bloom.enabled.Override(true);
        _bloom.intensity.Override(0f);
        _glow = PostProcessManager.instance.QuickVolume(gameObject.layer, Priority, _bloom);

        GameSettings.Changed += Apply;
        Apply(SettingId.Brightness, GameSettings.Get(SettingId.Brightness));
        Apply(SettingId.Glow, GameSettings.Get(SettingId.Glow));
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Apply;
        if (_brightness != null) RuntimeUtilities.DestroyVolume(_brightness, true, true);
        if (_glow != null) RuntimeUtilities.DestroyVolume(_glow, true, true);
    }

    private void Apply(SettingId id, float value)
    {
        if (id == SettingId.Brightness)
        {
            _grading.postExposure.value = (value - 1f) * _exposureRange;
            _brightness.weight = Mathf.Approximately(value, 1f) ? 0f : 1f; // Nothing to pay for in the normal picture
        }
        else if (id == SettingId.Glow)
        {
            _bloom.intensity.value = value > 1f ? _fullGlow : 0f;
            _glow.weight = Mathf.Abs(value - 1f);
        }
    }
}
