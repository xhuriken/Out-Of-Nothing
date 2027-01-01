using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Everything the player reads has a French text, which the font can write.
/// </summary>
public class WordsTests
{
    private const string FontPath = "Assets/_Project/Fonts/Mocha Choco SDF.asset";

    [SetUp]
    public void ChooseFrench() => GameSettings.Try(SettingId.Language, GameSettings.French);

    [TearDown]
    public void ChooseEnglish() => GameSettings.Try(SettingId.Language, GameSettings.English);

    [Test]
    public void EveryTextIsTranslated()
    {
        string missing = string.Join("\n", GetTexts().Where(text => !string.IsNullOrWhiteSpace(text) && !Words.Knows(text)).Distinct());
        Assert.IsEmpty(missing, "Add them in Resources/French.json");
    }

    [Test]
    public void TheFontWritesEveryLetter()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var letters = new HashSet<char>(GetTexts().Where(text => text != null).SelectMany(text => Words.In(text)));
        string missing = new string(letters.Where(letter => letter >= ' ' && !font.HasCharacter(letter, true)).ToArray());
        Assert.IsEmpty(missing);
    }

    [Test]
    public void BlanksStay()
    {
        foreach (string text in GetTexts().Where(text => text != null))
        {
            bool HasNumber(string words) => Regex.IsMatch(words, @"\{(n|h|H|0)\}");
            Assert.AreEqual(HasNumber(text), HasNumber(Words.In(text)), text);
        }
    }

    [Test]
    public void EnglishStaysEnglish()
    {
        Assert.AreEqual("Réglages", Words.In("Settings"));
        GameSettings.Try(SettingId.Language, GameSettings.English);
        Assert.AreEqual("Settings", Words.In("Settings"));
    }

    private static IEnumerable<string> GetTexts()
    {
        NothingLines lines = NothingLines.Load();
        foreach (Remark remark in lines.lines)
        {
            yield return remark.text;
            yield return remark.young;
        }
        foreach (StoryStep step in lines.stories.SelectMany(story => story.steps))
        {
            yield return step.text;
            yield return step.other;
        }
        foreach (WishSO wish in Load<WishSO>())
        {
            foreach (string text in new[] { wish.ask, wish.again, wish.half, wish.last, wish.wrong, wish.done, wish.found }) yield return text;
        }
        foreach (ItemData item in Load<ItemData>())
        {
            yield return item.itemName;
            yield return item.description;
            foreach (DocPage page in item.pages)
            {
                yield return page.title;
                yield return page.text;
            }
        }
        foreach (MonologueEventSO story in Load<MonologueEventSO>())
        {
            SerializedProperty all = new SerializedObject(story).FindProperty("lines");
            for (int i = 0; i < all.arraySize; i++)
            {
                yield return all.GetArrayElementAtIndex(i).FindPropertyRelative("text").stringValue;
                yield return all.GetArrayElementAtIndex(i).FindPropertyRelative("young").stringValue;
            }
        }
    }

    private static IEnumerable<T> Load<T>() where T : Object
    {
        return AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets/_Project" }).Select(id => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(id)));
    }
}
