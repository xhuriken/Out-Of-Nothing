using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Translates the texts of the menus that no script writes: the names of the settings and of the buttons. MenuController adds it.
/// </summary>
public class MenuWords : MonoBehaviour
{
    private readonly List<(TMP_Text text, string english)> _texts = new List<(TMP_Text, string)>();

    private void Awake()
    {
        SettingChoice[] choices = GetComponentsInChildren<SettingChoice>(true);
        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
        {
            // The others write their texts themselves
            bool isWritten = Array.Exists(choices, choice => choice.Writes(text)) || text.GetComponentInParent<JournalSwitch>(true) != null;
            if (!isWritten && Words.Knows(text.text)) _texts.Add((text, text.text));
        }
        Translate();
        Words.Changed += Translate;
    }

    private void OnDestroy() => Words.Changed -= Translate;

    private void Translate()
    {
        foreach (var (text, english) in _texts)
        {
            if (text != null) text.text = Words.In(english);
        }
    }
}
