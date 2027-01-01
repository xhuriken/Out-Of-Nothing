using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// Base of the play mode tests of the input and crafting systems.
/// Builds a small scene from the real prefabs and plays it with a virtual mouse and keyboard.
/// </summary>
public abstract class InputPlayModeBench
{
    private InputSettings _projectInputSettings;

    protected GameInputManager Input { get; private set; }
    protected Mouse Mouse { get; private set; }
    protected Keyboard Keyboard { get; private set; }

    [UnitySetUp]
    public IEnumerator EnterPlay()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();

        // Frames are very short without a screen: give them a normal length so that tweens and physics move
        Time.captureDeltaTime = 1f / 60f;

        // The Game view may not have the focus: send it the input anyway
        _projectInputSettings = InputSystem.settings;
        InputSettings settings = Object.Instantiate(_projectInputSettings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = settings;
        Mouse = InputSystem.AddDevice<Mouse>();
        Keyboard = InputSystem.AddDevice<Keyboard>();

        // Most tests were written for these controls. See NewControlsTests for the others
        GameSettings.Try(SettingId.Controls, GameSettings.ClassicControls);
        GameSettings.Try(SettingId.Language, GameSettings.English);

        Camera camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 10f;
        camera.transform.position = new Vector3(0f, 0f, -10f);

        Spawn<BallPoolManager>("Prefabs/Managers/BallPoolManager.prefab");
        Input = Spawn<GameInputManager>("Prefabs/Managers/GameInputManager.prefab");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator ExitPlay()
    {
        Time.captureDeltaTime = 0f;
        InputSystem.settings = _projectInputSettings;
        if (Mouse.added) InputSystem.RemoveDevice(Mouse);
        if (Keyboard.added) InputSystem.RemoveDevice(Keyboard);
        yield return new ExitPlayMode();
    }

    protected static T Load<T>(string path) where T : Object
    {
        return AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/" + path);
    }

    protected static T Spawn<T>(string prefabPath, Vector2 position = default) where T : Component
    {
        return Object.Instantiate(Load<GameObject>(prefabPath), position, Quaternion.identity).GetComponent<T>();
    }

    /// <summary>
    /// Puts the virtual mouse on a world position, with or without a button, and plays the frame that reads it.
    /// </summary>
    protected IEnumerator SetMouse(Vector2 worldPosition, MouseButton? pressedButton = null)
    {
        MouseState state = new MouseState { position = Camera.main.WorldToScreenPoint(worldPosition) };
        if (pressedButton.HasValue) state = state.WithButton(pressedButton.Value);
        InputSystem.QueueStateEvent(Mouse, state);
        yield return null;
    }

    /// <summary>
    /// Holds one key of the virtual keyboard, or none, and plays the frame that reads it.
    /// </summary>
    protected IEnumerator HoldKey(Key key = Key.None)
    {
        InputSystem.QueueStateEvent(Keyboard, key == Key.None ? new KeyboardState() : new KeyboardState(key));
        yield return null;
    }

    /// <summary>
    /// Creates a draggable object that counts its calls.
    /// </summary>
    protected static DragSpy CreateSpy(Vector2 position)
    {
        GameObject spy = new GameObject("DragSpy", typeof(CircleCollider2D), typeof(Rigidbody2D));
        spy.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        spy.transform.position = position;
        return spy.AddComponent<DragSpy>();
    }

    protected static IEnumerator Wait(float seconds)
    {
        for (float time = 0f; time < seconds; time += Time.captureDeltaTime)
        {
            yield return null;
        }
    }

    /// <summary>
    /// Draggable object that counts its calls.
    /// </summary>
    protected class DragSpy : MonoBehaviour, IDraggable
    {
        public int StartCount { get; private set; }
        public int EndCount { get; private set; }

        public bool OnDragStart()
        {
            StartCount++;
            return true;
        }

        public void OnDragUpdate(Vector2 velocity) { }
        public void OnDragEnd() => EndCount++;
        public void OnDragRotate(float scrollDelta) { }
    }
}
