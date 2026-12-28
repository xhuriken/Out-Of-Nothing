using DG.Tweening;
using UnityEngine;

/// <summary>
/// The Black Hole collapses into the Nightmare Ball, then grows back if the player gives up.
/// </summary>
public class NightmareSequence
{
    private BlackHole _blackHole;
    private float _blackHoleRadius;

    /// <summary>
    /// True from the collapse until the Black Hole is back.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Shrinks the Black Hole to nothing and puts the Nightmare Ball in its place, or at the center of the view if there is none.
    /// </summary>
    public void Begin(GameObject nightmareBallPrefab)
    {
        IsRunning = true;
        _blackHole = Object.FindAnyObjectByType<BlackHole>();

        if (_blackHole == null)
        {
            Vector2 center = Camera.main.ViewportToWorldPoint(new Vector2(0.5f, 0.5f));
            Object.Instantiate(nightmareBallPrefab, center, Quaternion.identity);
            return;
        }

        _blackHoleRadius = _blackHole.GRadius;
        _blackHole.GetComponent<BlackHolePhysics>().enabled = false;

        DOTween.To(() => _blackHole.GRadius, x => _blackHole.GRadius = x, 0f, 1.2f)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _blackHole.gameObject.SetActive(false);
                Object.Instantiate(nightmareBallPrefab, _blackHole.transform.position, Quaternion.identity);
            });
    }

    /// <summary>
    /// Brings the Black Hole back to its place and radius with a shockwave bounce.
    /// </summary>
    public void Cancel()
    {
        if (_blackHole == null)
        {
            IsRunning = false;
            return;
        }

        _blackHole.gameObject.SetActive(true);
        _blackHole.GRadius = 0f;

        Sequence restoreSequence = DOTween.Sequence().SetUpdate(true);

        // Step 1: Explosive expansion past its target radius (up to 1.35x)
        restoreSequence.Append(DOTween.To(() => _blackHole.GRadius, x => _blackHole.GRadius = x, _blackHoleRadius * 1.35f, 0.35f)
            .SetEase(Ease.OutQuad));

        // Step 2: Settle down to its target radius with a spring bounce
        restoreSequence.Append(DOTween.To(() => _blackHole.GRadius, x => _blackHole.GRadius = x, _blackHoleRadius, 1.0f)
            .SetEase(Ease.OutElastic));

        restoreSequence.OnComplete(() =>
        {
            // The attraction only comes back with the final radius
            _blackHole.GetComponent<BlackHolePhysics>().enabled = true;
            IsRunning = false;
        });
    }
}
