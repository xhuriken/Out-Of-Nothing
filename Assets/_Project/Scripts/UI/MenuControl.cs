using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Base of all that the player can press in the menus. They light up, sink and come back in the same way, with the mouse as with the keyboard.
/// </summary>
public abstract class MenuControl : Selectable, IPointerClickHandler, ISubmitHandler
{
    [Header("Menu Control")]
    [Tooltip("What sinks under a click.")]
    [SerializeField] private RectTransform _body;
    [Tooltip("The light in the smoke under the control. Can be empty.")]
    [SerializeField] private PowderLight _smoke;

    protected const float LitDuration = 0.14f;
    protected const float RestDuration = 0.18f;
    private const float SinkDuration = 0.05f;
    private const float SunkScale = 0.94f;
    private const float SmokeLight = 0.6f;
    private const float SmokeDuration = 0.28f;

    private bool _isFocused;
    private bool _isSunk;

    /// <summary>
    /// True while the mouse or the keyboard is on the control.
    /// </summary>
    protected bool IsLit { get; private set; }

    /// <summary>
    /// The control was clicked or validated.
    /// </summary>
    protected abstract void Press(PointerEventData click);

    /// <summary>
    /// Shows if the player is on the control. It starts from the look of the moment.
    /// </summary>
    protected abstract void ShowLit(bool isLit);

    /// <summary>
    /// Lights the smoke under the control: as long as the player is on it, for most of them.
    /// </summary>
    protected virtual void ShowSmoke(bool isLit)
    {
        if (_smoke != null) FadeSmoke(_smoke.color, isLit ? SmokeLight : 0f);
    }

    /// <summary>
    /// Fades to another light in the smoke. It goes down faster than it comes.
    /// </summary>
    protected void FadeSmoke(Color light, float strength, bool isBreathing = false)
    {
        _smoke.IsBreathing = isBreathing;
        _smoke.Glow(light, strength, strength > _smoke.Strength ? SmokeDuration : RestDuration);
    }

    public void OnPointerClick(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left && IsInteractable()) Press(click);
    }

    public void OnSubmit(BaseEventData submit)
    {
        if (IsInteractable()) Press(null);
    }

    public override void OnSelect(BaseEventData selection)
    {
        // A click also selects. Only the keyboard keeps the light on what it selects
        _isFocused = selection is AxisEventData;
        base.OnSelect(selection);
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        if (!Application.isPlaying) return;

        bool isLit = state is SelectionState.Highlighted or SelectionState.Pressed || (state == SelectionState.Selected && _isFocused);
        if (isLit != IsLit)
        {
            IsLit = isLit;
            ShowLit(isLit);
            ShowSmoke(isLit);
        }

        bool isSunk = state == SelectionState.Pressed;
        if (isSunk == _isSunk) return;

        _isSunk = isSunk;
        _body.DOKill();
        _body.DOScale(isSunk ? SunkScale : 1f, isSunk ? SinkDuration : RestDuration)
            .SetEase(isSunk ? Ease.OutQuad : Ease.OutBack, 3f).SetUpdate(true).SetLink(gameObject);
    }
}
