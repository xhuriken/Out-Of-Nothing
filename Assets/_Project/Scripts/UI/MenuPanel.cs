using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// A part of the menu. The mist takes its shape, then its elements come out of the mist in grains, all together. They go back in it the same way when it leaves.
/// It can turn back at any moment of its way, so the player never waits for it.
/// </summary>
public class MenuPanel : MonoBehaviour
{
    [SerializeField] private PowderShape _shape;
    [Tooltip("Its children are the elements.")]
    [SerializeField] private CanvasGroup _content;

    /// <summary>
    /// From the sides of a panel to its elements, the same for all the menus: across, then up. Its elements are placed from there.
    /// The height is the one of the middle of a title or of a button.
    /// </summary>
    public static readonly Vector2 Margin = new Vector2(50f, 62f);

    private PowderCover _cover;
    private Sequence _motion;

    public bool IsOpen { get; private set; }

    public PowderGraphic Mist => _shape.Mist;

    private void Awake()
    {
        RectTransform content = (RectTransform)_content.transform;
        content.offsetMin = Margin;
        content.offsetMax = -Margin;
        _cover = Mist.AddCover(_shape.rectTransform, _shape.Side == PowderBody.Left ? Vector2.left : Vector2.right);
        _content.gameObject.SetActive(false);
    }

    /// <summary>
    /// Moves down what is under an element that was hidden, by its height.
    /// </summary>
    public void MakeRoom(RectTransform row)
    {
        foreach (RectTransform element in _content.transform)
        {
            if (element.anchoredPosition.y < row.anchoredPosition.y) element.anchoredPosition += Vector2.down * row.sizeDelta.y;
        }
    }

    /// <summary>
    /// Opens the panel, from where it is now.
    /// </summary>
    /// <param name="swaps">Another panel leaves the same place: the mist goes back over it, and returns with this one.</param>
    /// <param name="shown">Called when its elements are there, still hidden by the mist.</param>
    public void Open(bool swaps = false, Action shown = null)
    {
        if (IsOpen) return;

        IsOpen = true;
        _content.blocksRaycasts = true;
        bool hasMist = Mist.GetDepth(_shape.transform.position) > 0f;
        Mist.Come(_shape);
        Restart();
        PowderLook look = Mist.Look;
        if (_content.gameObject.activeSelf) shown?.Invoke();
        else if (swaps) _motion.AppendInterval(look.SwapTime).AppendCallback(Enter);
        else
        {
            Enter();
            _motion.AppendInterval(hasMist ? 0f : look.showDelay);
        }
        _motion.Append(MoveCover(_cover, 0f, swaps ? look.swapDuration - look.SwapTime : look.showDuration));

        void Enter()
        {
            _cover.Amount = 1f;
            _content.gameObject.SetActive(true);
            shown?.Invoke();
        }
    }

    /// <summary>
    /// Closes the panel, from where it is now.
    /// </summary>
    /// <param name="keepsMist">The mist stays: all of it dissolves, or another panel takes it.</param>
    /// <param name="swaps">Another panel comes in the same place.</param>
    public void Close(bool keepsMist, bool swaps = false)
    {
        if (!IsOpen) return;

        IsOpen = false;
        _content.blocksRaycasts = false;
        if (!keepsMist) Mist.Leave(_shape);
        Restart();
        _motion.Append(MoveCover(_cover, 1f, swaps ? Mist.Look.SwapTime : Mist.Look.hideDuration)).OnComplete(() =>
        {
            // The mist is the same with nothing on it
            _content.gameObject.SetActive(false);
            _cover.Amount = 0f;
        });
    }

    /// <summary>
    /// Hides or shows what a cover is over, from what it does now.
    /// </summary>
    public static Tween MoveCover(PowderCover cover, float amount, float duration)
    {
        return DOTween.To(() => cover.Amount, value => cover.Amount = value, amount, duration).SetEase(Ease.Linear).SetUpdate(true);
    }

    private void Restart()
    {
        _motion?.Kill();
        _motion = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
    }
}
