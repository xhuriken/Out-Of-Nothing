using System.Collections;
using UnityEngine;

/// <summary>
/// The birth of the Rainbow Hole. Something pushes under the ground, and its colors pass through the cracks. Each click on it opens a part of a circle.
/// After the last one, everything closes on a white point, then she bursts out: seven rings cross the zone, she makes her first balls, and her name falls in all her colors.
/// Until the burst, the shop is switched off: for the rest of the game, it does not exist yet. Sits on the root of the Shop prefab, for the birth only.
/// </summary>
public class RainbowBirth : MonoBehaviour
{
    private const string PictureName = "RainbowBirth";
    private const string SparkName = "RainbowSpark";
    private const string Layer = "BlackHole";
    private const int PictureOrder = 10;
    private const int PartCount = 7;
    private const int AgainClicks = 3; // After a heritage, she knows the way

    // Before she is out
    private const float CircleRadius = 1.28f;
    private const float ClickRadius = 1.7f;
    private const float SlowKnock = 1.35f;
    private const float FastKnock = 0.5f;
    private const float KnockDuration = 1.1f;
    private const float KnockWave = 0.45f;
    private const float MealDelay = 0.5f;
    private const float HelpDelay = 7f;
    private const float AskDelay = 1.2f;
    private const float HoldDuration = 5f; // The view goes back to a player who does something else
    private const float CloseView = 3.9f;
    private const float ViewDuration = 0.45f;

    // The scene, in seconds after the last click
    private const float LastClickPause = 0.28f;
    private const float Shut = 0.95f;
    private const float Bang = 1.75f;
    private const float NameTime = 4.1f;
    private const float SwallowTime = 9.1f;
    private const float EndTime = 10.9f;
    private const float AgainEndTime = 4.2f;
    private const float ClosestView = 3f;
    private const float WideMargin = 3.2f;

    private const float FirstBallDelay = 0.35f;
    private const float BallGap = 0.13f;
    private const float BallSpeed = 9f;
    private const float BlastReach = 14f;
    private const float BlastSpeed = 26f;
    private const float GulpSize = 0.12f;
    private const float LineDuration = 2.5f;

    /// <summary>
    /// Her colors, clockwise from the top.
    /// </summary>
    public static readonly Color[] Colors =
    {
        new Color(1f, 0.1f, 0.1f), new Color(1f, 0.55f, 0.1f), new Color(1f, 0.91f, 0.1f), new Color(0.15f, 0.9f, 0.29f), new Color(0.1f, 0.7f, 1f), new Color(0.23f, 0.27f, 1f), new Color(0.7f, 0.24f, 1f)
    };

    private static readonly int HerId = Shader.PropertyToID("_Her");
    private static readonly int HoleId = Shader.PropertyToID("_Hole");
    private static readonly int PushId = Shader.PropertyToID("_Push");
    private static readonly int BurstId = Shader.PropertyToID("_Burst");
    private static readonly int ClickId = Shader.PropertyToID("_Click");

    private Shop _shop;
    private BlackHole _hole;
    private ShaderQuad _picture;
    private SparkShower _sparks;
    private BeatSounds _sounds;
    private Camera _camera;
    private Vector2 _place;
    private float _startView;
    private Vector2 _startPlace;
    private float _age;
    private int _clicks;
    private int _clicksNeeded;
    private float _partsShown;
    private float _nextKnock;
    private float _knockTime = Mathf.NegativeInfinity;
    private float _clickTime = Mathf.NegativeInfinity;
    private bool _holdsView;
    private bool _hasHelped;
    private float _dark;
    private float _burstTime = Mathf.Infinity;
    private float _gulpTime = Mathf.NegativeInfinity;
    private bool _hasName;
    private bool _isScene;

    /// <summary>
    /// The one that pushes under the ground now, or null.
    /// </summary>
    public static RainbowBirth Current { get; private set; }

    /// <summary>
    /// True from the last click to the end of the scene: the player only looks.
    /// </summary>
    public static bool IsRunning => Current != null && Current._isScene;

    private static bool IsAgain => Heritage.Count > 0;

    private static float Smooth(float part) => Mathf.SmoothStep(0f, 1f, part);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;

    /// <summary>
    /// Starts the birth of a shop that was just created. Nobody can see it until the burst.
    /// </summary>
    /// <param name="root">The root of its prefab.</param>
    public static RainbowBirth Begin(GameObject root) => root.AddComponent<RainbowBirth>();

    private void Awake()
    {
        Current = this;
        _shop = GetComponentInChildren<Shop>();
        _shop.gameObject.SetActive(false);
        _place = _shop.transform.position;
        _camera = Camera.main;
        _clicksNeeded = IsAgain ? AgainClicks : PartCount;
        _nextKnock = 0.2f;

        _picture = new ShaderQuad("Birth", Resources.Load<Material>(PictureName), transform, Layer, PictureOrder);
        _sparks = new GameObject("Sparks", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<SparkShower>();
        _sparks.transform.SetParent(transform, true);
        MeshRenderer sparks = _sparks.GetComponent<MeshRenderer>();
        sparks.sharedMaterial = Resources.Load<Material>(SparkName);
        sparks.sortingLayerName = Layer;
        sparks.sortingOrder = PictureOrder + 1;
        _sounds = gameObject.AddComponent<BeatSounds>();
    }

    private void OnEnable() => BlackHole.OnEntityEaten += OnMeal;

    private void OnDisable() => BlackHole.OnEntityEaten -= OnMeal;

    private void OnDestroy()
    {
        if (Current != this) return;

        Current = null;
        if (_holdsView && CameraController.Instance != null) CameraController.Instance.Unlock();
        if (_isScene && MenuController.Instance != null) MenuController.Instance.ShowHud(true, 0f);
    }

    private void Update()
    {
        _age += Time.deltaTime;
        if (!_isScene) Wait();
        Draw();
    }

    #region Before the burst

    /// <summary>
    /// What Nothing eats knocks too, farther away.
    /// </summary>
    private void OnMeal()
    {
        if (!_isScene) _nextKnock = Mathf.Min(_nextKnock, _age + MealDelay);
    }

    private void Wait()
    {
        if (_age >= _nextKnock)
        {
            float force = 0.5f + _clicks * 0.14f;
            _knockTime = _age;
            _nextKnock = _age + Mathf.Lerp(SlowKnock, FastKnock, (float)_clicks / PartCount);
            Shockwaves.Emit(_place, KnockWave * force, Colors[_clicks % PartCount]);
            if (CameraController.IsInView(_place, 0f)) _sounds.PlayHeart(force);
        }

        if (!_hasHelped && _clicks == 0 && _age > (IsAgain ? AskDelay : HelpDelay) && CanSpeak)
        {
            _hasHelped = true;
            Say(IsAgain ? "Her again." : "Help her.");
        }

        if (_holdsView && _age - _clickTime > HoldDuration) LetViewGo();
    }

    private static bool CanSpeak => MonologueManager.Instance != null && !MonologueManager.Instance.IsSpeaking;

    private static void Say(string text)
    {
        if (MonologueManager.Instance != null) MonologueManager.Instance.TriggerMonologueDirect(text, LineDuration);
    }

    private void LetViewGo()
    {
        _holdsView = false;
        if (CameraController.Instance != null) CameraController.Instance.Unlock();
    }

    /// <summary>
    /// Opens the next part of the circle if the player clicked on it.
    /// </summary>
    public static bool Click(Vector2 cursor)
    {
        if (Current == null || Current._isScene || Vector2.Distance(cursor, Current._place) > ClickRadius) return false;

        Current.OpenPart();
        return true;
    }

    private void OpenPart()
    {
        if (_clicks >= _clicksNeeded) return;

        _clicks++;
        _hasHelped = true;
        _clickTime = _knockTime = _age;
        _nextKnock = _age + FastKnock;
        _sounds.PlayGood(_clicks * 2);
        _sounds.PlayHeart();
        CameraShake.Shake(0.15f + _clicks * 0.06f, 0.3f);
        Shockwaves.Emit(_place, 0.4f + _clicks * 0.08f, Colors[_clicks - 1]);

        float angle = (0.25f - (_clicks - 0.5f) / PartCount) * 2f * Mathf.PI;
        Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        for (int i = 0; i < 10 + _clicks * 3; i++)
        {
            Vector2 velocity = Quaternion.Euler(0f, 0f, Random.Range(-43f, 43f)) * way * Random.Range(3f, 8f + _clicks);
            _sparks.Emit(_place + way * 1.1f, velocity, Random.Range(0.4f, 0.9f), 0.05f, Colors[_clicks - 1]);
        }

        if (_clicks == _clicksNeeded) StartCoroutine(Play());
        else ComeCloser();
    }

    private void ComeCloser()
    {
        CameraController view = CameraController.Instance;
        if (view == null || _camera == null) return;

        if (!_holdsView)
        {
            _startView = _camera.orthographicSize;
            _startPlace = _camera.transform.position;
        }
        _holdsView = true;
        float part = (float)_clicks / _clicksNeeded;
        view.LockOn(Vector2.Lerp(_startPlace, _place, 0.3f + 0.7f * part), Mathf.Lerp(_startView, Mathf.Min(CloseView, _startView), part), ViewDuration);
    }

    #endregion

    #region The scene

    private IEnumerator Play()
    {
        _isScene = true;
        if (MenuController.Instance != null) MenuController.Instance.ShowHud(false, 0.3f);
        _hole = FindAnyObjectByType<BlackHole>();
        ComeCloser();
        yield return new WaitForSeconds(LastClickPause);

        // Everything closes on one point
        float start = _age;
        _burstTime = start + Bang;
        if (CameraController.Instance != null) CameraController.Instance.LockOn(_place, ClosestView, Bang);
        while (_age < start + Shut)
        {
            Vector2 way = Random.insideUnitCircle.normalized;
            float distance = Random.Range(2.5f, 6f);
            _sparks.Emit(_place + way * distance, -way * (distance / 0.5f), 0.46f, 0.045f, Colors[Random.Range(0, PartCount)]);
            yield return null;
        }
        while (_age < _burstTime) yield return null;

        Burst();
        StartCoroutine(Co_MakeBalls());

        if (!IsAgain)
        {
            while (_age < start + NameTime) yield return null;
            _hasName = true;
            RainbowTitle.Show(_shop.transform, SwallowTime - NameTime, OnLetter, OnGulp);
        }

        while (_age < start + (IsAgain ? AgainEndTime : EndTime)) yield return null;
        End();
    }

    /// <summary>
    /// The view that holds her and Nothing.
    /// </summary>
    private void ShowBoth()
    {
        if (CameraController.Instance == null || _camera == null) return;

        Vector2 hole = _hole != null ? (Vector2)_hole.transform.position : _place;
        float holeRadius = _hole != null ? _hole.VisibleRadius : 0f;
        Vector2 half = new Vector2(Mathf.Abs(hole.x - _place.x), Mathf.Abs(hole.y - _place.y)) * 0.5f + Vector2.one * (holeRadius + WideMargin);
        float size = Mathf.Max(half.y, half.x / _camera.aspect, _holdsView ? _startView : 0f);
        CameraController.Instance.LockOn((hole + _place) * 0.5f, size, 0.35f);
    }

    private void Burst()
    {
        _shop.gameObject.SetActive(true);
        ShowBoth();
        CameraShake.Shake(1.6f, 1.6f);
        _sounds.PlayBoom(1f);
        StartCoroutine(Co_Scale());
        for (int i = 0; i < 150; i++)
        {
            Vector2 way = Random.insideUnitCircle.normalized;
            _sparks.Emit(_place, way * Random.Range(4f, 21f), Random.Range(0.8f, 1.8f), 0.04f, Colors[i % PartCount]);
        }
        for (int i = 0; i < PartCount; i += 2) Shockwaves.Emit(_place, 1f, Colors[i]);

        foreach (BallEntity ball in FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            if (ball.IsProcessing || ball.IsFrozen || ball.IsUnmovable || ball.IsAttracted || ball.Rb.bodyType != RigidbodyType2D.Dynamic) continue;

            Vector2 offset = (Vector2)ball.transform.position - _place;
            float distance = Mathf.Max(offset.magnitude, 1f);
            if (distance < BlastReach) ball.Throw(offset / distance * (BlastSpeed / Mathf.Sqrt(distance)));
        }
    }

    /// <summary>
    /// Her notes climb while the rings leave.
    /// </summary>
    private IEnumerator Co_Scale()
    {
        for (int i = 1; i <= PartCount; i++)
        {
            _sounds.PlayGood(i);
            yield return new WaitForSeconds(0.1f);
        }
    }

    /// <summary>
    /// She does not give back what Nothing ate: she makes her own balls, one by one, in her light.
    /// </summary>
    private IEnumerator Co_MakeBalls()
    {
        yield return new WaitForSeconds(FirstBallDelay);
        BallShop first = null;
        foreach (BallShop slot in _shop.GetComponentsInChildren<BallShop>(true))
        {
            if (first == null || slot.identity.Price < first.identity.Price) first = slot;
        }
        if (first == null || BallPoolManager.Instance == null) yield break;

        for (int i = 0; i < _clicksNeeded; i++)
        {
            float angle = (0.25f - (float)i / _clicksNeeded) * 2f * Mathf.PI;
            Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            BallEntity ball = BallPoolManager.Instance.SpawnBall(first.identity.BallData, _place + way * _shop.GRadius);
            if (ball != null)
            {
                ball.Appear();
                ball.IgnoreCollisionFor(_shop.GetComponent<Collider2D>(), 0.5f);
                ball.Throw(way * BallSpeed);
                Shockwaves.Emit(ball.transform.position, 0.35f, Colors[i * PartCount / _clicksNeeded]);
            }
            yield return new WaitForSeconds(BallGap);
        }
    }

    private void OnLetter(int index, float force)
    {
        CameraShake.Shake(0.4f * force, 0.3f);
        _sounds.PlayHeart(force);
        _sounds.PlayGood(index + 1);
        if (_shop.TryGetComponent(out RainbowMood mood)) mood.Flash(Color.HSVToRGB(index / 11f, 1f, 1f), 0.45f);
    }

    private void OnGulp(int left)
    {
        _gulpTime = _age;
        _sounds.PlayGood(left + 1);
    }

    private void End()
    {
        _isScene = false;
        Current = null;
        _holdsView = false;
        _shop.GRadius = _shop.BaseGRadius;
        if (CameraController.Instance != null) CameraController.Instance.Unlock();
        if (MenuController.Instance != null) MenuController.Instance.ShowHud(true, 0.6f);
        if (!IsAgain) Say("*She* makes things. How?");

        // The last sparks and notes are gone by then
        _picture.IsShown = false;
        enabled = false;
        Destroy(_sparks.gameObject);
        Destroy(_sounds);
        foreach (AudioSource source in GetComponents<AudioSource>()) Destroy(source, 1f);
        Destroy(this, 1f);
    }

    #endregion

    private void Draw()
    {
        float since = _age - _burstTime; // Below 0 before the burst
        bool isOut = since >= 0f;
        float knock = Mathf.Clamp01(1f - (_age - _knockTime) / KnockDuration);
        float shut = 1f;
        float point = 0f;
        float push = Mathf.Max(0.05f, knock) * Mathf.Clamp01(0.4f + _age / 8f);
        float dark = (float)_clicks / _clicksNeeded * (_holdsView ? 0.55f : 0.2f);

        if (_isScene && !isOut && !float.IsInfinity(_burstTime))
        {
            float time = since + Bang;
            shut = 1f - 0.985f * Smooth(time / Shut);
            push = shut;
            point = Smooth((time - 0.5f) / 0.45f);
            dark = Mathf.Lerp(0.55f, 1f, Smooth(time / 0.7f));
        }
        _dark = Mathf.MoveTowards(_dark, dark, Time.deltaTime * 4f);

        float feel = 0f;
        if (isOut)
        {
            float time = since + Bang;
            _dark = 0.35f * Mathf.Exp(-since * 1.2f);
            if (_hasName) _dark += 0.6f * Smooth((time - NameTime) / 0.5f) * (1f - Smooth((time - SwallowTime - 0.4f) / 0.8f));
            float end = IsAgain ? AgainEndTime : EndTime;
            feel = Smooth((since - 0.5f) / 0.5f) * (1f - Smooth((time - end + 2f) / 1.5f));
            ShowHer(since);
        }

        // A third of the circle opens with each click when three are enough
        _partsShown = Mathf.Lerp(_partsShown, (float)_clicks * PartCount / _clicksNeeded, 1f - Mathf.Exp(-Time.deltaTime * 12f));
        float clickAge = _age - _clickTime;

        MaterialPropertyBlock values = _picture.Properties;
        values.SetVector(HerId, new Vector4(_place.x, _place.y, CircleRadius * (1f + 0.05f * knock) * shut, isOut ? _shop.GRadius : 0f));
        if (_hole != null)
        {
            Vector2 hole = _hole.transform.position;
            values.SetVector(HoleId, new Vector4(hole.x, hole.y, _hole.VisibleRadius, feel));
        }
        values.SetVector(PushId, new Vector4(_partsShown, push, point, _dark));
        float rays = Smooth(since / 0.25f) * Mathf.Exp(-Mathf.Max(0f, since - 0.9f) * 1.05f);
        values.SetVector(BurstId, isOut ? new Vector4(since < 4f ? since : -1f, rays, Mathf.Exp(-since * 0.7f), Mathf.Exp(-since * 11f)) : new Vector4(-1f, 0f, 0f, 0f));
        values.SetVector(ClickId, new Vector4(Mathf.Clamp(_clicks - 1, 0, PartCount - 1), clickAge < 0.6f && !isOut ? clickAge : -1f, 0f, 0f));
        _picture.Cover(_camera);
        _picture.Apply();
    }

    /// <summary>
    /// She opens too large, comes back to her size, and gets a bit larger with each letter that she swallows.
    /// </summary>
    private void ShowHer(float since)
    {
        float birth = Smooth(since / 0.16f);
        float size = birth * (1f + 1.35f * Mathf.Exp(-since * 1.5f) * Mathf.Cos(Mathf.Max(0f, since - 0.25f) * 2.6f));
        float gulp = Mathf.Min(_age - _gulpTime, 10f);
        size += GulpSize * Mathf.Exp(-gulp * 9f) * Mathf.Cos(gulp * 14f);
        _shop.GRadius = _shop.BaseGRadius * Mathf.Max(0.05f, size);
    }
}
