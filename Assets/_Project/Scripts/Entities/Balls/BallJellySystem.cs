using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the jelly bounce of every active ball in one loop: impacts at each physics step, springs at each frame.
/// Sits next to the BallPoolManager.
/// </summary>
public class BallJellySystem : MonoBehaviour
{
    private static readonly List<BallJellyBounce> _bounces = new List<BallJellyBounce>();

    /// <summary>
    /// Starts to animate a ball.
    /// </summary>
    public static void Add(BallJellyBounce bounce)
    {
        bounce.SystemIndex = _bounces.Count;
        _bounces.Add(bounce);
    }

    /// <summary>
    /// Stops animating a ball. The last ball of the list takes its place, so the cost does not depend on the number of balls.
    /// </summary>
    public static void Remove(BallJellyBounce bounce)
    {
        int last = _bounces.Count - 1;
        _bounces[bounce.SystemIndex] = _bounces[last];
        _bounces[bounce.SystemIndex].SystemIndex = bounce.SystemIndex;
        _bounces.RemoveAt(last);
    }

    private void FixedUpdate()
    {
        float time = Time.time;
        for (int i = 0; i < _bounces.Count; i++)
        {
            _bounces[i].DetectImpact(time);
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        for (int i = 0; i < _bounces.Count; i++)
        {
            _bounces[i].Animate(deltaTime);
        }
    }
}
