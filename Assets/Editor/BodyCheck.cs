using System.Linq;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Adds fish and hands to the saved lake, works the rod by script without play mode and renders to Logs/body. The scene is not saved.
/// Tools/unity.sh BodyCheck.Fish "BODY CHECKED", and the same with Fish2, Fish3, Grip and Catch: five pictures a run, because memory is only freed between runs.
public static class BodyCheck
{
    static Camera cam;
    static RenderTexture rt;
    static Hands hands;

    public static void Fish() => Run(a => Species(a, 0, 4));
    public static void Fish2() => Run(a => Species(a, 4, 4));
    public static void Fish3() => Run(a => Species(a, 8, 9));
    /// Each kind's swimming from above, side by side, all swimming the same slow pace (0.6 body lengths a second), at two moments: Logs/body/gaits-*.
    public static void Gaits() => Run(a =>
    {
        var eye = cam.transform;
        string[] kinds = { "trout", "eel", "catfish", "carp", "minnow", "mandarin" };
        var made = new System.Collections.Generic.List<Fish>();
        var middle = eye.position + Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized * 2;
        var across = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized);
        for (int i = 0; i < kinds.Length; i++)
        {
            var f = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>($"Assets/Art/Fish/{kinds[i]}.prefab"));
            f.Weigh(kinds[i] is "minnow" ? 0.3f : 0.8f);
            made.Add(f);
        }
        var fwd = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        for (int step = 0; step < 240; step++)
            for (int i = 0; i < made.Count; i++)
            {
                var start = middle + across * ((i - 2.5f) * 0.42f) - fwd * 0.45f + Vector3.up * 0.3f;
                made[i].Swim(start + fwd * (step / 60f * 0.6f * made[i].Length), 0, 1 / 60f);
            }
        var top = middle + fwd * 0.15f + Vector3.up * 1.7f + fwd * 0.01f;
        Shot("gaits-1", top, middle + fwd * 0.2f);
        for (int step = 240; step < 255; step++)
            for (int i = 0; i < made.Count; i++)
            {
                var start = middle + across * ((i - 2.5f) * 0.42f) - fwd * 0.45f + Vector3.up * 0.3f;
                made[i].Swim(start + fwd * (step / 60f * 0.6f * made[i].Length), 0, 1 / 60f);
            }
        Shot("gaits-2", top, middle + fwd * 0.2f);
        foreach (var f in made) Object.DestroyImmediate(f.gameObject);
    });
    public static void Eel() => Run(a => Species(a, System.Array.IndexOf(global::Species.Models, "eel"), 1));
    /// Every fish mesh as Unity imported it (fbx LODs, *_still, *_bones): the share of area whose winding faces away from the body's axis
    /// (the model lies along z), and the share whose winding agrees with its vertex normals. An inward mesh draws black.
    public static void Faces()
    {
        foreach (var path in Directory.GetFiles("Assets/Art/Fish").Where(f => f.EndsWith(".fbx") || f.EndsWith("_still.asset") || f.EndsWith("_bones.asset")).OrderBy(f => f))
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
            {
                var (v, nv, t, c) = (mesh.vertices, mesh.normals, mesh.triangles, mesh.bounds.center);
                double all = 0, outward = 0, agrees = 0;
                for (int i = 0; i < t.Length; i += 3)
                {
                    var (a, b, d) = (v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                    var n = Vector3.Cross(b - a, d - a);
                    double area = n.magnitude; if (area <= 0) continue;
                    var mid = (a + b + d) / 3;
                    all += area;
                    if (Vector3.Dot(n, mid - new Vector3(c.x, c.y, mid.z)) > 0) outward += area;
                    if (nv.Length > 0 && Vector3.Dot(n, nv[t[i]] + nv[t[i + 1]] + nv[t[i + 2]]) > 0) agrees += area;
                }
                Debug.Log($"FACES {Path.GetFileName(path)} {mesh.name}: {t.Length / 3} triangles, {100 * outward / all:0}% outward, {100 * agrees / all:0}% agree with normals");
            }
        Debug.Log("FACES COUNTED");
    }

    public static void Grip() => Run(Holding);
    public static void Catch() => Run(Play);

    static void Run(System.Action<Angler> look)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        BodyBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();
        cam = Camera.main;
        rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Directory.CreateDirectory("Logs/body");

        var p = player.transform.position;
        while (ground.SampleHeight(p) + Landscape.Bottom > 0.25f) p.x -= 0.5f;
        p.y = ground.SampleHeight(p) + Landscape.Bottom;
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -90, 0));
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);

        var angler = player.GetComponent<Angler>();
        angler.bot = true;
        Call(angler, "Start");
        hands = player.GetComponent<Hands>();
        hands.Setup();
        look(angler);
        Debug.Log("BODY CHECKED");
    }

    static void Call(object on, string what) => on.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(on, null);

    static void Species(Angler angler, int from, int many)
    {
        angler.transform.rotation = Quaternion.Euler(0, 60, 0);
        var eye = cam.transform;
        int k = from;
        foreach (var name in System.Linq.Enumerable.Take(System.Linq.Enumerable.Skip(global::Species.Models, from), many))
        {
            var fish = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>($"Assets/Art/Fish/{name}.prefab"));
            fish.Weigh(1);
            var at = eye.position + eye.forward * 0.62f + eye.right * 0.2f;
            for (int i = 0; i < 90; i++) fish.Swim(at + eye.right * ((i - 89) * 0.012f) + Vector3.up * 0.02f, k == 0 ? 0 : 0.6f, 1 / 60f);
            Shot($"fish-{k}-{name}");
            if (k++ == 0)
            {
                Shot("fish-0-above", fish.transform.position + new Vector3(0, 0.7f, 0) - eye.right * 0.2f, fish.transform.position - eye.right * 0.2f);
                Shot("fish-0-head", fish.transform.position - eye.forward * 0.24f + Vector3.up * 0.04f + eye.right * 0.04f, fish.transform.position - eye.right * 0.06f);
            }
            Object.DestroyImmediate(fish.gameObject);
        }
    }

    static void Holding(Angler angler)
    {
        for (int i = 0; i < 60; i++) { angler.Tick(1 / 60f); hands.Draw(1 / 60f); }
        var eye = cam.transform;
        Vector3 grip = angler.Rod.TransformPoint(0, -0.03f, 0.14f);
        foreach (var (name, at) in new[] { ("a-above", new Vector3(0.02f, 0.28f, -0.12f)), ("b-left", new Vector3(-0.34f, 0.05f, 0.05f)), ("c-right", new Vector3(0.32f, 0.06f, 0.02f)), ("d-front", new Vector3(-0.1f, 0, 0.36f)), ("e-below", new Vector3(-0.15f, -0.2f, 0.12f)) })
            Shot("grip-" + name, grip + eye.TransformDirection(at), grip);
    }

    /// One whole catch, the way Bench plays it.
    static void Play(Angler angler)
    {
        const float dt = 1 / 60f;
        float time = 0, bite = 0, landed = 0;
        var seen = new System.Collections.Generic.HashSet<string>();
        void Once(string name) { if (seen.Add(name)) Shot(name); }
        void Step(float seconds) { for (float t = 0; t < seconds; t += dt, time += dt) { angler.Tick(dt); hands.Draw(dt); } }
        Step(1);
        Once("rod-0-ready");
        while (time < 400 && landed < 12)
        {
            var sim = angler.Sim;
            if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
            {
                angler.Reel = false;
                angler.Hold = true; Step(1.1f); Once("rod-1-loaded");
                angler.Hold = false; Step(0.12f); Step(0.3f); Step(4);
            }
            if (sim.Fish == FishState.Taking && (bite += dt) > 0.4f) { angler.Hold = true; Step(dt); angler.Hold = false; Step(0.08f); bite = 0; }
            angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || angler.Note.StartsWith("너무 얕");
            if (sim.Fish == FishState.Hooked && angler.Reel && sim.Stamina < 0.6f) Once("rod-7-reeling");
            if (sim.Fish == FishState.Landed)
            {
                landed += dt;
                // Turn away from the low sun, so that it falls on the fish.
                if (landed > 1.6f && landed < 3) angler.transform.Rotate(0, dt * 100, 0);
                if (landed > 0.9f) Once("rod-8-lifting");
                if (landed > 4) Once("rod-9-landed");
            }
            Step(dt);
        }
        Debug.Log($"BODY catch {angler.Sim.Fish} after {time:0} s, {angler.CaughtKg:0.00} kg, \"{angler.Note}\"");
    }

    /// Without play no frame ends: what was moved before a picture counts as moving in every one of its frames, and the smoothing over time smears it.
    /// The ash, lifted 12 mm, became a woven cloth with streaks in it (2026-12-25).
    internal static void Still()
    {
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            if (r.motionVectorGenerationMode == MotionVectorGenerationMode.Object) r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
    }

    public static void Render(Camera cam, int frames, System.Action each = null)
    {
        MirrorBuilder.Keep(cam); // or at both edges of the picture the lake mirrors bare sky
        // Outside play mode skinned meshes keep the shape of their first picture, so draw stiff copies.
        var stiff = new System.Collections.Generic.List<GameObject>();
        var soft = Object.FindObjectsByType<SkinnedMeshRenderer>();
        foreach (var s in soft)
        {
            if (!s.enabled || s.name.Contains("LOD") && !s.name.EndsWith("LOD0")) continue;
            var copy = new GameObject("stiff", typeof(MeshFilter), typeof(MeshRenderer)) { layer = s.gameObject.layer };
            var mesh = new Mesh();
            s.BakeMesh(mesh, true);
            copy.GetComponent<MeshFilter>().sharedMesh = mesh;
            copy.GetComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
            var look = new MaterialPropertyBlock();
            s.GetPropertyBlock(look);
            copy.GetComponent<MeshRenderer>().SetPropertyBlock(look);
            for (int m = 0; m < s.sharedMaterials.Length; m++)
                { s.GetPropertyBlock(look, m); if (!look.isEmpty) copy.GetComponent<MeshRenderer>().SetPropertyBlock(look, m); }
            copy.GetComponent<MeshRenderer>().lightProbeUsage = s.lightProbeUsage;
            copy.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
            copy.transform.localScale = s.transform.lossyScale;
            stiff.Add(copy);
        }
        foreach (var s in soft) s.forceRenderingOff = true;
        Still();
        for (int i = 0; i < frames; i++)
        {
            MirrorBuilder.Fresh();
            each?.Invoke();
            cam.Render();
        }
        foreach (var copy in stiff) { Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(copy); } // the meshes stayed, and Unity grew to 12 GB
        foreach (var s in soft) if (s) s.forceRenderingOff = false; // one may have been taken away meanwhile
    }

    static void Shot(string name, Vector3? from = null, Vector3? to = null)
    {
        var t = cam.transform;
        var (p, r) = (t.position, t.rotation);
        var held = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in t) held.Add(child);
        foreach (var child in held) child.SetParent(null, true); // the rod stays where it is
        if (from != null) t.SetPositionAndRotation(from.Value, Quaternion.LookRotation(to.Value - from.Value, Vector3.ProjectOnPlane(Vector3.up, to.Value - from.Value).sqrMagnitude > 1e-4f ? Vector3.up : r * Vector3.forward));
        cam.targetTexture = rt;
        Render(cam, 24);
        RenderTexture.active = rt;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes($"Logs/body/{name}.jpg", image.EncodeToJPG(90));
        Object.DestroyImmediate(image);
        RenderTexture.active = null;
        t.SetPositionAndRotation(p, r);
        foreach (var child in held) child.SetParent(t, true);
    }
}
