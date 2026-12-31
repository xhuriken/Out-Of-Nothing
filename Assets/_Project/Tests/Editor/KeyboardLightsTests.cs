using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The lights of the keyboard: Nothing never talks about them without a keyboard that works, and always gives them back.
/// </summary>
public class KeyboardLightsTests : BallPlayModeTests
{
    [Test]
    public void OneBall_LightsOneKey_AndEverythingWakesUp()
    {
        KeyboardCanvas canvas = new KeyboardCanvas(KeyboardLayout.CreateGrid(KeyboardLayout.Columns, 0), 1);
        Color32[] colors = new Color32[KeyboardLayout.Columns * KeyboardLayout.Rows];
        canvas.Sleep();
        canvas.Begin(KeyboardAct.Meal);
        for (int i = 0; i < 200; i++) canvas.Step(1f / 60f);
        canvas.Draw(colors);
        Assert.IsTrue(colors.All(color => color.r == 0 && color.g == 0 && color.b == 0));

        canvas.Eat(Color.red);
        canvas.Step(0.01f);
        canvas.Draw(colors);
        Assert.AreEqual(1, colors.Count(color => color.r > 200));

        canvas.Wake();
        for (int i = 0; i < 150; i++) canvas.Step(1f / 60f);
        Assert.IsTrue(canvas.IsAwake);
    }

    [Test]
    public void Devices_AreRead()
    {
        Assert.IsTrue(InputDevices.TryRead(@"\\?\HID#VID_1532&PID_0241&MI_01#8", out (int maker, int model) numbers));
        Assert.AreEqual((0x1532, 0x0241), numbers);
        Assert.IsFalse(InputDevices.TryRead(@"\\?\ACPI#MSFT0001#4", out numbers));
    }

    /// <summary>
    /// The search was never done here: it is the same as a computer without a good keyboard.
    /// </summary>
    [UnityTest]
    public IEnumerator WithoutAKeyboard_NothingSaysNothing()
    {
        CreateCanvasWithVoice();
        BlackHole hole = Create("Machines/BlackHole", new Vector2(50f, 50f)).GetComponent<BlackHole>();
        hole.FinishAppearing();
        yield return Play(7f);
        VoiceMemory memory = NothingVoice.Instance.Memory;
        KeyboardLights lights = KeyboardLights.Get();
        Assert.IsFalse(lights.IsFound);
        lights.Play(KeyboardAct.Meal);
        Assert.IsFalse(lights.IsTaken);

        // Even in the middle of the story
        memory.playTime = 1000d;
        memory.story = KeyboardStory.Id;
        memory.stories.Add(new StoryMemory { id = KeyboardStory.Id, step = 1, time = 100d });
        yield return Play(3f);
        Assert.AreEqual(1, memory.FindStory(KeyboardStory.Id).step);
        Object.Destroy(lights.gameObject);
    }
}
