using UnityEngine;

/// <summary>
/// The socket of a pinball in the hand of the player: it slides along the circle, and the core stays where it is.
/// It only hears the mouse: no ball and no machine touches it.
/// </summary>
[RequireComponent(typeof(CircleCollider2D), typeof(Rigidbody2D))]
public class PinballSocket : MonoBehaviour, IDraggable
{
    private const string LayerName = "Ignore Raycast";

    private PinballCore _core;

    /// <summary>
    /// Adds the handle of a socket.
    /// </summary>
    public static void Create(PinballCore core, Transform socket, float radius)
    {
        GameObject handle = new GameObject("Handle") { layer = LayerMask.NameToLayer(LayerName) };
        handle.SetActive(false);
        handle.transform.SetParent(socket, false);

        Rigidbody2D body = handle.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.excludeLayers = ~0;
        CircleCollider2D shape = handle.AddComponent<CircleCollider2D>();
        shape.radius = radius;
        shape.isTrigger = true;
        shape.excludeLayers = ~0;
        handle.AddComponent<PinballSocket>()._core = core;
        handle.SetActive(true);
    }

    public bool OnDragStart() => !_core.IsAttracted;

    /// <summary>
    /// The way to the hand is enough: the circle does the rest.
    /// </summary>
    public void OnDragUpdate(Vector2 velocity)
    {
        _core.MoveSocket((Vector2)transform.position + velocity * Time.fixedDeltaTime);
    }

    public void OnDragEnd() => transform.localPosition = Vector3.zero;

    public void OnDragRotate(float scrollDelta) { }
}
