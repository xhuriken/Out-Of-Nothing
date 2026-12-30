using System.Collections.Generic;
using Febucci.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// One text of Nothing: a whole line, or a single word of a wish. It glides to its place, and Text Animator writes it and takes it away.
/// Every one is a copy of the text of the panel, used again and again.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class VoiceText : MonoBehaviour
{
    private const float GlideSpeed = 13f;
    private const float LeaveDuration = 0.35f;
    private const float LeaveHeight = 44f;

    private static readonly List<VoiceText> _free = new List<VoiceText>();

    private TMP_Text _text;
    private TextAnimator_TMP _animator;
    private TypewriterByCharacter _typewriter;
    private CanvasGroup _group;
    private RectTransform _rect;
    private float _leaveTime;
    private bool _isLeaving;

    /// <summary>
    /// Where the text goes, in the units of the panel.
    /// </summary>
    public Vector2 Place { get; set; }

    /// <summary>
    /// The size it goes to. 1 is the size of the text of the panel.
    /// </summary>
    public float Size { get; set; } = 1f;

    /// <summary>
    /// The opacity it goes to.
    /// </summary>
    public float Light { get; set; } = 1f;

    /// <summary>
    /// Space taken by the text at a size of 1.
    /// </summary>
    public Vector2 Extent { get; private set; }

    /// <summary>
    /// Whether some letters are still to come.
    /// </summary>
    public bool IsTyping => _typewriter.isShowingText;

    /// <summary>
    /// Takes a free text, or makes one from the text of the panel.
    /// </summary>
    public static VoiceText Take(TypewriterByCharacter model, Transform parent)
    {
        _free.RemoveAll(text => text == null);
        int found = _free.FindIndex(text => text.transform.parent == parent);
        VoiceText taken;
        if (found >= 0)
        {
            taken = _free[found];
            _free.RemoveAt(found);
        }
        else
        {
            taken = Instantiate(model.gameObject, parent).AddComponent<VoiceText>();
            taken.Prepare();
        }
        taken._isLeaving = false;
        taken.gameObject.SetActive(true);
        return taken;
    }

    private void Prepare()
    {
        name = "Voice";
        _text = GetComponent<TMP_Text>();
        _animator = GetComponent<TextAnimator_TMP>();
        _typewriter = GetComponent<TypewriterByCharacter>();
        _group = GetComponent<CanvasGroup>();
        _rect = (RectTransform)transform;
        _text.raycastTarget = false;
    }

    /// <summary>
    /// Starts to write a text at a place, without a glide.
    /// </summary>
    /// <param name="isTyped">False to show all the letters together.</param>
    public void Write(string text, Vector2 place, float size, float light, bool isTyped)
    {
        Place = place;
        Size = size;
        Light = light;
        _rect.anchoredPosition = place;
        _rect.localScale = Vector3.one * size;
        _group.alpha = light;

        _typewriter.ShowText(text);
        if (!isTyped) _typewriter.SkipTypewriter();
        Extent = _text.GetPreferredValues(_animator.textWithoutTextAnimTags, _rect.rect.width, 0f);
    }

    /// <summary>
    /// Changes the tags of the text. The letters stay where they are, nothing is written again.
    /// </summary>
    public void Change(string text) => _animator.SwapText(text);

    /// <summary>
    /// Types faster or slower than usual.
    /// </summary>
    public void SetSpeed(float speed) => _typewriter.SetTypewriterSpeed(speed);

    /// <summary>
    /// Lets the text go up and fade, out of the way of the next one. Then it is free again.
    /// </summary>
    public void Leave()
    {
        if (_isLeaving) return;

        _isLeaving = true;
        _leaveTime = Time.time + LeaveDuration;
        _typewriter.StopShowingText();
        _animator.SetVisibilityEntireText(false);
        Place = _rect.anchoredPosition + Vector2.up * LeaveHeight;
        Light = 0f;
    }

    private void Update()
    {
        if (_isLeaving && Time.time > _leaveTime)
        {
            gameObject.SetActive(false);
            _free.Add(this);
            return;
        }

        float part = 1f - Mathf.Exp(-GlideSpeed * Time.deltaTime);
        _rect.anchoredPosition = Vector2.Lerp(_rect.anchoredPosition, Place, part);
        _rect.localScale = Vector3.one * Mathf.Lerp(_rect.localScale.x, Size, part);
        _group.alpha = Mathf.Lerp(_group.alpha, Light, part);
    }
}
