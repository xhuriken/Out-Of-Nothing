using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the factory map alone, without touching the scenes of the real build.
/// </summary>
public static class StressBuild
{
    public const string ScenePath = "Assets/_Project/Tests/Stress/StressFactories.unity";
    private const string OutputPath = "Builds/StressFactories/StressFactories.exe";

    [MenuItem("Tools/Stress/Build Factory Map")]
    public static void BuildFactoryMap()
    {
        BuildReport report = BuildPipeline.BuildPlayer(new[] { ScenePath }, OutputPath, BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("The stress build failed, see the errors above.");

        Debug.Log($"Stress build ready: {OutputPath} ({report.summary.totalSize / 1024 / 1024} MB)");
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(OutputPath);
    }
}
