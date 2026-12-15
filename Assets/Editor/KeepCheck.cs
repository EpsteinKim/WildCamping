using UnityEditor;
using UnityEngine;

/// Builds the world and a hidden player for `-framecheck <folder> 4`: credits, notebook, letting fish go, light on hands and fish.
public static class KeepCheck
{
    public static void Build()
    {
        WorldBuilder.Build();
        Player();
    }

    public static void Player()
    {
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Lake.unity" }, "Builds/Keep.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "KEEP PLAYER BUILT" : "KEEP PLAYER FAILED");
    }
}
