using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// What was found when reading a save.
/// </summary>
public enum SaveReadResult
{
    /// <summary>There is no save on the disk: this is a new game.</summary>
    Missing,

    /// <summary>A save was read, from the main file or from its backup.</summary>
    Loaded,

    /// <summary>There is a save, but neither the main file nor the backup can be used.</summary>
    Unreadable,

    /// <summary>The save comes from a newer version of the game.</summary>
    NewerVersion
}

/// <summary>
/// The save on the disk: one main file, and the previous good one kept as a backup.
/// </summary>
public class SaveFile
{
    private readonly string _path;
    private readonly string _backupPath;
    private readonly string _tempPath;

    // Only a main file known to be good may take the place of the backup
    private bool _isMainFileGood;

    /// <summary>
    /// Creates the access to the save kept in the given folder.
    /// </summary>
    public SaveFile(string folder)
    {
        _path = Path.Combine(folder, "savegame.json");
        _backupPath = _path + ".bak";
        _tempPath = _path + ".tmp";
    }

    /// <summary>
    /// Reads the save, or its backup when the main file is damaged. Never changes a file.
    /// The data is null unless the result is Loaded.
    /// </summary>
    public SaveReadResult Read(out SaveData data)
    {
        SaveReadResult result = ReadFile(_path, out data);
        _isMainFileGood = result == SaveReadResult.Loaded;

        if (result == SaveReadResult.Loaded || result == SaveReadResult.NewerVersion)
        {
            return result;
        }

        SaveReadResult backupResult = ReadFile(_backupPath, out data);

        // A damaged file with no backup is not a new game
        return backupResult == SaveReadResult.Missing ? result : backupResult;
    }

    /// <summary>
    /// Writes a new save. The old one stays in place until the new one is complete on the disk, then becomes the backup.
    /// </summary>
    public void Write(SaveData data)
    {
        data.version = SaveData.CurrentVersion;
        byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data, true));

        using (FileStream stream = new FileStream(_tempPath, FileMode.Create))
        {
            stream.Write(json, 0, json.Length);
            stream.Flush(true);
        }

        if (File.Exists(_path))
        {
            File.Replace(_tempPath, _path, _isMainFileGood ? _backupPath : null);
        }
        else
        {
            File.Move(_tempPath, _path);
        }

        _isMainFileGood = true;
    }

    /// <summary>
    /// Deletes the save for good, backup included.
    /// </summary>
    public void Delete()
    {
        // The backup goes first: alone on the disk, it would bring the game back
        File.Delete(_backupPath);
        File.Delete(_tempPath);
        File.Delete(_path);
    }

    private static SaveReadResult ReadFile(string path, out SaveData data)
    {
        data = null;
        if (!File.Exists(path))
        {
            return SaveReadResult.Missing;
        }

        SaveData content;
        try
        {
            content = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            Debug.LogWarning($"[SaveFile] {path} cannot be read: {e.Message}");
            return SaveReadResult.Unreadable;
        }

        // Every save has a version or, for the first ones, at least a zone size
        if (content == null || (content.version <= 0 && content.zoneWidth <= 0f))
        {
            Debug.LogWarning($"[SaveFile] {path} does not hold a save.");
            return SaveReadResult.Unreadable;
        }

        if (content.version > SaveData.CurrentVersion)
        {
            return SaveReadResult.NewerVersion;
        }

        data = content;
        return SaveReadResult.Loaded;
    }
}
