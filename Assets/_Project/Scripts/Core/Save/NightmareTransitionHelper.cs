using System.Collections;
using UnityEngine;

/// <summary>
/// The end of a world: time stops, the view shows the whole map, the Nightmare Ball stretches and swallows each thing, comes so close that the whole screen is its eye, and shuts it.
/// After a long dark and the name of the nightmare, a red light comes from very far and becomes the First Ball. The ground comes back around it.
/// The scene starts again behind the dark.
/// Its object survives the reload of the scene.
/// </summary>
public class NightmareTransitionHelper : MonoBehaviour
{
    /// <summary>
    /// True until the new world is in the hands of the player.
    /// </summary>
    public static bool IsRunning { get; private set; }

    // Not 0: some movements divide by the time of the frame
    private const float StoppedTime = 0.001f;

    private const float ArcsEnd = 0.35f;
    private const float PictureTime = 0.006f; // In each frame

    // The power of the eye grows with all that it swallows, and shakes everything. Once it is alone, it holds its breath
    private const float PowerCurve = 1.25f;
    private const float FirstShake = 0.35f;
    private const float LastShake = 2.4f;
    private const float ShakeDuration = 0.35f;
    private const float ReleaseShake = 3.5f;
    private const float ReleaseDuration = 0.7f;
    private const int PowerOrder = 17; // Over the threads, under the eye

    // The view of the whole map, then the way back to the eye
    private const float WideDuration = 1.5f;
    private const float WideMargin = 1.04f;
    private const float ReturnDuration = 1.1f;

    // Times once it is alone
    private const float ApproachStart = 1.3f;
    private const float ApproachDuration = 1.15f;
    private const float ApproachPower = 4.2f;
    private const float DilationStart = 1.8f;
    private const float DilationDuration = 0.52f;
    private const float DarkStart = 2.35f;

    // The eye shuts
    private const float ShutDuration = 0.75f;
    private const float LineStart = 0.8f;
    private const float LineDuration = 0.6f;
    private const float PointDuration = 0.5f;
    private const float PointRadius = 0.009f; // Same as the line

    // A long dark, the title, then the dark again
    private const string Title = "NIGHTMARE";
    private const float DarkDuration = 10f;
    private const float TitleHold = 2.6f;
    private const float TitleFade = 6.5f;
    private const float TitleSilence = 1.4f;

    // The light, then the ball
    private const float BirthDark = 1.2f; // Before it, for the first game
    private const float GlowDuration = 7f;
    private const float HaloDuration = 1.6f;
    private const float BallViewSize = 4.5f;

    // The zone comes back. Its reach starts under what the shader can show
    private const float RevealDuration = 6.5f;
    private const float RevealPower = 1.7f;
    private const float RevealMargin = 14f;
    private const float HiddenReach = -6f;
    private const float HudStart = 0.75f;

    private const string EyeLayer = "BlackHole";
    private const int EyeOrder = 30;
    private const string GroundLayer = "Background";
    private const int GroundOrder = 1000;

    private static readonly int PowerId = Shader.PropertyToID("_Power");
    private static readonly int MealId = Shader.PropertyToID("_Meal");
    private static readonly int EyeId = Shader.PropertyToID("_Eye");
    private static readonly int LidsId = Shader.PropertyToID("_Lids");
    private static readonly int LineId = Shader.PropertyToID("_Line");
    private static readonly int PointId = Shader.PropertyToID("_Point");
    private static readonly int GlowId = Shader.PropertyToID("_Glow");
    private static readonly int HaloId = Shader.PropertyToID("_Halo");
    private static readonly int UnitId = Shader.PropertyToID("_Unit");
    private static readonly int ClockId = Shader.PropertyToID("_Clock");

    private ShaderQuad _screen;

    /// <summary>
    /// Plays the whole sequence, reloads the scene in the middle, then destroys this object.
    /// </summary>
    public IEnumerator Run(NightmareBall eye)
    {
        IsRunning = true;
        Time.timeScale = StoppedTime;
        _screen = new ShaderQuad("Dark", eye.ScreenMaterial, transform, EyeLayer, EyeOrder) { IsShown = false };

        yield return SwallowWorld(eye);
        yield return ShutEye();

        // The scene loads in the dark
        float darkStart = Time.realtimeSinceStartup;
        AsyncOperation loading = SaveManager.ReloadScene();
        while (!loading.isDone) yield return WaitInDark();

        Time.timeScale = 1f;
        yield return WaitInDark();
        HoldNewWorld();

        yield return ShowName(darkStart);
        yield return GiveFirstBall();
        yield return RevealZone();
        Destroy(gameObject);
    }

    /// <summary>
    /// The first game of the player begins like the one after a nightmare: a red light comes from very far in the dark, and becomes the First Ball.
    /// </summary>
    /// <param name="dark">Material of the dark. See NightmareBall.ScreenMaterial.</param>
    public static void BeginBirth(Material dark)
    {
        IsRunning = true;
        NightmareTransitionHelper helper = new GameObject("Birth").AddComponent<NightmareTransitionHelper>();
        helper.StartCoroutine(helper.RunBirth(dark));
    }

    private IEnumerator RunBirth(Material dark)
    {
        _screen = new ShaderQuad("Dark", dark, transform, EyeLayer, EyeOrder);
        _screen.Properties.SetFloat(LidsId, -1f);
        _screen.Properties.SetFloat(LineId, -1f);
        _screen.Properties.SetFloat(PointId, 0f);
        HoldNewWorld();
        for (float time = 0f; time < BirthDark; time += DeltaTime) yield return WaitInDark();

        yield return GiveFirstBall();
        yield return RevealZone();
        Destroy(gameObject);
    }

    /// <summary>
    /// Nothing of the new world shows before its First Ball.
    /// </summary>
    private static void HoldNewWorld()
    {
        if (MonologueManager.Instance != null) MonologueManager.Instance.HoldFirstBall();
        if (MenuController.Instance != null) MenuController.Instance.ShowHud(false, 0f);
        if (CameraController.Instance != null) CameraController.Instance.LockOn(Vector2.zero, BallViewSize, 0f, true);
    }

    private void OnDestroy()
    {
        IsRunning = false;
        Time.timeScale = 1f;
        ElasticGround.RevealAll();
    }

    private static float DeltaTime => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    private static IEnumerator SwallowWorld(NightmareBall eye)
    {
        CameraShake.Shake(1.5f, 0.6f);
        NightmareThreads threads = NightmareThreads.Create(eye.ThreadMaterial, eye.transform.position);
        double points = IncrementManager.Instance == null ? 0d : IncrementManager.Instance.Points;
        Camera camera = Camera.main;
        float closeSize = camera == null ? 10f : camera.orthographicSize;
        ShowWholeMap(closeSize);
        bool hasArcs = true;
        bool hasHud = true;
        bool isWide = true;
        bool hasShaken = false;
        float lastFed = 0f;
        ShaderQuad storm = new ShaderQuad("Power", eye.ScreenMaterial, threads.transform, EyeLayer, PowerOrder) { IsShown = false };
        for (float time = 0f; time < threads.Duration + DarkStart; time += DeltaTime)
        {
            // Nothing leaves before its picture is taken
            threads.Prepare(PictureTime);
            if (!threads.IsReady) time = Mathf.Min(time, NightmareThreads.WaitTime);

            if (hasArcs && time > ArcsEnd)
            {
                hasArcs = false;
                foreach (ElectricArcs arcs in FindObjectsByType<ElectricArcs>(FindObjectsSortMode.None)) arcs.gameObject.SetActive(false);
            }

            float viewSize = camera == null ? closeSize : camera.orthographicSize;
            float fed = threads.Show(time, out float hunger);
            if (IncrementManager.Instance != null) IncrementManager.Instance.SetPoints(System.Math.Floor(points * (1d - fed)));

            float power = Mathf.Pow(threads.GetProgress(time), PowerCurve);
            if (fed > lastFed)
            {
                lastFed = fed;
                CameraShake.Shake(fed >= 1f ? ReleaseShake : Mathf.Lerp(FirstShake, LastShake, power), fed >= 1f ? ReleaseDuration : ShakeDuration);
            }
            float held = power * (1f - Mathf.SmoothStep(0f, 1f, (time - threads.Duration) / ReleaseDuration));
            ShowPower(storm, eye, camera, held, hunger, time);

            // Alone, it looks left, right, then at the player
            float alone = time - threads.Duration;
            if (isWide && alone > 0f)
            {
                isWide = false;
                if (CameraController.Instance != null) CameraController.Instance.LockOn(eye.transform.position, closeSize, ReturnDuration, true);
            }
            if (hasHud && alone > 0.2f)
            {
                hasHud = false;
                if (MenuController.Instance != null) MenuController.Instance.ShowHud(false, 0.6f);
            }
            if (!hasShaken && alone > ApproachStart)
            {
                hasShaken = true;
                CameraShake.Shake(1.2f, 1.6f);
            }
            float side = alone > 0.35f && alone < 0.7f ? -1f : alone >= 0.7f && alone < 1.05f ? 1f : 0f;
            float approach = Mathf.Clamp01((alone - ApproachStart) / ApproachDuration);
            float zoom = Mathf.Exp(ApproachPower * approach * approach * approach);
            float dilation = Mathf.Clamp01((alone - DilationStart) / DilationDuration);
            float grey = 1f - Mathf.SmoothStep(0f, 1f, (time - 0.3f) / 0.3f);
            eye.ShowEnd(DeltaTime, new Vector2(side, 0f), Mathf.Lerp(held, power, 0.45f), hunger, zoom, dilation, grey, viewSize);
            yield return null;
        }
        eye.gameObject.SetActive(false);
        Destroy(threads.gameObject);
    }

    /// <summary>
    /// The dark closes on the map, and rays run to the eye.
    /// </summary>
    private static void ShowPower(ShaderQuad storm, NightmareBall eye, Camera camera, float power, float meal, float time)
    {
        storm.IsShown = power > 0.001f && camera != null;
        if (power <= 0.001f || camera == null) return;

        storm.Cover(camera);
        Vector2 place = (eye.transform.position - camera.transform.position) / camera.orthographicSize;
        storm.Properties.SetVector(EyeId, new Vector4(place.x, place.y, eye.ShownSize / camera.orthographicSize, 0f));
        storm.Properties.SetFloat(PowerId, power);
        storm.Properties.SetFloat(MealId, meal);
        storm.Properties.SetFloat(ClockId, time * (1f + power));
        storm.Apply();
    }

    /// <summary>
    /// Moves the view back to the middle of the map, until it shows all of it.
    /// </summary>
    private static void ShowWholeMap(float closeSize)
    {
        CameraController view = CameraController.Instance;
        if (view == null || GameZone.Instance == null) return;

        view.LockOn(GameZone.Instance.transform.position, Mathf.Max(view.ZoneViewSize * WideMargin, closeSize), WideDuration, true);
    }

    private IEnumerator ShutEye()
    {
        float aspect = Camera.main == null ? 1.78f : Camera.main.aspect;
        for (float time = 0f; time < LineStart + LineDuration + PointDuration; time += DeltaTime)
        {
            float lids = 1f - Mathf.SmoothStep(0f, 1f, time / ShutDuration);
            float line = aspect * 1.25f * (1f - Mathf.SmoothStep(0f, 1f, (time - LineStart) / LineDuration));
            float left = 1f - Mathf.SmoothStep(0f, 1f, (time - LineStart - LineDuration) / PointDuration);
            _screen.Properties.SetFloat(LidsId, time < LineStart ? lids : -1f);
            _screen.Properties.SetFloat(LineId, time >= LineStart && line > 0f ? line : -1f);
            _screen.Properties.SetFloat(PointId, line > 0f ? 0f : PointRadius * left);
            ShowDark();
            yield return null;
        }
        _screen.Properties.SetFloat(LidsId, -1f);
        _screen.Properties.SetFloat(LineId, -1f);
        _screen.Properties.SetFloat(PointId, 0f);
        ShowDark();
    }

    /// <summary>
    /// Nothing at all for a long time, then the name of what just happened.
    /// </summary>
    /// <param name="darkStart">Real time at which the eye was shut.</param>
    private IEnumerator ShowName(float darkStart)
    {
        while (Time.realtimeSinceStartup < darkStart + DarkDuration) yield return WaitInDark();

        MegaStructureTitle.Strike(Title, TitleHold, TitleFade);
        for (float time = 0f; time < TitleHold + TitleFade + TitleSilence; time += DeltaTime) yield return WaitInDark();
    }

    private object WaitInDark()
    {
        ShowDark();
        return null;
    }

    /// <summary>
    /// A light comes from very far and gathers in the First Ball. Then the real ball takes its place, and the light around it goes out.
    /// </summary>
    private IEnumerator GiveFirstBall()
    {
        _screen.Properties.SetFloat(HaloId, 1f);
        for (float time = 0f; time < GlowDuration; time += DeltaTime)
        {
            ShowGlow(Mathf.Max(0.001f, time / GlowDuration), time);
            yield return null;
        }

        if (MonologueManager.Instance != null) MonologueManager.Instance.GiveFirstBall();
        _screen.Sort(GroundLayer, GroundOrder);
        for (float time = 0f; time < HaloDuration; time += DeltaTime)
        {
            _screen.Properties.SetFloat(HaloId, 1f - Mathf.SmoothStep(0f, 1f, time / HaloDuration));
            ShowGlow(1f, GlowDuration + time);
            yield return null;
        }
    }

    /// <summary>
    /// The view moves back while the ground comes out of the dark, around the ball first.
    /// </summary>
    private IEnumerator RevealZone()
    {
        CameraController view = CameraController.Instance;
        GameZone zone = GameZone.Instance;
        float end = RevealMargin + (zone == null ? 20f : new Vector2(zone.Width, zone.Height).magnitude * 0.5f);
        if (view != null) view.LockOn(Vector2.zero, view.NormalViewSize, RevealDuration, true);

        // The ground is as dark as what was over it
        ElasticGround.Reveal(Vector2.zero, HiddenReach);
        _screen.IsShown = false;
        bool hasHud = false;
        for (float time = 0f; time < RevealDuration; time += DeltaTime)
        {
            float part = time / RevealDuration;
            ElasticGround.Reveal(Vector2.zero, Mathf.Lerp(HiddenReach, end, Mathf.Pow(part, RevealPower)));
            if (!hasHud && part > HudStart)
            {
                hasHud = true;
                if (MenuController.Instance != null) MenuController.Instance.ShowHud(true, RevealDuration * (1f - HudStart));
            }
            yield return null;
        }
        ElasticGround.RevealAll();
        if (view != null) view.Unlock();
    }

    private void ShowGlow(float glow, float clock)
    {
        _screen.Properties.SetFloat(GlowId, glow);
        _screen.Properties.SetFloat(ClockId, clock);
        ShowDark();
    }

    /// <summary>
    /// Covers the view with the dark, and what shows in it.
    /// </summary>
    private void ShowDark()
    {
        Camera view = Camera.main;
        _screen.IsShown = view != null;
        if (view == null) return;

        _screen.Cover(view);
        _screen.Properties.SetFloat(UnitId, 1f / view.orthographicSize);
        _screen.Apply();
    }
}
