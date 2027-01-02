using UnityEngine;

/// <summary>
/// Nothing teaches what the player can do with a selection: first the filter of the Multi Selector.
/// At a selection, it gives the key, and comes back at a later one as long as the player does not press it, less and less often.
/// Once the player takes only the balls, it says one time that they stick together.
/// With several machines, it says one time that they can sleep together, if the player already knows the key for one machine.
/// </summary>
public class FilterLesson
{
    // Seconds of play before it gives the key again. Twice longer each time
    private const double FirstRest = 120d;
    private const double LongestRest = 960d;

    // If something else is written, it waits this long, then for the next selection
    private const float Patience = 10f;

    private const string FirstLine = "filter.first";
    private const string AgainLine = "filter.again";
    private const string MagnetLine = "magnet";
    private const string SwitchLine = "group.switch";
    private const string SwitchGame = "switch";

    private readonly NothingVoice _voice;
    private SelectionFilter _filter;
    private string _line; // What it wants to say. Null for nothing
    private float _lineEnd;
    private double _nextTime;
    private double _rest;

    public FilterLesson(NothingVoice voice)
    {
        _voice = voice;
    }

    public void Listen()
    {
        GameInputManager.Selected += OnSelected;
        GameInputManager.FilterChanged += OnFilterChanged;
        GameInputManager.SelectionSwitched += OnSwitched;
    }

    public void StopListening()
    {
        GameInputManager.Selected -= OnSelected;
        GameInputManager.FilterChanged -= OnFilterChanged;
        GameInputManager.SelectionSwitched -= OnSwitched;
    }

    /// <summary>
    /// Says the line as soon as it can. Call it often.
    /// </summary>
    public void Look()
    {
        if (_line == null) return;

        if (Time.time > _lineEnd)
        {
            _line = null;
            return;
        }
        if (!_voice.Teach(_line)) return;

        if (_line == MagnetLine)
        {
            _voice.Memory.knowsMagnet = true;
        }
        else if (_line == SwitchLine)
        {
            _voice.Memory.knowsGroupSwitch = true;
        }
        else
        {
            _rest = _rest == 0d ? FirstRest : System.Math.Min(_rest * 2d, LongestRest);
            _nextTime = _voice.Memory.playTime + _rest;
        }
        _line = null;
    }

    private void OnSelected(int count)
    {
        if (count > 1) Prepare();
    }

    // The player found it alone
    private void OnSwitched()
    {
        _voice.Memory.knowsGroupSwitch = true;
        if (_line == SwitchLine) _line = null;
    }

    private bool CanTeachSwitch => !_voice.Memory.knowsGroupSwitch && _voice.Memory.FindGame(SwitchGame) != null && GameInputManager.Instance != null && GameInputManager.Instance.SelectedMachines > 1;

    private void OnFilterChanged(SelectionFilter filter)
    {
        _voice.Memory.knowsFilter = true;
        _filter = filter;
        _line = null;
        Prepare();
    }

    /// <summary>
    /// Finds what the player does not know yet with this filter.
    /// </summary>
    private void Prepare()
    {
        if (_filter == SelectionFilter.Balls && !_voice.Memory.knowsMagnet) _line = MagnetLine;
        else if (CanTeachSwitch) _line = SwitchLine;
        else if (!_voice.Memory.knowsFilter && _voice.Memory.playTime >= _nextTime) _line = _rest == 0d ? FirstLine : AgainLine;
        else return;

        _lineEnd = Time.time + Patience;
    }
}
