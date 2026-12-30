using UnityEngine;

/// <summary>
/// Throws the balls of a list one after the other, one on each beat. Feeds the examples of a test scene.
/// </summary>
public class BallFountain : MonoBehaviour
{
    [SerializeField] private BallDataSO[] _balls;
    [SerializeField] private float _speed = 13f;

    private long _lastBeat;

    private void Update()
    {
        long beat = (long)PowerTickManager.Instance.BeatTime;
        if (beat == _lastBeat) return;

        _lastBeat = beat;
        BallEntity ball = BallPoolManager.Instance.SpawnBall(_balls[beat % _balls.Length], transform.position);
        ball.Appear();
        ball.Throw(transform.right * _speed);
    }
}
