using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static partial class HandsCheck
{
    /// `Seen`: is a hooked fish found from the bank? Each case one frame drawn as before (the wild fish's veil, the stones' colour) and as now (a dark back),
    /// the player's full view and a crop round it. 0.4 kg at 3.5 and 6 m, 2 kg at 6 m; noon, overcast, dusk, by the lantern. -> Logs/hands/<n>/seen-*.jpg
    static void SeenHooked() => Run(() =>
    {
        var was = (Wide, High, Columns);
        (Wide, High, Columns) = (1280, 720, 2);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var lantern = player.GetComponent<Lantern>();
        Fish fish = null;
        var baked = new Mesh();
        Vector3 At() { var near = fish.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name.EndsWith("LOD0")); if (!near) return angler.Sim.FishPosition; near.BakeMesh(baked, true); return near.transform.TransformPoint(baked.bounds.center); }
        var full = new List<Texture2D>(); var close = new List<Texture2D>();
        void Crop()
        {
            (cam.targetTexture, cam.fieldOfView) = (rt, 60); var p = cam.WorldToScreenPoint(At()); cam.targetTexture = null;
            int w = 320, h = 180, x = Mathf.Clamp((int)p.x - w / 2, 0, Wide - w), y = Mathf.Clamp((int)p.y - h / 2, 0, High - h);
            var src = panels[^1].GetPixels(x, y, w, h); var dst = new Color[Wide * High];
            for (int j = 0; j < High; j++) for (int i = 0; i < Wide; i++) dst[j * Wide + i] = src[j * h / High * w + i * w / Wide];
            var c = new Texture2D(Wide, High, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave }; c.SetPixels(dst); c.Apply(); close.Add(c);
        }
        var cases = new[] { ("붕어", 0.4f, 5f, 3.5f), ("붕어", 0.4f, 5f, 6f), ("무지개송어", 2f, 14f, 6f) };
        var lights = new[] { ("noon", 12.0, 0f, false), ("overcast", 12.0, 1f, false), ("dusk", 20.2, 0f, false), ("lamp", 23.5, 0f, true) };
        if (System.IO.File.Exists("Logs/hands/seen-noon-only")) lights = lights.Take(1).ToArray(); // a quick look at one light
        foreach (var (light, hour, cloud, lamp) in lights)
        {
            var settled = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; panels.Add(settled); // Shot renders 6 frames, not 20
            foreach (var (kind, kg, strength, far) in cases)
            {
                void Sky() { Object.FindAnyObjectByType<Day>().Show(hour); Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 }; }
                Sky();
                if (lamp) { lantern.lantern.position = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.1f; Call(lantern, "Light", true); }
                Hooked(kg, far, 0.8f, strength, kind);
                fish = Of<Fish>(angler, "fish");
                for (float t = 0; t < 0.6f; t += Dt) { Sky(); Step(Dt); }
                cam.transform.rotation = Quaternion.LookRotation(At() - cam.transform.position);
                var v = angler.Veiled; var view = cam.WorldToViewportPoint(At());
                Sky();
                var shade = Shader.GetGlobalVector("_FishShade"); Shader.SetGlobalVector("_FishShade", Vector4.zero);
                fish.Veil(v.rawHidden, v.murk, v.bottom, Mathf.Max(v.rawTop, v.flank)); Shot(null, null, 60); Crop(); full.Add(panels[^1]); panels.RemoveAt(panels.Count - 1);
                Shader.SetGlobalVector("_FishShade", shade);
                Sky();
                fish.Veil(v.hidden, v.murk, v.bottom, v.flank > 0.02f ? v.flank : v.top); Shot(null, null, 60); Crop(); full.Add(panels[^1]); panels.RemoveAt(panels.Count - 1);
                Debug.Log($"SEEN {kind} {kg} kg {far} m {light}: sun {Weather.Now.Sun:0.00}, sun up {Object.FindAnyObjectByType<Wildlife>().Sunward.y:0.00}, lamp {(lamp ? "on" : "off")}, view {view.x:0.00} {view.y:0.00}, {(At() - cam.transform.position).magnitude:0.0} m, under {Of<float>(angler, "waterAt") - At().y:0.00} m, hidden {v.rawHidden:0.00} -> {v.hidden:0.00}, shadow {Shader.GetGlobalVector("_FishShade")} along {Shader.GetGlobalVector("_FishShadeWay")}, gleam {Mathf.Max(v.rawTop, v.flank):0.00} -> {(v.flank > 0.02f ? v.flank : v.top):0.00}");
                if (lamp) Call(lantern, "Light", false);
                typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None);
                Step(0.2f);
            }
            panels.Remove(settled); Object.DestroyImmediate(settled);
            panels.AddRange(full); full.Clear(); Sheet($"seen-{light}"); // each row one case: before, now
            panels.AddRange(close); close.Clear(); Sheet($"seen-{light}-close");
        }
        (Wide, High, Columns) = was;
    });
}
