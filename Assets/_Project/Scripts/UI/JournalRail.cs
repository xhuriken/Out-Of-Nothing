using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows where the player is in a page: one small ball for each part, and a larger one that goes along. A click or a drag goes to a part, as the up and down keys do.
/// The object is turned: its first ball is at the top.
/// </summary>
public class JournalRail : MenuControl, IInitializePotentialDragHandler, IDragHandler
{
    [SerializeField] private BeadRail _beads;
    [SerializeField] private RectTransform _knob;
    [SerializeField] private OutlineGraphic _ball;

    private const float Space = 32f;
    private const float LitScale = 1.25f;

    private int _count;

    /// <summary>
    /// Called with the part where the player wants to go.
    /// </summary>
    public event Action<int> Picked;

    /// <summary>
    /// Called with 1 for the next part and -1 for the last one.
    /// </summary>
    public event Action<int> Stepped;

    /// <summary>
    /// Place of the knob: 0 on the first part, 1 on the second one, and all that is between.
    /// </summary>
    public float Place
    {
        set
        {
            if (_count < 2) return;

            float part = value / (_count - 1);
            _beads.Knob = part;
            Rect rail = _beads.rectTransform.rect;
            _knob.anchoredPosition = new Vector2(Mathf.Lerp(rail.xMin, rail.xMax, part), 0f);
        }
    }

    /// <summary>
    /// Gives it as many balls as the page has parts. With a single one there is nothing to show.
    /// </summary>
    public void Show(int count, Color color)
    {
        _count = count;
        gameObject.SetActive(count > 1);
        if (count < 2) return;

        // The balls are a bit inside, so the ones of the ends are easy to click too
        RectTransform body = (RectTransform)transform;
        body.sizeDelta = new Vector2(count * Space, body.sizeDelta.y);
        _beads.rectTransform.sizeDelta = new Vector2((count - 1) * Space, _beads.rectTransform.sizeDelta.y);
        _beads.Count = count;
        _beads.color = color;
        _ball.color = color;
    }

    public void OnInitializePotentialDrag(PointerEventData click)
    {
        click.useDragThreshold = true;
    }

    public void OnDrag(PointerEventData click) => Pick(click);

    public override void OnMove(AxisEventData move)
    {
        if (move.moveDir is MoveDirection.Up or MoveDirection.Down) Stepped?.Invoke(move.moveDir == MoveDirection.Down ? 1 : -1);
        else base.OnMove(move);
    }

    protected override void Press(PointerEventData click)
    {
        if (click != null) Pick(click);
    }

    protected override void ShowLit(bool isLit)
    {
        _knob.DOKill();
        _knob.DOScale(isLit ? LitScale : 1f, isLit ? LitDuration : RestDuration).SetEase(Ease.OutBack, 3f).SetUpdate(true).SetLink(gameObject);
    }

    private void Pick(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_beads.rectTransform, click.position, click.pressEventCamera, out Vector2 place);
        Picked?.Invoke(Mathf.RoundToInt((place.x - _beads.rectTransform.rect.xMin) / Space));
    }
}
