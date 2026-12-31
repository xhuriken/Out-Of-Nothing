/// <summary>
/// What the box of the Multi Selector takes.
/// </summary>
public enum SelectionFilter
{
    All,

    /// <summary>Only the balls. Once selected, they stick together.</summary>
    Balls,

    Machines
}

public static class SelectionFilters
{
    /// <summary>
    /// Tells if a filter takes an object.
    /// </summary>
    public static bool Takes(this SelectionFilter filter, IDraggable target)
    {
        switch (filter)
        {
            case SelectionFilter.Balls: return target is BallEntity;
            case SelectionFilter.Machines: return target is MachineEntity;
            default: return true;
        }
    }

    public static SelectionFilter GetNext(this SelectionFilter filter) => filter == SelectionFilter.Machines ? SelectionFilter.All : filter + 1;
}
