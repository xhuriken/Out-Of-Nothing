using DG.Tweening;
using UnityEngine;

/// <summary>
/// The Black Hole collapses into the Nightmare Ball, then grows back if the player gives up.
/// </summary>
public class NightmareSequence
{
    private BlackHole _blackHole;
    private BlackHoleVisuals _visuals;

    /// <summary>
    /// True from the collapse until the Black Hole is back.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Closes the Black Hole and puts the Nightmare Ball in its place, or at the center of the view if there is none.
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

        _blackHole.GetComponent<BlackHolePhysics>().enabled = false;

        // It can still be in its birth: it closes from what it shows now
        _visuals = _blackHole.GetComponent<BlackHoleVisuals>();
        float opening = _visuals.Opening;
        float inside = _visuals.Inside;
        float groundReach = _visuals.GroundReach;
        _blackHole.FinishAppearing();
        _visuals.Open(opening, inside, groundReach);

        DOVirtual.Float(1f, 0f, 1.2f, left => _visuals.Open(opening * left, inside * left, groundReach * left))
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _blackHole.gameObject.SetActive(false);
                Object.Instantiate(nightmareBallPrefab, _blackHole.transform.position, Quaternion.identity);
            });
    }

    /// <summary>
    /// Opens the Black Hole again, in its place and at its size, with a shockwave bounce.
    /// </summary>
    public void Cancel()
    {
        if (_blackHole == null)
        {
            IsRunning = false;
            return;
        }

        _blackHole.gameObject.SetActive(true);
        _visuals.Open(0f, 0f, 0f);

        Sequence restoreSequence = DOTween.Sequence().SetUpdate(true);

        // Step 1: Explosive expansion past its real size (up to 1.35x)
        restoreSequence.Append(DOTween.To(() => _visuals.Opening, x => _visuals.Open(x, x, x), 1.35f, 0.35f)
            .SetEase(Ease.OutQuad));

        // Step 2: Settle down to its real size with a spring bounce
        restoreSequence.Append(DOTween.To(() => _visuals.Opening, x => _visuals.Open(x, x, x), 1f, 1.0f)
            .SetEase(Ease.OutElastic));

        restoreSequence.OnComplete(() =>
        {
            // The attraction only comes back with the final size
            _blackHole.GetComponent<BlackHolePhysics>().enabled = true;
            IsRunning = false;
        });
    }
}
