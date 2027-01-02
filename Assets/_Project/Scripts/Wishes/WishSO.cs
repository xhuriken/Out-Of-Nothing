using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The ways Nothing can want something.
/// </summary>
public enum WishKind
{
    /// <summary>A number of balls.</summary>
    Quantity,

    /// <summary>A ball the player has never seen. The sign does not show its color.</summary>
    Dream,

    /// <summary>One of each ball in each measure, for a number of measures.</summary>
    Pace,

    /// <summary>The balls one after the other.</summary>
    Order,

    /// <summary>A number of points in the same measure, with any ball.</summary>
    Feast
}

/// <summary>
/// Something Nothing wants, what it says about it, and what the player gets for it.
/// The names of the wanted balls ("Red", "Blue") take their color in the lines, except in a dream.
/// </summary>
[CreateAssetMenu(fileName = "NewWish", menuName = "Data/Wish")]
public class WishSO : ScriptableObject
{
    [Header("Wish")]
    public WishKind kind;
    [Tooltip("The wanted ball. All of them for an order or a pace, none for a feast.")]
    public List<BallDataSO> balls = new List<BallDataSO>();
    [Tooltip("Balls for a quantity or an order, measures for a pace, 1 for a dream. An order longer than its list starts it again.")]
    public int count = 1;
    [Tooltip("Only for a feast: the points to give in one measure.")]
    public double points;

    [Tooltip("The machines that the player must have made before: the wish waits for them, and for its balls. The balls are never in this list.")]
    public List<CraftRecipeSO> needs = new List<CraftRecipeSO>();

    [Header("Lines")]
    [TextArea] public string ask;
    [Tooltip("The other way to say it, for the reminders. It can help a bit more.")]
    [TextArea] public string again;
    [Tooltip("Said when a measure is missed, a feast is too small or a dream gets another ball. An order says the right ball by itself.")]
    [TextArea] public string wrong;
    [Tooltip("Said at the end. Empty when it has nothing to add.")]
    [TextArea] public string done;
    [Tooltip("Only for a dream: said in place of the others when the player already has the ball.")]
    [TextArea] public string found;

    [Header("Reward")]
    [Tooltip("Their slots open in the shop.")]
    public List<BallDataSO> newBalls = new List<BallDataSO>();
    [Tooltip("Their machines show in the journal, as soon as the player had all their balls.")]
    public List<CraftRecipeSO> newRecipes = new List<CraftRecipeSO>();

    [Min(1)]
    [Tooltip("How many of these machines come at once. The others come one by one, while the player tries the first ones.")]
    public int giftsAtOnce = 1;

    /// <summary>
    /// Whether the wish is a number of balls that have a name. The others only have their sentence.
    /// </summary>
    public bool HasWords => kind == WishKind.Quantity || kind == WishKind.Order || kind == WishKind.Pace;

    /// <summary>
    /// Gets the ball that is wanted at a step of the wish.
    /// </summary>
    public BallDataSO GetBall(int step) => balls[step % balls.Count];
}
