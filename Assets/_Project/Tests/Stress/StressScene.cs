using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base of the scenes made to measure the game under load: builds a world, then shows what a frame costs.
/// Outside the editor the numbers also go to the player log, so a long run can be read afterwards.
/// </summary>
public abstract class StressScene : MonoBehaviour
{
    private const float MeasureDuration = 0.5f;
    private const float LogPeriod = 10f;

    private readonly List<MachineEntity> _spawnedMachines = new List<MachineEntity>();
    private float _measureTime;
    private int _measureFrames;
    private float _worstFrame;
    private float _nextLogTime;
    private string _report = string.Empty;

    /// <summary>
    /// Creates the balls and the machines of the scene.
    /// </summary>
    protected abstract void Build();

    /// <summary>
    /// Draws the settings of the scene in the panel.
    /// </summary>
    protected abstract void DrawSettings();

    private void Start()
    {
        if (!Application.isEditor)
        {
            // Vertical sync would hide the real cost of a frame, and a long run must go on behind other windows
            QualitySettings.vSyncCount = 0;
            Application.runInBackground = true;
        }
        Respawn();
    }

    private void Update()
    {
        _measureFrames++;
        _measureTime += Time.unscaledDeltaTime;
        _worstFrame = Mathf.Max(_worstFrame, Time.unscaledDeltaTime);
        if (_measureTime < MeasureDuration) return;

        _report = $"{_measureTime / _measureFrames * 1000f:F1} ms per frame, worst {_worstFrame * 1000f:F1} ms\n{DescribeWorld()}";
        _measureFrames = 0;
        _measureTime = 0f;
        _worstFrame = 0f;

        if (Application.isEditor || Time.unscaledTime < _nextLogTime) return;
        _nextLogTime = Time.unscaledTime + LogPeriod;
        Debug.Log($"[Stress] {Time.unscaledTime:F0} s: {_report.Replace("\n", ", ")}");
    }

    /// <summary>
    /// Clears the world and builds it again with the current settings.
    /// </summary>
    [ContextMenu("Respawn")]
    public void Respawn()
    {
        Clear();
        Build();
    }

    private void Clear()
    {
        foreach (MachineEntity machine in _spawnedMachines)
        {
            if (machine != null) Destroy(machine.gameObject);
        }
        _spawnedMachines.Clear();

        // Machines also create balls, so take every active ball of the scene
        foreach (BallEntity ball in FindObjectsByType<BallEntity>(FindObjectsSortMode.None))
        {
            BallPoolManager.Instance.ReleaseBall(ball);
        }
    }

    protected void SpawnMachine(MachineEntity prefab, Vector2 position, float angle = 0f)
    {
        _spawnedMachines.Add(Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle), transform));
    }

    /// <summary>
    /// Text shown under the frame time.
    /// </summary>
    protected virtual string DescribeWorld()
    {
        int consumers = 0;
        int powered = 0;
        foreach (MachineEntity machine in _spawnedMachines)
        {
            if (machine is not IEnergyConsumer) continue;
            consumers++;
            if (machine.CurrentEnergy > 0f) powered++;
        }
        return $"{powered} / {consumers} machines powered";
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10f, 10f, 280f, 260f), GUI.skin.box);
        DrawSettings();
        if (GUILayout.Button("Respawn")) Respawn();
        GUILayout.Label(_report);
        GUILayout.EndArea();
    }

    protected static int Slider(string label, int value, int min, int max)
    {
        GUILayout.Label($"{label}: {value}");
        return Mathf.RoundToInt(GUILayout.HorizontalSlider(value, min, max));
    }
}
