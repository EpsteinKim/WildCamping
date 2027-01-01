using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// Which of the project's shaders the SRP Batcher takes, and why not (the reason the shader's inspector shows): one it does not take falls out of the batched drawing.
public static class BatcherCheck
{
    public static void Run()
    {
        var code = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", BindingFlags.NonPublic | BindingFlags.Static);
        var reason = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityIssueReason", BindingFlags.NonPublic | BindingFlags.Static);
        foreach (var path in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            var m = new Material(shader); // compiled for the pipeline first: otherwise "Not initialized"
            for (int p = 0; p < m.passCount; p++) ShaderUtil.CompilePass(m, p, true);
            int c = (int)code.Invoke(null, new object[] { shader, 0 });
            Debug.Log($"BATCHER {shader.name}: {(c == 0 ? "ok" : reason.Invoke(null, new object[] { shader, 0, c }))}");
        }
        Debug.Log("BATCHER DONE");
    }
}
