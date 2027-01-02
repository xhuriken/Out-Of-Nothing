using DG.Tweening;
using UnityEngine;

/// <summary>
/// Removes what the player throws away with the trash cursor. It gives back half of the points of the thing, rounded down.
/// A machine is worth the balls of its recipe and of its modules.
/// </summary>
public static class Trash
{
    private const float Duration = 0.16f;
    private const float MachineWave = 0.5f;
    private static readonly Color MachineColor = new Color(0.91f, 0.43f, 0.09f);

    /// <summary>
    /// Raised when the player throws something away.
    /// </summary>
    public static event System.Action<IDraggable> Thrown;

    /// <summary>
    /// Tells if the player can throw something away. The First Ball, the Sun, the shop and the black hole always stay.
    /// </summary>
    public static bool CanTake(IDraggable target)
    {
        if (!(target is MonoBehaviour thing) || !thing.isActiveAndEnabled) return false;
        if (target is BallEntity ball) return !ball.IsProcessing && !ball.IsAttracted && !ball.IsUnmovable && !(ball.Behavior is FirstBallBehavior);
        return target is MachineEntity machine && !machine.IsAttracted && !(machine is SunMachine) && !(machine is ShieldMachine);
    }

    /// <summary>
    /// Finds what the balls of a thing would give in the black hole.
    /// </summary>
    private static int GetPoints(IDraggable target)
    {
        if (target is BallEntity ball) return ball.Behavior != null ? ball.Behavior.GetPointValue(ball) : ball.Data.pointValue;
        if (!(target is MachineEntity machine)) return 0;

        CraftRecipeSO recipe = CraftingManager.FindRecipe(WorldCapture.GetPrefabName(machine.name));
        return machine.ModulePoints + (recipe != null ? recipe.Points : 0);
    }

    /// <summary>
    /// Finds what the player gets back when he throws a thing away.
    /// </summary>
    public static int GetRefund(IDraggable target) => GetPoints(target) / 2;

    /// <summary>
    /// Removes a ball or a machine, and gives back its points.
    /// </summary>
    public static void Throw(IDraggable target)
    {
        Thrown?.Invoke(target);
        int points = GetRefund(target);
        if (points > 0 && IncrementManager.Instance != null)
        {
            IncrementManager.Instance.AddPoints(points);
            ScoreCoins.GiveBack(((Component)target).transform.position, points);
        }
        Remove(target);
    }

    /// <summary>
    /// Makes a ball or a machine shrink, then removes it. A machine first lets the balls inside it go.
    /// </summary>
    public static void Remove(IDraggable target)
    {
        if (target is BallEntity ball)
        {
            ball.PlayDuplicationParticles();
            ball.Lock();
            ball.transform.DOScale(0f, Duration).SetEase(Ease.InBack).SetTarget(ball).OnComplete(() => BallPoolManager.Instance.ReleaseBall(ball));
        }
        else if (target is MachineEntity machine)
        {
            Shockwaves.Emit(machine.transform.position, MachineWave, MachineColor);
            machine.IsAttracted = true; // It takes no other ball
            DOTween.Kill(machine.transform);
            machine.transform.DOScale(0f, Duration).SetEase(Ease.InBack).SetLink(machine.gameObject).OnComplete(() =>
            {
                // At once, so that its network knows
                machine.gameObject.SetActive(false);
                Object.Destroy(machine.gameObject);
            });
        }
    }
}
