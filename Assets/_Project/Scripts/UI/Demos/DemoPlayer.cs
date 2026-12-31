using DG.Tweening;
using UnityEngine;

/// <summary>
/// Plays the small scenes of the journal in a loop: real looks that move by themselves, without any logic of the game.
/// One unit of its transform is one unit of the game.
/// </summary>
public class DemoPlayer : MonoBehaviour
{
    [SerializeField] private DemoProps _props;

    private const float LeaveDuration = 0.15f;

    private DemoStage _stage;

    /// <summary>
    /// Half of the size of the place that the scene needs, in units of the game. Known as soon as it plays.
    /// </summary>
    public Vector2 View { get; private set; } = new Vector2(6f, 4.4f);

    /// <summary>
    /// Time that the scene takes before it starts again. 0 when nothing plays.
    /// </summary>
    public float Duration => _stage?.Duration ?? 0f;

    private void Awake()
    {
        enabled = _stage != null;
    }

    private void OnDisable()
    {
        // Its own component is disabled each time nothing plays
        if (!gameObject.activeInHierarchy) Stop();
    }

    private void Update()
    {
        _stage.Age += Time.unscaledDeltaTime;
        Show(_stage.Age % _stage.Duration);
    }

    /// <summary>
    /// Starts a scene in place of the last one.
    /// </summary>
    public void Play(ItemData item, DocPage page, int sortingLayerID, int order)
    {
        Stop();
        if (page.demo == DemoKind.None) return;

        _stage = new DemoStage(transform, sortingLayerID, order);
        DemoScenes.Build(_stage, _props, item, page);
        View = _stage.View;
        Show(0f);
        enabled = true;
    }

    /// <summary>
    /// Shows one moment of the scene.
    /// </summary>
    public void Show(float time)
    {
        _stage.Show(time);
    }

    /// <summary>
    /// Everything shrinks and leaves.
    /// </summary>
    public void Stop()
    {
        if (_stage == null) return;

        Transform old = _stage.Root;
        _stage.Left?.Invoke();
        _stage = null;
        enabled = false;
        if (gameObject.activeInHierarchy) old.DOScale(0f, LeaveDuration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(old.gameObject).OnComplete(() => Destroy(old.gameObject));
        else Destroy(old.gameObject);
    }
}
