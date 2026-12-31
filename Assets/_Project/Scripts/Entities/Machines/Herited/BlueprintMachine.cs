using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the drawing of a part of a factory, made with the Multi Selector. Only one can exist.
/// A click on it with a selection scans the selection. A click without one puts the drawing in the hand of the player, who pays to build it.
/// Its screen shows the drawing and its price.
/// </summary>
public class BlueprintMachine : MachineEntity
{
    [SerializeField]
    [Tooltip("The ball that links the machines of a copy.")]
    private BallDataSO _cable;

    [Header("Screen")]
    [SerializeField]
    [Tooltip("Middle of the screen.")]
    private Transform _screen;
    [SerializeField] private Vector2 _screenSize = new Vector2(1.95f, 1.25f);
    [SerializeField]
    [Tooltip("Place of the price, under the screen.")]
    private Transform _pricePlace;
    [SerializeField] private TMP_FontAsset _font;

    // The drawing never gets larger than this on the screen
    private const float MaxScale = 0.3f;
    private const int DrawingOrder = 6;
    private const float PriceSize = 3.4f;

    private const float ScanDuration = 0.8f;
    private const float ScanThickness = 0.1f;
    private const int ScanOrder = 60;
    private const float PunchSize = 0.12f;
    private const float PunchDuration = 0.35f;
    private const float ShakeSize = 0.12f;

    private Blueprint _drawing = new Blueprint();
    private GameObject _picture;
    private TextMeshPro _priceText;

    public override bool IsUnique => true;

    /// <summary>
    /// The player knows the drawing of another world: this machine has it at once.
    /// </summary>
    private void Start()
    {
        if (_drawing.IsEmpty && Heritage.Drawing != null && !Heritage.Drawing.IsEmpty) Drawing = Heritage.Drawing;
    }

    // A click already uses it
    public override bool HasSwitch => false;

    /// <summary>
    /// What it keeps. Never null.
    /// </summary>
    public Blueprint Drawing
    {
        get => _drawing;
        set
        {
            _drawing = value ?? new Blueprint();
            ShowDrawing();
        }
    }

    /// <summary>
    /// Price of a copy, in points.
    /// </summary>
    public int Price => _drawing.GetPrice(_cable);

    public BallDataSO Cable => _cable;
    public TMP_FontAsset Font => _font;

    /// <summary>
    /// Draws the selection, in place of the last drawing.
    /// </summary>
    /// <returns>False if there is nothing to copy, or too much: the last drawing stays.</returns>
    public bool Scan(IEnumerable<IDraggable> selection)
    {
        Blueprint drawing = Blueprint.Draw(selection);
        if (drawing.IsEmpty)
        {
            Refuse();
            return false;
        }

        ShowScan(selection);
        Drawing = drawing;
        DOTween.Complete(this);
        transform.DOPunchScale(Vector3.one * PunchSize, PunchDuration, 6).SetTarget(this).SetLink(gameObject);
        return true;
    }

    /// <summary>
    /// Shakes its head.
    /// </summary>
    public void Refuse()
    {
        DOTween.Complete(this);
        _screen.DOPunchPosition(Vector3.right * ShakeSize, PunchDuration, 14).SetTarget(this).SetLink(gameObject);
    }

    /// <summary>
    /// Creates a text of the game in the world, for a price.
    /// </summary>
    public TextMeshPro CreateText(Transform parent, float size, int sortingLayerID, int order)
    {
        TextMeshPro text = new GameObject("Price").AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.font = _font;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.sortingLayerID = sortingLayerID;
        text.sortingOrder = order;
        return text;
    }

    /// <summary>
    /// Draws the machines, very small, and the price.
    /// </summary>
    private void ShowDrawing()
    {
        if (_picture != null) Destroy(_picture);
        if (_priceText == null) _priceText = CreateText(_pricePlace, PriceSize, 0, DrawingOrder);
        _priceText.text = _drawing.IsEmpty ? string.Empty : ShortNumber.Format(Price);
        if (_drawing.IsEmpty) return;

        _picture = new GameObject("Drawing");
        _picture.transform.SetParent(_screen, false);
        Vector2 extents = _drawing.GetExtents();
        _picture.transform.localScale = Vector3.one * Mathf.Min(MaxScale, _screenSize.x * 0.5f / extents.x, _screenSize.y * 0.5f / extents.y);
        foreach (EntityLook look in BlueprintGhost.CreateLooks(_drawing, _cable, _picture.transform))
        {
            look.Sort(0, DrawingOrder);
            BlueprintGhost.Tint(look, BlueprintGhost.FreeColor);
        }
    }

    /// <summary>
    /// A line of light goes through the selection.
    /// </summary>
    private static void ShowScan(IEnumerable<IDraggable> selection)
    {
        Bounds bounds = default;
        bool isEmpty = true;
        foreach (IDraggable thing in selection)
        {
            Transform target = ((Component)thing).transform;
            Bounds part = new Bounds(target.position, Vector3.one * (2f * Blueprint.GetReach(ObjectShape.Find(target, out _))));
            if (isEmpty) bounds = part;
            else bounds.Encapsulate(part);
            isEmpty = false;
        }

        Line line = new GameObject("Scan").AddComponent<Line>();
        line.Start = new Vector3(0f, bounds.min.y);
        line.End = new Vector3(0f, bounds.max.y);
        line.Thickness = ScanThickness;
        line.Color = BlueprintGhost.FreeColor;
        line.SortingLayerID = SortingLayer.NameToID(BlueprintGhost.SortingLayerName);
        line.SortingOrder = ScanOrder;
        line.transform.position = new Vector3(bounds.min.x, 0f);
        line.transform.DOMoveX(bounds.max.x, ScanDuration).SetEase(Ease.InOutSine).SetLink(line.gameObject).OnComplete(() => Destroy(line.gameObject));
    }
}
