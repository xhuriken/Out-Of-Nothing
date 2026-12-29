using Shapes;
using UnityEngine;

/// <summary>
/// Shows the energy of a machine with a dashed line. The gaps between the dashes close as the energy goes up.
/// The dashes move while energy comes in, and get gray when it is missing.
/// </summary>
public class EnergyGauge : MonoBehaviour
{
    [SerializeField] private MachineEntity _machine;
    [SerializeField]
    [Tooltip("Any shape with dashes: a disc, a rectangle...")]
    private ShapeRenderer _shape;

    // The gauge has nothing to do out of the screen
    private const float LookRadius = 4f;
    private const float DashSpeed = 0.5f;

    private IDashable _dashes;
    private Color _color;
    private float _offset;

    private void Awake()
    {
        _dashes = (IDashable)_shape;
        _color = _shape.Color;
    }

    private void Update()
    {
        if (!CameraController.IsInView(transform.position, LookRadius)) return;

        float energy = PowerTickManager.Smooth(_machine.CurrentEnergy, _machine.LastTransfer);
        _dashes.DashSpacing = 1f - Mathf.Clamp01(energy / _machine.MaxStorage);

        bool isReceiving = _machine.LastTransfer > EnergyNetwork.Tolerance;
        float period = _dashes.DashSize + _dashes.DashSpacing;
        if (isReceiving && period > 0f)
        {
            _offset += Time.deltaTime * DashSpeed;
            _dashes.DashOffset = _offset % period;
        }

        bool isFull = _machine.CurrentEnergy >= _machine.MaxStorage - 0.001f;
        _shape.Color = isFull || isReceiving ? _color : Color.gray;
    }
}
