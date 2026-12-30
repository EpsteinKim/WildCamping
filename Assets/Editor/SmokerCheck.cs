using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The smoker by the drying pole from the player's eye: at noon front, side, close and standing; the fish from silver to gold to brown and dark; at dusk from the shore with its smoke;
/// by night beside the fire. Each step in its own try. "SMOKER SEEN" -> Logs/smoker/<n>.
public static class SmokerCheck
{
    const int Wide = 1600, High = 900;

    static bool smokeOnly;
    /// The smoke alone, five pictures: noon from 4 m and from 22 m against the firs, 19:00 from 22 m against the firs and walking up, noon close. "SMOKER SEEN".
    public static void Smoke() { smokeOnly = true; try { Look(); } finally { smokeOnly = false; } }

    public static void Look()
    {
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/smoker/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Settings.Now.guide = 0;
        Settings.Apply();
        bool Step(string what, System.Action act) { try { act(); return true; } catch (System.Exception e) { Debug.LogError($"SMOKER STEP FAILED {what}: {e}"); return false; } }
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Step("trees", () => Object.FindAnyObjectByType<Trees>().Spawn());
        var day = Object.FindAnyObjectByType<Day>();
        var cam = Camera.main; var eye = cam.transform;
        var camper = player.GetComponent<Camper>();
        var walker = player.GetComponent<Walker>();
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(walker, eye);
        double clock = 24 + 12;
        Save.Clock = () => clock;
        var levels = Gear.Kept(); levels[(int)Gear.Thing.Smoker] = 1; Gear.Restore(levels);
        foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Drying or Trap or Stool or Rests or Nibbling)) Object.DestroyImmediate(other); // as HandsCheck: the boat's Rower and the like cannot begin outside play
        var angler = player.GetComponent<Angler>();
        if (angler && (angler.fishes == null || angler.fishes.Length == 0)) Step("fishes", () => angler.fishes = BodyBuilder.Fishes());
        Step("camper", camper.Begin);
        Shader.SetGlobalTexture("_Grain", camper.fire.grain); // Campfire.Awake does this in play: without it the smoker's smoke had no noise and drew nothing (SmokerCheck 05)
        var smoker = Drying.Of(player, true);
        if (!smoker) { Debug.LogError("SMOKER none was set up"); Debug.Log("SMOKER SEEN " + Path.GetFullPath(folder)); return; }
        var built = smoker.rack.root;
        Debug.Log($"SMOKER shown: {built.gameObject.activeInHierarchy}");
        var lit = typeof(Drying).GetField("lit", BindingFlags.NonPublic | BindingFlags.Instance);
        var fume = (ParticleSystem)typeof(Drying).GetField("fume", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(smoker);
        var air = typeof(Drying).GetMethod("Air", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var r in built.GetComponentsInChildren<Renderer>()) Debug.Log($"SMOKER part {r.name}: {string.Join(", ", System.Array.ConvertAll(r.sharedMaterials, m => m ? m.name : "none"))}");
        Debug.Log($"SMOKER stands at {built.position}, the fire at {camper.fire.transform.position}, the pole at {Drying.Of(player, false).rack.position}");

        // Before any picture: how far it stands from what it must not crowd; a wrong place is replaced by the next free one, not photographed.
        var fireAt = camper.fire.transform.position;
        var near15 = System.Array.FindAll(Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None), c => (c.transform.position - fireAt).sqrMagnitude < 225);
        float To(CampSpot.Kind kind, Vector3 p) { float d = float.MaxValue; foreach (var c in near15) if (c.kind == kind) d = Mathf.Min(d, Vector2.Distance(new Vector2(c.transform.position.x, c.transform.position.z), new Vector2(p.x, p.z))); return d; }
        var poleRack = Drying.Of(player, false).rack;
        float ToPole(Vector3 p) { var d = poleRack.InverseTransformPoint(p); d.x = Mathf.Max(0, Mathf.Abs(d.x) - 0.87f); d.y = 0; return d.magnitude; }
        bool Fine(Vector3 p, string tag)
        {
            float tent = To(CampSpot.Kind.Bed, p), bench = To(CampSpot.Kind.Bench, p), block = To(CampSpot.Kind.Block, p), pole = ToPole(p);
            Debug.Log($"SMOKER place {tag} {p}: tent {tent:0.0} m, bench {bench:0.0} m, block {block:0.0} m, pole {pole:0.0} m, fire {Vector3.Distance(p, fireAt):0.0} m");
            return tent >= 4 && bench >= 1.5f && block >= 1.5f && pole >= 1.5f;
        }
        if (!Fine(built.position, "chosen"))
        {
            var box = built.GetComponent<BoxCollider>(); if (box) box.enabled = false;
            Physics.SyncTransforms();
            foreach (var p in Drying.Places(camper, poleRack)) if (Fine(p, "next")) { Drying.Face(built, p, fireAt); break; }
            if (box) box.enabled = true;
            Physics.SyncTransforms();
        }
        float Y(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        var middle = built.position + Vector3.up * 0.8f;
        var flap = Vector3.ProjectOnPlane(camper.fire.transform.position - built.position, Vector3.up).normalized;
        void Stand(Vector3 feet, Vector3 at, float low = 0)
        {
            feet.y = Y(feet);
            player.transform.position = feet;
            eye.localPosition = new Vector3(eye.localPosition.x, 1.65f - low, eye.localPosition.z);
            var d = at - eye.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            Physics.SyncTransforms();
        }
        var rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        void Shot(string name)
        {
            air.Invoke(smoker, null);
            if (fume) fume.Simulate(6, true, true);
            cam.targetTexture = rt; BodyCheck.Render(cam, 24); RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null;
            Debug.Log($"SMOKER SHOT {name}: {smoker.Offer(built.GetComponent<CampSpot>())}");
        }
        // Three small fish hung at noon, the fire laid at once.
        void Hang(double from, double fire)
        {
            smoker.Restore(new List<Drying.Hung>
            {
                new() { kg = 0.12f, kind = "피라미", from = from, slot = 0, smoked = true },
                new() { kg = 0.18f, kind = "빙어", from = from, slot = 1, smoked = true },
                new() { kg = 0.15f, kind = "피라미", from = from, slot = 2, smoked = true },
            });
            lit.SetValue(smoker, fire);
            smoker.Restore(new List<Drying.Hung>(smoker.Hanging)); // again, now that the fire is known: the shapes and done hours follow it
        }
        double noon = 24 + 12;
        if (smokeOnly)
        {
            var look = fume ? fume.GetComponent<ParticleSystemRenderer>() : null;
            var dots = new ParticleSystem.Particle[64];
            void Fume(string when)
            {
                if (!fume) { Debug.LogError("SMOKER no smoke"); return; }
                int alive = fume.GetParticles(dots);
                float sum = 0, most = 0;
                for (int i = 0; i < alive; i++) { float a = dots[i].GetCurrentColor(fume).a / 255f; sum += a; most = Mathf.Max(most, a); }
                Debug.Log($"SMOKER smoke {when}: {alive} alive, alpha mean {(alive > 0 ? sum / alive : 0):0.00} largest {most:0.00}, renderer on {look.enabled} visible {look.isVisible}, bounds {look.bounds.center} size {look.bounds.size}, queue {look.sharedMaterial.renderQueue}, active {fume.gameObject.activeInHierarchy}, emitting {fume.emission.enabled}");
            }
            // 22 m off, where the firs stand behind it: of 24 ways round, the one with most terrain trees within 3 degrees beyond it, 15 to 150 m off, on dry ground.
            Vector3 Far()
            {
                var data = ground.terrainData; var size = data.size; var origin = ground.transform.position;
                var top = built.position + Vector3.up * 1.6f; Vector3 best = built.position + flap * 22; int most = -1;
                for (int k = 0; k < 24; k++)
                {
                    var away = Quaternion.Euler(0, k * 15, 0) * Vector3.forward;
                    var from = built.position - away * 22;
                    if (Y(from) < built.position.y - 1.5f) continue; // the lake
                    int count = 0;
                    foreach (var t in data.treeInstances)
                    {
                        var at = Vector3.Scale(t.position, size) + origin - top; at.y = 0;
                        float d = at.magnitude;
                        if (d > 15 && d < 150 && Vector3.Angle(at, away) < 3) count++;
                    }
                    if (count > most) (most, best) = (count, from);
                }
                Debug.Log($"SMOKER from {best}: {most} firs behind it");
                return best;
            }
            void Crop(string name)
            {
                cam.targetTexture = rt; var sp = cam.WorldToScreenPoint(built.position + Vector3.up * 1.6f); cam.targetTexture = null; // in the picture's own pixels
                int x = Mathf.Clamp((int)sp.x - 200, 0, Wide - 400), y = Mathf.Clamp((int)sp.y - 150, 0, High - 300);
                var crop = new Texture2D(400, 300, TextureFormat.RGB24, false);
                crop.SetPixels(image.GetPixels(x, y, 400, 300)); crop.Apply();
                File.WriteAllBytes($"{folder}/{name}-crop.jpg", crop.EncodeToJPG(92));
            }
            var far = Far();
            Step("noon", () =>
            {
                clock = noon + 1; day.Show(clock); Hang(noon, noon);
                Stand(built.position + flap * 4, middle + Vector3.up * 0.5f); Shot("1-noon-4m"); Fume("noon");
                Stand(far, built.position + Vector3.up * 1.2f); Shot("2-noon-22m"); Crop("2-noon-22m");
                Stand(built.position + flap * 0.9f, smoker.rack.position + Vector3.down * 0.15f, 0.55f); Shot("5-noon-close");
            });
            Step("19:00", () =>
            {
                clock = 24 + 19; day.Show(clock); Hang(clock - 1.5, clock - 1.5);
                Stand(far, built.position + Vector3.up * 1.2f); Shot("3-1900-22m"); Crop("3-1900-22m"); Fume("19:00");
                Stand(built.position + flap * 2.6f + Vector3.Cross(flap, Vector3.up) * 0.5f, middle + Vector3.down * 0.2f); Shot("4-1900-walking-up");
            });
            Debug.Log("SMOKER SEEN " + Path.GetFullPath(folder));
            return;
        }
        Step("silver", () =>
        {
            clock = noon; day.Show(clock); Hang(noon, noon);
            Stand(built.position + flap * 3.2f, middle); Shot("1-noon-front");
            Stand(built.position + Quaternion.Euler(0, 90, 0) * flap * 3.2f, middle); Shot("2-noon-side");
            Stand(built.position + flap * 2.6f + Vector3.Cross(flap, Vector3.up) * 0.6f, middle + Vector3.down * 0.3f); Shot("3-noon-eye");
            Stand(built.position + flap * 0.9f, smoker.rack.position + Vector3.down * 0.15f, 0.55f); Shot("4-noon-close-silver");
        });
        foreach (var (tag, hours) in new[] { ("5-close-gold", 2.2), ("6-close-brown", 4.2), ("7-close-forgotten", 4.0 + 16) })
            Step(tag, () => { clock = noon + hours; Hang(noon, noon); day.Show(noon); Stand(built.position + flap * 0.9f, smoker.rack.position + Vector3.down * 0.15f, 0.55f); Shot(tag); });
        // The smoke at three strengths, at noon from 4 m and at dusk from 22 m: the thinnest one known at 22 m is the one to keep.
        if (fume)
        {
            var main0 = fume.main; var size0 = main0.startSize; var colour0 = main0.startColor.color; var rate0 = fume.emission.rateOverTime.constant;
            foreach (float k in new[] { 1f, 1.6f, 2.5f })
                Step($"smoke {k}", () =>
                {
                    var main = fume.main; main.startSize = new ParticleSystem.MinMaxCurve(size0.constantMin * k, size0.constantMax * k);
                    var c = colour0; c.a = Mathf.Min(1, colour0.a * k); main.startColor = c; // alpha stops at 1: what is left of k goes into the count
                    var rate = fume.emission; rate.rateOverTime = rate0 * Mathf.Max(1, colour0.a * k);
                    clock = noon + 1; day.Show(clock); Hang(noon, noon);
                    Stand(built.position + flap * 4, middle + Vector3.up * 0.5f); Shot($"14-smoke-{k:0.0}-noon-4m");
                    Debug.Log($"SMOKER smoke {k}: {fume.particleCount} particles");
                    clock = 24 + 20.6; day.Show(clock); Hang(clock - 1.5, clock - 1.5);
                    Stand(built.position + flap * 22, middle + Vector3.up * 0.6f); Shot($"15-smoke-{k:0.0}-dusk-22m");
                });
            var back = fume.main; (back.startSize, back.startColor) = (size0, colour0); var r0 = fume.emission; r0.rateOverTime = rate0;
        }
        Step("dusk", () =>
        {
            clock = 24 + 20.6; day.Show(clock); Hang(clock - 1.5, clock - 1.5);
            Stand(built.position + flap * 2.6f + Vector3.Cross(flap, Vector3.up) * 0.5f, middle + Vector3.down * 0.2f); Shot("8b-dusk-walking-up");
        });
        Step("night", () =>
        {
            clock = 24 + 22.5; day.Show(clock); Hang(clock - 3, clock - 3);
            Stand(built.position + flap * 2.4f, middle); Shot("9-night-by-the-fire");
        });
        // Where it stands, from the fire, from the drying pole and from the tent's way.
        Step("place", () =>
        {
            clock = noon + 1; day.Show(clock); Hang(noon, noon);
            var fire = camper.fire.transform.position;
            Stand(fire + (fire - built.position).normalized * 1.2f, middle); Shot("10-from-the-fire");
            var pole = Drying.Of(player, false).rack.position;
            Stand(pole + (pole - built.position).normalized * 2.5f, middle); Shot("11-from-the-pole");
            CampSpot bed = null; foreach (var c in Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None)) if (c.kind == CampSpot.Kind.Bed && (!bed || (c.transform.position - fire).sqrMagnitude < (bed.transform.position - fire).sqrMagnitude)) bed = c;
            if (bed) { Stand(bed.transform.position + (bed.transform.position - fire).normalized * 2.5f + Vector3.up * 0, (fire + built.position) / 2 + Vector3.up * 0.6f); Shot("12-from-the-tent-way"); }
            Debug.Log($"SMOKER from the tent {(bed ? Vector3.Distance(bed.transform.position, built.position) : -1):0.0} m, the fire {Vector3.Distance(fire, built.position):0.0} m");
        });
        // Saved with fish in the smoke, and opened again: the same fish, the same fire.
        Step("save", () =>
        {
            Save.Folder = Path.Combine(Path.GetTempPath(), "wildcamping-smokercheck");
            Directory.CreateDirectory(Save.Folder);
            clock = noon + 2.2; day.Show(noon); Hang(noon, noon);
            typeof(Drying).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(smoker, null);
            Save.Restart();
            Hang(noon, noon);
            Debug.Log($"SMOKER written {Save.Write()}: {System.Linq.Enumerable.Count(smoker.Hanging)} hang, fire at {lit.GetValue(smoker)}");
            smoker.Restore(null); lit.SetValue(smoker, double.NaN);
            Debug.Log($"SMOKER read {Save.Continue()}: {System.Linq.Enumerable.Count(smoker.Hanging)} hang, fire at {lit.GetValue(smoker)}");
            Stand(built.position + flap * 0.9f, smoker.rack.position + Vector3.down * 0.15f, 0.55f); Shot("13-opened-again-gold");
            Save.Close();
        });
        Debug.Log("SMOKER SEEN " + Path.GetFullPath(folder));
    }
}
