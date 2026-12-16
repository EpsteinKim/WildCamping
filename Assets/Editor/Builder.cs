using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Builder
{
    public static void Mac() => Build(BuildOptions.None);

    /// Can time every pass, but runs a little slower. For bench.sh -d.
    public static void Dev() => Build(BuildOptions.Development);

    static void Build(BuildOptions options)
    {
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/WildCamping.app", BuildTarget.StandaloneOSX, options).summary;
        Debug.Log(result.result == BuildResult.Succeeded ? $"PLAYER BUILT {result.totalSize >> 20} MB" : "PLAYER FAILED");
    }
}
