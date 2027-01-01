using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// Which of our shaders the SRP Batcher takes, asked of Unity itself: Tools/unity.sh SrpCheck.Run "SRP CHECKED". Writes Logs/srp-check.txt:
/// for every pass of every shader in Assets/Shaders, Unity's compatibility code and its reason.
public static class SrpCheck
{
    public static void Run()
    {
        var flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var methods = typeof(ShaderUtil).GetMethods(flags).Where(m => m.Name.Contains("SRPBatcher")).ToArray();
        var text = new System.Text.StringBuilder();
        foreach (var m in methods) text.AppendLine("method " + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ") -> " + m.ReturnType.Name);
        var code = methods.FirstOrDefault(m => m.Name == "GetSRPBatcherCompatibilityCode");
        var why = methods.FirstOrDefault(m => m.Name == "GetSRPBatcherCompatibilityIssueReason");
        foreach (var path in Directory.GetFiles("Assets/Shaders", "*.shader").OrderBy(p => p))
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); // the compatibility is known once it is compiled
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            // A material of it drawn once, so that its variants are compiled for this platform.
            var mat = new Material(shader);
            var cam = new GameObject("srp").AddComponent<Camera>();
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.GetComponent<Renderer>().sharedMaterial = mat;
            quad.transform.position = cam.transform.position + cam.transform.forward * 2;
            cam.targetTexture = new RenderTexture(64, 64, 24);
            cam.Render();
            Object.DestroyImmediate(quad); Object.DestroyImmediate(cam.gameObject);
            if (!shader) { text.AppendLine($"{path}: not loaded"); continue; }
            var data = ShaderUtil.GetShaderData(shader);
            for (int sub = 0; sub < data.SubshaderCount; sub++)
            {
                var ss = data.GetSubshader(sub);
                for (int pass = 0; pass < 1; pass++) // the answer is for the whole subshader
                {
                    string result;
                    try
                    {
                        var args = code.GetParameters().Length == 3 ? new object[] { shader, sub, pass } : new object[] { shader, sub };
                        int c = (int)code.Invoke(null, args);
                        string reason = c == 0 ? "" : why != null ? (string)why.Invoke(null, why.GetParameters().Length == 3 ? new object[] { shader, sub, c } : new object[] { shader, c }) : "";
                        result = c == 0 ? "compatible" : $"NOT compatible ({c}): {reason}";
                    }
                    catch (System.Exception e) { result = "ask failed: " + (e.InnerException ?? e).Message; }
                    text.AppendLine($"{shader.name} | sub {sub} pass {pass} {ss.GetPass(pass).Name} | {result}");
                }
            }
        }
        File.WriteAllText("Logs/srp-check.txt", text.ToString());
        Debug.Log("SRP CHECKED " + Path.GetFullPath("Logs/srp-check.txt"));
    }
}
