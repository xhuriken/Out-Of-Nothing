using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Nothing eats the shop, then everything, and a new world begins around the First Ball. See HeritageTimeline for the scene.
/// The time of the game stops, the scene is drawn over the world (HeritageScreen), and the world changes behind it, through the data of a save.
/// Then Nothing explains what is different.
/// </summary>
public class HeritageSequence : MonoBehaviour
{
    /// <summary>
    /// True until the new world is in the hands of the player.
    /// </summary>
    public static bool IsRunning { get; private set; }

    /// <summary>
    /// True while Nothing explains what happened. It says nothing else then.
    /// </summary>
    public static bool IsExplaining { get; private set; }

    /// <summary>
    /// True until Nothing talks about its appetite.
    /// </summary>
    public static bool IsAppetiteSecret { get; private set; }

    // Not 0: some movements divide by the time of the frame
    private const float StoppedTime = 0.001f;
    private const float MaxStep = 0.05f;

    // The player already knows the scene
    private const float NextSpeed = 1.5f;

    private const float FirstView = 11f;
    private const float ZoneHeight = 20f; // Of the lengths of the scene
    private const float RingWidth = 0.06f; // Half of the line of the First Ball

    // The fall of the shop: how far it swings out, and how far it turns
    private const float ShopSwing = 2.2f;
    private const float ShopTurn = 3.8f;
    private const float ScoreEnd = 9.3f;
    private const float HudFade = 0.7f;
    private const float HudReturn = 22f;

    private const float LineTime = 3f;
    private const float LineGap = 1.5f;
    private const string AppetiteLine = "heritage.hungry"; // Its sign comes with this line
    private static readonly string[] _firstLines = { "heritage.ate", "heritage.alone", "heritage.first", "heritage.known", AppetiteLine, "heritage.start" };
    private static readonly string[] _nextLines = { "heritage.again", AppetiteLine };
    private static readonly string[] _numbers = { "zero", "one time", "two times", "three times", "four times", "five times", "six times", "seven times", "eight times", "nine times", "ten times", "eleven times", "twelve times" };

    private HeritageScreen _screen;
    private HeritageTitle _title;
    private BlackHole _hole;
    private Camera _view;
    private HeritageTimeline.Start _start;
    private Shop _shop;
    private Vector2 _shopPlace;
    private BallEntity _ball;
    private Vector2 _center;
    private double _points;
    private float _clock;

    /// <summary>
    /// Starts the scene. The shop falls first, in the real world.
    /// </summary>
    public static void Begin(BlackHole hole, Shop shop, Material material)
    {
        if (IsRunning || Camera.main == null || GameZone.Instance == null || SaveManager.Instance == null || FindFirstBall() == null) return;

        // A player who quits during the scene finds the world of before
        SaveManager.Instance.SaveForEvent(false);
        HeritageSequence sequence = new GameObject("Heritage").AddComponent<HeritageSequence>();
        sequence.Prepare(hole, shop, material);
        sequence.StartCoroutine(sequence.Run());
    }

    private static BallEntity FindFirstBall() => BallSystem.Balls.FirstOrDefault(ball => ball.Behavior is FirstBallBehavior);

    private void Prepare(BlackHole hole, Shop shop, Material material)
    {
        IsRunning = true;
        IsAppetiteSecret = true;
        _hole = hole;
        _view = Camera.main;
        _center = hole.transform.position;
        _points = IncrementManager.Instance != null ? IncrementManager.Instance.Points : 0d;

        GameZone zone = GameZone.Instance;
        _ball = FindFirstBall();
        float unit = zone.TargetSize.y / ZoneHeight;
        _start = new HeritageTimeline.Start
        {
            Aspect = _view.aspect,
            Unit = unit,
            Hole = hole.VisibleRadius / unit,
            Ball = (Vector2)_ball.transform.position - _center,
            BallRadius = _ball.Data.radius + RingWidth,
            NewBall = Heritage.GetNewPlace((Vector2)_ball.transform.position - _center, (Vector2)zone.TargetSize * 0.5f, (Vector2)zone.StartSize * 0.5f)
        };
        _shop = shop;
        if (shop != null) _shopPlace = (Vector2)shop.transform.position - _center;

        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.ForceDrop();
            GameInputManager.Instance.ClearSelection();
        }
        // What it was saying is over
        if (MonologueManager.Instance != null) MonologueManager.Instance.Forget(null);

        Time.timeScale = StoppedTime;
        _screen = new HeritageScreen(material, transform, _view);
        _title = HeritageTitle.Create();
        _title.transform.SetParent(transform, false);
    }

    private IEnumerator Run()
    {
        float speed = Heritage.Count == 0 ? 1f : NextSpeed;
        if (CameraController.Instance != null) CameraController.Instance.LockOn(_center, FirstView * _start.Unit, HeritageTimeline.Contact * 0.9f / speed, true);

        yield return DropShop(speed);
        TakePictures();
        yield return Play(HeritageTimeline.Contact, HeritageTimeline.Whole + 0.3f, speed);
        ChangeWorld();
        yield return null; // What was just created needs a frame to be whole
        yield return Play(HeritageTimeline.Whole + 0.3f, HeritageTimeline.HoleBirth, speed);

        // The world lives again. The First Ball moves: the scene follows the real one
        _ball = FindFirstBall();
        Time.timeScale = 1f;
        _hole.gameObject.SetActive(true);
        _hole.Appear();
        yield return Play(HeritageTimeline.HoleBirth, HeritageTimeline.End, speed);

        if (CameraController.Instance != null) CameraController.Instance.Release();
        IsRunning = false;
        IsExplaining = true;
        SaveManager.Instance.SaveForEvent(true);
        Destroy(_title.gameObject);
        _screen.Release();
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        yield return Explain();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        _screen?.Release();
        IsExplaining = false;
        IsAppetiteSecret = false;
        if (!IsRunning) return;

        // The scene was cut
        IsRunning = false;
        Time.timeScale = 1f;
    }

    private IEnumerator Play(float from, float to, float speed)
    {
        for (float time = from; time < to; time += Mathf.Min(Time.unscaledDeltaTime, MaxStep) * speed)
        {
            Shake(time);
            ShowScore(time);
            _clock += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (time >= HeritageTimeline.HoleBirth && _ball != null) _start.NewBall = _ball.transform.position;
            HeritagePicture picture = HeritageTimeline.Get(time, _start);
            if (time > HeritageTimeline.Return) FollowBall(picture);
            _screen.Draw(picture, _clock);
            _title.Show(time, picture, picture.Hole / picture.View * HeritageTimeline.ScreenWidth * 0.5f / _start.Aspect, _start.Aspect);
            yield return null;
        }
    }

    // Times of the shakes, their force and their duration
    private static readonly (float time, float force, float duration)[] _shakes =
    {
        (HeritageTimeline.Implosion, 1.2f, 0.8f), (HeritageTimeline.LetterN, 0.5f, 0.3f), (HeritageTimeline.Whole, 0.6f, 0.4f)
    };
    private int _shaken;
    private int _landed;
    private int _swallowed;

    private void Shake(float time)
    {
        while (_shaken < _shakes.Length && time >= _shakes[_shaken].time)
        {
            CameraShake.Shake(_shakes[_shaken].force, _shakes[_shaken].duration);
            _shaken++;
        }
        while (_landed < HeritageTimeline.Title.Length && time >= HeritageTimeline.FirstLetter + _landed * HeritageTimeline.LetterInterval)
        {
            _landed++;
            CameraShake.Shake(_landed == HeritageTimeline.Title.Length ? 1.4f : 0.6f, 0.3f);
        }
        while (_swallowed < HeritageTimeline.GulpCount && time >= HeritageTimeline.FirstGulp + _swallowed * HeritageTimeline.GulpInterval + HeritageTimeline.GulpDuration * 0.75f)
        {
            _swallowed++;
            CameraShake.Shake(0.5f, 0.25f);
        }
    }

    private bool _isScoreGone;
    private bool _isScoreBack;

    /// <summary>
    /// The score goes into the hole too.
    /// </summary>
    private void ShowScore(float time)
    {
        if (IncrementManager.Instance != null && time > HeritageTimeline.Implosion && time < HeritageTimeline.Whole)
        {
            float eaten = HeritageTimeline.Smooth((time - HeritageTimeline.Implosion) / (ScoreEnd - HeritageTimeline.Implosion));
            IncrementManager.Instance.SetPoints(System.Math.Floor(_points * (1d - eaten)));
        }
        if (MenuController.Instance == null) return;

        if (!_isScoreGone && time > ScoreEnd)
        {
            _isScoreGone = true;
            MenuController.Instance.ShowHud(false, HudFade);
        }
        if (!_isScoreBack && time > HudReturn)
        {
            _isScoreBack = true;
            MenuController.Instance.ShowHud(true, 1f);
        }
    }

    /// <summary>
    /// The hole catches the real shop: it swings around, smaller and smaller, until it is gone. The view shows the whole zone in the meantime.
    /// </summary>
    private IEnumerator DropShop(float speed)
    {
        float edge = _start.Hole * _start.Unit;
        float angle = Mathf.Atan2(_shopPlace.y, _shopPlace.x);
        for (float time = 0f; time < HeritageTimeline.Contact; time += Mathf.Min(Time.unscaledDeltaTime, MaxStep) * speed)
        {
            if (_shop != null)
            {
                float part = time / HeritageTimeline.Contact;
                float fall = Mathf.Pow(part, 2.1f);
                float turn = angle + ShopTurn * (0.3f * part * part + 0.7f * fall);
                float distance = Mathf.Lerp(_shopPlace.magnitude, edge * 0.5f, fall) + ShopSwing * Mathf.Sin(part * Mathf.PI) * (1f - fall) * HeritageTimeline.Smooth(part * 2f);
                _shop.transform.position = (Vector3)(_center + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * distance) + Vector3.forward * _shop.transform.position.z;
                _shop.ShowFall(1f - HeritageTimeline.Smooth((part - 0.25f) / 0.75f));
            }
            yield return null;
        }
        if (_shop == null) yield break;

        // The parent only holds the shop
        GameObject whole = _shop.transform.parent != null ? _shop.transform.parent.gameObject : _shop.gameObject;
        whole.SetActive(false);
        Destroy(whole);
        yield return null; // The ground forgets it
    }

    /// <summary>
    /// The scene takes the place of the game: same view, same hole, same First Ball.
    /// </summary>
    private void TakePictures()
    {
        _start.View = _view.orthographicSize / _start.Unit;
        _start.Center = ((Vector2)_view.transform.position - _center) / _start.Unit;
        _start.Ball = (Vector2)_ball.transform.position - _center;

        _screen.PictureBall(_ball.gameObject, _start.BallRadius);
        List<Renderer> looks = _ball.GetComponentsInChildren<Renderer>().Where(look => look.enabled).ToList();
        foreach (Renderer look in looks) look.enabled = false;
        _screen.PictureWorld(_center, _start.Unit);
        foreach (Renderer look in looks) look.enabled = true;
    }

    /// <summary>
    /// Puts the new world in place of the old one. Nobody sees it.
    /// </summary>
    private void ChangeWorld()
    {
        SaveData data = WorldCapture.Capture();
        Heritage.Pass(data, _points, _start.NewBall, GameZone.Instance.StartSize, _hole.StartRadius);
        SaveManager.Instance.ReplaceWorld(data);
        _center = Vector2.zero;
        _hole.gameObject.SetActive(false); // It is born again later
        _screen.ForgetWorld();
    }

    /// <summary>
    /// The real camera sees the new world like the scene does: the real First Ball is always under the one of the scene.
    /// </summary>
    private void FollowBall(in HeritagePicture picture)
    {
        DOTween.Kill(_view);
        DOTween.Kill(_view.transform);
        float size = picture.Ball.z / (1f + HeritageTimeline.BeatSize * picture.Beat);
        _view.orthographicSize = picture.View / size;
        Vector2 center = _start.NewBall - (Vector2)picture.Ball / size;
        _view.transform.position = new Vector3(center.x, center.y, _view.transform.position.z);
    }

    private IEnumerator Explain()
    {
        if (MonologueManager.Instance == null || NothingVoice.Instance == null) yield break;

        // It says nothing before it is born again
        while (_hole != null && _hole.IsAppearing) yield return null;

        string[] lines = Heritage.Count > 1 ? _nextLines : _firstLines;
        for (int i = 0; i < lines.Length; i++)
        {
            string id = lines[i];
            if (id == AppetiteLine) IsAppetiteSecret = false;
            string number = Heritage.Appetite < _numbers.Length ? Words.In(_numbers[Heritage.Appetite]) : $"{Heritage.Appetite} {Words.In("times")}";
            MonologueManager.Instance.TriggerMonologueDirect(NothingVoice.Instance.GetLine(id).Replace("{n}", number), LineTime);
            yield return null;
            while (MonologueManager.Instance.IsSpeaking) yield return null;
            yield return new WaitForSeconds(LineGap);
        }
    }
}
