using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A cursor that rests next to Nothing slides slowly to it. It keeps the cursor for a second, then gives it back.
/// Only the drawing of the cursor moves: the real mouse stays where it is, and a touch of the player always wins.
/// </summary>
public class MouseThief
{
    private const float StillTime = 5f;
    private const float PullDuration = 4f;
    private const float HoldDuration = 1.2f;
    private const float ReturnDuration = 0.35f;
    private const float Reach = 4f; // From its edge, at the normal zoom
    private const double Rest = 3600d; // Seconds of play between two
    private const int KnownMeals = 60;
    private const float WordPatience = 10f;

    // One for each time, then it eats in silence
    private static readonly string[] _words = { "mouse.first", "mouse.again", "mouse.hope" };

    private enum Act { None, Pull, Hold, Return }

    private readonly NothingVoice _voice;
    private Act _act;
    private float _time;
    private float _stillSince;
    private Vector2 _lastMouse;
    private Vector2 _start;
    private bool _isTest;
    private bool _isWordTest;
    private float _wordEnd;

    public MouseThief(NothingVoice voice)
    {
        _voice = voice;
    }

    /// <summary>
    /// It wants the cursor now, if it is close enough.
    /// </summary>
    public void Test()
    {
        LetGo();
        _isTest = true;
        _stillSince = Time.time - StillTime + 1f;
    }

    /// <summary>
    /// Gives the cursor back at once.
    /// </summary>
    public void LetGo()
    {
        if (_act != Act.None && GameCursor.Instance != null) GameCursor.Instance.LetGo();
        _act = Act.None;
        _stillSince = Time.time;
    }

    /// <summary>
    /// Looks at the cursor, and pulls it. Call it at each frame.
    /// </summary>
    public void Update(BlackHole hole, HolePose pose)
    {
        Complain();
        GameCursor cursor = GameCursor.Instance;
        GameInputManager input = GameInputManager.Instance;
        if (cursor == null || input == null || Mouse.current == null) return;

        Vector2 mouse = Mouse.current.position.ReadValue();
        bool hasMoved = (mouse - _lastMouse).sqrMagnitude > 1f;
        bool isClicking = Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed || Mouse.current.scroll.ReadValue() != Vector2.zero;
        _lastMouse = mouse;

        // Once it has the cursor in its mouth, only a click opens it
        if (isClicking || !_voice.IsFree || hasMoved && _act is Act.None or Act.Pull)
        {
            LetGo();
            return;
        }

        Vector2 center = hole.transform.position;
        Vector2 place = input.GetCursorWorldPosition();
        _time += Time.deltaTime;
        switch (_act)
        {
            case Act.None:
                if (!CanSteal(cursor, input, hole, Vector2.Distance(place, center))) return;
                _start = place;
                Go(Act.Pull);
                break;

            case Act.Pull:
                // Slow at first: the player must doubt
                float pull = Mathf.Clamp01(_time / PullDuration);
                cursor.Hold(Vector2.Lerp(_start, center, pull * pull * pull), 1f - Mathf.InverseLerp(0.85f, 1f, pull));
                if (pull < 1f) break;

                _isWordTest = _isTest;
                if (!_isTest) _voice.Memory.lastTheft = _voice.Memory.playTime;
                _isTest = false;
                hole.Flash();
                pose.Gulp();
                Go(Act.Hold);
                break;

            case Act.Hold:
                cursor.Hold(center, 0f);
                if (_time < HoldDuration) break;

                pose.Gulp();
                _wordEnd = Time.time + WordPatience;
                Go(Act.Return);
                break;

            case Act.Return:
                float back = Mathf.Clamp01(_time / ReturnDuration);
                back = 1f - (1f - back) * (1f - back);
                cursor.Hold(Vector2.Lerp(center, place, back), back);
                if (_time >= ReturnDuration) LetGo();
                break;
        }
    }

    /// <summary>
    /// It did not like it. If it is already talking, it says it just after.
    /// </summary>
    private void Complain()
    {
        if (Time.time >= _wordEnd) return;

        if (_isWordTest)
        {
            if (_voice.SayNow(_words[0], true)) _wordEnd = 0f;
            return;
        }
        foreach (string word in _words)
        {
            if (_voice.Memory.said.Contains(word)) continue;

            if (_voice.SayNow(word)) _wordEnd = 0f;
            return;
        }
        _wordEnd = 0f;
    }

    private bool CanSteal(GameCursor cursor, GameInputManager input, BlackHole hole, float distance)
    {
        if (Time.time - _stillSince < StillTime || !cursor.IsPlain || input.CurrentDraggedObject != null || CreativeMode.IsPointerOnPanel) return false;
        if (distance <= hole.GRadius || distance > hole.GRadius + Reach * CameraController.ViewScale) return false;
        if (_isTest) return true;

        VoiceMemory memory = _voice.Memory;
        return memory.counts.eaten >= KnownMeals && (memory.lastTheft == 0d || memory.playTime - memory.lastTheft >= Rest);
    }

    private void Go(Act act)
    {
        _act = act;
        _time = 0f;
    }
}
