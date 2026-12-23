using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Pictures of the saved world without play mode. Logs/polish/shots.txt holds the folder under Logs/polish on its first line, then one picture a line, five at most:
/// name, hour, x, z, height above ground or water, yaw, pitch (down is positive), lens.
public static class PolishCheck
{
    /// Every check named in Logs/polish/run.txt, one Class.Method a line, in one run of Unity. At most five pictures together.
    public static void Several()
    {
        foreach (var line in File.ReadAllLines("Logs/polish/run.txt").Where(l => l.Contains('.')))
        {
            var name = line.Trim().Split('.');
            try { typeof(PolishCheck).Assembly.GetType(name[0]).GetMethod(name[1]).Invoke(null, null); Debug.Log("POLISH ok " + line); }
            catch (System.Exception e) { Debug.Log($"POLISH FAILED {line}: {e.InnerException ?? e}"); }
        }
        Debug.Log("POLISH DONE");
    }

    public static void Shoot()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        var lines = File.ReadAllLines("Logs/polish/shots.txt").Where(l => l.Trim() != "").ToArray();
        string folder = "Logs/polish/" + lines[0].Trim();
        Directory.CreateDirectory(folder);
        if (lines.Length > 6) throw new System.Exception("five pictures a run at most");
        var cam = Camera.main;
        cam.transform.SetParent(null); // the player's body would stand in the picture
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var day = Object.FindAnyObjectByType<Day>();
        var trees = Object.FindAnyObjectByType<Trees>();
        // What the fall's shaders are told when the game starts.
        static void Call(object on, string what, params object[] with)
        {
            try { on.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(on, with); } catch (System.Exception e) { Debug.Log($"POLISH {what}: {e.InnerException ?? e}"); }
        }
        Object.FindAnyObjectByType<Campfire>().Begin();
        var fall = Object.FindAnyObjectByType<Stream>();
        Call(fall, "Start");
        var cover = Object.FindAnyObjectByType<GroundCover>();
        Call(cover, "Start");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        // Asked for once a run, as the nearest of its pictures sees it: no frame ends here, and asked for again it is painted over itself until water and mist are a wall (ShoreCheck).
        Call(fall, "Draw", lines.Skip(1).Min(l => { var t = l.Split(' ', System.StringSplitOptions.RemoveEmptyEntries); float N(int i) => float.Parse(t[i], CultureInfo.InvariantCulture); return Vector3.Distance(new Vector3(N(2), Brook.Pool.y, N(3)), Brook.Pool); }));
        foreach (var line in lines.Skip(1))
        {
            var w = line.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            var n = w.Skip(1).Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
            var at = new Vector3(n[1], 0, n[2]);
            float y = Mathf.Max(0, ground.SampleHeight(at) + Landscape.Bottom);
            if (Physics.Raycast(new Vector3(at.x, y + 3, at.z), Vector3.down, out var hit, 4)) y = Mathf.Max(y, hit.point.y);
            at.y = y + n[3];
            cam.transform.SetPositionAndRotation(at, Quaternion.Euler(n[5], n[4], 0));
            cam.fieldOfView = n[6];
            trees.Spawn();
            day.Show(n[0]);
            var profile = Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile;
            if (profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
            if (profile.TryGet(out Fog fog)) Heights.Sea(fog, at.y);
            Call(Object.FindAnyObjectByType<Campfire>(), "LightSmoke", 0f); // tells every shader the sun
            Call(fall, "Light", true);
            // The game makes the light of the sky anew twice a second. Here no time passes, so it is asked for, and waited for.
            var pipeline = (HDRenderPipeline)RenderPipelineManager.currentPipeline;
            HDCamera.GetOrCreate(cam).Reset(); // or the clouds of the picture before stay in small gaps between leaves: noon's were white points at night
            MirrorBuilder.Take(cam); // or the lake mirrors bare sky at both edges of the picture
            for (int i = 0; i < 30; i++)
            {
                if (i < 24) pipeline?.RequestSkyEnvironmentUpdate();
                Call(cover, "LateUpdate");
                Shader.SetGlobalVector("_Brook", new Vector4(0.85f, 20 + i / 60f));
                Shader.SetGlobalVector("_FallWind", new Vector4(1, 0.4f));
                cam.Render();
            }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"{folder}/{w[0]}.jpg", image.EncodeToJPG(90));
        }
        Debug.Log("POLISH SHOT");
    }
}
