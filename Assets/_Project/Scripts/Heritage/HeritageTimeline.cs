using UnityEngine;

/// <summary>
/// One picture of the scene of the heritage. The lengths are for a zone 20 high, from the middle of the hole.
/// </summary>
public struct HeritagePicture
{
    public float View; // Half of the height of the screen
    public Vector2 Center; // Middle of the screen

    // The sheet of the old world
    public float Grip; // How much the hole pulls it when it breathes in: 1 at rest, less when it is tight
    public float Flow; // How much of it went into the hole. It only grows
    public float Light;
    public float Snap; // Time since the implosion, 0 without its wave

    // The hole
    public float Hole; // Its radius
    public float Power; // 0 while the real one shows, 1 once it eats
    public float Turn; // How far the disc fell
    public float Disc;
    public float Flash;

    public float Dim; // Behind the title
    public Vector4 Blow; // Place, age and force of the last letter

    // The balls that Nothing ate
    public float Inside;
    public float Fall;
    public float Gather;

    // The First Ball: always the same one, from the first picture to the last
    public Vector3 Ball; // Place, then size: 1 for its size in a zone 20 high
    public float Shield; // Radius of the light that keeps it, from its own ring
    public float ShieldLight;
    public float Heat; // White when all the balls run into it
    public float Beat;
    public float Aura;

    public float Reveal; // How far the new world shows around it
}

/// <summary>
/// The whole scene of the heritage, from its time. Nothing jumps: each thing turns into the next one.
/// The hole breathes in, and a light opens around the First Ball. The zone goes into the hole, then the title, then the camera. Inside, all the balls
/// run into the First Ball, which is the O of NOTHING. The view goes to it, then moves back while the new world comes out of the dark around it.
/// </summary>
public static class HeritageTimeline
{
    public const string Title = "EVERYTHING";

    // Seconds. The shop falls in the real world, then the scene takes its place
    public const float Contact = 1.45f;
    public const float Implosion = 3.1f;
    public const float FirstLetter = 5.4f;
    public const float LetterInterval = 0.36f;
    public const float FirstGulp = 10f;
    public const float GulpInterval = 0.27f;
    public const float GulpDuration = 0.85f;
    public const int GulpCount = 5; // EVERY
    public const float Dive = 11.4f;
    public const float LetterN = 14.4f;
    public const float LetterO = 14.9f;
    public const float Whole = 16.4f; // NOTHING is there, and does not move: the best moment to change the world
    public const float Approach = 17.4f;
    public const float ApproachDuration = 1.7f;
    public const float Return = 19.5f;
    public const float ReturnDuration = 2.4f;
    public const float RevealStart = 19.9f;
    public const float HoleBirth = 22f; // The game runs again
    public const float End = 24.4f;

    // The title, for a screen 1920 wide
    public const float ScreenWidth = 1920f;
    public const float LetterSize = 134f;
    public const float WideDistance = 176f;
    public const float Distance = 215f;

    /// <summary>
    /// How much larger a beat makes the First Ball.
    /// </summary>
    public const float BeatSize = 0.05f;

    private const float TitleView = 11f;
    private const float TightView = 10.1f;
    private const float WideView = 14.5f;
    private const float CloseUp = 3.1f; // From the size of the O to the one that shows what it is
    private const float FarBall = 0.55f;
    private const float TightHole = 0.26f;
    private const float WideShield = 1.9f;

    // The breath pulls what is closer than this
    private const float BreathReach = 9f;

    private static readonly float[] _beats = { 2f, 2.75f, Whole, 18.4f, 19.3f, 20.3f, 21.2f };

    /// <summary>
    /// What the scene starts from.
    /// </summary>
    public struct Start
    {
        public float Aspect;
        public float Unit; // Size of the old zone, 1 for a height of 20
        public float View; // Where the real view is when the scene takes its place
        public Vector2 Center;
        public float Hole;
        public Vector2 Ball; // In the world
        public Vector2 NewBall;
        public float BallRadius; // Its ring
    }

    /// <summary>
    /// From 0 to 1, with no speed and no force at both ends.
    /// </summary>
    public static float Smooth(float part)
    {
        part = Mathf.Clamp01(part);
        return part * part * part * (part * (part * 6f - 15f) + 10f);
    }

    /// <summary>
    /// From 0 to 1 and back, around a time.
    /// </summary>
    private static float Bump(float time, float rise, float fall) => time < 0f ? Smooth(1f + time / rise) : 1f - Smooth(time / fall);

    // The steps of a zoom must feel the same: it multiplies
    private static float Zoom(float from, float to, float part) => from * Mathf.Pow(to / from, part);

    /// <summary>
    /// Place of a letter of a title, in units of the screen.
    /// </summary>
    public static float GetPlace(int index, int count, float distance) => (index - (count - 1) * 0.5f) * distance;

    /// <summary>
    /// How much larger the First Ball is than the O of the title. The other letters follow it.
    /// </summary>
    public static float GetCloseUp(float time) => Zoom(1f, CloseUp, Smooth((time - Approach) / ApproachDuration));

    /// <summary>
    /// How far the First Ball still is from the middle of the screen while it comes close: 1 at the place of the O.
    /// </summary>
    public static float GetCloseUpCenter(float zoom) => 1f - Mathf.Log(zoom) / Mathf.Log(CloseUp);

    public static HeritagePicture Get(float time, in Start start)
    {
        HeritagePicture picture = new HeritagePicture();
        ShowSheet(ref picture, time, start);
        ShowHole(ref picture, time);
        ShowBlows(ref picture, time, start.Aspect);
        ShowInside(ref picture, time);
        ShowBall(ref picture, time, start);
        return picture;
    }

    private static void ShowSheet(ref HeritagePicture picture, float time, in Start start)
    {
        // Every part of the way of the view starts and ends at rest
        float view = Mathf.Lerp(start.View, TightView, Smooth((time - Contact) / (Implosion - Contact)));
        view = Mathf.Lerp(view, WideView, Smooth((time - Implosion + 0.1f) / 6.5f));
        picture.View = Mathf.Lerp(view, TitleView, Smooth((time - 11f) / 2.4f));
        picture.Center = start.Center * (1f - Smooth((time - Contact) / 1.2f));

        // It holds its breath for a moment, then lets go
        float breath = Smooth((time - Contact) / 1.35f) * (1f - Smooth((time - Implosion) / 0.5f));
        float tight = Mathf.Log(start.Hole / BreathReach) / Mathf.Log(TightHole / BreathReach);
        picture.Grip = Mathf.Lerp(1f, tight, breath);

        // One flow, that never stops: it starts from nothing and only gets faster
        float age = Mathf.Clamp(time - Implosion, 0f, 9.5f);
        picture.Flow = 5f * (Mathf.Exp(0.98f * age) - 1f - 0.98f * age * Mathf.Exp(-3f * age));
        picture.Light = (1f - 0.5f * Smooth((time - Contact) / 1.1f) * (1f - Smooth((time - Implosion) / 0.4f))) * (1f - Smooth((time - 11.5f) / 0.9f));
        picture.Snap = Mathf.Clamp(time - Implosion, 0f, 2.5f);
    }

    private static void ShowHole(ref HeritagePicture picture, float time)
    {
        // It swallows each letter
        float swell = 0f;
        float flash = 0f;
        for (int i = 0; i < GulpCount; i++)
        {
            float age = time - (FirstGulp + i * GulpInterval + GulpDuration * 0.8f);
            swell += Bump(age, 0.16f, 0.5f);
            flash += Bump(age, 0.12f, 0.5f);
        }

        // It opens, and at the end it is larger than the screen: the camera falls inside
        float open = Mathf.Lerp(TightHole, 4.7f, Smooth((time - Implosion) / 7.2f)) + swell * 0.3f;
        picture.Hole = Mathf.Min(400f, open * Mathf.Exp(0.8f * Mathf.Pow(Mathf.Max(0f, time - 11.4f) * 1.18f, 2.4f)));
        picture.Power = Smooth((time - Implosion + 0.15f) / 0.3f);
        picture.Turn = 0.42f * Mathf.Pow(Mathf.Max(0f, time - Implosion), 1.7f);
        picture.Disc = Smooth((time - Implosion) / 4.4f);
        picture.Flash = Bump(time - Implosion, 0.25f, 0.8f) * 1.4f + flash * 0.7f;
        picture.Dim = Smooth((time - 5f) / 1f) * (1f - Smooth((time - 11.2f) / 0.9f));
    }

    private static void ShowBlows(ref HeritagePicture picture, float time, float aspect)
    {
        int letter = Mathf.Min(Mathf.FloorToInt((time - FirstLetter) / LetterInterval), Title.Length - 1);
        if (letter < 0) return;

        float age = time - FirstLetter - letter * LetterInterval;
        if (age > 2f) return;

        // The wave of a letter is gone when the next one lands
        float force = (letter == Title.Length - 1 ? 1.7f : 1f) * Smooth(age / 0.07f);
        if (letter < Title.Length - 1) force *= 1f - Smooth((age - LetterInterval * 0.55f) / (LetterInterval * 0.45f));
        picture.Blow = new Vector4(ToUnits(GetPlace(letter, Title.Length, WideDistance), picture.View, aspect), 0f, age, force);
    }

    private static void ShowInside(ref HeritagePicture picture, float time)
    {
        picture.Inside = Smooth((time - 11.8f) / 1.1f) * (1f - Smooth((time - 16.15f) / 0.35f));
        picture.Fall = 1.9f * (1f - Mathf.Exp(-0.62f * Mathf.Max(0f, time - 11.4f)));
        picture.Gather = Mathf.Min(2600f, 0.6f * (Mathf.Exp(5f * Mathf.Max(0f, time - 14.55f)) - 1f));
    }

    private static void ShowBall(ref HeritagePicture picture, float time, in Start start)
    {
        float letterSize = ToUnits(LetterSize * 0.33f, TitleView, start.Aspect) / start.BallRadius;
        Vector2 letter = new Vector2(GetLetterO(start.Aspect), 0f);

        // It falls in with the camera, becomes a letter, comes close, then goes back to its place
        float fall = Smooth((time - Dive) / 2.6f);
        float grow = Smooth((time - LetterO) / 1.4f);
        float approach = Smooth((time - Approach) / ApproachDuration);
        float back = Smooth((time - Return) / ReturnDuration);
        float size = Zoom(1f / start.Unit, FarBall, fall);
        size = Zoom(size, letterSize, grow);
        size = Zoom(size, letterSize * CloseUp, approach);
        size = Zoom(size, 1f, back);
        Vector2 place = Vector2.Lerp(start.Ball / start.Unit, letter, fall);
        place = Vector2.Lerp(place, Vector2.zero, approach);
        place = Vector2.Lerp(place, start.NewBall, back);

        foreach (float beat in _beats) picture.Beat += 0.7f * Bump(time - beat, 0.24f, 0.6f);
        picture.Ball = new Vector3(place.x, place.y, size * (1f + BeatSize * picture.Beat));

        // The light that keeps it leaves its ring, and comes back into it once it is inside
        float open = Smooth((time - 1.7f) / 1f) * (1f - Smooth((time - Dive - 0.3f) / 1.3f));
        picture.Shield = Mathf.Lerp(start.BallRadius, WideShield, open);
        picture.ShieldLight = Smooth((time - 1.65f) / 0.5f) * (1f - Smooth((time - Dive - 1f) / 0.7f));
        picture.Heat = Smooth((time - 15f) / 1.1f) * (1f - Smooth((time - 16.5f) / 1f));
        picture.Aura = Smooth((time - Contact) / 0.9f) * (1f - Smooth((time - 21.2f) / 1.4f));

        float reveal = Mathf.Max(0f, time - RevealStart) / 2.7f;
        picture.Reveal = 40f * Mathf.Pow(reveal, 1.8f);
    }

    /// <summary>
    /// Place of the O of NOTHING.
    /// </summary>
    private static float GetLetterO(float aspect) => ToUnits(GetPlace(1, 7, Distance), TitleView, aspect);

    private static float ToUnits(float pixels, float view, float aspect) => pixels * 2f / ScreenWidth * aspect * view;

    /// <summary>
    /// Where the First Ball is when it is the O, in units of the screen.
    /// </summary>
    public static float LetterOPlace => GetPlace(1, 7, Distance);
}
