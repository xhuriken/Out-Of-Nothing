using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// What the player did to his factory, to take it back: the moves, the turns and what the trash took. Not what the black hole ate.
/// </summary>
public class UndoHistory
{
    private const int MaxSteps = 40;
    private const float SmallestMove = 0.05f;
    private const float SmallestTurn = 1f;
    private const float BirthDuration = 0.25f;

    // What the trash takes needs this time to leave its place free
    private const float ThrowDuration = 0.25f;

    /// <summary>
    /// Where an object was.
    /// </summary>
    public class Home
    {
        public IDraggable Target;
        public Vector2 Place;
        public float Angle;
    }

    private class Step
    {
        public readonly List<Home> Homes = new List<Home>();
        public bool IsTurn;

        // Only for the trash
        public readonly List<(IDraggable thing, MachineSaveData data, Blueprint drawing)> Machines = new List<(IDraggable, MachineSaveData, Blueprint)>();
        public readonly List<BallSaveData> Balls = new List<BallSaveData>();
        public int Points;
        public float Time;
    }

    private readonly List<Step> _steps = new List<Step>();

    public static Home GetHome(IDraggable target)
    {
        Transform thing = ((Component)target).transform;
        return new Home { Target = target, Place = thing.position, Angle = target is MachineEntity machine ? machine.AskedAngle : 0f };
    }

    public void Clear() => _steps.Clear();

    /// <summary>
    /// Keeps a move that has just ended. A ball never stays where it is: only the yellow ones count, which link the machines.
    /// </summary>
    /// <param name="homes">Where everything was before.</param>
    public void AddMove(List<Home> homes)
    {
        Step step = new Step();
        foreach (Home home in homes)
        {
            if (!IsThere(home.Target) || home.Target is BallEntity ball && !(ball.Behavior is YellowBallBehavior)) continue;

            Home now = GetHome(home.Target);
            if (Vector2.Distance(now.Place, home.Place) > SmallestMove || Mathf.Abs(Mathf.DeltaAngle(now.Angle, home.Angle)) > SmallestTurn) step.Homes.Add(home);
        }
        if (step.Homes.Count > 0) Add(step);
    }

    /// <summary>
    /// Keeps a turn. Several turns of the same machine are only one step.
    /// </summary>
    public void AddTurn(Home home)
    {
        if (_steps.Count > 0 && _steps[_steps.Count - 1] is { IsTurn: true } last && last.Homes[0].Target == home.Target) return;

        Step step = new Step { IsTurn = true };
        step.Homes.Add(home);
        Add(step);
    }

    /// <summary>
    /// Keeps what the trash is about to take. Call it before.
    /// </summary>
    public void AddThrow(List<IDraggable> things)
    {
        Step step = new Step { Time = Time.time };
        foreach (IDraggable thing in things)
        {
            step.Points += Trash.GetRefund(thing);
            if (thing is MachineEntity machine) step.Machines.Add((thing, WorldCapture.CaptureMachine(machine), (machine as BlueprintMachine)?.Drawing));
            else if (thing is BallEntity ball) step.Balls.Add(WorldCapture.CaptureBall(ball));
        }
        if (step.Machines.Count + step.Balls.Count > 0) Add(step);
    }

    /// <summary>
    /// Takes the last step back. What is gone since then is skipped.
    /// </summary>
    /// <param name="homes">Where the player's hand must bring things back. Null if there is nothing to move.</param>
    /// <returns>False if there is nothing to take back, or if it cannot be done.</returns>
    public bool TryUndo(out List<Home> homes)
    {
        homes = null;
        while (_steps.Count > 0)
        {
            Step step = _steps[_steps.Count - 1];
            if (step.Homes.Count == 0) return TryBringBack(step);

            _steps.RemoveAt(_steps.Count - 1);
            step.Homes.RemoveAll(home => !IsThere(home.Target) || home.Target is MachineEntity { IsAttracted: true });
            if (step.Homes.Count == 0) continue;

            if (step.IsTurn) ((MachineEntity)step.Homes[0].Target).TurnBack(step.Homes[0].Angle);
            else homes = step.Homes;
            return true;
        }
        return false;
    }

    private void Add(Step step)
    {
        _steps.Add(step);
        if (_steps.Count > MaxSteps) _steps.RemoveAt(0);
    }

    /// <summary>
    /// Builds again what the trash took, and takes back the points it gave.
    /// </summary>
    private bool TryBringBack(Step step)
    {
        SaveManager saves = SaveManager.Instance;
        IncrementManager score = IncrementManager.Instance;
        if (saves == null || Time.time - step.Time < ThrowDuration || step.Points > 0 && (score == null || score.Points < step.Points)) return false;

        _steps.Remove(step);
        List<MachineEntity> built = new List<MachineEntity>();
        bool hasRoom = true;
        foreach (var (_, data, drawing) in step.Machines)
        {
            GameObject prefab = saves.FindMachinePrefab(data.prefabName);
            MachineEntity machine = prefab != null ? WorldRestorer.BuildMachine(prefab, data, saves.FindBallType) : null;
            built.Add(machine);
            if (machine == null)
            {
                hasRoom = false;
                continue;
            }

            if (machine is BlueprintMachine plan)
            {
                plan.Drawing = drawing;
                hasRoom &= Object.FindObjectsByType<BlueprintMachine>(FindObjectsSortMode.None).Length == 1;
            }
        }

        Physics2D.SyncTransforms();
        if (!hasRoom || !built.TrueForAll(machine => machine.HasRoom))
        {
            // Something else is there now
            foreach (MachineEntity machine in built)
            {
                if (machine == null) continue;

                machine.gameObject.SetActive(false);
                Object.Destroy(machine.gameObject);
            }
            return false;
        }

        List<Vector2> places = new List<Vector2>();
        for (int i = 0; i < built.Count; i++)
        {
            MachineEntity machine = built[i];
            places.Add(machine.transform.position);
            Replace(step.Machines[i].thing, machine);
            Vector3 size = machine.transform.localScale;
            machine.transform.localScale = Vector3.zero;
            machine.transform.DOScale(size, BirthDuration).SetEase(Ease.OutBack).SetTarget(machine).SetLink(machine.gameObject);
        }
        foreach (BallSaveData data in step.Balls)
        {
            BallDataSO type = saves.FindBallType(data.ballDataId);
            BallEntity ball = type != null ? BallPoolManager.Instance.SpawnBall(type, data.position) : null;
            if (ball == null) continue;

            WorldRestorer.Describe(ball, data);
            ball.Appear();
            places.Add(data.position);
        }
        if (step.Points > 0)
        {
            score.RemovePoints(step.Points);
            ScoreCoins.Spend(places, step.Points);
        }
        return true;
    }

    /// <summary>
    /// The older steps are about the machine that came back, not about the lost one.
    /// </summary>
    private void Replace(IDraggable lost, IDraggable back)
    {
        foreach (Step step in _steps)
        {
            foreach (Home home in step.Homes)
            {
                if (ReferenceEquals(home.Target, lost)) home.Target = back;
            }
        }
    }

    private static bool IsThere(IDraggable target) => target is MonoBehaviour thing && thing != null && thing.isActiveAndEnabled;
}
