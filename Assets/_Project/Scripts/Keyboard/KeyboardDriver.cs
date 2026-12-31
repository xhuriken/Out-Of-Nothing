using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

/// <summary>
/// Talks to the keyboard on its own thread, so a slow or broken maker software never stops the game.
/// It gives the lights back when it is asked to, when the game shows no picture for a moment (frozen or in the background), on any error, and when the game ends.
/// After an error it does not try again in this session.
/// </summary>
public class KeyboardDriver : IDisposable
{
    private const int WaitTime = 15; // Milliseconds
    private const double KeepAlivePeriod = 1d;
    private const double SilenceBeforeRelease = 1.5d;
    private const int EndTime = 2500;

    private readonly KeyboardLink[] _links;
    private readonly Func<ISet<(int maker, int model)>> _findDevices;
    private readonly Action<string> _log;
    private readonly object _lock = new object();
    private readonly AutoResetEvent _wake = new AutoResetEvent(false);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Thread _thread;

    // Shared with the thread, under the lock
    private Color32[] _picture;
    private double _pictureTime;
    private bool _isNew;
    private bool _isWanted;
    private bool _mustSearch;

    private volatile bool _isOver;
    private volatile bool _isSearching;
    private volatile bool _isBroken;
    private volatile bool _isOpen;
    private volatile KeyboardLink _link;

    /// <summary>
    /// Creates a driver that tries the links in this order. It does nothing before Search.
    /// </summary>
    /// <param name="findDevices">Lists the input devices of the computer. Called on the thread of the driver.</param>
    /// <param name="log">Called on the thread of the driver too. Can be null.</param>
    public KeyboardDriver(KeyboardLink[] links, Func<ISet<(int maker, int model)>> findDevices, Action<string> log)
    {
        _links = links;
        _findDevices = findDevices;
        _log = log;
        _thread = new Thread(Run) { IsBackground = true, Name = "Keyboard lights" };
        _thread.Start();
    }

    /// <summary>
    /// True while it looks for a keyboard.
    /// </summary>
    public bool IsSearching => _isSearching;

    /// <summary>
    /// The layout of the keyboard. Null when there is none that works.
    /// </summary>
    public KeyboardLayout Layout => _isBroken ? null : _link?.Layout;

    /// <summary>
    /// Whether the lights are taken right now.
    /// </summary>
    public bool IsOpen => _isOpen;

    /// <summary>
    /// Name of what gives the lights.
    /// </summary>
    public string LinkName => _link?.Name;

    /// <summary>
    /// Looks for a keyboard again. Its lights do not change.
    /// </summary>
    public void Search()
    {
        if (_isBroken || _isOver || _isSearching) return;

        _isSearching = true;
        lock (_lock) _mustSearch = true;
        _wake.Set();
    }

    /// <summary>
    /// Takes the lights if needed, and shows a picture. Only the last one counts.
    /// </summary>
    public void Show(Color32[] colors)
    {
        if (_isBroken || _isOver) return;

        lock (_lock)
        {
            if (_picture == null || _picture.Length != colors.Length) _picture = new Color32[colors.Length];
            Array.Copy(colors, _picture, colors.Length);
            _pictureTime = _clock.Elapsed.TotalSeconds;
            _isNew = true;
            _isWanted = true;
        }
        _wake.Set();
    }

    /// <summary>
    /// Gives the lights back.
    /// </summary>
    public void Release()
    {
        lock (_lock)
        {
            _isWanted = false;
            _isNew = false;
        }
        _wake.Set();
    }

    /// <summary>
    /// Gives the lights back and ends the thread. Waits for it a little.
    /// </summary>
    public void Dispose()
    {
        if (_isOver) return;

        _isOver = true;
        _wake.Set();
        _thread.Join(EndTime);
    }

    private void Run()
    {
        Color32[] shown = Array.Empty<Color32>();
        double nextPicture = 0d;
        double nextKeepAlive = 0d;
        while (!_isOver)
        {
            _wake.WaitOne(_isOpen ? WaitTime : 200);
            if (_isOver) break;

            try
            {
                bool mustSearch;
                bool isWanted;
                bool isNew;
                double now = _clock.Elapsed.TotalSeconds;
                lock (_lock)
                {
                    mustSearch = _mustSearch;
                    _mustSearch = false;
                    isWanted = _isWanted && now - _pictureTime < SilenceBeforeRelease;
                    isNew = isWanted && _isNew && now >= nextPicture;
                    if (isNew)
                    {
                        if (shown.Length != _picture.Length) shown = new Color32[_picture.Length];
                        Array.Copy(_picture, shown, shown.Length);
                        _isNew = false;
                    }
                }

                if (mustSearch) FindLink();
                KeyboardLink link = _link;
                if (link == null) continue;

                if (!isWanted)
                {
                    if (_isOpen) Close(link);
                    continue;
                }

                if (!_isOpen)
                {
                    _isOpen = true; // First: a link that opens halfway must be closed too
                    if (!link.Open()) throw new InvalidOperationException($"{link.Name} refused the lights");
                    nextKeepAlive = 0d;
                }
                if (isNew && shown.Length == link.Layout.Lamps.Length)
                {
                    link.Show(shown);
                    nextPicture = now + link.Period;
                }
                if (now >= nextKeepAlive)
                {
                    link.KeepAlive();
                    nextKeepAlive = now + KeepAlivePeriod;
                }
            }
            catch (Exception e)
            {
                _isBroken = true;
                _isSearching = false;
                _log?.Invoke($"The lights are left alone from now on: {e.Message}");
                break;
            }
        }
        if (_link != null) Close(_link);
    }

    private void Close(KeyboardLink link)
    {
        try
        {
            link.Close();
        }
        catch (Exception e)
        {
            _log?.Invoke($"{link.Name} did not take the lights back at once, it does it by itself: {e.Message}");
        }
        _isOpen = false;
    }

    private void FindLink()
    {
        if (_isOpen && _link != null) Close(_link);
        _link = null;
        try
        {
            ISet<(int maker, int model)> devices = _findDevices();
            foreach (KeyboardLink link in _links)
            {
                if (_isOver) return;

                try
                {
                    if (!link.Find(devices)) continue;

                    _link = link;
                    _log?.Invoke($"Found {link.Name}, {link.Layout.Lamps.Length} lights.");
                    return;
                }
                catch (Exception e)
                {
                    // The software of this maker is not there, or not the one we know
                    _log?.Invoke($"{link.Name}: {e.GetType().Name}, {e.Message}");
                }
            }
        }
        finally
        {
            _isSearching = false;
        }
    }
}
