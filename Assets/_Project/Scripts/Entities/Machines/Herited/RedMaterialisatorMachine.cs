using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Makes a red ball on each of its beats, out of energy only.
/// </summary>
public class RedMaterialisatorMachine : GridMachine
{
    [Header("Materialisator Settings")]
    [SerializeField] private float _ejectionForce = 5f;
    [SerializeField] private BallDataSO _redBallData;
    [SerializeField]
    [Tooltip("Turns the machine into a test spawner of this ball, which needs no energy. Empty for the real machine.")]
    private BallDataSO _testBall;

    [Header("Parts")]
    [SerializeField]
    [Tooltip("The two halves of the hammer. They go up during the wind-up and hit on the beat.")]
    private Transform[] _pistons;
    [SerializeField]
    [Tooltip("Drawing of a ball in the middle.")]
    private Transform _heart;
    [SerializeField] private Transform _exitArrow;

    // The ball opens on its way out, just after its slide
    private const float SlideDuration = 0.15f;
    private const float BirthDuration = 0.3f;

    private const float PistonRise = 0.24f;
    private const float PistonDrop = 0.3f;
    private const float ArrowPush = 0.1f;
    private const float ArrowDuration = 0.35f;

    private Vector3[] _pistonRests;
    private Vector3 _arrowRest;

    /// <summary>
    /// Ball of a test spawner of the creative mode, which needs no energy. Null for the real machine.
    /// </summary>
    public BallDataSO TestBall => _testBall;

    /// <summary>
    /// Color of the balls it makes, and of the machine in a darker shade.
    /// </summary>
    public Color BallColor => _redBallData.color;

    // A test spawner works alone, at full speed
    protected override bool WantsSparks => TestBall == null;
    protected override float EnergyCost => TestBall != null ? 0f : base.EnergyCost;
    protected override bool IsReady => true;

    protected override void Awake()
    {
        base.Awake();
        _pistonRests = System.Array.ConvertAll(_pistons, piston => piston.localPosition);
        _arrowRest = _exitArrow.localPosition;
        if (_testBall != null) SetTestBall(_testBall);
    }

    /// <summary>
    /// Turns the machine into a test spawner of another ball.
    /// </summary>
    public void SetTestBall(BallDataSO ball)
    {
        Recolor(transform, BallColor, ball.color);
        _redBallData = ball;
        _testBall = ball;
        CurrentEnergy = MaxStorage;
    }

    /// <summary>
    /// Replaces every shade of a color by the same shade of another one, in all the shapes under an object.
    /// </summary>
    public static void Recolor(Transform root, Color from, Color to)
    {
        foreach (ShapeRenderer shape in root.GetComponentsInChildren<ShapeRenderer>(true))
        {
            Color color = shape.Color;
            float shade = color.maxColorComponent / from.maxColorComponent;
            Vector3 gap = new Vector3(color.r - from.r * shade, color.g - from.g * shade, color.b - from.b * shade);
            if (shade <= 0f || gap.magnitude > 0.05f) continue;

            shape.Color = new Color(to.r * shade, to.g * shade, to.b * shade, color.a);
        }
    }

    public override bool FindThrow(out BallThrow next)
    {
        next = new BallThrow(TestBall != null ? TestBall : _redBallData, (Vector2)transform.position + (Vector2)transform.right * (PhysicalRadius * 1.5f), transform.right, _ejectionForce);
        return true;
    }

    /// <summary>
    /// Makes a ball in the center, which slides out and leaves on the side of the arrow.
    /// </summary>
    protected override void Strike()
    {
        BallEntity ball = BallPoolManager.Instance.SpawnBall(_redBallData, transform.position);
        if (ball == null) return;

        ball.Maker = this;
        ball.Appear(BirthDuration);
        ball.IsProcessing = true;
        ball.Passport.SetLockState(true);

        // Ignore collision so the ball doesn't get stuck inside the machine, for the slide and the time to exit
        ball.IgnoreCollisionFor(PhysicsCollider, 0.35f);

        Vector3 exit = transform.position + transform.right * (PhysicalRadius * 1.5f);
        ball.transform.DOMove(exit, SlideDuration).SetEase(Ease.OutQuad).SetTarget(ball).OnComplete(() =>
        {
            // Temporarily increase mass to easily push other balls out of the way during ejection
            ball.Throw(transform.right * _ejectionForce);
            ball.SetTemporaryHeavyMass(0.4f);
        });
    }

    protected override void ShowMotion()
    {
        for (int i = 0; i < _pistons.Length; i++)
        {
            // The smaller half follows the other one
            float rise = PistonRise * WindUp * (i == 0 ? 1f : 0.67f);
            _pistons[i].localPosition = _pistonRests[i] + Vector3.up * (rise - PistonDrop * Hit);
        }
        _heart.localScale = Vector3.one * Pop;
        _exitArrow.localPosition = _arrowRest + Vector3.right * (ArrowPush * Fall(TimeSinceStrike, ArrowDuration));
    }
}
