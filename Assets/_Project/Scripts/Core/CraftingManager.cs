using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Manages the crafting system, centralizing the crafting state and visuals.
/// The player selects balls in craft mode. When the mode ends, a selection that matches a recipe becomes a running craft,
/// which owns its balls until the result appears. Any other selection flashes red, then its balls are free again.
/// The player can also select one machine and one ball: when the mode ends, the ball improves the machine.
/// </summary>
public class CraftingManager : MonoBehaviour
{
    public static CraftingManager Instance { get; private set; }

    /// <summary>
    /// Event triggered when a craft recipe has been successfully executed.
    /// </summary>
    public static event System.Action<CraftRecipeSO> OnCraftExecuted;

    [Header("Settings")]
    [SerializeField] private float _maxRadius = 4f;
    [SerializeField] private float _radiusGrowthDuration = 0.3f;
    [SerializeField] private Color _failColor = Color.red;
    [SerializeField] private LayerMask _ballLayerMask;
    [SerializeField] private List<CraftRecipeSO> _recipes;

    [Header("Camera")]
    [Tooltip("Zoom of the camera when the first ball is selected: 1 for the normal view, 1.2 for 20% closer. It does not move if it is already as close.")]
    [SerializeField, Min(0.1f)] private float _zoom = 1.2f;
    [Tooltip("Time the camera takes to go there, in seconds.")]
    [SerializeField] private float _zoomDuration = 0.5f;

    [Header("Visuals")]
    [SerializeField] private Disc _selectionDisc;
    [SerializeField] private CraftArc _craftArcPrefab;
    [SerializeField] private GameObject _additionalPreviewObject;
    [SerializeField] private GameObject _ballSelectionFeedbackPrefab;

    [Header("Animations")]
    [SerializeField] private float _craftAnimationDuration = 0.8f;
    [SerializeField] private Ease _craftEase = Ease.InElastic;
    [SerializeField] private float _shadowAnimationDuration = 0.3f;
    [SerializeField] private float _resultSpawnDuration = 0.5f;
    [SerializeField] private Ease _resultSpawnEase = Ease.OutBack;
    [SerializeField] private float _selectionFeedbackAnimationDuration = 0.15f;

    [Header("Line Settings")]
    [SerializeField] private int _lineSegments = 8;
    [SerializeField] private float _lineJitter = 0.03f;
    [SerializeField] private float _lineUpdateFrequency = 0.05f;

    // The preview of the machine, over the balls
    private const int GhostOrder = 5;

    /// <summary>
    /// A craft that plays its animation. It owns its balls, so the player can already select others.
    /// </summary>
    private class RunningCraft
    {
        public CraftRecipeSO recipe;
        public Vector3 center;
        public List<BallEntity> balls;
        public Tween completion;
    }

    private readonly List<BallEntity> _selectedBalls = new List<BallEntity>();
    private MachineEntity _selectedMachine;
    private HeldObjectWatcher _machineWatcher;
    private readonly List<RunningCraft> _runningCrafts = new List<RunningCraft>();
    private readonly Dictionary<BallEntity, HeldObjectWatcher> _lockedBalls = new Dictionary<BallEntity, HeldObjectWatcher>();
    private List<CraftArc> _activeLines = new List<CraftArc>();
    private bool _areLinesDirty;
    private bool _isCrafting;
    private GameObject _currentPreview;
    private CraftRecipeSO _currentMatchingRecipe;
    private CraftRecipeSO _previewedRecipe;
    private Color _initialDiscColor;
    private Tween _discRadiusTween;
    private GameObject _additionalPreviewInstance;
    private readonly Dictionary<Component, GameObject> _selectionFeedbacks = new Dictionary<Component, GameObject>();

    [Header("Orbit Preview Settings")]
    [SerializeField] private float _previewOrbitRadius = 1.2f;
    [SerializeField] private float _previewOrbitSpeed = 150f;
    [SerializeField] private float _previewTransitionDuration = 0.3f;
    [Tooltip("Push that spreads the balls of a craft that is canceled.")]
    [SerializeField] private float _cancelPushForce = 2f;

    private class OrbitBallState
    {
        public Vector3 startPosition;
        public float transitionProgress;
        public int assignedSlotIndex;
    }

    private readonly Dictionary<BallEntity, OrbitBallState> _orbitBallStates = new Dictionary<BallEntity, OrbitBallState>();
    private float _currentOrbitAngle;

    /// <summary>
    /// Gets all that the player can craft.
    /// </summary>
    public IReadOnlyList<CraftRecipeSO> Recipes => _recipes;

    /// <summary>
    /// Finds the recipe of a machine. Null when it cannot be crafted.
    /// </summary>
    /// <param name="machine">The prefab of the machine.</param>
    public static CraftRecipeSO FindRecipe(GameObject machine)
    {
        return Instance == null ? null : Instance._recipes.Find(recipe => recipe != null && recipe.resultPrefab == machine);
    }

    /// <summary>
    /// Finds the recipe of a machine from the name of its prefab. Null when it cannot be crafted.
    /// </summary>
    public static CraftRecipeSO FindRecipe(string machineName)
    {
        return Instance == null ? null : Instance._recipes.Find(recipe => recipe != null && recipe.resultPrefab != null && recipe.resultPrefab.name == machineName);
    }

    /// <summary>
    /// Gets how far from the center the balls of a right recipe turn. The journal shows them the same way.
    /// </summary>
    public float OrbitRadius => _previewOrbitRadius;

    /// <summary>
    /// Gets how fast they turn, in degrees per second.
    /// </summary>
    public float OrbitSpeed => _previewOrbitSpeed;

    /// <summary>
    /// Gets whether the craft mode is on, where the player selects balls.
    /// </summary>
    public bool IsCrafting => _isCrafting;

    private bool HasSelection => _selectedBalls.Count > 0 || _selectedMachine != null;

    // The ball that would improve the selected machine if the mode ended now
    private BallEntity UpgradeBall => _selectedMachine != null && _selectedBalls.Count == 1 && _selectedMachine.CanUpgradeWith(_selectedBalls[0]) ? _selectedBalls[0] : null;

    /// <summary>
    /// Tells if a ball is in the current selection. A ball already taken by a running craft is not.
    /// </summary>
    public bool IsBallSelected(BallEntity ball) => _selectedBalls.Contains(ball);

    /// <summary>
    /// Tells if the crafting system holds a ball, in the selection or in a running craft. Nothing else may take it.
    /// </summary>
    public bool OwnsBall(BallEntity ball) => _lockedBalls.ContainsKey(ball);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _initialDiscColor = _selectionDisc.Color;
        _selectionDisc.gameObject.SetActive(false);

        if (_additionalPreviewObject != null)
        {
            // If it's a prefab, instantiate it. If it's a scene object, this will duplicate it, which is usually fine if it's meant to be a template.
            _additionalPreviewInstance = Instantiate(_additionalPreviewObject, transform);
            _additionalPreviewInstance.SetActive(false);
        }
    }

    private void OnDisable()
    {
        while (_runningCrafts.Count > 0)
        {
            CancelCraft(_runningCrafts[0]);
        }
        if (HasSelection) ClearSelection();
        _isCrafting = false;
    }

    /// <summary>
    /// Handles the input toggle for crafting mode.
    /// </summary>
    public void OnCraftInput(bool isPressed)
    {
        if (isPressed) StartCrafting();
        else StopCrafting();
    }

    private void StartCrafting()
    {
        if (_isCrafting) return;
        _isCrafting = true;

        // A failed selection may still flash red: free its balls now
        if (HasSelection) ClearSelection();

        GameCursor.Instance?.SetMode(CursorMode.Craft);
    }

    private void StopCrafting()
    {
        if (!_isCrafting) return;
        _isCrafting = false;

        if (_currentMatchingRecipe != null)
        {
            ExecuteCraft();
        }
        else if (UpgradeBall != null)
        {
            ExecuteUpgrade();
        }
        else if (HasSelection)
        {
            FailCraft();
        }

        GameCursor.Instance?.SetMode(CursorMode.Normal);
    }

    private void Update()
    {
        if (!_isCrafting) return;

        UpdateDynamicCenter();
        ValidateSelectedBalls();
        UpdateLine();
        UpdatePreview();
        UpdateFeedbackPositions();
        UpdateOrbitPreview();
    }

    private void UpdateFeedbackPositions()
    {
        foreach (var kvp in _selectionFeedbacks)
        {
            kvp.Value.transform.position = kvp.Key.transform.position;
        }
    }

    private void UpdateDynamicCenter()
    {
        if (!HasSelection) return;

        // A selected machine stays in the center of the circle
        Vector2 centroid = Vector2.zero;
        if (_selectedMachine != null)
        {
            centroid = _selectedMachine.transform.position;
        }
        else
        {
            foreach (var ball in _selectedBalls)
            {
                centroid += (Vector2)ball.transform.position;
            }
            centroid /= _selectedBalls.Count;
        }

        // Smoothly move the disc to the centroid
        _selectionDisc.transform.position = Vector3.Lerp(_selectionDisc.transform.position, (Vector3)centroid, Time.deltaTime * 10f);
    }

    /// <summary>
    /// Lets go of a ball that the player drags out of the circle, or of the ball of a machine that is dragged away.
    /// The other balls do not move: they stay, even if the circle moves a little each time a ball is added.
    /// </summary>
    private void ValidateSelectedBalls()
    {
        for (int i = _selectedBalls.Count - 1; i >= 0; i--)
        {
            BallEntity ball = _selectedBalls[i];
            if (!ball.IsBeingDragged && _selectedMachine == null) continue;

            if (Vector2.Distance(ball.transform.position, _selectionDisc.transform.position) > _maxRadius)
            {
                DeselectBall(ball);
            }
        }
    }

    /// <summary>
    /// Takes a ball out of the current selection and makes it free again.
    /// </summary>
    public void DeselectBall(BallEntity ball)
    {
        if (!_selectedBalls.Contains(ball)) return;

        RemoveFromSelection(ball);
        Punch(ball, -0.1f, 0.2f);
    }

    /// <summary>
    /// Small jolt of a ball, from its normal size and back to it.
    /// </summary>
    private static void Punch(BallEntity ball, float strength, float duration)
    {
        ball.ResetShape();
        ball.transform.DOPunchScale(Vector3.one * strength, duration).SetTarget(ball);
    }

    private void RemoveFromSelection(BallEntity ball)
    {
        ClearOrbitPreview();
        _selectedBalls.Remove(ball);
        UnlockBall(ball);
        DespawnFeedback(ball);
        _areLinesDirty = true;
        CheckRecipes();

        if (!HasSelection)
        {
            ClearSelection();
        }
    }

    /// <summary>
    /// Takes a ball for the crafting system. It stays frozen, in the selection then in the craft, until it is unlocked.
    /// </summary>
    private void LockBall(BallEntity ball)
    {
        ball.Freeze();
        _lockedBalls.Add(ball, HeldObjectWatcher.Watch(ball, () => OnLockedBallLeft(ball)));
    }

    /// <summary>
    /// Gives a ball back to the game, at rest and with its normal look.
    /// </summary>
    private void UnlockBall(BallEntity ball)
    {
        ball.Free();
        _lockedBalls[ball].StopWatching();
        _lockedBalls.Remove(ball);
    }

    /// <summary>
    /// Called when a locked ball leaves the game (eaten, pooled or destroyed) before the crafting system is done with it.
    /// The selection goes on without it. A running craft misses an ingredient, so it is canceled.
    /// </summary>
    private void OnLockedBallLeft(BallEntity ball)
    {
        if (_selectedBalls.Contains(ball))
        {
            _orbitBallStates.Remove(ball);
            RemoveFromSelection(ball);
            return;
        }

        RunningCraft craft = _runningCrafts.Find(c => c.balls.Contains(ball));
        craft.balls.Remove(ball);
        UnlockBall(ball);
        CancelCraft(craft);
    }

    /// <summary>
    /// Called from GameInputManager when a click occurs during crafting.
    /// Handles toggling balls in/out of the crafting pool, and the machine to improve.
    /// </summary>
    public void OnClickSelection()
    {
        GameInputManager input = GameInputManager.Instance;
        BallEntity ball = input.FindClosestTarget<BallEntity>(input.GetCursorWorldPosition(), input.CursorActionRadius, _ballLayerMask);
        if (ball == null)
        {
            ToggleMachine(input.FindClosestTarget<MachineEntity>(input.GetCursorWorldPosition(), input.CursorActionRadius, ~0));
        }
        else if (_selectedBalls.Contains(ball))
        {
            DeselectBall(ball);
        }
        else
        {
            SelectBall(ball);
        }
    }

    /// <summary>
    /// Puts a machine in the center of the selection, in place of another one, or takes it out.
    /// </summary>
    private void ToggleMachine(MachineEntity machine)
    {
        if (machine == null || !machine.IsUpgradable) return;

        if (machine == _selectedMachine)
        {
            DeselectMachine();
            return;
        }

        // Only one ball improves a machine
        if (_selectedBalls.Count > 1 || !ReachesCircle(machine))
        {
            FlashRedAndShake();
            return;
        }

        if (_selectedMachine != null) LeaveMachine();
        _selectedMachine = machine;
        _machineWatcher = HeldObjectWatcher.Watch(machine, DeselectMachine);
        SpawnFeedback(machine);
        _areLinesDirty = true;
        CheckRecipes();
    }

    private void DeselectMachine()
    {
        LeaveMachine();
        _areLinesDirty = true;
        CheckRecipes();
        if (!HasSelection) ClearSelection();
    }

    private void LeaveMachine()
    {
        _selectedMachine.ShowUpgrade(null);
        _machineWatcher.StopWatching();
        DespawnFeedback(_selectedMachine);
        _selectedMachine = null;
    }

    /// <summary>
    /// Opens the circle on the first thing the player selects. The next ones must be inside.
    /// </summary>
    /// <returns>False if the thing is too far.</returns>
    private bool ReachesCircle(Component target)
    {
        Vector2 place = target.transform.position;
        if (HasSelection) return Vector2.Distance(_selectionDisc.transform.position, place) <= _maxRadius;

        StopDiscEffects();
        _selectionDisc.transform.position = place;
        _selectionDisc.gameObject.SetActive(true);
        _selectionDisc.Radius = 0;

        AnimateDiscRadius(_maxRadius, _radiusGrowthDuration, Ease.OutBack);
        CameraController.Instance?.ZoomOn(place, _maxRadius, _zoom, _zoomDuration);
        return true;
    }

    private void SelectBall(BallEntity ball)
    {
        // Already used by a running craft (even if a machine took the ball since), a machine or its own duplication
        if (OwnsBall(ball) || ball.IsProcessing) return;
        if (ball.IsUnmovable || ball.Behavior is FirstBallBehavior) return;
        if (ball.Behavior is OrangeBallBehavior orange && orange.IsJackpot) return;
        if (ball.Behavior is BlackBallBehavior black && black.EatenPoints > 0) return;
        if (ball.Behavior is BallShitBehavior shit && shit.Level > 0) return;

        if (!ReachesCircle(ball))
        {
            FlashRedAndShake();
            return;
        }

        // Only one ball improves a machine: the new one takes the place of the other
        if (_selectedMachine != null && _selectedBalls.Count > 0) DeselectBall(_selectedBalls[0]);

        ClearOrbitPreview();
        _selectedBalls.Add(ball);
        LockBall(ball);
        _areLinesDirty = true;

        Punch(ball, 0.2f, 0.2f);
        SpawnFeedback(ball);
        CheckRecipes();
    }

    /// <summary>
    /// Marks a selected ball or machine.
    /// </summary>
    private void SpawnFeedback(Component target)
    {
        GameObject feedback = Instantiate(_ballSelectionFeedbackPrefab, target.transform.position, Quaternion.identity, transform);
        feedback.transform.localScale = Vector3.zero;
        feedback.transform.DOScale(Vector3.one, _selectionFeedbackAnimationDuration).SetEase(Ease.OutBack).SetLink(feedback);
        _selectionFeedbacks.Add(target, feedback);
    }

    private void FlashRedAndShake()
    {
        StopDiscEffects();

        // Flash Red once
        DOTween.Sequence()
            .Append(DOTween.To(() => _selectionDisc.Color, x => _selectionDisc.Color = x, _failColor, 0.1f))
            .Append(DOTween.To(() => _selectionDisc.Color, x => _selectionDisc.Color = x, _initialDiscColor, 0.15f))
            .SetTarget(_selectionDisc)
            .SetLink(gameObject);

        // Random slight shake
        Vector2 randomDir = Random.insideUnitCircle.normalized * 0.15f;
        _selectionDisc.transform.DOPunchPosition((Vector3)randomDir, 0.25f, 10, 1f);
    }

    /// <summary>
    /// Stops the red flash and the shake of the disc.
    /// </summary>
    private void StopDiscEffects()
    {
        DOTween.Kill(_selectionDisc);
        DOTween.Kill(_selectionDisc.transform);
        _selectionDisc.Color = _initialDiscColor;
    }

    private void AnimateDiscRadius(float radius, float duration, Ease ease)
    {
        _discRadiusTween?.Kill();
        _discRadiusTween = DOTween.To(() => _selectionDisc.Radius, x => _selectionDisc.Radius = x, radius, duration)
            .SetEase(ease)
            .SetLink(gameObject);
    }

    private void HideDisc(float duration, Ease ease)
    {
        AnimateDiscRadius(0f, duration, ease);
        _discRadiusTween.OnComplete(() => _selectionDisc.gameObject.SetActive(false));
    }

    private void CheckRecipes()
    {
        _currentMatchingRecipe = _selectedMachine != null ? null
            : _recipes.Find(recipe => recipe != null && recipe.Matches(_selectedBalls) && IsAvailable(recipe));

        // The machine itself shows what the ball would change
        if (_selectedMachine != null) _selectedMachine.ShowUpgrade(UpgradeBall);
    }

    /// <summary>
    /// The recipe of a unique machine is closed as long as one is in the scene or being crafted.
    /// </summary>
    private bool IsAvailable(CraftRecipeSO recipe)
    {
        if (recipe.resultPrefab == null || !recipe.resultPrefab.TryGetComponent(out MachineEntity machine) || !machine.IsUnique) return true;
        if (_runningCrafts.Exists(craft => craft.recipe == recipe)) return false;

        foreach (MachineEntity other in FindObjectsByType<MachineEntity>(FindObjectsSortMode.None))
        {
            if (other.GetType() == machine.GetType()) return false;
        }
        return true;
    }

    private void UpdatePreview()
    {
        if (_previewedRecipe != _currentMatchingRecipe)
        {
            DestroyPreview();
            if (_currentMatchingRecipe != null) SpawnPreview(_currentMatchingRecipe);
        }

        if (_currentPreview == null) return;

        // Follow the selection disc (which is at the centroid)
        _currentPreview.transform.position = _selectionDisc.transform.position;
        if (_additionalPreviewInstance != null)
        {
            _additionalPreviewInstance.transform.position = _selectionDisc.transform.position;
        }
    }

    private void SpawnPreview(CraftRecipeSO recipe)
    {
        EntityLook look = EntityLook.Create(recipe.resultPrefab, null);
        look.TurnIntoGhost();
        look.Sort(0, GhostOrder);
        GameObject preview = look.gameObject;
        _currentPreview = preview;
        _previewedRecipe = recipe;

        look.Appear(_shadowAnimationDuration).OnComplete(() =>
        {
            // Subtle hover animation for the preview after appearing
            preview.transform.DOScale(1.05f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(preview);
        });

        if (_additionalPreviewInstance != null)
        {
            _additionalPreviewInstance.SetActive(true);
            _additionalPreviewInstance.transform.DOKill();
            _additionalPreviewInstance.transform.localScale = Vector3.zero;
            _additionalPreviewInstance.transform.DOScale(0.5f, _shadowAnimationDuration).SetEase(Ease.OutBack).SetLink(_additionalPreviewInstance);
        }
    }

    private void DestroyPreview()
    {
        if (_currentPreview == null) return;

        GameObject previewToDestroy = _currentPreview;
        _currentPreview = null;
        _previewedRecipe = null;

        previewToDestroy.transform.DOKill();
        previewToDestroy.transform.DOScale(0, _shadowAnimationDuration).SetEase(Ease.InBack).SetLink(previewToDestroy)
            .OnComplete(() => Destroy(previewToDestroy));

        if (_additionalPreviewInstance != null)
        {
            _additionalPreviewInstance.transform.DOKill();
            _additionalPreviewInstance.transform.DOScale(0, _shadowAnimationDuration).SetEase(Ease.InBack).SetLink(_additionalPreviewInstance)
                .OnComplete(() => _additionalPreviewInstance.SetActive(false));
        }
    }

    private void DespawnFeedback(Component target)
    {
        if (!_selectionFeedbacks.Remove(target, out GameObject feedback)) return;

        feedback.transform.DOKill();
        feedback.transform.DOScale(Vector3.zero, _selectionFeedbackAnimationDuration).SetEase(Ease.InBack).SetLink(feedback)
            .OnComplete(() => Destroy(feedback));
    }

    private void UpdateLine()
    {
        if (!_areLinesDirty) return;
        _areLinesDirty = false;

        // One line links a machine and its ball
        List<(Component, Component)> desiredPairs = new List<(Component, Component)>();
        if (_selectedMachine != null && _selectedBalls.Count > 0) desiredPairs.Add((_selectedMachine, _selectedBalls[0]));

        // Balls alone make a closed ring: by selection order, or around the circle in orbit preview to prevent diagonals/crossings
        List<BallEntity> ring = new List<BallEntity>(_selectedBalls);
        if (_orbitBallStates.Count > 0)
        {
            ring.Sort((a, b) => _orbitBallStates[a].assignedSlotIndex.CompareTo(_orbitBallStates[b].assignedSlotIndex));
        }

        if (ring.Count >= 2)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                desiredPairs.Add((ring[i], ring[(i + 1) % ring.Count]));
            }
        }

        List<CraftArc> linesToKeep = new List<CraftArc>();
        List<CraftArc> linesToDespawn = new List<CraftArc>();

        foreach (var arc in _activeLines)
        {
            bool stillDesired = false;
            for (int i = desiredPairs.Count - 1; i >= 0; i--)
            {
                var pair = desiredPairs[i];
                // Match symmetrically (interchangeable start/end) to keep line visual stability
                if ((arc.From == pair.Item1 && arc.To == pair.Item2) ||
                    (arc.From == pair.Item2 && arc.To == pair.Item1))
                {
                    stillDesired = true;
                    linesToKeep.Add(arc);
                    desiredPairs.RemoveAt(i);
                    break;
                }
            }

            if (!stillDesired)
            {
                linesToDespawn.Add(arc);
            }
        }

        // Animate out and destroy all lines that are no longer needed
        foreach (var arc in linesToDespawn)
        {
            arc.Despawn();
        }

        // Instantiate and spawn any new lines
        foreach (var pair in desiredPairs)
        {
            CraftArc arc = Instantiate(_craftArcPrefab, transform);
            arc.Setup(pair.Item1, pair.Item2, _lineSegments, _lineJitter, _lineUpdateFrequency);
            linesToKeep.Add(arc);
        }

        _activeLines = linesToKeep;
    }

    /// <summary>
    /// Moves the selected balls into a running craft and plays its animation.
    /// </summary>
    private void ExecuteCraft()
    {
        RunningCraft craft = new RunningCraft
        {
            recipe = _currentMatchingRecipe,
            center = _selectionDisc.transform.position,
            balls = new List<BallEntity>(_selectedBalls)
        };
        _runningCrafts.Add(craft);

        // The balls stay locked, but they leave the selection and its visuals
        ClearLines();
        DestroyPreview();
        foreach (var ball in craft.balls)
        {
            DespawnFeedback(ball);
        }
        _orbitBallStates.Clear();
        _selectedBalls.Clear();
        _currentMatchingRecipe = null;

        // Synchronized shrink animation
        HideDisc(_craftAnimationDuration, _craftEase);

        foreach (var ball in craft.balls)
        {
            GameInputManager.Instance?.ForceDrop(ball);
            ball.ResetShape();
            ball.transform.DOMove(craft.center, _craftAnimationDuration).SetEase(_craftEase);
            ball.transform.DOScale(0, _craftAnimationDuration).SetEase(_craftEase);
        }

        craft.completion = DOVirtual.DelayedCall(_craftAnimationDuration, () => CompleteCraft(craft), false).SetLink(gameObject);
    }

    /// <summary>
    /// Gives the selected ball to the selected machine, which plays its own animation.
    /// </summary>
    private void ExecuteUpgrade()
    {
        MachineEntity machine = _selectedMachine;
        BallEntity ball = UpgradeBall;
        GameInputManager.Instance?.ForceDrop(ball);
        ClearSelection();
        machine.Upgrade(ball);
    }

    /// <summary>
    /// Consumes the balls of a craft and spawns its result.
    /// </summary>
    private void CompleteCraft(RunningCraft craft)
    {
        _runningCrafts.Remove(craft);
        foreach (var ball in craft.balls)
        {
            UnlockBall(ball);
            BallPoolManager.Instance.ReleaseBall(ball);
        }

        GameObject result = Instantiate(craft.recipe.resultPrefab, craft.center, Quaternion.identity);

        // Bouncy spawn animation
        result.transform.localScale = Vector3.zero;
        result.transform.DOScale(1f, _resultSpawnDuration).SetEase(_resultSpawnEase);

        // Trigger monologue craft event
        OnCraftExecuted?.Invoke(craft.recipe);
    }

    /// <summary>
    /// Stops a craft before its result appears and frees its balls.
    /// </summary>
    private void CancelCraft(RunningCraft craft)
    {
        _runningCrafts.Remove(craft);
        craft.completion.Kill();
        foreach (var ball in craft.balls)
        {
            UnlockBall(ball);
            PushOut(ball, craft.center);
        }
    }

    private void FailCraft()
    {
        // Failure: Flash red and unlock balls
        StopDiscEffects();
        DOTween.To(() => _selectionDisc.Color, x => _selectionDisc.Color = x, _failColor, 0.1f)
            .SetLoops(4, LoopType.Yoyo)
            .SetTarget(_selectionDisc)
            .SetLink(gameObject)
            .OnComplete(ClearSelection);
    }

    /// <summary>
    /// Frees the selected balls and hides everything that shows the selection.
    /// </summary>
    private void ClearSelection()
    {
        ClearOrbitPreview();
        ClearLines();
        DestroyPreview();
        if (_selectedMachine != null) LeaveMachine();

        foreach (var ball in _selectedBalls)
        {
            UnlockBall(ball);
            DespawnFeedback(ball);
        }
        _selectedBalls.Clear();
        _currentMatchingRecipe = null;

        StopDiscEffects();
        HideDisc(0.3f, Ease.InSine);
    }

    /// <summary>
    /// Determines if the start of a craft line should be treated as the anchor of its animation. The machine of an upgrade always is.
    /// </summary>
    public bool DetermineAnchorOnStart(Component start, Component end)
    {
        if (start is MachineEntity) return true;

        int startIndex = _selectedBalls.IndexOf((BallEntity)start);
        int endIndex = _selectedBalls.IndexOf(end as BallEntity);

        // The ball that stays selected holds the line. When both do, it is the one selected first.
        return endIndex < 0 || (startIndex >= 0 && startIndex < endIndex);
    }

    private void ClearLines()
    {
        foreach (var arc in _activeLines)
        {
            arc.Despawn();
        }
        _activeLines.Clear();
    }

    private void UpdateOrbitPreview()
    {
        bool shouldOrbit = _currentMatchingRecipe != null && _selectedBalls.Count >= 2 && !_selectedBalls.Exists(b => b.IsBeingDragged);
        if (!shouldOrbit)
        {
            ClearOrbitPreview();
            return;
        }

        _currentOrbitAngle += _previewOrbitSpeed * Time.deltaTime;

        if (_orbitBallStates.Count == 0)
        {
            StartOrbitPreview();
        }

        foreach (var kvp in _orbitBallStates)
        {
            OrbitBallState state = kvp.Value;
            state.transitionProgress = Mathf.Min(1f, state.transitionProgress + Time.deltaTime / _previewTransitionDuration);

            // Move ball smoothly
            Vector3 targetOrbitPos = GetOrbitSlotPosition(state.assignedSlotIndex);
            kvp.Key.transform.position = Vector3.Lerp(state.startPosition, targetOrbitPos, state.transitionProgress);
        }
    }

    /// <summary>
    /// Gives each selected ball its slot on the orbit circle.
    /// </summary>
    private void StartOrbitPreview()
    {
        int count = _selectedBalls.Count;
        Vector2[] ballPositions = new Vector2[count];
        Vector2[] slotPositions = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            ballPositions[i] = _selectedBalls[i].transform.position;
            slotPositions[i] = GetOrbitSlotPosition(i);
        }
        int[] assignments = CraftSlots.Assign(ballPositions, slotPositions, _selectionDisc.transform.position);

        for (int i = 0; i < count; i++)
        {
            BallEntity ball = _selectedBalls[i];
            _orbitBallStates.Add(ball, new OrbitBallState
            {
                startPosition = ball.transform.position,
                transitionProgress = 0f,
                assignedSlotIndex = assignments[i]
            });
            Punch(ball, 0.15f, 0.25f);
        }
        _areLinesDirty = true;
    }

    /// <summary>
    /// Position of a slot on the orbit circle, which turns around the selection disc.
    /// </summary>
    private Vector3 GetOrbitSlotPosition(int slotIndex)
    {
        float angle = _currentOrbitAngle + (slotIndex * 360f / _selectedBalls.Count);
        return _selectionDisc.transform.position + Quaternion.Euler(0, 0, angle) * Vector3.right * _previewOrbitRadius;
    }

    /// <summary>
    /// Stops the orbit. The balls stay where they are, frozen.
    /// </summary>
    private void ClearOrbitPreview()
    {
        if (_orbitBallStates.Count == 0) return;

        _orbitBallStates.Clear();
        _areLinesDirty = true;
    }

    /// <summary>
    /// Pushes a ball of a canceled craft away from the center, where they were all going.
    /// </summary>
    private void PushOut(BallEntity ball, Vector2 center)
    {
        Vector2 pushDir = ((Vector2)ball.transform.position - center).normalized;
        if (pushDir.sqrMagnitude < 0.001f)
        {
            pushDir = Random.insideUnitCircle.normalized;
        }
        ball.Passport.ApplyImpulse(pushDir * _cancelPushForce, PhysicsPriority.Behavior);
    }
}
