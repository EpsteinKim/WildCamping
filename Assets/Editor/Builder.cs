using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Builder
{
    public static void Mac()
    {
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/WildCamping.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == BuildResult.Succeeded ? $"PLAYER BUILT {result.totalSize >> 20} MB" : "PLAYER FAILED");
    }
}
