using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Goes from the balls to the machines and back. Its knob is crafted on the way: the ball rolls, splits in four, and the four balls weld into a machine.
/// A click on a side goes there, a click on the knob changes side, and the knob can be dragged: its shape follows the hand.
/// </summary>
public class JournalSwitch : MenuControl, IInitializePotentialDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private BeadRail _rail;
    [SerializeField] private RectTransform _knob;
    [SerializeField] private OutlineGraphic _shape;
    [SerializeField] private TMP_Text _balls;
    [SerializeField] private TMP_Text _machines;
    [SerializeField] private Color _ballColor = new Color(0.84f, 0f, 0f);
    [SerializeField] private Color _machineColor = new Color(1f, 0.45f, 0.02f);
    [SerializeField] private Color _restColor = new Color(0.4f, 0.43f, 0.6f);
    [SerializeField] private Color _litColor = Color.white;

    private const float Duration = 0.42f;
    private const float Turn = -270f;
    private const float LitScale = 1.12f;

    // From 0 on the balls to 1 on the machines
    private float _place;
    private float _scale = 1f;

    /// <summary>
    /// Called with true for the machines, as soon as the player chooses.
    /// </summary>
    public event Action<bool> Changed;

    public bool IsOnMachines { get; private set; }

    /// <summary>
    /// Writes how many of each there are.
    /// </summary>
    public void SetCounts(int balls, int machines)
    {
        _balls.text = $"{Words.In("Balls")} {balls}";
        _machines.text = $"{Words.In("Machines")} {machines}";
        Place(_place);
    }

    /// <summary>
    /// Goes to a side.
    /// </summary>
    public void Show(bool isOnMachines)
    {
        bool isNew = IsOnMachines != isOnMachines;
        IsOnMachines = isOnMachines;
        float end = isOnMachines ? 1f : 0f;
        if (!isNew && _place == end) return;

        DOTween.Kill(_knob);
        DOTween.To(() => _place, Place, end, Duration * Mathf.Lerp(0.35f, 1f, Mathf.Abs(end - _place))).SetEase(Ease.InOutCubic)
            .SetUpdate(true).SetTarget(_knob).SetLink(gameObject)
            .OnComplete(() => _shape.rectTransform.DOPunchScale(Vector3.one * 0.22f, 0.22f, 6, 0.6f).SetUpdate(true).SetLink(gameObject));

        if (isNew) Changed?.Invoke(isOnMachines);
    }

    public void OnInitializePotentialDrag(PointerEventData click)
    {
        click.useDragThreshold = true;
    }

    public void OnDrag(PointerEventData click)
    {
        DOTween.Kill(_knob);
        Rect rail = _rail.rectTransform.rect;
        Place(Mathf.InverseLerp(rail.xMin, rail.xMax, GetPlaceOnRail(click)));
    }

    public void OnEndDrag(PointerEventData click) => Show(_place > 0.5f);

    public override void OnMove(AxisEventData move)
    {
        if (move.moveDir is MoveDirection.Left or MoveDirection.Right) Show(move.moveDir == MoveDirection.Right);
        else base.OnMove(move);
    }

    protected override void Press(PointerEventData click)
    {
        if (click == null)
        {
            Show(!IsOnMachines);
            return;
        }

        // The end of a drag is also a click
        if (click.dragging) return;

        float fromKnob = GetPlaceOnRail(click) - _knob.anchoredPosition.x;
        bool isOnKnob = Mathf.Abs(fromKnob) < _knob.rect.width * 0.7f;
        Show(isOnKnob ? !IsOnMachines : fromKnob > 0f);
    }

    protected override void ShowLit(bool isLit)
    {
        DOTween.Kill(this);
        DOTween.To(() => _scale, value => _knob.localScale = Vector3.one * (_scale = value), isLit ? LitScale : 1f, isLit ? LitDuration : RestDuration)
            .SetEase(Ease.OutBack, 3f).SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    // From the middle of the rail, like the knob
    private float GetPlaceOnRail(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rail.rectTransform, click.position, click.pressEventCamera, out Vector2 place);
        return place.x;
    }

    private void Place(float place)
    {
        _place = place;
        Rect rail = _rail.rectTransform.rect;
        _knob.anchoredPosition = new Vector2(Mathf.Lerp(rail.xMin, rail.xMax, place), 0f);
        _knob.localRotation = Quaternion.Euler(0f, 0f, Turn * place);
        _shape.Change = place;
        _shape.color = Color.Lerp(_ballColor, _machineColor, place);
        _rail.Knob = place;
        _balls.color = Color.Lerp(_litColor, _restColor, place);
        _machines.color = Color.Lerp(_restColor, _litColor, place);
    }
}
