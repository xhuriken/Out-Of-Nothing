using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// All the sliders of the mist of the menus: how it looks, and how it moves. They act at once, also in play, and what is changed there stays.
/// The lengths are in units of the menu: the screen is 1080 high.
/// </summary>
[CreateAssetMenu(menuName = "Data/Powder Look")]
public class PowderLook : ScriptableObject
{
    [FoldoutGroup("Mist, edges"), Tooltip("Length of the fraying: how thick the edge of the mist is."), Range(30f, 300f)]
    public float edgeThickness = 130f;
    [FoldoutGroup("Mist, edges"), Tooltip("How far the edges wave."), Range(0f, 200f)]
    public float edgeWaves = 60f;
    [FoldoutGroup("Mist, edges"), Tooltip("Size of these waves."), Range(0.3f, 3f)]
    public float edgeWaveSize = 1f;
    [FoldoutGroup("Mist, edges"), Range(0f, 6f)]
    public float edgeWaveSpeed = 1.6f;
    [FoldoutGroup("Mist, edges"), Tooltip("How much more the edges wave and fray while the mist moves."), Range(0f, 3f)]
    public float agitation = 0.9f;

    [FoldoutGroup("Mist, grains"), Tooltip("They always go out of the mist. In units per second."), Range(0f, 150f)]
    public float grainSpeed = 34f;
    [FoldoutGroup("Mist, grains"), Range(0.3f, 2f)]
    public float grainSize = 1f;
    [FoldoutGroup("Mist, grains"), Tooltip("How many there are."), Range(0f, 1.25f)]
    public float grainDensity = 1f;
    [FoldoutGroup("Mist, grains"), Tooltip("The dark veil between the grains, near the edge."), Range(0f, 1f)]
    public float veil = 0.8f;
    [FoldoutGroup("Mist, grains"), Range(0.5f, 1f)]
    public float opacity = 1f;

    [FoldoutGroup("Smoke"), Tooltip("How much light it has. 0 for black dust only."), Range(0f, 0.2f)]
    public float smokePresence = 0.03f;
    [FoldoutGroup("Smoke"), Tooltip("Part of the mist that has clouds."), Range(0f, 1f)]
    public float smokeDensity = 0.5f;
    [FoldoutGroup("Smoke"), Tooltip("0 for the same smoke everywhere, 1 for a few pools that come and go."), Range(0f, 1f)]
    public float smokeRandomness = 0.82f;
    [FoldoutGroup("Smoke"), Tooltip("Size of these pools."), Range(0.3f, 3f)]
    public float smokePoolSize = 1f;
    [FoldoutGroup("Smoke"), Range(0f, 6f)]
    public float smokePoolSpeed = 1f;
    [FoldoutGroup("Smoke"), Tooltip("Size of the clouds."), Range(0.3f, 3f)]
    public float smokeSize = 1f;
    [FoldoutGroup("Smoke"), Range(0f, 6f)]
    public float smokeSpeed = 1f;
    [FoldoutGroup("Smoke"), Tooltip("0 for blurred clouds, 1 for sharp ones."), Range(0f, 1f)]
    public float smokeContrast = 0.5f;
    [FoldoutGroup("Smoke"), Tooltip("From the edge of the mist to the first smoke, then to the smoke that has all its light."), MinMaxSlider(0f, 500f, true)]
    public Vector2 smokeDepth = new Vector2(45f, 260f);

    [FoldoutGroup("Smoke"), Tooltip("How well the mist pushes its smoke when it moves."), Range(0f, 3f)]
    public float smokePush = 1f;
    [FoldoutGroup("Smoke"), Tooltip("How long the smoke takes to come back, in seconds."), Range(0.1f, 4f)]
    public float smokePushFade = 0.9f;

    [FoldoutGroup("Smoke, lights"), Tooltip("Smoke that shows around the titles and the items."), Range(0f, 3f)]
    public float lights = 1f;
    [FoldoutGroup("Smoke, lights"), Tooltip("How well the smoke leaves the chosen item."), Range(0f, 4f)]
    public float clearing = 2.2f;
    [FoldoutGroup("Smoke, lights"), Tooltip("Room that it leaves, from the size of the item."), Range(0.5f, 2.5f)]
    public float clearingSize = 1.15f;
    [FoldoutGroup("Smoke, lights"), Tooltip("How well the mouse pushes the smoke."), Range(0f, 2f)]
    public float mousePush = 1f;
    [FoldoutGroup("Smoke, lights"), Tooltip("Tiny lights in the smoke."), Range(0f, 1f)]
    public float motes = 0.55f;
    [FoldoutGroup("Smoke, lights"), Range(0f, 0.6f)]
    public float moteLight = 0.12f;
    [FoldoutGroup("Smoke, lights"), Tooltip("How much the smoke moves with a notch of the page."), Range(0f, 800f)]
    public float parallax = 260f;

    [FoldoutGroup("Motion"), Tooltip("The points of the mist do not all start together: the edge gets irregular on its way."), Range(0f, 2f)]
    public float disorder = 0.6f;
    [FoldoutGroup("Motion"), Range(0.1f, 2f)]
    public float openDuration = 0.6f;
    [FoldoutGroup("Motion"), Tooltip("The menu, the settings and the strip of the journal. The settings do it the other way round.")]
    public PowderMotion panelOpening = new PowderMotion(3f, 0f);
    [FoldoutGroup("Motion"), Range(0.1f, 2f)]
    public float closeDuration = 0.4f;
    [FoldoutGroup("Motion")]
    public PowderMotion panelClosing = new PowderMotion();
    [FoldoutGroup("Motion"), Tooltip("From the menu to the journal, and back."), Range(0.1f, 2f)]
    public float swapDuration = 0.45f;
    [FoldoutGroup("Motion"), Tooltip("The mist goes back and returns. What is written changes at the time of its first shape.")]
    public PowderMotion panelSwapping = new PowderMotion
    {
        passes =
        {
            new PowderMotion.Pass
            {
                time = 0.45f,
                ways = new[]
                {
                    Vector2.zero, new Vector2(-0.12f, 0f), new Vector2(-0.24f, 0f), new Vector2(-0.34f, 0f), new Vector2(-0.44f, 0f), new Vector2(-0.46f, 0f),
                    new Vector2(-0.36f, 0f), new Vector2(-0.24f, 0f), new Vector2(-0.12f, 0f), Vector2.zero, Vector2.zero, Vector2.zero
                }
            }
        }
    };
    [FoldoutGroup("Motion"), Tooltip("When the menu closes on the game, all the mist dissolves."), Range(0.1f, 2f)]
    public float dissolveDuration = 0.55f;
    [FoldoutGroup("Motion")]
    public AnimationCurve dissolveSpeed = PowderMotion.GetCurve(0f, Mathf.PI / 2f);
    [FoldoutGroup("Motion"), Tooltip("Size of the holes that open in it."), Range(0.3f, 3f)]
    public float dissolveSize = 1f;

    [FoldoutGroup("Motion, texts and icons"), Tooltip("Size of the grains that eat them."), Range(8f, 120f)]
    public float eatenGrains = 34f;
    [FoldoutGroup("Motion, texts and icons"), Tooltip("When a menu closes."), Range(0.05f, 1f)]
    public float hideDuration = 0.16f;
    [FoldoutGroup("Motion, texts and icons"), Tooltip("When a menu opens."), Range(0.05f, 1f)]
    public float showDuration = 0.3f;
    [FoldoutGroup("Motion, texts and icons"), Tooltip("The mist has to be there before they show."), Range(0f, 1f)]
    public float showDelay = 0.16f;
    [FoldoutGroup("Motion, texts and icons"), Tooltip("The title and the text of the page, when it closes or for another item."), Range(0.03f, 1f)]
    public float pageHides = 0.12f;
    [FoldoutGroup("Motion, texts and icons"), Tooltip("They never wait for the window."), Range(0.03f, 1f)]
    public float pageShows = 0.2f;
    [FoldoutGroup("Motion, texts and icons"), Tooltip("How long the smoke takes to have the color of the item."), Range(0.03f, 1f)]
    public float tintDuration = 0.25f;

    [FoldoutGroup("Journal, whole screen"), Tooltip("On: the mist comes from the sides of the screen to the window. Off: from the strip of the items.")]
    public bool comesFromSides = true;
    [FoldoutGroup("Journal, whole screen"), Tooltip("On: the mist leaves to the middle of the window. Off: back to the strip of the items.")]
    public bool leavesByCenter = true;
    [FoldoutGroup("Journal, whole screen"), Range(0.1f, 2f)]
    public float wideDuration = 0.5f;
    [FoldoutGroup("Journal, whole screen"), Tooltip("When it comes from the sides."), ShowIf("comesFromSides")]
    public PowderMotion pageFromSides = new PowderMotion();
    [FoldoutGroup("Journal, whole screen"), Tooltip("When it comes from the strip."), HideIf("comesFromSides")]
    public PowderMotion pageFromStrip = new PowderMotion();
    [FoldoutGroup("Journal, whole screen"), Range(0.1f, 2f)]
    public float foldDuration = 0.55f;
    [FoldoutGroup("Journal, whole screen"), Tooltip("When it leaves by the middle."), ShowIf("leavesByCenter")]
    public PowderMotion pageToCenter = new PowderMotion();
    [FoldoutGroup("Journal, whole screen"), Tooltip("When it goes back to the strip."), HideIf("leavesByCenter")]
    public PowderMotion pageToStrip = new PowderMotion();

    [FoldoutGroup("Journal, window"), Tooltip("The walls of the zone around what the window shows.")]
    public bool walls;
    [FoldoutGroup("Journal, window"), Tooltip("Room between the scene and the mist."), Range(0f, 160f)]
    public float windowRoom = 95f;
    [FoldoutGroup("Journal, window"), Tooltip("0 for straight corners."), Range(0f, 300f)]
    public float windowRoundness = 130f;
    [FoldoutGroup("Journal, window"), Range(0.1f, 2f)]
    public float windowOpens = 0.45f;
    [FoldoutGroup("Journal, window")]
    public PowderMotion windowOpening = new PowderMotion(Mathf.PI / 2f, 0f);
    [FoldoutGroup("Journal, window"), Tooltip("Before another item, and before the page folds."), Range(0.05f, 1f)]
    public float windowCloses = 0.22f;
    [FoldoutGroup("Journal, window")]
    public PowderMotion windowClosing = new PowderMotion(0f, Mathf.PI / 2f);
    [FoldoutGroup("Journal, window"), Tooltip("A notch: the mist crosses the window with the page. This is until it is full."), Range(0.05f, 1f)]
    public float notchCloses = 0.2f;
    [FoldoutGroup("Journal, window"), Tooltip("For a notch down. A notch up does it upside down.")]
    public PowderMotion notchClosing = new PowderMotion(0f, Mathf.PI / 2f);
    [FoldoutGroup("Journal, window"), Range(0.05f, 1f)]
    public float notchOpens = 0.36f;
    [FoldoutGroup("Journal, window"), Tooltip("For a notch down. A notch up does it upside down.")]
    public PowderMotion notchOpening = new PowderMotion(Mathf.PI / 2f, 0f);

    private float Waves => edgeWaves * (1f + agitation);

    /// <summary>
    /// This far inside its contours, the mist hides everything, whatever its edges do.
    /// </summary>
    public float Inside => Waves * 1.3f + edgeThickness * 0.4f;

    /// <summary>
    /// This far out of its contours, there is no grain left.
    /// </summary>
    public float Outside => Waves + edgeThickness * 2.4f;

    /// <summary>
    /// When what is written changes in a swap, in seconds.
    /// </summary>
    public float SwapTime => swapDuration * (panelSwapping.passes.Count > 0 ? panelSwapping.passes[0].time : 0.5f);

    /// <summary>
    /// How long a motion lasts, in seconds.
    /// </summary>
    public float GetDuration(PowderMotion motion)
    {
        if (motion == panelOpening) return openDuration;
        if (motion == panelClosing) return closeDuration;
        if (motion == panelSwapping) return swapDuration;
        if (motion == pageFromSides || motion == pageFromStrip) return wideDuration;
        if (motion == pageToCenter || motion == pageToStrip) return foldDuration;
        if (motion == windowOpening) return windowOpens;
        if (motion == windowClosing) return windowCloses;
        return motion == notchClosing ? notchCloses : notchOpens;
    }

#if UNITY_EDITOR
    [Button("Everything back to default"), PropertyOrder(-1)]
    private void GoBackToDefault()
    {
        if (!UnityEditor.EditorUtility.DisplayDialog("Mist and smoke", "All the sliders, the curves and the shapes go back to their first values. Ctrl+Z brings yours back.", "Back to default", "Cancel")) return;

        PowderLook first = CreateInstance<PowderLook>();
        UnityEditor.Undo.RecordObject(this, "Mist back to default");
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(first), this);
        UnityEditor.EditorUtility.SetDirty(this);
        DestroyImmediate(first);
    }
#endif
}
