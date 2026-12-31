using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.InputSystem;

/// <summary>
/// Once the player gave it a gift, Nothing makes one too: a drawing of the factory, in the folder of the save.
/// The next click on it opens the picture, once.
/// </summary>
public class DrawingGift
{
    private const double Delay = 420d; // Seconds of play after the story of the gift
    private const float Patience = 3600f;
    private const int MaxThings = 140;
    private const string FileName = "for you";

    private readonly NothingVoice _voice;
    private Task<string> _work;
    private bool _isTest;
    private string _testFile;

    public DrawingGift(NothingVoice voice)
    {
        _voice = voice;
    }

    /// <summary>
    /// Draws when the time has come, then says it. Call it a few times per second.
    /// </summary>
    public void Look(BlackHole hole)
    {
        if (_work != null)
        {
            TakeResult();
            return;
        }

        VoiceMemory memory = _voice.Memory;
        if (memory.drawing.Length > 0)
        {
            if (!memory.said.Contains("drawing")) _voice.Suggest("drawing", Patience);
            return;
        }
        if (_voice.IsFree && memory.FindStory("gift") is { isOver: true } told && memory.playTime - told.time >= Delay) Draw(hole);
    }

    /// <summary>
    /// Draws now. The memory does not change.
    /// </summary>
    public void Test(BlackHole hole)
    {
        if (_work != null) return;

        _isTest = true;
        Draw(hole);
    }

    /// <summary>
    /// The player touched it after it told about its drawing: it shows it.
    /// </summary>
    public void Open()
    {
        VoiceMemory memory = _voice.Memory;
        string file = _testFile;
        if (file == null)
        {
            if (memory.drawing.Length == 0 || memory.isDrawingSeen || !memory.said.Contains("drawing")) return;

            memory.isDrawingSeen = true;
            file = memory.drawing;
        }
        _testFile = null;
        string path = Path.Combine(Application.persistentDataPath, Path.GetFileName(file));
        if (File.Exists(path)) Application.OpenURL(new Uri(path).AbsoluteUri);
    }

    private void TakeResult()
    {
        if (!_work.IsCompleted) return;

        string file = _work.Status == TaskStatus.RanToCompletion ? _work.Result : null;
        if (file == null) Debug.LogWarning($"[DrawingGift] No drawing: {_work.Exception?.GetBaseException().Message}");
        _work = null;
        if (_isTest)
        {
            _isTest = false;
            _testFile = file;
            if (file != null) _voice.SayNow("drawing", true);
            return;
        }

        // Without a file, it keeps quiet about it for this game
        if (file == null) _voice.Skip("drawing");
        _voice.Memory.drawing = file ?? "-";
    }

    /// <summary>
    /// Looks at the factory here, and draws it on another thread: the game does not wait.
    /// </summary>
    private void Draw(BlackHole hole)
    {
        List<DrawnThing> things = new List<DrawnThing>();
        foreach (MachineEntity machine in UnityEngine.Object.FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            float size = machine.PhysicsCollider != null ? machine.PhysicsCollider.bounds.extents.magnitude * 0.7f : 0.7f;
            things.Add(new DrawnThing(GetKind(machine), machine.transform.position, size, new Color32(225, 222, 235, 255)));
        }
        foreach (BallEntity ball in BallSystem.Balls)
        {
            if (ball.Data != null) things.Add(new DrawnThing(DrawnKind.Ball, ball.transform.position, ball.Data.radius, ball.Data.color));
        }

        Vector2 center = hole.transform.position;
        things.Sort((a, b) => (a.Place - center).sqrMagnitude.CompareTo((b.Place - center).sqrMagnitude));
        if (things.Count > MaxThings) things.RemoveRange(MaxThings, things.Count - MaxThings);

        Vector2 hand = GameInputManager.Instance != null && Mouse.current != null ? (Vector2)GameInputManager.Instance.GetCursorWorldPosition() : center + Vector2.right;
        float radius = hole.GRadius;
        int seed = Environment.TickCount;
        string folder = Application.persistentDataPath;
        _work = Task.Run(() =>
        {
            Color32[] picture = new ChildDrawing(seed).Draw(things, center, radius, hand);
            byte[] file = ImageConversion.EncodeArrayToPNG(picture, GraphicsFormat.R8G8B8A8_SRGB, ChildDrawing.Width, ChildDrawing.Height);
            string name = FindFreeName(folder);
            File.WriteAllBytes(Path.Combine(folder, name), file);
            return name;
        });
    }

    private static DrawnKind GetKind(MachineEntity machine)
    {
        string name = machine.GetType().Name;
        if (name.StartsWith("Sun")) return DrawnKind.Sun;
        if (name.StartsWith("Beacon") || name.StartsWith("Laser") || name.StartsWith("Mirror")) return DrawnKind.Triangle;
        return DrawnKind.Box;
    }

    /// <summary>
    /// A drawing from another game stays there.
    /// </summary>
    private static string FindFreeName(string folder)
    {
        string name = $"{FileName}.png";
        for (int i = 2; File.Exists(Path.Combine(folder, name)); i++) name = $"{FileName} {i}.png";
        return name;
    }
}
