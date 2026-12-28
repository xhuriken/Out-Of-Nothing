using System.IO;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Checks what happens to the files of a save, in a temporary folder.
/// </summary>
public class SaveFileTests
{
    private const string FirstFormat = "{\"points\":42.0,\"zoneWidth\":18.0,\"zoneHeight\":10.0,\"zoneThickness\":0.1,\"balls\":[{\"id\":3,\"ballDataId\":\"RedBall\",\"position\":{\"x\":1.0,\"y\":2.0},\"velocity\":{\"x\":0.0,\"y\":0.0},\"currentClickCount\":2,\"isProcessing\":true,\"currentEnergy\":0.0}],\"machines\":[{\"prefabName\":\"BlueMachine\",\"position\":{\"x\":1.0,\"y\":2.0},\"rotationZ\":90.0,\"currentEnergy\":5.0,\"capturedBallId\":3,\"entryDirection\":{\"x\":1.0,\"y\":0.0}}]}";

    private string _folder;
    private string _main;
    private string _backup;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "OutOfNothing" + Path.GetRandomFileName());
        Directory.CreateDirectory(_folder);
        _main = Path.Combine(_folder, "savegame.json");
        _backup = _main + ".bak";
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_folder, true);
    }

    [Test]
    public void NoFile_IsANewGame()
    {
        Assert.AreEqual(SaveReadResult.Missing, new SaveFile(_folder).Read(out SaveData data));
        Assert.IsNull(data);
    }

    [Test]
    public void SavedData_ComesBack()
    {
        SaveData saved = World(1234567890123);
        saved.balls.Add(new BallSaveData { ballDataId = "YellowBall", position = new Vector2(1f, -2f), velocity = Vector2.up, currentClickCount = 3, currentEnergy = 0.5f });
        saved.machines.Add(new MachineSaveData { prefabName = "Bumper", position = Vector2.one, rotationZ = 90f, currentEnergy = 4f });
        new SaveFile(_folder).Write(saved);

        Assert.AreEqual(SaveReadResult.Loaded, new SaveFile(_folder).Read(out SaveData data));
        Assert.AreEqual(SaveData.CurrentVersion, data.version);
        Assert.AreEqual(JsonUtility.ToJson(saved), JsonUtility.ToJson(data));
    }

    [TestCase(null, TestName = "MissingMainFile_LoadsTheBackup")]
    [TestCase("", TestName = "EmptyMainFile_LoadsTheBackup")]
    [TestCase("{\"version\":1,\"points\":2.0,\"balls\":[{\"ball", TestName = "CutMainFile_LoadsTheBackup")]
    [TestCase("\0\0\0\0", TestName = "ZeroedMainFile_LoadsTheBackup")]
    [TestCase("{}", TestName = "MainFileWithoutContent_LoadsTheBackup")]
    public void DamagedMainFile_LoadsTheBackup_AndNeverReplacesIt(string mainContent)
    {
        SaveFile writer = new SaveFile(_folder);
        writer.Write(World(1));
        writer.Write(World(2));
        string goodBackup = File.ReadAllText(_backup);
        Damage(_main, mainContent);

        SaveFile file = new SaveFile(_folder);
        Assert.AreEqual(SaveReadResult.Loaded, file.Read(out SaveData data));
        Assert.AreEqual(1, data.points);

        file.Write(World(3));
        Assert.AreEqual(goodBackup, File.ReadAllText(_backup), "The damaged file took the place of the good backup");

        // Once the main file is good again, it becomes the backup as usual
        file.Write(World(4));
        Assert.AreEqual(3, JsonUtility.FromJson<SaveData>(File.ReadAllText(_backup)).points);
        Assert.AreEqual(4, JsonUtility.FromJson<SaveData>(File.ReadAllText(_main)).points);
    }

    [Test]
    public void BothFilesDamaged_FailsAndLeavesThemAlone()
    {
        Damage(_main, "");
        Damage(_backup, "{\"points\":");

        Assert.AreEqual(SaveReadResult.Unreadable, new SaveFile(_folder).Read(out SaveData data));
        Assert.IsNull(data);
        Assert.AreEqual("", File.ReadAllText(_main));
        Assert.AreEqual("{\"points\":", File.ReadAllText(_backup));
    }

    [Test]
    public void FirstFormat_StillLoads()
    {
        File.WriteAllText(_main, FirstFormat);

        Assert.AreEqual(SaveReadResult.Loaded, new SaveFile(_folder).Read(out SaveData data));
        Assert.AreEqual(42, data.points);
        Assert.AreEqual(18f, data.zoneWidth);
        Assert.AreEqual("RedBall", data.balls[0].ballDataId);
        Assert.AreEqual("BlueMachine", data.machines[0].prefabName);
    }

    [Test]
    public void NewerVersion_IsRefused_EvenWithAGoodBackup()
    {
        SaveFile file = new SaveFile(_folder);
        file.Write(World(1));
        file.Write(World(2));
        string newer = JsonUtility.ToJson(new SaveData { version = SaveData.CurrentVersion + 1, zoneWidth = 18f });
        File.WriteAllText(_main, newer);

        Assert.AreEqual(SaveReadResult.NewerVersion, new SaveFile(_folder).Read(out SaveData data));
        Assert.IsNull(data);
        Assert.AreEqual(newer, File.ReadAllText(_main));
    }

    [Test]
    public void InterruptedWrite_KeepsTheSave()
    {
        SaveFile file = new SaveFile(_folder);
        file.Write(World(1));

        // The new save cannot be written: its temporary file is blocked
        Directory.CreateDirectory(_main + ".tmp");
        Assert.Catch(() => file.Write(World(2)));

        Assert.AreEqual(SaveReadResult.Loaded, new SaveFile(_folder).Read(out SaveData data));
        Assert.AreEqual(1, data.points);
    }

    [Test]
    public void DeletedSave_DoesNotComeBack()
    {
        SaveFile file = new SaveFile(_folder);
        file.Write(World(1));
        file.Write(World(2));

        file.Delete();

        Assert.IsEmpty(Directory.GetFiles(_folder));
        Assert.AreEqual(SaveReadResult.Missing, new SaveFile(_folder).Read(out _));
    }

    private static SaveData World(double points)
    {
        return new SaveData { points = points, zoneWidth = 18f, zoneHeight = 10f, zoneThickness = 0.1f };
    }

    private static void Damage(string path, string content)
    {
        File.Delete(path);
        if (content != null)
        {
            File.WriteAllText(path, content);
        }
    }
}
