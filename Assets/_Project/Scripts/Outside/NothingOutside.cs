using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Where Nothing goes out of the game: the pictures the player takes, the night of the new year, the taskbar, the battery, the mouse, a stream and a drawing.
/// It feels the battery from its birth. The rest waits until it talks well: the player must know it first.
/// It only reads the keys, the clock, the battery and if OBS streams. It never moves the real mouse, and it writes one picture, next to the save.
/// NothingVoice creates it.
/// </summary>
public class NothingOutside : MonoBehaviour
{
    private const float LookPeriod = 0.5f;

    private NothingVoice _voice;
    private NothingSenses _senses;
    private HolePose _pose;
    private PhotoModel _photos;
    private YearMeal _year;
    private SharedBattery _battery;
    private MouseThief _thief;
    private StreamGreeting _stream;
    private DrawingGift _drawing;
    private TaskbarFace _face;
    private float _nextLook;
    private bool _isTested;

    /// <summary>
    /// Starts to look outside.
    /// </summary>
    public void Begin(NothingVoice voice, NothingSenses senses)
    {
        _voice = voice;
        _senses = senses;
        _photos = new PhotoModel(voice);
        _year = new YearMeal(voice);
        _battery = new SharedBattery(voice);
        _thief = new MouseThief(voice);
        _stream = new StreamGreeting(voice);
        _drawing = new DrawingGift(voice);
        _face = new TaskbarFace();
        BlackHole.Poked += _drawing.Open;
        Application.focusChanged += OnFocusChanged;
    }

    private void OnDestroy()
    {
        if (_voice == null) return;

        BlackHole.Poked -= _drawing.Open;
        Application.focusChanged -= OnFocusChanged;
        _thief.LetGo();
        _year.Clear();
        _face.Dispose();
    }

    private void OnFocusChanged(bool hasFocus)
    {
        _photos.OnFocusChanged(hasFocus);
        _face.OnFocusChanged(hasFocus);
        if (!hasFocus) _thief.LetGo();
    }

    private void Update()
    {
        if (_voice == null) return;
        if (NightmareTransitionHelper.IsRunning || HeritageSequence.IsRunning)
        {
            if (_pose != null) _pose.CanPose = false;
            return;
        }

        BlackHole hole = _senses.Hole;
        if (hole == null) return;

        if (_pose == null) _pose = hole.gameObject.AddComponent<HolePose>();
        _pose.CanPose = _voice.IsFree;
        if (Debug.isDebugBuild) ReadTestKeys(hole);

        _battery.Update(hole, _pose);
        if (!_voice.TalksWell && !_isTested) return;

        _photos.Update(hole, _pose);
        _year.Update(hole, _pose);
        _thief.Update(hole, _pose);
        _stream.Update(_pose);
        if (Time.time < _nextLook) return;

        _nextLook = Time.time + LookPeriod;
        _face.Look(hole);
        _drawing.Look(hole);
    }

    /// <summary>
    /// For the developers: Shift and a number plays each thing now. After the first one, everything works until the end of the session, whatever its age.
    /// </summary>
    private void ReadTestKeys(BlackHole hole)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.shiftKey.isPressed) return;

        // Before the tests: what comes next must not wait for its age
        for (Key key = Key.Digit1; key <= Key.Digit7; key++) _isTested |= keyboard[key].wasPressedThisFrame;

        if (keyboard.digit1Key.wasPressedThisFrame) _photos.Test();
        if (keyboard.digit2Key.wasPressedThisFrame) _year.Test(hole);
        if (keyboard.digit3Key.wasPressedThisFrame) gameObject.AddComponent<TaskbarPreview>().Show(hole);
        if (keyboard.digit4Key.wasPressedThisFrame) _battery.Test();
        if (keyboard.digit5Key.wasPressedThisFrame) _thief.Test();
        if (keyboard.digit6Key.wasPressedThisFrame) _drawing.Test(hole);
        if (keyboard.digit7Key.wasPressedThisFrame) _stream.Test();
    }
}
