using Shapes;
using UnityEngine;

/// <summary>
/// The light of all the shapes of a machine: they get darker without current, and much darker once the player turned the machine off.
/// Every machine adds its own. The pearls come later: they keep their colors.
/// </summary>
public class MachineLight : MonoBehaviour
{
    // What is left of the colors of a machine that is off
    private const float OffLight = 0.2f;
    private const float SwitchDuration = 0.25f;

    // It flashes when the switch moves, like a bulb
    private const float FlashLight = 0.9f;
    private const float FlashDuration = 0.3f;

    private const float AlarmGreen = 0.08f;

    private MachineEntity _machine;

    // The shapes, with the colors their scripts gave them and the ones they show
    private ShapeRenderer[] _shapes;
    private Color[] _givenColors;
    private Color[] _shownColors;
    private float _shownLight = 1f;
    private float _shownAlarm;
    private float _on = 1f; // From 0, off, to 1
    private bool _wasOn;
    private float _flash;

    /// <summary>
    /// Part of the colors that the current leaves, from 0 to 1. Set by the gauge.
    /// </summary>
    public float Current { private get; set; } = 1f;

    /// <summary>
    /// How much the colors turn red, from 0 to 1.
    /// </summary>
    public float Alarm { private get; set; }

    /// <summary>
    /// Part of the light that the switch leaves, for what is not a shape.
    /// </summary>
    public float Switch => Mathf.Lerp(OffLight, 1f, _on);

    private void Awake()
    {
        _machine = GetComponent<MachineEntity>();
        _shapes = GetComponentsInChildren<ShapeRenderer>(true);
        _givenColors = System.Array.ConvertAll(_shapes, shape => shape.Color);
        _shownColors = (Color[])_givenColors.Clone();
        _wasOn = _machine.IsOn;
        _on = _wasOn ? 1f : 0f;
    }

    private void LateUpdate()
    {
        _on = Mathf.MoveTowards(_on, _machine.IsOn ? 1f : 0f, Time.deltaTime / SwitchDuration);
        _flash = Mathf.MoveTowards(_flash, _machine.IsOn == _wasOn ? 0f : 1f, _machine.IsOn == _wasOn ? Time.deltaTime / FlashDuration : 1f);
        _wasOn = _machine.IsOn;
        Show(Mathf.Lerp(OffLight, Current, _on) * (1f + FlashLight * _flash * _flash));
    }

    /// <summary>
    /// The scripts of the machine can still change their colors: a color that is not the one shown here is a new one.
    /// When only the alpha is new, as for a ghost in the hand, the color is still the darker one of this light: it must not become the real one.
    /// A ShapeGroup would do it too, but with a single one in the scene, each color given to any shape of the game allocates memory.
    /// </summary>
    /// <param name="light">Part of their colors that is left, from 0 to 1.</param>
    private void Show(float light)
    {
        if (light == 1f && _shownLight == 1f && Alarm == 0f && _shownAlarm == 0f) return;

        _shownLight = light;
        _shownAlarm = Alarm;
        for (int i = 0; i < _shapes.Length; i++)
        {
            if (_shapes[i] == null) continue;

            Color current = _shapes[i].Color;
            if (HasSameHue(current, _shownColors[i])) _givenColors[i].a = current.a;
            else _givenColors[i] = current;

            Color color = Redden(_givenColors[i]) * light;
            color.a = _givenColors[i].a;
            _shownColors[i] = color;
            if (current != color) _shapes[i].Color = color;
        }
    }

    /// <summary>
    /// Gives a color with the red of the alarm. It keeps its brightness: black stays black.
    /// </summary>
    public Color Redden(Color color)
    {
        float light = color.maxColorComponent;
        return Color.Lerp(color, new Color(light, AlarmGreen * light, AlarmGreen * light, color.a), Alarm);
    }

    private static bool HasSameHue(Color a, Color b)
    {
        a.a = b.a;
        return a == b;
    }
}
