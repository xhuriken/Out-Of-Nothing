using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// R turns a machine without taking it, and the keyboard moves the view.
/// </summary>
public class ComfortKeysTests : InputPlayModeBench
{
    [UnityTest]
    public IEnumerator TurnKey_TurnsTheMachineUnderTheMouse_InItsPlace()
    {
        MachineEntity machine = SpawnBumper(Vector2.zero);
        yield return Wait(0.2f);
        yield return Press(Key.R, Vector2.zero);
        Assert.AreEqual(-15f, Mathf.DeltaAngle(0f, machine.transform.eulerAngles.z), 0.1f);
        Assert.AreEqual(Vector2.zero, (Vector2)machine.transform.position);
        Assert.IsTrue(machine.IsRunning);

        yield return Press(Key.R, new Vector2(8f, 0f));
        Assert.AreEqual(-15f, Mathf.DeltaAngle(0f, machine.transform.eulerAngles.z), 0.1f, "the mouse is elsewhere");
    }

    [UnityTest]
    public IEnumerator TurnKey_JumpsOverTheAnglesWithoutRoom()
    {
        MachineEntity machine = SpawnBumper(Vector2.zero);
        Rect shape = ObjectShape.Find(machine.transform, out _);
        SpawnBumper(new Vector2(0f, shape.height + 0.02f));
        yield return Wait(0.2f);
        yield return Press(Key.R, Vector2.zero);
        Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(0f, machine.transform.eulerAngles.z)), 0.1f);
    }

    [UnityTest]
    public IEnumerator Shift_MakesTheZoomFaster_AndControlDoesNot()
    {
        yield return CreateView(10f);
        yield return Zoom(Key.None);
        float normal = Camera.main.orthographicSize;
        yield return CreateView(10f);
        yield return Zoom(Key.LeftCtrl);
        Assert.AreEqual(normal, Camera.main.orthographicSize, 0.01f);
        yield return CreateView(10f);
        yield return Zoom(Key.LeftShift);
        Assert.That(Camera.main.orthographicSize, Is.GreaterThan(normal * 1.3f));
    }

    [UnityTest]
    public IEnumerator Keys_SlideTheView_ThenBringItBack()
    {
        yield return CreateView(9.8f);
        yield return HoldKey(Key.D);
        yield return Wait(0.5f);
        yield return HoldKey();
        yield return Wait(0.3f);
        Assert.That(Camera.main.transform.position.x, Is.GreaterThan(3f));

        yield return Press(Key.Q, Vector2.zero);
        yield return Wait(0.6f);
        Assert.AreEqual(0f, Camera.main.transform.position.x, 0.01f);
    }

    [UnityTest]
    public IEnumerator WholeZoneKey_ShowsEverything_ThenDivesOnTheMouse()
    {
        yield return CreateView(9.8f);
        yield return Press(Key.E, Vector2.zero);
        yield return Wait(0.6f);
        Assert.AreEqual(CameraController.Instance.ZoneViewSize, Camera.main.orthographicSize, 0.1f);

        yield return Press(Key.E, new Vector2(60f, -40f));
        yield return Wait(0.6f);
        Assert.AreEqual(9.8f, Camera.main.orthographicSize, 0.01f);
        Assert.That(Vector2.Distance(Camera.main.transform.position, new Vector2(60f, -40f)), Is.LessThan(1f));
    }

    private static MachineEntity SpawnBumper(Vector2 place) => Spawn<MachineEntity>("Prefabs/Machines/Bumper.prefab", place);

    private static IEnumerator CreateView(float size)
    {
        if (GameZone.Instance == null) Spawn<GameZone>("Prefabs/Main/ZONE.prefab").SetSize(400f, 400f, 0.1f);
        if (CameraController.Instance == null) Camera.main.gameObject.AddComponent<CameraController>();
        Camera.main.transform.position = new Vector3(0f, 0f, -10f);
        CameraController.Instance.AnimateOrthoSize(size, 0.05f);
        yield return Wait(0.2f);
    }

    private IEnumerator Press(Key key, Vector2 mouse)
    {
        yield return SetMouse(mouse);
        yield return HoldKey(key);
        yield return HoldKey();
        yield return Wait(0.2f);
    }

    private IEnumerator Zoom(Key key)
    {
        yield return HoldKey(key);
        InputSystem.QueueStateEvent(Mouse, new MouseState { position = Camera.main.WorldToScreenPoint(Vector3.zero), scroll = new Vector2(0f, -1f) });
        yield return Wait(0.5f);
        yield return HoldKey();
    }
}
