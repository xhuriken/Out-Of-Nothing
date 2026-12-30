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

    /// <summary>The balls one after the other, again and again.</summary>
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
    [Tooltip("The wanted balls. Empty for a feast.")]
    public List<BallDataSO> balls = new List<BallDataSO>();
    [Tooltip("Balls for a quantity or an order, measures for a pace, 1 for a dream.")]
    public int count = 1;
    [Tooltip("Only for a feast: the points to give in one measure.")]
    public double points;

    [Header("Lines")]
    [TextArea] public string ask;
    [Tooltip("Said when nothing happens for a long time. It can help a bit more.")]
    [TextArea] public string again;
    [Tooltip("Said halfway. Can be empty.")]
    [TextArea] public string half;
    [Tooltip("Said before the last one. Can be empty.")]
    [TextArea] public string last;
    [Tooltip("Said when the player gives something else, or misses a measure. An order says the right ball by itself.")]
    [TextArea] public string wrong;
    [TextArea] public string done;

    [Header("Reward")]
    [Tooltip("Their slots open in the shop.")]
    public List<BallDataSO> newBalls = new List<BallDataSO>();
    public List<CraftRecipeSO> newRecipes = new List<CraftRecipeSO>();
}
