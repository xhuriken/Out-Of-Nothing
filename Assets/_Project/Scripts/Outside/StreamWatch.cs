using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

/// <summary>
/// Knows if OBS Studio is streaming now. OBS writes in its journal when a stream starts and stops: only these two lines are looked for.
/// Everything is read on another thread, and nothing leaves the computer. Other programs than OBS Studio are not seen.
/// </summary>
public class StreamWatch
{
    private const string StartMark = "==== Streaming Start ====";
    private const string StopMark = "==== Streaming Stop ====";
    private static readonly string[] _programs = { "obs64", "obs32" };

    private Task<string> _work;

    /// <summary>
    /// The name of the stream that runs now, the same until it stops. Empty without one.
    /// </summary>
    public string Current { get; private set; } = string.Empty;

    /// <summary>
    /// Asks again. The answer comes a bit later.
    /// </summary>
    public void Look()
    {
        if (_work != null)
        {
            if (!_work.IsCompleted) return;

            // Without an answer, there is no stream
            Current = _work.Status == TaskStatus.RanToCompletion ? _work.Result : string.Empty;
            _ = _work.Exception;
            _work = null;
        }

        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "obs-studio", "logs");
        _work = Task.Run(() => IsProgramOpen() ? FindStream(folder) : string.Empty);
    }

    /// <summary>
    /// Finds the stream that runs in the last journal of a folder.
    /// </summary>
    public static string FindStream(string folder)
    {
        if (!Directory.Exists(folder)) return string.Empty;

        // Their names are dates
        string last = null;
        foreach (string file in Directory.GetFiles(folder, "*.txt"))
        {
            if (last == null || string.CompareOrdinal(Path.GetFileName(file), Path.GetFileName(last)) > 0) last = file;
        }
        if (last == null) return string.Empty;

        // OBS is still writing in it
        using FileStream stream = new FileStream(last, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using StreamReader reader = new StreamReader(stream);
        int start = -1;
        string line;
        for (int number = 0; (line = reader.ReadLine()) != null; number++)
        {
            if (line.Contains(StartMark)) start = number;
            else if (line.Contains(StopMark)) start = -1;
        }
        return start < 0 ? string.Empty : $"{Path.GetFileNameWithoutExtension(last)} {start}";
    }

    /// <summary>
    /// After a crash, the journal says that the stream still runs.
    /// </summary>
    private static bool IsProgramOpen()
    {
        bool isOpen = false;
        foreach (string program in _programs)
        {
            foreach (Process process in Process.GetProcessesByName(program))
            {
                isOpen = true;
                process.Dispose();
            }
        }
        return isOpen;
    }
}
