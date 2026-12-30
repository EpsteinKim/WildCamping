using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// Pictures of the camp and the boat as they are now, without building the world: Tools/unity.sh CampLook.Shoot "CAMP LOOKED". The scene is not saved.
/// Logs/look/views.txt, five lines a run at most: <picture> <hour> <lens> <thing in the scene> <eye x y z from it> <look at x y z from it>. An hour of 24 or more is lit by the lantern.
/// A picture named burn<seconds>... has the fire lit and fed with three logs so long before; with "bare" in its name the flames are left out; with "lamp" the lantern burns where it stands, with "held" in the hand, which is not seen; with "rake", coals are raked out to where it looks.
/// Logs/look/remake.txt: models of Assets/Art/Camp whose prefabs are made anew first.
public static class CampLook
{
    public static void Shoot()
    {
        CampBuilder.Afresh();
        if (File.Exists("Logs/look/remake.txt")) foreach (var name in File.ReadAllText("Logs/look/remake.txt").Split((char[])null, StringSplitOptions.RemoveEmptyEntries)) CampBuilder.Model(name, !CampLifeBuilder.Loose(name));
        RainBuilder.Soakable(); // what was made anew is dry
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        // The saved world may still hold an older block, which stood otherwise.
        (CampBuilder.land, CampBuilder.camp) = (ground, GameObject.Find("Camp").transform);
        CampBuilder.hearth = CampBuilder.camp.position;
        foreach (var old in new[] { "Chopping block", "camp_hatchet", "camp_chips" }) Object.DestroyImmediate(GameObject.Find(old));
        CampBuilder.Chopping();
        if (GameObject.Find("Rounds") is { } rounds) CampLifeBuilder.Lay(rounds.transform);
        if (!GameObject.Find("camp_airer")) CampBuilder.Airer();
        // So may it hold the rods' rest of plain tubes.
        if (GameObject.Find("Rod rest") is { } rest)
        {
            Object.DestroyImmediate(rest.transform.Find("Frame").gameObject);
            ((GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model("rodrest", false), rest.transform)).name = "Frame";
        }
        var day = Object.FindAnyObjectByType<Day>();
        var fire = Object.FindAnyObjectByType<Campfire>();
        var cam = Camera.main;
        foreach (var path in Object.FindObjectsByType<MeshFilter>().Where(f => f.name is "path" or "far path")) PlacesBuilder.Aside(path.sharedMesh = Object.Instantiate(path.sharedMesh));
        CampBuilder.Coals(fire);
        CampBuilder.Soot();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            if (AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh) is var file && (file.EndsWith("/firering.fbx") || file.EndsWith("/windbreak.fbx") || file.EndsWith("/cairn.fbx") || file.EndsWith("/hut.fbx")))
                r.sharedMaterials = AssetDatabase.LoadAllAssetsAtPath(file).OfType<GameObject>().First(g => g.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh == r.GetComponent<MeshFilter>().sharedMesh).GetComponent<MeshRenderer>().sharedMaterials.Select(m => file.EndsWith("/hut.fbx") ? PlacesBuilder.Household(m.name.Split('.')[0]) : PlacesBuilder.Stones(m.name.Split('.')[0], m)).ToArray();
        if (GameObject.Find("Rod rest") is { } stood) CampBuilder.Footed(stood.transform, "rest_stones");
        fire.logShapes = new[] { CampBuilder.Model("split_0"), CampBuilder.Model("split_1"), CampBuilder.Model("split_2") };
        RainBuilder.Soakable(); // as when the world is built: what was made anew above has the dry shader
        fire.Begin();
        float burnt = -1;
        // Grass is drawn by code in play mode only: without this the camp stood on a bare green carpet.
        var cover = Object.FindAnyObjectByType<GroundCover>();
        typeof(GroundCover).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(cover, null);
        Forest.Plants().CopyTo(cover.plants, 0);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
        Object.FindAnyObjectByType<Pot>().Begin();
        typeof(Boat).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Object.FindAnyObjectByType<Boat>(), null);
        var skins = BoatBuilder.Skins();
        foreach (var file in new[] { "boat", "oar" }) foreach (var made in AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Boat/{file}.fbx").GetComponentsInChildren<MeshRenderer>())
            foreach (var r in Object.FindAnyObjectByType<Boat>().GetComponentsInChildren<MeshRenderer>().Where(r => r.name == made.name && r.name.Contains("_LOD")))
                r.sharedMaterials = made.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(skins(m.name))).ToArray();
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        // Blending with earlier frames goes wrong where no time passes: it left speckled ghosts of ribs and planks in the boat.
        var plain = cam.GetComponent<HDAdditionalCameraData>();
        (plain.antialiasing, plain.allowDynamicResolution) = (HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing, false);
        cam.transform.SetParent(null);
        foreach (var water in Object.FindObjectsByType<WaterSurface>(FindObjectsInactive.Include)) if (water.geometryType == WaterGeometryType.Custom) Object.DestroyImmediate(water); // far ones, whose shape only a freshly built world has
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure);
        exposure.adaptationMode.Override(AdaptationMode.Fixed); // no time passes here in which the eye could adapt
        // The shadow maps as the running game cuts them (Settings.cs); the scene alone has four, the first of them 45 m long.
        var maps = new GameObject("Shadow distance").AddComponent<Volume>();
        (maps.priority, maps.profile) = (10, ScriptableObject.CreateInstance<VolumeProfile>());
        var cut = maps.profile.Add<HDShadowSettings>();
        cut.maxShadowDistance.Override(900);
        cut.cascadeShadowSplitCount.Override(Settings.Cascades);
        cut.cascadeShadowSplit0.Override(18f / 900);
        bool failed = false;
        Application.logMessageReceived += (_, _, type) => failed |= type == LogType.Exception; // a picture that cannot be drawn fills the memory at each try
        string folder = "Logs/look/" + DateTime.Now.ToString("HHmmss");
        Directory.CreateDirectory(folder);
        foreach (var line in File.ReadAllLines("Logs/look/views.txt").Where(l => l.Trim() != "").Take(5))
        {
            var w = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            float N(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
            var spot = w[3].Split(','); // or a place in the world, x,z
            var thing = spot.Length == 2 ? CampBuilder.camp.gameObject : GameObject.Find(w[3].Replace('_', ' ')) ?? GameObject.Find(w[3]) ?? throw new Exception("no " + w[3]);
            var at = spot.Length == 2 ? new Vector3(float.Parse(spot[0], CultureInfo.InvariantCulture), 0, float.Parse(spot[1], CultureInfo.InvariantCulture)) : thing.transform.position;
            at.y = ground.SampleHeight(at) + ground.transform.position.y;
            var turn = w.Length > 10 && w[10] == "own" ? Quaternion.Euler(0, thing.transform.eulerAngles.y, 0) : Quaternion.identity; // measured from the thing's own front
            Vector3 eye = at + turn * new Vector3(N(4), N(5), N(6)), to = at + turn * new Vector3(N(7), N(8), N(9));
            player.transform.position = new Vector3(eye.x, at.y, eye.z);
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye));
            cam.fieldOfView = N(2);
            double hour = w[1][0] != 'r' ? N(1) : Enumerable.Range(3, 200).Select(d => d * 24 + double.Parse(w[1][1..], CultureInfo.InvariantCulture)).First(h => Weather.At(h).Rain > 0.6f && Weather.At(h).Puddles > 0.7f); // r12: noon of the first day it pours then
            day.Show((float)hour);
            if (w[0].Contains("heel")) thing.transform.Rotate(0, 0, 8); // the boat, as it lies when one leans out
            TreeCheck.TellRain(cam); // the clock alone says whether it rains
            if (w[0].Contains("undrenched")) { Shader.SetGlobalVector("_Rain", Vector4.zero); Shader.SetGlobalFloat("_Wetness", 0); } // by the light of the rain, but dry: what the wet alone does
            // One exposure for all pictures so named: where a dark thing fills the view, the eye opens for it and hides how much darker it became.
            exposure.mode.Override(w[0].Contains("even") && !w[0].Contains("evening") ? ExposureMode.Fixed : ExposureMode.AutomaticHistogram);
            exposure.fixedExposure.Override(11);
            Debug.Log($"LIGHT {w[0]}: raise {Day.Raise:0.00}, wet {Shader.GetGlobalFloat("_Wetness"):0.00}");
            // As the game smooths its edges, over time: "game" in the name. The rest of the pictures do without, see above.
            bool played = w[0].Contains("game");
            (plain.antialiasing, plain.allowDynamicResolution) = (played ? HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing : HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing, played);
            if (w[0].Contains("drying")) // three on the pole: a crucian half dried, one done, a trout done
            {
                Save.Clock = () => 400;
                double Since(float dry) { double h = 400; while (DryFish.At(h, 400) < dry) h -= 0.25; return h; }
                var drying = Object.FindAnyObjectByType<Drying>();
                typeof(Drying).GetMethod("Find", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(drying, null);
                drying.Restore(new() { new() { kg = 0.25f, kind = "붕어", slot = 0, from = Since(0.5f) }, new() { kg = 0.25f, kind = "붕어", slot = 1, from = Since(1) }, new() { kg = 0.25f, kind = "무지개송어", slot = 2, from = Since(1) } });
            }
            if (w[0].Contains("stick")) ((GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model("stick"))).transform.SetPositionAndRotation(to + Vector3.forward * 0.77f, Quaternion.identity); // in the air, the end of its bark where one looks
            if (w[0].Contains("slab") && Object.FindAnyObjectByType<HotStone>() is { } stone) stone.slab.SetPositionAndRotation(stone.laid.position, stone.laid.rotation);
            if (w[0].StartsWith("burn"))
            {
                if (burnt < 0) { fire.Light(); for (int i = 0; i < (w[0].Contains("six") ? 6 : 3); i++) if (Object.Instantiate(fire.logShapes[i % 3], fire.transform.position + Vector3.up * 0.5f, Quaternion.identity).transform is var log && !fire.Feed(log)) Object.DestroyImmediate(log.gameObject); burnt = 0; }
                var puffs = Object.FindObjectsByType<ParticleSystem>();
                for (float until = float.Parse(new string(w[0].Skip(4).TakeWhile(char.IsDigit).ToArray())); burnt < until; burnt += 1 / 30f)
                {
                    fire.Tick(1 / 30f);
                    if (w[0].Contains("rake")) fire.Rake(to, 0, 1 / 30f);
                    if (until - burnt < 6) foreach (var p in puffs) p.Simulate(1 / 30f, true, false);
                }
                fire.Tick(0); // its light goes by the hour, too
            }
            if (w[0].Contains("lamp") || w[0].Contains("held"))
            {
                const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
                var lamp = Object.FindAnyObjectByType<Lantern>();
                bool held = w[0].Contains("held");
                player.transform.rotation = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
                typeof(Lantern).GetField("carried", hidden).SetValue(lamp, held);
                lamp.beam.colorTemperature = lamp.flame.colorTemperature = Lantern.Kelvin; // the saved world may hold an older one
                if (w[0].Contains("set")) lamp.lantern.SetPositionAndRotation(new Vector3(to.x, ground.SampleHeight(to) + ground.transform.position.y, to.z), Quaternion.identity); // put down where one looks
                if (held) lamp.lantern.SetPositionAndRotation(cam.transform.TransformPoint(new Vector3(-0.2f, -0.24f, 0.52f)), Quaternion.Euler(0, cam.transform.eulerAngles.y + 20, 0));
                if (w[0].Contains("aboard")) typeof(Lantern).GetMethod("Board", hidden).Invoke(lamp, new object[] { Object.FindAnyObjectByType<Boat>() });
                typeof(Lantern).GetMethod("Light", hidden).Invoke(lamp, new object[] { true });
                lamp.beam.cookie = (Texture)typeof(Lantern).GetMethod("Spread", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 0.2466f, 3f, lamp.Roofed ? Lantern.Up : 0f, held, 0f }); // as Begin does
            }
            if (w[0].Contains("pot")) { var pot = Object.FindAnyObjectByType<Pot>(); pot.Hang(); for (int i = 0; i < 90; i++) { pot.Tick(1 / 30f); fire.Tick(1 / 30f); } }
            if (w[0].Contains("glare")) { Shader.SetGlobalVector("_Hearth", Vector4.zero); fire.glow.cookie = (Texture)typeof(Lantern).GetMethod("Spread", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 0.19f, 1.6f, 0.45f, false, 0f }); } // as it was: neither ByTheFire (Lamp.hlsl) nor the evening's share (Campfire)
            if (w[0].StartsWith("burn")) Debug.Log($"TOP of the wood {fire.Top:0.000} m, {burnt:0} s"); // a pot hangs over it (Pot)
            // How far the logs reach out: the stones of the ring begin at 0.42 to 0.47.
            if (w[0].Contains("rake")) Debug.Log("WOOD reaches " + string.Join(", ", fire.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("split_") && f.name.EndsWith("LOD0")).Select(f => f.sharedMesh.vertices.Max(v => Vector3.ProjectOnPlane(f.transform.TransformPoint(v) - fire.transform.position, Vector3.up).magnitude).ToString("0.00"))));
            if (w[0].Contains("bare")) foreach (var r in fire.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial && r.sharedMaterial.shader.name.EndsWith("Flame")) r.enabled = false;
            // A scene from before these were built.
            if (GameObject.Find("camp_tarp") is { } tent) (tent.GetComponentInChildren<ClothShade>() is var shade && shade ? shade : CampBuilder.Shade(tent.transform)).Follow();
            if (w[3] == "camp_bag") CampBuilder.Lay(thing.transform);
            if (w[3] == "Chopping_block") CampBuilder.Strike(GameObject.Find("camp_hatchet").transform, thing.transform);
            var lantern = GameObject.Find("Lantern light");
            lantern.GetComponent<Light>().enabled = (float)hour >= 24 && !w[0].StartsWith("moon");
            lantern.transform.GetChild(0).gameObject.SetActive((float)hour >= 24 && !w[0].StartsWith("moon"));
            CampBuilder.Alight(lantern.transform);
            lantern.transform.GetChild(0).rotation = Lantern.Upright(lantern.transform.position - cam.transform.position);
            Object.FindAnyObjectByType<Wind>().Blow(w[0].Contains("gale") ? 14 : Wind.Speed); // time stands still in the editor: only the lean shows, not the swing
            MirrorBuilder.Keep(cam); // or the water mirrors the bare sky: pale bands by moonlight
            BodyCheck.Still();
            for (int i = 0; i < 30; i++)
            {
                if (i % 10 == 0) MirrorBuilder.Fresh();
                grow.Invoke(cover, null);
                cam.Render();
                if (failed) throw new Exception("not drawn: " + w[0]);
            }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            File.WriteAllBytes($"{folder}/{w[0]}.jpg", image.EncodeToJPG(92));
        }
        Debug.Log("CAMP LOOKED " + Path.GetFullPath(folder));
    }
}
