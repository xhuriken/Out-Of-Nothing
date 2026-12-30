using DG.Tweening;
using UnityEngine;

/// <summary>
/// Hole that takes the balls that enter it. The black hole would grow, and pull the machines around.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BallDrain : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Only takes the balls slower than this: around a machine, it removes the ones that wait outside.")]
    private float _maxSpeed = float.PositiveInfinity;

    private const float FallDuration = 0.3f;

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.TryGetComponent(out BallEntity ball) || ball.IsProcessing || ball.IsBeingDragged) return;
        if (ball.Rb.linearVelocity.magnitude > _maxSpeed) return;

        ball.Lock();
        ball.transform.DOMove(transform.position, FallDuration).SetEase(Ease.OutQuad);
        ball.transform.DOScale(0f, FallDuration).SetEase(Ease.InQuad).OnComplete(() => BallPoolManager.Instance.ReleaseBall(ball));
    }
}
