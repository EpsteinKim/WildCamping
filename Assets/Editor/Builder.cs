using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Builder
{
    /// The world and then the game from it, in one Unity turn instead of two.
    public static void All()
    {
        WorldBuilder.Build();
        Mac();
    }

    public static void Mac()
    {
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/WildCamping.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == BuildResult.Succeeded ? $"PLAYER BUILT {result.totalSize >> 20} MB" : "PLAYER FAILED");
    }
}
