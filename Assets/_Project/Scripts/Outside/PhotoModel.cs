using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Nothing sees when the player takes a picture of the game. It is never ready for the first one, then it poses, until it has enough.
/// The game never sees the picture: it only knows that the key was pressed, or that Windows has just copied an image.
/// </summary>
public class PhotoModel
{
    private const float ShotPause = 1.5f; // One picture can be noticed twice
    private const float FirstDelay = 0.5f; // The first picture must show it as it is
    private const float PoseDuration = 14f; // Long enough for the next picture
    private const float SulkDuration = 20f;
    private const float ShortSulk = 6f;
    private const float ToolTime = 40f; // How long a player stays in the tool of Windows
    private const int Enough = 10;

    // Swell, how open it is, tilt
    private static readonly Vector3[] _poses =
    {
        new Vector3(1.32f, 1f, 0f),
        new Vector3(1.12f, 0.3f, 14f),
        new Vector3(1.22f, 0.72f, -24f),
        new Vector3(1.4f, 0.86f, 90f)
    };

    private readonly NothingVoice _voice;
    private float _lastShot = Mathf.NegativeInfinity;
    private float _reaction = Mathf.Infinity;
    private uint _copies;
    private bool _isListening;
    private float _sameShotEnd; // Until when an image is the one of the key
    private DateTime _focusLost;
    private int _testCount;
    private bool _isTest;

    public PhotoModel(NothingVoice voice)
    {
        _voice = voice;
    }

    /// <summary>
    /// Looks for a picture, and reacts to the last one. Call it at each frame.
    /// </summary>
    public void Update(BlackHole hole, HolePose pose)
    {
        if (HasNewPicture() && CameraController.IsInView(hole.transform.position, hole.GRadius)) Take();
        if (Time.time < _reaction) return;

        _reaction = Mathf.Infinity;
        React(pose);
    }

    /// <summary>
    /// Takes a picture that does not count, from the first one to the one that is too much, then again.
    /// </summary>
    public void Test()
    {
        if (!_voice.IsFree || Time.time - _lastShot < ShotPause) return;

        _isTest = true;
        _lastShot = Time.time;
        _testCount = _testCount % Enough + 1;
        _reaction = Time.time + (_testCount == 1 ? FirstDelay : 0f);
    }

    /// <summary>
    /// The player took a picture.
    /// </summary>
    public void Take()
    {
        if (!_voice.IsFree || Time.time - _lastShot < ShotPause) return;

        _lastShot = Time.time;
        _isTest = false;
        _voice.Memory.counts.photos++;
        _reaction = Time.time + (_voice.Memory.counts.photos == 1 ? FirstDelay : 0f);
    }

    /// <summary>
    /// The tool of Windows covers the game for a few seconds, and copies its image a bit after it is gone.
    /// What happens during a longer time in another window is not about the game.
    /// </summary>
    public void OnFocusChanged(bool hasFocus)
    {
        if (!hasFocus) _focusLost = DateTime.Now;
        else if ((DateTime.Now - _focusLost).TotalSeconds >= ToolTime) _isListening = false;
        else IsPrintPressed(); // Forgets a key that was for another window
    }

    /// <summary>
    /// Looks for the key first, then for an image that Windows has just copied: some computers keep the key for themselves.
    /// </summary>
    private bool HasNewPicture()
    {
        bool isKey = IsShotKeyPressed();
        uint copies = CountCopies();
        bool isCopied = _isListening && copies != _copies && IsImageCopied();
        _copies = copies;
        if (!_isListening)
        {
            _isListening = true;
            return false;
        }

        float now = Time.realtimeSinceStartup;
        if (isKey)
        {
            _sameShotEnd = now + ToolTime;
        }
        else if (isCopied && now < _sameShotEnd)
        {
            _sameShotEnd = 0f;
            return false;
        }
        if ((isKey || isCopied) && Debug.isDebugBuild) Debug.Log($"[PhotoModel] Picture seen: {(isKey ? "key" : "image")}. Free: {_voice.IsFree}");
        return isKey || isCopied;
    }

    private void React(HolePose pose)
    {
        int count = _isTest ? _testCount : _voice.Memory.counts.photos;
        if (count >= Enough)
        {
            // Its eye is a line
            pose.Take(1f, 0.03f, 0f, count == Enough ? SulkDuration : ShortSulk);
            _voice.SayNow("photo.enough", _isTest);
            return;
        }

        Vector3 look = _poses[Mathf.Max(0, count - 2) % _poses.Length];
        pose.Take(look.x, look.y, look.z, PoseDuration);
        if (_isTest)
        {
            if (count is 1 or 2 or 5) _voice.SayNow(count == 1 ? "photo.wait" : count == 2 ? "photo.side" : "photo.who", true);
            return;
        }

        // In this order, even if it could not talk at the first picture
        if (_voice.SayNow("photo.wait") || count == 1) return;
        _voice.SayNow(count >= 5 ? "photo.who" : "photo.side");
    }

    private static bool IsShotKeyPressed()
    {
        bool isWindowsPrint = IsPrintPressed();
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return isWindowsPrint;

        // Windows can keep the first half of this key for itself
        bool isPrint = keyboard.printScreenKey.wasPressedThisFrame || keyboard.printScreenKey.wasReleasedThisFrame;
        bool isTool = keyboard.sKey.wasPressedThisFrame && keyboard.shiftKey.isPressed && (keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed);
        return isWindowsPrint || isPrint || isTool || keyboard.f12Key.wasPressedThisFrame;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const uint Image = 8; // CF_DIB
    private const int PrintKey = 0x2C;

    private static uint CountCopies() => GetClipboardSequenceNumber();

    private static bool IsImageCopied() => IsClipboardFormatAvailable(Image);

    /// <summary>
    /// Asks Windows about this key only, since the last time.
    /// </summary>
    private static bool IsPrintPressed() => GetAsyncKeyState(PrintKey) != 0;

    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32")] private static extern bool IsClipboardFormatAvailable(uint format);
#else
    private static uint CountCopies() => 0;

    private static bool IsImageCopied() => false;

    private static bool IsPrintPressed() => false;
#endif
}
