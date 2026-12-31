using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The ball in the title of the menu. It takes the same clicks as in the game, and the last one duplicates it. Its twin leaves into the zone.
/// </summary>
public class MenuBall : RealBall, IPointerDownHandler
{
    [SerializeField] private ParticleSystem _split;

    private const float TwinSpeed = 6f;
    private const float TwinSpread = 50f;

    private int _clicks;
    private float _lastClickTime = float.NegativeInfinity;

    public void OnPointerDown(PointerEventData click)
    {
        if (click.button != PointerEventData.InputButton.Left || Time.unscaledTime - _lastClickTime < Data.clickCooldown) return;

        _lastClickTime = Time.unscaledTime;
        GameCursor.Instance?.PlayClickAnimation();
        Click();

        _clicks++;
        if (_clicks < Data.clicksRequiredForDuplication) return;

        _clicks = 0;
        SendTwin();
    }

    /// <summary>
    /// The twin leaves the title to the right, where the menu does not hide the zone.
    /// </summary>
    private void SendTwin()
    {
        Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-TwinSpread, TwinSpread)) * Vector3.right;
        BallParticles.ThrowSplit(_split, Vector2.zero, Rim, Data.color, direction);
        BallParticles.ThrowSplit(_split, Vector2.zero, Rim, Data.color, -direction);

        BallEntity twin = BallPoolManager.Instance.SpawnBall(Data, GameZone.Instance.Clamp(transform.position, Data.radius));
        twin.Passport.ApplyImpulse(direction * (TwinSpeed * twin.Rb.mass), PhysicsPriority.Behavior);
    }
}
