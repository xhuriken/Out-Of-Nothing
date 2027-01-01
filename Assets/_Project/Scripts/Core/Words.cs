using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The language of the game. Every text is written in English in the project, and the English text is the key of its translation in Resources/French.json.
/// The name of the game and the large titles of the events are never translated.
/// To change a French text, change it in the file. To change an English one, change it in the file too, or it loses its translation.
/// </summary>
public static class Words
{
    private const string FileName = "French";

    [Serializable]
    private class Word
    {
        public string en;
        public string fr;
    }

    [Serializable]
    private class Dictionary
    {
        public List<Word> words = new List<Word>();
    }

    // Filled once, on the main thread: then any thread can read them
    private static Dictionary<string, string> _french;

    /// <summary>
    /// The player chose another language. What is already on the screen must be written again.
    /// </summary>
    public static event Action Changed;

    /// <summary>
    /// Gives a text in the language of the player. A text without translation stays as it is.
    /// </summary>
    public static string In(string english)
    {
        if (_french == null) Load();
        return GameSettings.Get(SettingId.Language) == GameSettings.French && !string.IsNullOrEmpty(english) && _french.TryGetValue(english, out string french) ? french : english;
    }

    /// <summary>
    /// Tells if a text has a translation.
    /// </summary>
    public static bool Knows(string english)
    {
        if (_french == null) Load();
        return !string.IsNullOrEmpty(english) && _french.ContainsKey(english);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        var french = new Dictionary<string, string>();
        TextAsset file = Resources.Load<TextAsset>(FileName);
        if (file == null) Debug.LogError($"[Words] Resources/{FileName}.json is missing: the game stays in English.");
        else
        {
            foreach (Word word in JsonUtility.FromJson<Dictionary>(file.text).words) french[word.en] = word.fr;
        }

        _french = french;
        GameSettings.Changed -= OnSettingChanged;
        GameSettings.Changed += OnSettingChanged;
    }

    private static void OnSettingChanged(SettingId id, float value)
    {
        if (id == SettingId.Language) Changed?.Invoke();
    }
}
