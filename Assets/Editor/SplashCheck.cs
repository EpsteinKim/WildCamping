using System.IO;
using System.Linq;
using UnityEngine;

public static partial class HandsCheck
{
    /// `Splash`: the white a small hooked fish throws, from the player's eye, in the editor (particles show here, ring decals do not): four throws at 3.5, 6 and 10 m,
    /// at 0.05, 0.1, 0.15, 0.2 and 0.3 s, one light a run named in Logs/hands/splash.txt (noon, overcast, dusk). Each row a throw at one distance; a crop beside.
    static void Splash() => Run(() =>
    {
        var was = (Wide, High, Columns);
        (Wide, High, Columns) = (640, 360, 5);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        string light = File.Exists("Logs/hands/splash.txt") ? File.ReadAllText("Logs/hands/splash.txt").Trim() : "noon";
        var (hour, cloud) = light switch { "overcast" => (12.0, 1f), "dusk" => (20.2, 0f), _ => (12.0, 0f) };
        void Sky() { Object.FindAnyObjectByType<Day>().Show(hour); Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 }; }
        var life = Object.FindAnyObjectByType<Wildlife>();
        var rings = life.Get<global::Rings>();
        // The saved scene is older than the torn sheets (Sheets under Spray): made as WildlifeBuilder makes them, for this run only.
        var sprayAt = life.transform.Find("Spray");
        if (sprayAt && !sprayAt.Find("Sheets"))
        {
            var spare = new GameObject("spare");
            WildlifeBuilder.Spray(spare.transform);
            var made = spare.transform.Find("Spray/Sheets");
            made.SetParent(sprayAt, false);
            Object.DestroyImmediate(spare);
            typeof(global::Rings).GetField("sheets", Own).SetValue(rings, made.GetComponent<ParticleSystem>());
            Debug.Log("SPLASH the scene had no Sheets: made for this run");
        }
        var throws = new (string name, System.Action<Vector3> throw_)[]
        {
            ("before", at => rings.Spray(at, 6, Mathf.Max(0.55f, global::Rings.Heft(0.4f, 1)))),
            ("game", at => angler.SplashNow(at)),
        };
        var crops = new System.Collections.Generic.List<Texture2D>();
        foreach (float far in new[] { 3.5f, 6f, 10f })
        {
            var at = player.transform.position + player.transform.forward * far; at.y = Of<float>(angler, "waterAt");
            foreach (var (name, throw_) in throws)
            {
                Sky();
                var systems = life.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var p in systems) p.Clear(true);
                cam.transform.rotation = Quaternion.LookRotation(at + Vector3.up * 0.1f - cam.transform.position);
                throw_(at);
                systems = life.GetComponentsInChildren<ParticleSystem>(true); // Sheet makes its own the first time
                float t = 0;
                var settled = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; panels.Add(settled);
                foreach (float when in new[] { 0.05f, 0.1f, 0.15f, 0.2f, 0.3f })
                {
                    for (; t < when - 1e-4f; t += 1 / 120f) foreach (var p in systems) p.Simulate(1 / 120f, false, false, false);
                    Sky(); Shot(null, null, 60);
                    if (when == 0.15f) foreach (var p in systems.Where(p => p.particleCount > 0))
                    {
                        var dots = new ParticleSystem.Particle[p.particleCount]; p.GetParticles(dots);
                        var r = p.GetComponent<ParticleSystemRenderer>();
                        Debug.Log($"SPLASH {far} m {name} 0.15 s: {p.name} {p.particleCount}, first at {dots[0].position} size {dots[0].GetCurrentSize3D(p)}, renderer on {r.enabled} bounds {r.bounds.center} {r.bounds.size}, spot {at}, eye {cam.transform.position}, view {cam.WorldToViewportPoint(dots[0].position)}");
                    }
                    (cam.targetTexture, cam.fieldOfView) = (rt, 60); var sp = cam.WorldToScreenPoint(at); cam.targetTexture = null;
                    int w = 160, h = 90, x = Mathf.Clamp((int)sp.x - w / 2, 0, Wide - w), y = Mathf.Clamp((int)sp.y - h / 3, 0, High - h);
                    var src = panels[^1].GetPixels(x, y, w, h); var dst = new Color[Wide * High];
                    for (int j = 0; j < High; j++) for (int i = 0; i < Wide; i++) dst[j * Wide + i] = src[j * h / High * w + i * w / Wide];
                    var c = new Texture2D(Wide, High, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave }; c.SetPixels(dst); c.Apply(); crops.Add(c);
                }
                panels.Remove(settled); Object.DestroyImmediate(settled);
                Debug.Log($"SPLASH {light} {far} m {name}: {string.Join(", ", systems.Select(p => $"{p.name} {p.particleCount}"))}");
            }
            Sheet($"splash-{light}-{far:0.0}m"); // rows: now, low40, low50, low30crown; columns 0.05 to 0.3 s
            panels.AddRange(crops); crops.Clear(); Sheet($"splash-{light}-{far:0.0}m-close");
        }
        (Wide, High, Columns) = was;
    });
}
