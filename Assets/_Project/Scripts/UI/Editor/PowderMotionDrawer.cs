using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws a motion of the mist in a small screen, with its points to move at any moment: what is drawn there is the shape that the mist takes then.
/// In play, the button also shows the motion in the game.
/// </summary>
public class PowderMotionDrawer : OdinValueDrawer<PowderMotion>
{
    // The reference screen, and the picture of it
    private static readonly Vector2 Screen = new Vector2(1920f, 1080f);
    private const int PictureWidth = 96;
    private const int PictureHeight = 54;
    private const float MaxWidth = 640f;

    // The first and the last shapes come from the menu. A shape has to be this far from them, and from the others
    private const float Step = 0.02f;
    private const float PointSize = 4f;
    private const float Reach = 12f; // Of the mouse, in pixels

    private static readonly Color Mist = new Color(0.02f, 0.02f, 0.03f);
    private static readonly Color Clear = new Color(0.2f, 0.22f, 0.32f);
    private static readonly Color Line = new Color(0.45f, 0.5f, 1f);
    private static readonly Color Still = new Color(1f, 1f, 1f, 0.35f);

    private float _moment = 0.5f;
    private double _started = -1.0; // Negative when it does not play
    private int _held = -1;
    private Texture2D _picture;
    private readonly Color[] _pixels = new Color[PictureWidth * PictureHeight];

    // What is on the screen with this motion. Null for what is not there
    private struct Scene
    {
        public PowderContour? Strip;
        public PowderContour? Sheet;
        public PowderContour? Hole;
        public PowderBody Moved;
        public PowderContour From;
        public PowderContour Goal;
    }

    protected override void DrawPropertyLayout(GUIContent label)
    {
        PowderLook look = (PowderLook)Property.Tree.WeakTargets[0];
        PowderMotion motion = ValueEntry.SmartValue;
        Property.State.Expanded = SirenixEditorGUI.Foldout(Property.State.Expanded, label);
        if (!Property.State.Expanded) return;

        SirenixEditorGUI.BeginBox();
        float progress = Play(look, motion);
        Scene scene = GetScene(look, motion);
        PowderContour now = motion.Blend(scene.From, scene.Goal, progress, look.disorder);
        Rect screen = GUILayoutUtility.GetAspectRect(Screen.x / Screen.y, GUILayout.MaxWidth(MaxWidth));
        if (Event.current.type == EventType.Repaint) Paint(screen, look, scene, now);
        MovePoints(screen, look, motion, scene, now);
        DrawPasses(look, motion);
        Property.Children["speed"].Draw();
        Property.Children["delays"].Draw();
        if (GUILayout.Button("Only this motion back to default")) GoBackToDefault(look, motion);
        SirenixEditorGUI.EndBox();
    }

    /// <summary>
    /// Draws the button and the slider of the time, and gives the moment to show.
    /// </summary>
    private float Play(PowderLook look, PowderMotion motion)
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button($"Play ({look.GetDuration(motion):0.00} s)", GUILayout.Width(110f)))
        {
            _started = EditorApplication.timeSinceStartup;
            if (Application.isPlaying)
            {
                PowderGraphic mist = Object.FindFirstObjectByType<PowderGraphic>();
                if (mist != null) mist.Replay(motion);
            }
        }

        float progress = _started < 0.0 ? _moment : (float)(EditorApplication.timeSinceStartup - _started) / look.GetDuration(motion);
        if (progress > 1f)
        {
            _started = -1.0;
            progress = _moment;
        }
        if (_started >= 0.0) GUIHelper.RequestRepaint();
        EditorGUI.BeginChangeCheck();
        float moment = EditorGUILayout.Slider(progress, 0f, 1f);
        if (EditorGUI.EndChangeCheck())
        {
            _started = -1.0;
            _moment = progress = moment;
        }
        EditorGUILayout.EndHorizontal();
        return progress;
    }

    /// <summary>
    /// The shapes, that a drag of a point adds. They can move in time, and go.
    /// </summary>
    private void DrawPasses(PowderLook look, PowderMotion motion)
    {
        if (motion.passes.Count == 0) EditorGUILayout.LabelField("Choose a moment, then move a point: this adds a shape there.", EditorStyles.miniLabel);
        for (int i = 0; i < motion.passes.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button($"Shape {i + 1}", GUILayout.Width(110f))) Show(motion.passes[i].time);

            float first = i == 0 ? 0f : motion.passes[i - 1].time;
            float last = i == motion.passes.Count - 1 ? 1f : motion.passes[i + 1].time;
            EditorGUI.BeginChangeCheck();
            float time = Mathf.Clamp(EditorGUILayout.Slider(motion.passes[i].time, 0f, 1f), first + Step, last - Step);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(look, "Move a shape of the mist");
                motion.passes[i].time = time;
                EditorUtility.SetDirty(look);
                Show(time);
            }
            if (GUILayout.Button("Delete", GUILayout.Width(60f)))
            {
                Undo.RecordObject(look, "Delete a shape of the mist");
                motion.passes.RemoveAt(i--);
                EditorUtility.SetDirty(look);
            }
            EditorGUILayout.EndHorizontal();
        }

        void Show(float time)
        {
            _started = -1.0;
            _moment = time;
        }
    }

    private void MovePoints(Rect screen, PowderLook look, PowderMotion motion, Scene scene, PowderContour now)
    {
        Event current = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if (current.type == EventType.MouseDown && current.button == 0 && screen.Contains(current.mousePosition) && _started < 0.0 && _moment >= Step && _moment <= 1f - Step)
        {
            float nearest = Reach;
            for (int i = 0; i < now.Points.Length; i++)
            {
                float distance = Vector2.Distance(ToPicture(screen, now.Points[i]), current.mousePosition);
                if (distance > nearest) continue;

                nearest = distance;
                _held = i;
            }
            if (_held < 0) return;

            GUIUtility.hotControl = id;
            current.Use();
        }
        if (GUIUtility.hotControl != id) return;

        if (current.type == EventType.MouseDrag)
        {
            Undo.RecordObject(look, "Move a point of the mist");
            Vector2 place = new Vector2(current.mousePosition.x - screen.x, screen.yMax - current.mousePosition.y) / screen.size * Screen;
            Vector2 size = PowderMotion.GetSize(scene.From, scene.Goal);
            GetPass(motion).ways[_held] += (place - now.Points[_held]) / size;
            EditorUtility.SetDirty(look);
            current.Use();
        }
        else if (current.rawType == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            _held = -1;
            current.Use();
        }
    }

    /// <summary>
    /// The shape of this moment. A new one changes nothing until a point moves.
    /// </summary>
    private PowderMotion.Pass GetPass(PowderMotion motion)
    {
        int next = 0;
        while (next < motion.passes.Count && motion.passes[next].time < _moment - Step) next++;
        if (next < motion.passes.Count && motion.passes[next].time <= _moment + Step)
        {
            _moment = motion.passes[next].time;
            return motion.passes[next];
        }

        PowderMotion.Pass pass = new PowderMotion.Pass { time = _moment };
        for (int i = 0; i < pass.ways.Length; i++) pass.ways[i] = motion.GetWay(i, _moment);
        motion.passes.Insert(next, pass);
        return pass;
    }

    private void Paint(Rect screen, PowderLook look, Scene scene, PowderContour now)
    {
        if (scene.Moved == PowderBody.Left) scene.Strip = now;
        if (scene.Moved == PowderBody.Sheet) scene.Sheet = now;
        if (scene.Moved == PowderBody.Hole) scene.Hole = now;
        if (_picture == null) _picture = new Texture2D(PictureWidth, PictureHeight, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        for (int i = 0; i < _pixels.Length; i++)
        {
            Vector2 place = new Vector2((i % PictureWidth + 0.5f) / PictureWidth, (i / PictureWidth + 0.5f) / PictureHeight) * Screen;
            float clearness = scene.Sheet?.GetDistance(place) ?? float.MaxValue;
            if (scene.Hole != null) clearness = Mathf.Max(clearness, -scene.Hole.Value.GetDistance(place));
            if (scene.Strip != null) clearness = Mathf.Min(clearness, scene.Strip.Value.GetDistance(place));
            _pixels[i] = Color.Lerp(Mist, Clear, Mathf.InverseLerp(-0.4f, 0.9f, clearness / look.edgeThickness));
        }
        _picture.SetPixels(_pixels);
        _picture.Apply();
        GUI.DrawTexture(screen, _picture);

        // The points can be out of the screen
        GUI.BeginClip(screen);
        Rect inside = new Rect(Vector2.zero, screen.size);
        bool canMove = _started < 0.0 && _moment >= Step && _moment <= 1f - Step;
        Handles.color = canMove ? Line : Still;
        for (int i = 0; i < now.Points.Length; i++)
        {
            Vector2 place = ToPicture(inside, now.Points[i]);
            Handles.DrawAAPolyLine(2f, place, ToPicture(inside, now.Points[(i + 1) % now.Points.Length]));
            if (!canMove) continue;

            Handles.DrawSolidDisc(place, Vector3.forward, i == _held ? PointSize * 1.5f : PointSize);
            GUI.Label(new Rect(place + Vector2.one * PointSize, new Vector2(30f, 16f)), i.ToString(), EditorStyles.whiteMiniLabel);
        }
        GUI.EndClip();
    }

    private static Vector2 ToPicture(Rect screen, Vector2 place) => new Vector2(screen.x + place.x / Screen.x * screen.width, screen.yMax - place.y / Screen.y * screen.height);

    /// <summary>
    /// The places that the menu has on a large screen, to draw the motion without the game.
    /// </summary>
    private static Scene GetScene(PowderLook look, PowderMotion motion)
    {
        Vector2 center = new Vector2(972f, 483f);
        Vector2 half = new Vector2(450f, 430f);
        PowderContour strip = PowderContour.Box(new Vector2(160f, 540f), new Vector2(360f, 540f + look.Inside), 0f);
        PowderContour full = PowderContour.Box(Screen * 0.5f, Screen * 0.5f + Vector2.one * look.Inside, 0f);
        PowderContour window = PowderContour.Box(center, half, look.windowRoundness);
        PowderContour shut = PowderContour.Shut(center, look.Inside);
        PowderContour hidden = strip.Shift(Vector2.left * (520f + look.Outside));

        if (motion == look.panelOpening) return new Scene { Moved = PowderBody.Left, From = hidden, Goal = strip };
        if (motion == look.panelClosing) return new Scene { Moved = PowderBody.Left, From = strip, Goal = hidden };
        if (motion == look.panelSwapping) return new Scene { Moved = PowderBody.Left, From = strip, Goal = strip };
        if (motion == look.pageFromStrip) return new Scene { Strip = strip, Moved = PowderBody.Sheet, From = strip, Goal = full };
        if (motion == look.pageToCenter) return new Scene { Strip = strip, Moved = PowderBody.Sheet, From = full, Goal = PowderContour.Shut(center, look.Outside) };
        if (motion == look.pageToStrip) return new Scene { Strip = strip, Moved = PowderBody.Sheet, From = full, Goal = strip };

        Scene scene = new Scene { Strip = strip, Sheet = full, Moved = PowderBody.Hole, From = window, Goal = window };
        if (motion == look.pageFromSides) (scene.From, scene.Goal) = (full, shut);
        else if (motion == look.windowOpening) scene.From = shut;
        else if (motion == look.windowClosing) scene.Goal = shut;
        else if (motion == look.notchClosing) scene.Goal = window.Flatten(center.y + half.y, look.Inside);
        else scene.From = window.Flatten(center.y - half.y, look.Inside);
        return scene;
    }

    private void GoBackToDefault(PowderLook look, PowderMotion motion)
    {
        PowderLook first = ScriptableObject.CreateInstance<PowderLook>();
        Undo.RecordObject(look, "Motion back to default");
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(typeof(PowderLook).GetField(Property.Name).GetValue(first)), motion);
        EditorUtility.SetDirty(look);
        Object.DestroyImmediate(first);
    }
}
