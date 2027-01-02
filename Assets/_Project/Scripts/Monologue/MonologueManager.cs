using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Triggers the monologues when their conditions are met, and spawns the First Ball, the Black Hole and the Shop at their story moment.
/// </summary>
public class MonologueManager : MonoBehaviour
{
    /// <summary>
    /// Gets the manager of the current scene.
    /// </summary>
    public static MonologueManager Instance { get; private set; }

    [Header("UI Reference")]
    [SerializeField] private MonologueUI monologueUI;

    [Header("Monologue Events Database")]
    [SerializeField] [Tooltip("All dialogue/monologue events that can be evaluated automatically based on conditions.")]
    private List<MonologueEventSO> monologueEvents = new List<MonologueEventSO>();

    [Header("Evaluation Settings")]
    [SerializeField] [Tooltip("How often (in seconds) the system checks the ball counts on the board.")]
    private float ballCountCheckInterval = 1f;
    [SerializeField] [Tooltip("How often (in seconds) the system rolls for random playtime monologues.")]
    private float randomCheckInterval = 15f;

    [Header("Event Prefabs and Data")]
    [SerializeField]
    [Tooltip("The prefab of the Black Hole to spawn.")]
    private GameObject _blackHolePrefab;

    [SerializeField]
    [Tooltip("The prefab of the Shop to spawn.")]
    private GameObject _shopPrefab;

    [SerializeField]
    [Tooltip("The prefab of the First Ball to spawn.")]
    private GameObject _firstBallPrefab;

    [SerializeField]
    [Tooltip("The monologue event that triggers the Black Hole spawn.")]
    private MonologueEventSO _blackHoleStartEvent;

    [Header("Event Delays")]
    [SerializeField]
    [Tooltip("Delay in seconds between the welcome monologue trigger and the First Ball spawn.")]
    private float _firstBallSpawnDelay = 0.5f;

    [SerializeField]
    [Tooltip("Delay in seconds between the 10-balls monologue trigger and the Black Hole spawn.")]
    private float _blackHoleSpawnDelay = 0f;

    [SerializeField]
    [Tooltip("Delay in seconds between the 20-points monologue trigger and the Shop spawn.")]
    private float _shopSpawnDelay = 1f;

    [Header("Shop Spawn")]
    [SerializeField]
    [Tooltip("Safety margin added to the Black Hole attraction range when spawning the Shop.")]
    private float _shopSpawnSafetyMargin = 1.5f;

    private bool _hasTriggered20PointsEvent = false;
    private bool _hasGivenFirstBall;

    // Runtime state tracking
    private readonly HashSet<MonologueEventSO> _triggeredEvents = new HashSet<MonologueEventSO>();
    private readonly HashSet<MonologueEventSO> _metBallRequirements = new HashSet<MonologueEventSO>();

    // Lines whose condition is there, and that wait for a calm moment
    private readonly List<MonologueEventSO> _due = new List<MonologueEventSO>();
    private const float LongDelay = 5f; // A line that waits longer teaches a key
    private const int ShopPoints = 20;

    /// <summary>
    /// Sets the singleton and finds the monologue panel if it is not assigned.
    /// </summary>
    private void Awake()
    {
        // Setup Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        gameObject.AddComponent<NothingVoice>();

        // Auto-find MonologueUI in the scene if not set
        if (monologueUI == null)
        {
            monologueUI = FindAnyObjectByType<MonologueUI>();
            if (monologueUI == null)
            {
                Debug.LogWarning("MonologueManager: MonologueUI component not found in the scene.");
            }
        }
    }

    /// <summary>
    /// Starts the periodic checks and the monologues of the game start.
    /// </summary>
    private void Start()
    {
        // Initialize evaluations
        StartCoroutine(Co_CheckBallCounts());
        StartCoroutine(Co_RandomPlaytimeCheck());
        
        CraftingManager.OnCraftExecuted += OnCraftExecuted;

        // Trigger GameStart monologues
        TriggerGameStartMonologues();
    }

    /// <summary>
    /// Stops listening to the crafts.
    /// </summary>
    private void OnDestroy()
    {
        CraftingManager.OnCraftExecuted -= OnCraftExecuted;
    }

    /// <summary>
    /// Triggers a monologue event immediately.
    /// </summary>
    /// <param name="monologueEvent">The scriptable object representing the monologue event.</param>
    public void TriggerMonologue(MonologueEventSO monologueEvent)
    {
        if (monologueEvent == null)
        {
            Debug.LogWarning("MonologueManager: Triggered monologue event is null.");
            return;
        }

        MonologueLine line = monologueEvent.GetLine();
        bool isYoung = NothingVoice.Instance != null && !NothingVoice.Instance.TalksWell && !string.IsNullOrEmpty(line.young);
        TriggerMonologueDirect(isYoung ? line.young : line.text, line.exposureTime);
    }

    /// <summary>
    /// Displays a monologue line directly with the specified text and exposure time.
    /// </summary>
    /// <param name="text">The raw text to display.</param>
    /// <param name="exposureTime">The duration to keep the text on screen after typing finishes.</param>
    /// <param name="topic">What the line is about. See Forget.</param>
    public void TriggerMonologueDirect(string text, float exposureTime, object topic = null)
    {
        if (monologueUI == null)
        {
            Debug.LogError("MonologueManager: Cannot show monologue because MonologueUI is missing from the scene!");
            return;
        }

        monologueUI.ShowLine(Words.In(text), exposureTime, topic);
    }

    /// <summary>
    /// Writes a line next to the thing it is about, or at its usual place when the player cannot see the thing.
    /// </summary>
    /// <param name="thing">Null for a line about nothing in the zone.</param>
    public void SayOn(Component thing, string text, float exposureTime, object topic = null)
    {
        // The same words next to a thing, then at the usual place, look like a mistake
        string line = Words.In(text);
        bool isAgain = _placed.TryGetValue(line, out (float time, bool isOnThing) last) && Time.time - last.time < RepeatPause;
        if (isAgain && thing != null && !last.isOnThing) return;

        bool isOnThing = thing != null && monologueUI != null && monologueUI.ShowOn(thing, line, exposureTime, topic);
        if (!isOnThing)
        {
            if (isAgain && last.isOnThing) return;
            TriggerMonologueDirect(text, exposureTime, topic);
        }
        _placed[line] = (Time.time, isOnThing);
    }

    private const float RepeatPause = 120f;

    // When each line about a thing was said, and if it was next to the thing
    private readonly Dictionary<string, (float time, bool isOnThing)> _placed = new Dictionary<string, (float, bool)>();

    /// <summary>
    /// Makes Nothing say a short word at once, for what cannot wait. See MonologueUI.Say.
    /// </summary>
    public void Say(string text, float exposureTime, object topic = null)
    {
        if (monologueUI != null) monologueUI.Say(Words.In(text), exposureTime, topic);
    }

    /// <summary>
    /// Drops the lines about something that is over.
    /// </summary>
    public void Forget(object topic)
    {
        if (monologueUI != null) monologueUI.Forget(topic);
    }

    /// <summary>
    /// Whether Nothing is writing a line, or has others to write.
    /// </summary>
    public bool IsSpeaking => monologueUI != null && monologueUI.IsSpeaking;

    /// <summary>
    /// Whether a line is on the screen, or about to be.
    /// </summary>
    public bool IsShowing => monologueUI != null && monologueUI.IsShowing;

    /// <summary>
    /// Seconds since the last line of Nothing left, wherever it came from.
    /// </summary>
    public float QuietTime { get; private set; }

    private void Update() => QuietTime = IsShowing ? 0f : QuietTime + Time.deltaTime;

    /// <summary>
    /// Nothing is the Black Hole: it says nothing before it is there, whole.
    /// </summary>
    private static bool HasVoice
    {
        get
        {
            BlackHole hole = FindAnyObjectByType<BlackHole>();
            return hole != null && !hole.IsAppearing;
        }
    }

    /// <summary>
    /// The first words of Nothing, once it is born.
    /// </summary>
    private IEnumerator Co_SayFirstWords(MonologueEventSO words)
    {
        while (!HasVoice) yield return null;
        TriggerMonologue(words);
    }

    // --- EVALUATION UTILITIES ---

    /// <summary>
    /// Tells if this event can still trigger.
    /// </summary>
    private bool ShouldEvaluate(MonologueEventSO mEvent)
    {
        if (mEvent == null) return false;
        if (mEvent.TriggerOnlyOnce && _triggeredEvents.Contains(mEvent) || _due.Contains(mEvent)) return false;
        return true;
    }

    // --- GAME START EVALUATION ---
    /// <summary>
    /// Schedules every monologue of the game start.
    /// </summary>
    private void TriggerGameStartMonologues()
    {
        foreach (var mEvent in monologueEvents)
        {
            if (mEvent == null || mEvent.ConditionType != MonologueConditionType.GameStart) continue;
            if (!ShouldEvaluate(mEvent)) continue;

            StartCoroutine(Co_TriggerAfterDelay(mEvent));
        }
    }

    /// <summary>
    /// Triggers a monologue of the game start after its delay, then the First Ball.
    /// </summary>
    private IEnumerator Co_TriggerAfterDelay(MonologueEventSO mEvent)
    {
        yield return new WaitForSeconds(mEvent.StartDelay);

        // Double check condition in case it triggered via another pathway during the delay
        if (ShouldEvaluate(mEvent))
        {
            if (HasVoice) TriggerMonologue(mEvent);
            _triggeredEvents.Add(mEvent);

            // Welcome event logic: spawn FirstBall
            if (mEvent.ConditionType == MonologueConditionType.GameStart)
            {
                if (_firstBallSpawnDelay > 0f)
                {
                    StartCoroutine(Co_SpawnFirstBallAfterDelay(_firstBallSpawnDelay));
                }
                else
                {
                    SpawnFirstBall();
                }
            }
        }
    }

    // --- BALL COUNT EVALUATION ---
    /// <summary>
    /// Checks the ball and point conditions at a fixed interval.
    /// </summary>
    private IEnumerator Co_CheckBallCounts()
    {
        var wait = new WaitForSeconds(ballCountCheckInterval);
        while (true)
        {
            yield return wait;

            bool hasVoice = HasVoice;
            foreach (var mEvent in monologueEvents)
            {
                if (mEvent == null) continue;
                if (!ShouldEvaluate(mEvent)) continue;

                // The others wait for the Black Hole
                bool isBirth = mEvent == _blackHoleStartEvent || mEvent.name == "BlackHoleStart";
                if (!hasVoice && !isBirth) continue;

                if (mEvent.ConditionType == MonologueConditionType.BallCount)
                {
                    bool currentlyMet = AreBallRequirementsMet(mEvent);
                    bool previouslyMet = _metBallRequirements.Contains(mEvent);

                    // Trigger on positive transition (not-met -> met)
                    if (currentlyMet && !previouslyMet)
                    {
                        // 10 balls event (represented by BlackHoleStart) triggers the Black Hole spawn
                        if (!isBirth) _due.Add(mEvent);
                        else
                        {
                            _triggeredEvents.Add(mEvent);
                            StartCoroutine(Co_SayFirstWords(mEvent));
                            if (_blackHoleSpawnDelay > 0f)
                            {
                                StartCoroutine(Co_SpawnBlackHoleAfterDelay(_blackHoleSpawnDelay));
                            }
                            else
                            {
                                SpawnBlackHole();
                            }
                        }
                    }

                    if (currentlyMet)
                    {
                        _metBallRequirements.Add(mEvent);
                    }
                    else
                    {
                        _metBallRequirements.Remove(mEvent);
                    }
                }
                else if (mEvent.ConditionType == MonologueConditionType.PointsCount)
                {
                    // What is about the shop comes with it
                    bool isTime = mEvent.RequiredPoints < ShopPoints || _hasTriggered20PointsEvent;
                    if (isTime && IncrementManager.Instance != null && IncrementManager.Instance.Points >= mEvent.RequiredPoints) _due.Add(mEvent);
                }
            }

            // The player first learns the keys, then something else comes out of the ground
            if (!_hasTriggered20PointsEvent && IncrementManager.Instance != null && IncrementManager.Instance.Points >= ShopPoints && !_due.Exists(line => line.StartDelay > LongDelay))
            {
                _hasTriggered20PointsEvent = true;
                RequestShopSpawn();
            }
            SayDue();
        }
    }

    /// <summary>
    /// Says the next line that waits, once Nothing was quiet for as long as it needs. Start Delay is that time, in seconds.
    /// A line about a key never comes while something wants to come out of the ground.
    /// </summary>
    private void SayDue()
    {
        if (_due.Count == 0 || !HasVoice) return;

        MonologueEventSO next = _due[0];
        if (QuietTime < next.StartDelay) return;
        if (next.StartDelay > LongDelay && RainbowBirth.Current != null) return;

        _due.RemoveAt(0);
        _triggeredEvents.Add(next);
        TriggerMonologue(next);
    }

    /// <summary>
    /// Tells if enough balls of each required type are in the game.
    /// </summary>
    private bool AreBallRequirementsMet(MonologueEventSO mEvent)
    {
        var requirements = mEvent.BallRequirements;
        if (requirements == null || requirements.Length == 0) return false;

        foreach (var req in requirements)
        {
            if (req.ballData == null) continue;

            int activeCount = GetActiveBallCount(req.ballData.id);
            if (activeCount < req.requiredCount)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Counts the balls of one type that are in the game.
    /// </summary>
    private int GetActiveBallCount(string ballId)
    {
        return BallPoolManager.Instance != null ? BallPoolManager.Instance.GetActiveBallCount(ballId) : 0;
    }

    // --- CRAFTING EVALUATION ---
    /// <summary>
    /// Triggers the monologues that wait for this craft. Before the Black Hole, they wait for the next one.
    /// </summary>
    private void OnCraftExecuted(CraftRecipeSO recipe)
    {
        if (!HasVoice) return;

        foreach (var mEvent in monologueEvents)
        {
            if (mEvent == null || mEvent.ConditionType != MonologueConditionType.CraftCompleted) continue;
            if (!ShouldEvaluate(mEvent)) continue;

            // Trigger if target recipe matches (or if target recipe is null, meaning "any craft")
            if (mEvent.TargetRecipe == null || mEvent.TargetRecipe == recipe)
            {
                // Nothing will play with this one instead
                if (!NothingGames.PlaysWith(recipe.resultPrefab.name)) TriggerMonologue(mEvent);
                _triggeredEvents.Add(mEvent);
            }
        }
    }

    // --- RANDOM PLAYTIME EVALUATION ---
    /// <summary>
    /// Tries the random monologues at a fixed interval.
    /// </summary>
    private IEnumerator Co_RandomPlaytimeCheck()
    {
        var wait = new WaitForSeconds(randomCheckInterval);
        while (true)
        {
            yield return wait;
            if (!HasVoice) continue;

            foreach (var mEvent in monologueEvents)
            {
                if (mEvent == null || mEvent.ConditionType != MonologueConditionType.RandomPlaytime) continue;
                if (!ShouldEvaluate(mEvent)) continue;

                if (Random.value <= mEvent.TriggerChance)
                {
                    TriggerMonologue(mEvent);
                    _triggeredEvents.Add(mEvent);
                    
                    // Break so we only trigger one random event at a time to prevent overlapping voices
                    break;
                }
            }
        }
    }

    /// <summary>
    /// The nightmare will give the First Ball itself: the welcome must not.
    /// </summary>
    public void HoldFirstBall() => _hasGivenFirstBall = true;

    /// <summary>
    /// Gives the First Ball at once, already whole: the light of the nightmare turned into it.
    /// </summary>
    public void GiveFirstBall()
    {
        _hasGivenFirstBall = true;
        if (_firstBallPrefab != null) Instantiate(_firstBallPrefab, Vector3.zero, Quaternion.identity);
    }

    /// <summary>
    /// Spawns the First Ball at (0,0,0), out of nothing.
    /// </summary>
    private void SpawnFirstBall()
    {
        if (_hasGivenFirstBall) return;

        if (_firstBallPrefab == null)
        {
            Debug.LogError("MonologueManager: Cannot spawn First Ball because _firstBallPrefab is missing.");
            return;
        }

        Instantiate(_firstBallPrefab, Vector3.zero, Quaternion.identity).GetComponent<BallEntity>().Appear();
    }

    /// <summary>
    /// Lets the Black Hole be born at Vector3.zero. There is never a second one.
    /// </summary>
    private void SpawnBlackHole()
    {
        if (_blackHolePrefab == null)
        {
            Debug.LogError("MonologueManager: Black Hole prefab is not assigned.");
            return;
        }

        // Avoid spawning multiple Black Holes
        if (FindAnyObjectByType<BlackHole>() != null)
        {
            Debug.LogWarning("MonologueManager: A Black Hole already exists in the scene.");
            return;
        }

        Instantiate(_blackHolePrefab, Vector3.zero, Quaternion.identity).GetComponent<BlackHole>().Appear();
    }

    /// <summary>
    /// Triggers the Shop spawn sequence with the configured delay and animation, when 20 points are reached.
    /// Exposes a public interface for spawning the Shop after Black Hole implosions/explosions.
    /// </summary>
    public void RequestShopSpawn()
    {
        StartCoroutine(Co_SpawnShopAfterDelay(_shopSpawnDelay));
    }

    /// <summary>
    /// Coroutine to put the Shop under the ground after a delay: the player helps it out. See RainbowBirth.
    /// </summary>
    private IEnumerator Co_SpawnShopAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (_shopPrefab == null)
        {
            Debug.LogError("MonologueManager: Shop prefab is not assigned.");
            yield break;
        }

        // Avoid spawning multiple Shops
        if (FindAnyObjectByType<Shop>() != null || RainbowBirth.Current != null)
        {
            Debug.LogWarning("MonologueManager: A Shop already exists in the scene.");
            yield break;
        }

        // Choose a random position on a circle around Vector3.zero, ensuring it is outside the black hole attraction range
        float spawnRadius = 6f;
        BlackHole bh = FindAnyObjectByType<BlackHole>();
        if (bh != null)
        {
            float bhPhysicsRange = bh.GRadius;
            BlackHolePhysics physics = bh.GetComponent<BlackHolePhysics>();
            if (physics != null)
            {
                bhPhysicsRange += physics.AttractRadiusOffset;
            }
            else
            {
                bhPhysicsRange += 2f;
            }
            float safeMinRadius = bhPhysicsRange + _shopSpawnSafetyMargin;
            if (spawnRadius < safeMinRadius)
            {
                spawnRadius = safeMinRadius;
            }
        }

        Vector2 randomDir = UnityEngine.Random.insideUnitCircle.normalized;
        Vector3 spawnPosition = (Vector3)(randomDir * spawnRadius);

        // Ensure the spawn position is strictly within the GameZone boundaries
        if (GameZone.Instance != null)
        {
            float margin = 1.0f; // Safe margin for the Shop radius
            spawnPosition.x = Mathf.Clamp(spawnPosition.x, GameZone.Instance.MinX + margin, GameZone.Instance.MaxX - margin);
            spawnPosition.y = Mathf.Clamp(spawnPosition.y, GameZone.Instance.MinY + margin, GameZone.Instance.MaxY - margin);
        }

        RainbowBirth.Begin(Instantiate(_shopPrefab, spawnPosition, Quaternion.identity));
    }

    /// <summary>
    /// Coroutine to spawn the First Ball after a delay.
    /// </summary>
    private IEnumerator Co_SpawnFirstBallAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SpawnFirstBall();
    }

    /// <summary>
    /// Coroutine to spawn the Black Hole after a delay.
    /// </summary>
    private IEnumerator Co_SpawnBlackHoleAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SpawnBlackHole();
    }

    #region Save/Load State Restoration
    /// <summary>
    /// Restores which events already happened, from a save.
    /// </summary>
    public void RestoreState(List<string> triggeredEventNames, bool hasTriggered20PointsEvent)
    {
        _hasTriggered20PointsEvent = hasTriggered20PointsEvent;
        _triggeredEvents.Clear();
        _due.Clear();

        if (triggeredEventNames != null)
        {
            foreach (var name in triggeredEventNames)
            {
                MonologueEventSO mEvent = monologueEvents.Find(e => e != null && e.name == name);
                if (mEvent != null)
                {
                    _triggeredEvents.Add(mEvent);
                }
            }
        }
    }

    /// <summary>
    /// Gets the names of the events that already happened, for the save.
    /// </summary>
    public List<string> GetTriggeredEventNames()
    {
        List<string> list = new List<string>();
        foreach (var mEvent in _triggeredEvents)
        {
            if (mEvent != null)
            {
                list.Add(mEvent.name);
            }
        }
        return list;
    }

    /// <summary>
    /// Gets whether the Shop spawn at 20 points already happened, for the save.
    /// </summary>
    public bool HasTriggered20PointsEvent => _hasTriggered20PointsEvent;
    #endregion
}
