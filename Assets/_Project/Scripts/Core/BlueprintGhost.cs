using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// The drawing of a blueprint in the hand of the player, at its real size, with its price. The wheel turns it, a click builds it.
/// It is red while it cannot be there, or while the player has not enough points.
/// </summary>
public class BlueprintGhost : MonoBehaviour
{
    public const string SortingLayerName = "SomeParts";

    /// <summary>
    /// Color of a drawing that can be built.
    /// </summary>
    public static readonly Color FreeColor = new Color(0.49f, 0.77f, 1f);

    private static readonly Color BlockedColor = new Color(1f, 0.25f, 0.2f);

    private const int SortingOrder = 40;
    private const float Contrast = 1.4f;
    private const float PriceSize = 9f;
    private const float PriceGap = 0.9f;

    private const float TurnStep = 15f;
    private const float TurnSpeed = 18f;

    // Two machines can touch each other
    private const float Tightness = 0.96f;

    private const float ShakeSize = 0.25f;
    private const float ShakeDuration = 0.35f;

    // The points come from the score, then the machines open one after the other
    private const float BirthDelay = 0.4f;
    private const float BirthStep = 0.12f;
    private const float BirthDuration = 0.45f;

    private readonly List<Collider2D> _overlaps = new List<Collider2D>();
    private Blueprint _drawing;
    private BallDataSO _cable;
    private int _price;
    private List<EntityLook> _looks;
    private Transform _body;
    private TextMeshPro _priceText;
    private BlackHole _blackHole;
    private float _priceDepth;
    private float _angle;
    private bool _isFree = true;

    /// <summary>
    /// Takes the drawing out of its machine.
    /// </summary>
    public static BlueprintGhost Create(BlueprintMachine source)
    {
        BlueprintGhost ghost = new GameObject("Blueprint").AddComponent<BlueprintGhost>();
        ghost.Setup(source);
        return ghost;
    }

    private void Setup(BlueprintMachine source)
    {
        _drawing = source.Drawing;
        _cable = source.Cable;
        _price = source.Price;
        _blackHole = FindAnyObjectByType<BlackHole>();

        _body = new GameObject("Body").transform;
        _body.SetParent(transform, false);
        _looks = CreateLooks(_drawing, _cable, _body);
        int layer = SortingLayer.NameToID(SortingLayerName);
        foreach (EntityLook look in _looks)
        {
            look.Sort(layer, SortingOrder);
            Tint(look, FreeColor);
        }

        // Under the drawing at any angle
        _priceDepth = _drawing.GetExtents().magnitude * 0.75f + PriceGap;
        _priceText = source.CreateText(transform, PriceSize, layer, SortingOrder + 1);
        _priceText.text = ShortNumber.Format(_price);
        Follow();
    }

    /// <summary>
    /// Creates the look of every machine and every cable of a drawing, at its place.
    /// </summary>
    public static List<EntityLook> CreateLooks(Blueprint drawing, BallDataSO cable, Transform parent)
    {
        List<EntityLook> looks = new List<EntityLook>();
        foreach (MachineSaveData machine in drawing.machines)
        {
            CraftRecipeSO recipe = CraftingManager.FindRecipe(machine.prefabName);
            if (recipe != null) Add(recipe.resultPrefab, machine.position, machine.rotationZ);
        }
        foreach (Vector2 place in drawing.cables) Add(cable.prefab.gameObject, place, 0f);
        return looks;

        void Add(GameObject prefab, Vector2 place, float angle)
        {
            EntityLook look = EntityLook.Create(prefab, parent);
            look.transform.localPosition = place;
            look.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            looks.Add(look);
        }
    }

    /// <summary>
    /// Draws a look with one color only.
    /// </summary>
    public static void Tint(EntityLook look, Color tint)
    {
        look.TurnIntoGhost();
        look.Paint(color =>
        {
            float light = Mathf.Clamp01(Contrast * color.maxColorComponent);
            return new Color(tint.r * light, tint.g * light, tint.b * light, color.a);
        });
    }

    private void Update()
    {
        Follow();
        bool isFree = CanPay() && HasRoom();
        if (isFree == _isFree) return;

        _isFree = isFree;
        foreach (EntityLook look in _looks) Tint(look, isFree ? FreeColor : BlockedColor);
        _priceText.color = CanPay() ? Color.white : BlockedColor;
    }

    private void Follow()
    {
        if (GameInputManager.Instance != null) transform.position = (Vector3)GameInputManager.Instance.GetCursorWorldPosition();
        _body.localRotation = Quaternion.Slerp(_body.localRotation, Quaternion.Euler(0f, 0f, _angle), 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
        _priceText.transform.localPosition = Vector3.down * _priceDepth;
    }

    /// <summary>
    /// Turns the drawing by one notch of the wheel.
    /// </summary>
    public void Turn(float scroll)
    {
        if (!Mathf.Approximately(scroll, 0f)) _angle += Mathf.Sign(scroll) * TurnStep;
    }

    private bool CanPay() => IncrementManager.Instance != null && IncrementManager.Instance.Points >= _price;

    private Vector2 GetPlace(Vector2 local) => (Vector2)transform.position + (Vector2)(Quaternion.Euler(0f, 0f, _angle) * local);

    /// <summary>
    /// Tells if no machine, no wall and no black hole is in the way. The balls will be pushed.
    /// </summary>
    private bool HasRoom()
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(LayerMask.GetMask("Machine"));
        for (int i = 0; i < _drawing.machines.Count; i++)
        {
            MachineSaveData machine = _drawing.machines[i];
            Rect shape = _drawing.shapes[i];
            Vector2 center = GetPlace(machine.position + (Vector2)(Quaternion.Euler(0f, 0f, machine.rotationZ) * shape.center));
            if (Physics2D.OverlapBox(center, shape.size * Tightness, _angle + machine.rotationZ, filter, _overlaps) > 0) return false;

            float reach = Mathf.Max(shape.width, shape.height) * 0.5f;
            if (_blackHole != null && Vector2.Distance(center, _blackHole.transform.position) < _blackHole.GRadius + reach) return false;
            if (GameZone.Instance != null && (Vector2)GameZone.Instance.Clamp(center, reach) != center) return false;
        }
        return true;
    }

    /// <summary>
    /// Pays and builds the copy. The drawing leaves the hand.
    /// </summary>
    /// <returns>False if the player has not enough points, or not enough room.</returns>
    public bool TryBuild()
    {
        if (!CanPay() || !HasRoom())
        {
            DOTween.Complete(this);
            _body.DOPunchPosition(Vector3.right * ShakeSize, ShakeDuration, 14).SetTarget(this).SetLink(gameObject);
            return false;
        }

        IncrementManager.Instance.RemovePoints(_price);
        float delay = BirthDelay;
        List<Vector2> places = new List<Vector2>();
        foreach (MachineSaveData drawn in _drawing.machines)
        {
            CraftRecipeSO recipe = CraftingManager.FindRecipe(drawn.prefabName);
            if (recipe == null) continue;

            MachineSaveData data = JsonUtility.FromJson<MachineSaveData>(JsonUtility.ToJson(drawn));
            data.position = GetPlace(drawn.position);
            data.rotationZ = drawn.rotationZ + _angle;
            places.Add(data.position);
            Open(WorldRestorer.BuildMachine(recipe.resultPrefab, data, FindBall).gameObject, delay);
            delay += BirthStep;
        }
        foreach (Vector2 cable in _drawing.cables)
        {
            BallEntity ball = BallPoolManager.Instance.SpawnBall(_cable, GetPlace(cable));
            if (ball != null) ball.Appear();
        }
        ScoreCoins.Spend(places, _price);
        Destroy(gameObject);
        return true;
    }

    private static BallDataSO FindBall(string id) => SaveManager.Instance == null ? null : SaveManager.Instance.FindBallType(id);

    // Not on the transform itself: the wheel stops its tweens when it turns a machine
    private static void Open(GameObject machine, float delay)
    {
        machine.transform.localScale = Vector3.zero;
        machine.transform.DOScale(1f, BirthDuration).SetDelay(delay).SetEase(Ease.OutBack).SetTarget(machine).SetLink(machine);
    }
}
