using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static partial class HandsCheck
{
    static bool ProbeOnly = false; // the probe alone while it is not yet known why the fish is not seen from the bank
    /// `Flank`: a hooked fish under the water turning, from the player's eye, aimed at its drawn body. First one probe frame at clear noon, 3 m off and 0.3 m down.
    /// Then strips of 0.1 s round one turn, each frame drawn three ways: without the flank's glint, at 0.5 and at 0.7 (Angler.FlankGleam): the player's full view,
    /// and a crop round the fish. Clear noon at 3 m and 6 m, overcast, dusk, night by the lantern; a 0.4 kg crucian and a 2 kg trout. -> Logs/hands/<n>/flank-*.jpg.
    static void Flank() => Run(() =>
    {
        var was = (Wide, High, Columns);
        (Wide, High, Columns) = (1280, 720, 3); // a 20 cm fish 3.5 m off is 15 px high at 480 x 300 and cannot be judged
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); // Run made it at the size before: the pictures were its lower left corner, and the fish at their upper right edge
        var lantern = player.GetComponent<Lantern>();
        Renderer Body(Fish f) => f.GetComponentsInChildren<Renderer>(true).Where(r => r is SkinnedMeshRenderer or MeshRenderer).OrderByDescending(r => r.bounds.size.sqrMagnitude).FirstOrDefault();
        Fish fish = null;
        // Where the body is drawn: its bones as BodyCheck.Render bakes them (the skinned bounds and the fish's root both lay off it, and the picture looked too low).
        var baked = new Mesh();
        Vector3 At()
        {
            var near = fish.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name.EndsWith("LOD0"));
            if (!near) return angler.Sim.FishPosition + Vector3.up * Of<float>(angler, "raised");
            near.BakeMesh(baked, true);
            return near.transform.TransformPoint(baked.bounds.center);
        }
        Vector2 off = Vector2.zero; // degrees the picture comes out turned from where the camera is aimed (found by the red ball in the probe)
        void Aim() => cam.transform.rotation = Quaternion.LookRotation(At() - cam.transform.position) * Quaternion.Euler(-off.y, off.x, 0);
        // Aimed last, right before the picture; where it came out in the view, 0.5 0.5 the middle.
        string InView() { var v = cam.WorldToViewportPoint(At()); return $"view {v.x:0.00} {v.y:0.00}"; }
        bool Centred() { var v = cam.WorldToViewportPoint(At()); return v.z > 0 && v.x is > 0.45f and < 0.55f && v.y is > 0.45f and < 0.55f; }
        void Sky(double hour, float cloud)
        {
            Object.FindAnyObjectByType<Day>().Show(hour);
            Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 }; // after Day.Show, which sets the weather of the hour
        }
        string Told() { var r = Body(fish); var v = angler.Veiled; return $"sun {Weather.Now.Sun:0.00}, sun up {Object.FindAnyObjectByType<Wildlife>().Sunward.y:0.00}, body {(r ? r.name : "none")} on {(r && r.enabled && r.gameObject.activeInHierarchy)} {(r ? (r.bounds.center - cam.transform.position).magnitude : 0):0.0} m, flash {fish.Flash:0.00}, hidden {v.hidden:0.00}, glint {v.flank:0.00}, {InView()}, line end {(Of<Vector3>(angler, "lipAt") - At()).magnitude:0.00} m from the body"; }
        // A crop round the fish, twice as large, out of the last panel.
        var crops = new List<Texture2D>();
        void Crop()
        {
            var full = panels[^1];
            (cam.targetTexture, cam.fieldOfView) = (rt, 60);
            var p = cam.WorldToScreenPoint(At()); cam.targetTexture = null;
            int w = 320, h = 180, x = Mathf.Clamp((int)p.x - w / 2, 0, Wide - w), y = Mathf.Clamp((int)p.y - h / 2, 0, High - h);
            var c = new Texture2D(Wide, High, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            var src = full.GetPixels(x, y, w, h); var dst = new Color[Wide * High];
            for (int j = 0; j < High; j++) for (int i = 0; i < Wide; i++) dst[j * Wide + i] = src[Mathf.Min(h - 1, j * h / High) * w + Mathf.Min(w - 1, i * w / Wide)];
            c.SetPixels(dst); c.Apply(); crops.Add(c);
        }
        void Pose(string kind, float kg, float strength, float far, float deep)
        {
            Hooked(kg, far, 0.8f, strength, kind);
            fish = Of<Fish>(angler, "fish");
            var at = angler.Sim.FishPosition; at.y = Of<float>(angler, "waterAt") - deep; typeof(FishingSim).GetProperty("FishPosition").SetValue(angler.Sim, at);
        }
        void Free() { typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None); Step(0.2f); }

        // The probe: one frame, aimed, with a red ball 4 cm across at the aimed point, over the water where the line goes in, and at the fish's root.
        Sky(12, 0); Pose("붕어", 0.4f, 5, 3, 0.3f); Step(0.3f);
        GameObject Ball(Vector3 p, Color c) { var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(b.GetComponent<Collider>()); b.transform.position = p; b.transform.localScale = Vector3.one * 0.04f; var m = new Material(Shader.Find("HDRP/Unlit")); m.SetColor("_UnlitColor", c); b.GetComponent<Renderer>().sharedMaterial = m; return b; }
        var balls = new[] { Ball(At(), Color.red), Ball(fish.transform.position, Color.blue), Ball(angler.Sim.FishPosition, Color.yellow) };
        Aim(); Seen(); Crop();
        (cam.targetTexture, cam.fieldOfView) = (rt, 60);
        Debug.Log($"FLANK probe camera: fov {cam.fieldOfView}, physical {cam.usePhysicalProperties}, lens shift {cam.lensShift}, projection row1 {cam.projectionMatrix.GetRow(1)}, expected {Matrix4x4.Perspective(60, cam.aspect, cam.nearClipPlane, cam.farClipPlane).GetRow(1)}, parent {cam.transform.parent?.name}, local {cam.transform.localEulerAngles}, world {cam.transform.eulerAngles}, components {string.Join(", ", cam.GetComponents<Component>().Select(c => c.GetType().Name))}");
        cam.targetTexture = null;
        Vector2 Red(Texture2D t) { var px = t.GetPixels(); Vector2 sum = Vector2.zero; int n = 0; for (int i = 0; i < px.Length; i++) if (px[i].r > 0.7f && px[i].g < 0.25f && px[i].b < 0.25f) { sum += new Vector2(i % t.width, i / t.width); n++; } return n > 0 ? sum / n : new Vector2(-1, -1); }
        var red = Red(panels[^1]);
        if (red.x >= 0)
        {
            off = new Vector2((red.x / Wide - 0.5f) * 60 * Wide / High, (red.y / High - 0.5f) * 60);
            Aim(); Seen(); Crop();
            Debug.Log($"FLANK probe: the red ball came out at {red} of {Wide} x {High}, so the picture is turned {off} degrees from the aim; again: {Red(panels[^1])}");
        }
        Debug.Log($"FLANK probe balls: red aimed {At()}, blue root {fish.transform.position}, yellow sim {angler.Sim.FishPosition}, {InView()}, cam {cam.transform.position} looking {cam.transform.forward}");
        Shot(At() + Vector3.up * 1.2f + Vector3.back * 0.3f, At(), 40);
        foreach (var b in balls) Object.DestroyImmediate(b);
        Debug.Log($"FLANK probe noon 3 m 0.3 m deep: {Told()}; sim {angler.Sim.FishPosition}, drawn {fish.transform.position}, bounds {Body(fish).bounds.center} size {Body(fish).bounds.size}, eye {cam.transform.position}, water {Of<float>(angler, "waterAt"):0.00}, bed {Ground(angler.Sim.FishPosition):0.00}, raised {Of<float>(angler, "raised"):0.00}, active {fish.gameObject.activeInHierarchy}");
        // And from a metre over it, looking down: is it drawn at all?
        Near(At(), null, 40); var look = cam.transform.rotation; var from = cam.transform.position;
        Shot(At() + Vector3.up * 1.2f + Vector3.back * 0.3f, At(), 40); Crop();
        // The same from the bank with the lake's surface left out, and with the fish a plain red: is it there, under the water, and what hides it?
        var lakes = Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsSortMode.None).Where(w => w.enabled).ToArray();
        Debug.Log($"FLANK probe water surfaces: {string.Join(", ", lakes.Select(w => w.name + " absorb " + w.absorptionDistance.ToString("0.0") + " m, refraction " + w.maxRefractionDistance.ToString("0.00") + " m"))}; fish skins: {string.Join(", ", fish.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.shader.name + " q" + m.renderQueue).Distinct())}");
        Aim(); Seen(); Crop();
        foreach (var r in lakes) r.enabled = false;
        Aim(); Seen(); Crop();
        foreach (var r in lakes) r.enabled = true;
        panels.AddRange(crops); crops.Clear(); Columns = 5; Sheet("flank-probe"); Columns = 3;
        if (ProbeOnly) { (Wide, High, Columns) = was; return; }
        Free();

        var fishes = new[] { ("붕어", 0.4f, 5f), ("무지개송어", 2f, 14f) };
        var skies = new[] { ("noon-3m", 12.0, 0f, 3f, false), ("noon-6m", 12.0, 0f, 6f, false), ("overcast-6m", 12.0, 1f, 6f, false), ("dusk-6m", 20.2, 0f, 6f, false), ("night-lamp-4m", 23.5, 0f, 4f, true) };
        foreach (var (kind, kg, strength) in fishes)
            foreach (var (tag, hour, cloud, far, lamp) in skies)
            {
                if (kg > 1 && tag != "noon-6m" || kg < 1 && tag is not ("noon-3m" or "noon-6m" or "overcast-6m")) continue; // this round: is the glint seen by day, and less under cloud // the big one at two lights only: memory holds twelve strips at most
                Sky(hour, cloud);
                if (lamp) { lantern.lantern.position = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.1f; Call(lantern, "Light", true); }
                Pose(kind, kg, strength, far, 0.45f);
                float waited = 0;
                for (; waited < 6 && fish.Flash < 0.3f; waited += Dt) Step(Dt);
                var settled = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; panels.Add(settled); // so that Shot renders 6 frames, not the 20 of a first picture
                var rows = new List<Texture2D>[3] { new(), new(), new() };
                var cropRows = new List<Texture2D>[3] { new(), new(), new() };
                string row = "";
                for (int i = 0; i < 3; i++)
                {
                    Aim();
                    var v = angler.Veiled;
                    float glint = v.flank / Mathf.Max(Angler.FlankGleam, 1e-3f); // the same turn at another strength
                    float[] strengths = { 0, 0.5f, 0.7f };
                    for (int k = 0; k < 3; k++)
                    {
                        fish.Veil(v.hidden, v.murk, v.bottom, Mathf.Max(v.top, glint * strengths[k])); Shot(null, null, 60); Crop();
                        rows[k].Add(panels[^1]); panels.RemoveAt(panels.Count - 1); cropRows[k].Add(crops[^1]); crops.RemoveAt(crops.Count - 1);
                    }
                    row += $" [{i * 0.1f:0.0}s {Told()}]";
                    for (float t = 0; t < 0.1f - 1e-4f; t += Dt) { Step(Dt); if (cloud > 0) Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 }; }
                }
                Debug.Log($"FLANK {kind} {kg} kg {tag}: waited {waited:0.0} s:{row}");
                panels.Remove(settled); Object.DestroyImmediate(settled);
                foreach (var r in rows) panels.AddRange(r);
                Sheet($"flank-{(kg < 1 ? "small" : "big")}-{tag}"); // rows: none, 0.5, 0.7
                foreach (var r in cropRows) panels.AddRange(r);
                Sheet($"flank-{(kg < 1 ? "small" : "big")}-{tag}-close");
                if (lamp) Call(lantern, "Light", false);
                Free();
            }
        (Wide, High, Columns) = was;
    });
}
