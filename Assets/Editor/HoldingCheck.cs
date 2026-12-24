using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The fish that can be seen, without play mode: who stands where, what frightens them, whether one takes the float, and how they look from the bank and the boat. Logs/holding.
public static class HoldingCheck
{
    const float Dt = 1 / 60f;
    static GameObject player;
    static Terrain ground;
    static Wildlife life;
    static Angler angler;
    static Holding holding;
    static double clock;

    /// The world anew, then all of it.
    public static void Whole()
    {
        WorldBuilder.Build();
        ShallowsCheck.Ask();
        Look();
    }

    /// Who is about at which hour, and the two other rods; without pictures.
    public static void Rods()
    {
        System.Type.GetType("TestRun, WildCamping.Tests").GetMethod("All").Invoke(null, null);
        Open();
        Who();
        Tackled();
        Debug.Log("HOLDING SEEN");
    }

    /// What `-campcheck holding` looks at, from the same stands.
    public static void Sights()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-sights";
        Directory.CreateDirectory(folder);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        Shader.SetGlobalVector("_Walker", new Vector4(1e6f, 0, 1e6f, 55));
        Shader.SetGlobalVector("_ShallowsHull", new Vector4(1e6f, 1e6f, 0, 1));
        var cam = Camera.main;
        var s = Object.FindAnyObjectByType<Shallows>();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        void Shot(string name, Vector3 at, float lens, System.Func<IEnumerable<GameObject>> bodies)
        {
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.fieldOfView = lens;
            cam.targetTexture = rt;
            var plants = ShallowsCheck.Plant(s, cam.transform.position);
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            Object.DestroyImmediate(plants);
            Must(CampLifePlay.Sees(cam.transform.position, at) && bodies().All(b => b.activeInHierarchy), $"{name}: {bodies().Count()} bodies at {at}, {(at - cam.transform.position).magnitude:0.0} m off, seen {CampLifePlay.Sees(cam.transform.position, at)}, {string.Join(" ", holding.groups.SelectMany(g => g.fish).Select(f => $"{f.doing} {f.alarm:0.00}"))}, {(Physics.Linecast(cam.transform.position, at + Vector3.up * 0.1f, out var hit) ? hit.collider.name : "free")}");
        }

        Set(9);
        Clear();
        var weed = s.stands.Where(t => t.at.x > 800 && life.Depth(t.at) is > 0.88f and < 1.4f).Select(t => new Vector3(t.at.x, -0.5f, t.at.z)).First(p => CampLifePlay.Uncovered(p) && CampLifePlay.Sight(life, p, 3.5f, 5.5f, -0.7f) != null);
        var stand = CampLifePlay.Sight(life, weed, 3.5f, 5.5f, -0.7f).Value;
        Stand(stand, weed);
        for (float t = 0; t < 2; t += Dt) life.Tick(Dt);
        var g = Settle("붕어", Waters.Lake, new Vector3(weed.x, 0, weed.z), 3, 0.6f);
        for (float t = 0; t < 4; t += Dt) life.Tick(Dt);
        Shot("1-nosing", g.fish[0].at, 30, () => g.fish.Select(f => f.body.gameObject));
        typeof(Holding).GetMethod("Scatter", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(holding, new object[] { g, stand });
        for (float t = 0; t < 0.45f; t += Dt) life.Tick(Dt);
        Shot("2-fleeing", g.fish[0].at, 30, () => g.fish.Select(f => f.body.gameObject));

        Set(12);
        Clear();
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.35f, pool.at.y);
        Stand(CampLifePlay.Sight(life, lane, 4.5f, 9, -0.2f).Value, lane);
        for (float t = 0; t < 2; t += Dt) life.Tick(Dt);
        g = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
        holding.Join(g, 0.25f, 3);
        for (float t = 0; t < 2; t += Dt) life.Tick(Dt);
        Shot("3-brook-trout", g.fish[0].at, 18, () => g.fish.Select(f => f.body.gameObject));

        Set(7.5f);
        Clear();
        var (shore, smelt) = CampLifePlay.SmeltStand(life, new Vector3(Island.Centre.x, 0, Island.Centre.y));
        Stand(shore, smelt);
        var shoal = life.Get<Smelt>();
        shoal.Settle(smelt);
        for (float t = 0; t < 3; t += Dt) life.Tick(Dt);
        Shot("4-smelt", shoal.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / shoal.fish.Count, 40, () => shoal.fish.Select(f => f.body.gameObject));
        Debug.Log("HOLDING SEEN");
    }

    /// The same crucians from the side the sun is on and from the other: lost in the glare, then plain. Logs/holding/<time>-glare.
    public static void Glare()
    {
        Open();
        var camp = player.transform.position; // the water straight out from it is kept open
        Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-glare";
        Directory.CreateDirectory(folder);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        Shader.SetGlobalVector("_Walker", new Vector4(1e6f, 0, 1e6f, 55));
        var cam = Camera.main;
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Set(16.5f);
        Clear();
        var s = Object.FindAnyObjectByType<Shallows>();
        // A clear brook pool, seen from either bank: the one across from the sun looks into its glare.
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var weed = new Vector3(pool.at.x, pool.level - pool.deep * 0.45f, pool.at.y);
        var sun = life.Sunward;
        var across = Vector3.Cross(Vector3.up, new Vector3(pool.along.x, 0, pool.along.y)).normalized;
        var flat = across * Mathf.Sign(Vector3.Dot(across, new Vector3(sun.x, 0, sun.z)));
        var g = holding.Put(Species.Of("산천어"), Waters.Stream, weed, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
        holding.Join(g, 0.3f, 3);
        flat *= (pool.half + 1.8f) / 4.5f;
        foreach (var (name, from) in new[] { ("1-into-the-sun", weed - flat * 4.5f), ("2-sun-behind", weed + flat * 4.5f) })
        {
            Stand(from, weed);
            for (float t = 0; t < 3; t += Dt) life.Tick(Dt);
            var at = g.fish[0].at;
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.fieldOfView = 30;
            cam.targetTexture = rt;
            var plants = ShallowsCheck.Plant(s, cam.transform.position);
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            Object.DestroyImmediate(plants);
            Must(true, $"{name}: seen {string.Join(" ", g.fish.Select(f => f.sight.seen.ToString("0.00")))}, dark {g.fish[0].sight.dark}, sun {sun}, eye {cam.transform.position}");
        }
        // The lake from the open shore below the camp, standing: a trout three metres out, morning, noon and evening.
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > -0.16f) shore.x -= 0.2f;
        var dry = shore + Vector3.right * 1.6f;
        var out3 = shore + Vector3.left * 3;
        foreach (var (hour, minnow) in new[] { (8.5f, false), (12f, false), (12f, true), (17.5f, false) })
        {
            Set(hour);
            Clear();
            var trout = holding.Put(Species.Of(hour == 12 && minnow ? "피라미" : "무지개송어"), Waters.Lake, new Vector3(out3.x, 0, out3.z), 0, Vector3.left);
            holding.Join(trout, hour == 12 && minnow ? 0.06f : 0.6f, 6);
            Stand(dry, out3);
            for (float t = 0; t < 3; t += Dt) life.Tick(Dt);
            var at = trout.fish[0].at;
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.fieldOfView = 30;
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/3-lake-{hour}{(minnow ? "-minnow" : "")}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            Must(true, $"lake {hour}: seen {trout.fish[0].sight.seen:0.00}, dark {trout.fish[0].sight.dark}, sun {life.Sunward}, eye {cam.transform.position}, fish {at}");
        }
        Debug.Log("HOLDING SEEN");
    }

    /// Brook fish over the stones one sees (Brook.Bed), which lie above the ground: the least gap between the body's line and those stones in 30 s,
    /// in the deepest slow pool and in the shallowest one that holds fish.
    public static void Beds()
    {
        Open();
        foreach (var pool in new[] { Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First(), Brook.Down.Where(n => n.deep > 0.45f && n.speed < 1.5f).OrderBy(n => n.deep).First() })
        {
            Clear();
            var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.6f, pool.at.y);
            var g = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
            holding.Join(g, 0.3f, 3); holding.Join(g, 0.2f, 2);
            float least = 9, under = 9;
            for (float t = 0; t < 30; t += Dt)
            {
                life.Tick(Dt);
                foreach (var f in g.fish)
                    if (Brook.Bed(new Vector2(f.at.x, f.at.z), out float y)) { least = Mathf.Min(least, f.at.y - y); under = Mathf.Min(under, f.at.y - life.GroundAt(f.at)); }
            }
            Must(least > 0, $"pool {pool.deep:0.00} m deep: least gap over the seen stones {least:0.00} m, over the ground {under:0.00} m");
        }
        // Then forced down: a fish pushed into the ground every second, in the brook and in the pool under the fall, must come up over the stones.
        var floor = typeof(Holding).GetMethod("Floor", BindingFlags.Instance | BindingFlags.NonPublic);
        var brookPool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var fall = Brook.Place(0, 8);
        float fallLevel = Brook.Level(new Vector3(fall.x, Brook.Floor, fall.y));
        foreach (var (name, waters, home, level) in new[] { ("brook", Waters.Stream, new Vector3(brookPool.at.x, brookPool.level - 0.3f, brookPool.at.y), brookPool.level), ("fall pool", Waters.Fall, new Vector3(fall.x, (float.IsNaN(fallLevel) ? Brook.Floor : fallLevel) - 0.4f, fall.y), float.IsNaN(fallLevel) ? Brook.Floor : fallLevel) })
        {
            Clear();
            Stand(home + Vector3.right * 5, home);
            Camera.main.transform.rotation = Quaternion.LookRotation(home - Camera.main.transform.position);
            var g = holding.Put(Species.Of("산천어"), waters, home, level, Vector3.forward);
            holding.Join(g, 0.3f, 3);
            float worst = 9, inside = 0, forced = 0, near = 9;
            for (float t = 0; t < 20; t += Dt)
            {
                var f = g.fish[0];
                if ((t % 1) < Dt) { f.at.y = life.GroundAt(f.at) - 0.02f; forced++; }
                life.Tick(Dt);
                var drawn = f.body.transform.position; // what is seen: the body, not f.at
                if ((t % 1) > 0.5f) near = Mathf.Min(near, Vector3.Distance(drawn, f.at));
                if ((t % 1) > 0.5f && Brook.Bed(new Vector2(drawn.x, drawn.z), out float y) && y < level) { worst = Mathf.Min(worst, drawn.y - y); if (drawn.y < y) inside += Dt; }
            }
            int good = 0, all = 0;
            for (int i = 0; i < 60; i++)
            {
                var p = home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (0.2f + 0.05f * i);
                if (!Brook.Bed(new Vector2(p.x, p.z), out float y) || y >= level) continue;
                all++;
                if ((float)floor.Invoke(holding, new object[] { g, p }) >= y + 0.079f) good++;
            }
            Must(inside == 0 && good == all && all > 10, $"{name}, forced down {forced} times: the body half a second later at least {worst:0.00} m over the seen stones, {inside:0.0} s inside them, body and f.at as close as {near:0.00} m, shown {g.fish[0].Seen}; Floor over the stones at {good} of {all} points (level {level:0.00}, ground {life.GroundAt(home):0.00})");
        }
        Debug.Log("HOLDING SEEN");
    }

    /// Night: the lantern set down at the water's edge below the camp, small fish gathered in its light, a trout going round its edge and rushing in. Logs/holding/<time>-night.
    public static void Night()
    {
        Open();
        var camp = player.transform.position;
        Object.FindAnyObjectByType<Trees>().Spawn();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-night";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Set(22.5f);
        Clear();
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > -0.05f) shore.x -= 0.2f;
        var lantern = Object.FindAnyObjectByType<Lantern>();
        var on = new Vector3(shore.x + 0.6f, 0, shore.z);
        on.y = Ground(on) + 0.02f;
        lantern.lantern.position = on;
        lantern.flame.enabled = true;
        foreach (Transform c in lantern.flame.transform) c.gameObject.SetActive(true);
        lantern.flame.intensity = Mathf.Max(lantern.flame.intensity, 2);
        lantern.flame.range = 7;
        Stand(shore + Vector3.right * 2.2f, shore + Vector3.left * 3);
        var trout = holding.Put(Species.Of("무지개송어"), Waters.Lake, shore + Vector3.left * 5, 0, Vector3.left);
        holding.Join(trout, 0.9f, 9);
        trout.fish[0].slash = 60;
        for (float t = 0; t < 8; t += Dt) life.Tick(Dt);
        var shoal = life.Get<Shoal>();
        void Shot(string name, Vector3 at)
        {
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.fieldOfView = 40;
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            var f = trout.fish[0];
            Must(shoal.Lamp != null && shoal.fish.Count > 0, $"{name}: lamp {shoal.Lamp}, {shoal.fish.Count} small fish at {shoal.Centre}, trout at {f.at} {(f.dashing ? "rushing" : "round the edge")}, seen {f.sight.seen:0.00}, lamplight there {life.LampLit(new Vector3(f.at.x, 0, f.at.z)):0.00}");
        }
        var water = shoal.Lamp ?? shore + Vector3.left;
        Shot("1-gathered", water + Vector3.down * 0.3f);
        trout.fish[0].slash = 0.01f;
        for (float t = 0; t < 4 && !trout.fish[0].dashing; t += Dt) life.Tick(Dt);
        for (float t = 0; t < 3 && trout.fish[0].dashing && Flat(trout.fish[0].at - shoal.Centre) > 0.7f; t += Dt) life.Tick(Dt);
        Shot("2-rush", water + Vector3.down * 0.3f);
        Debug.Log("HOLDING SEEN");
    }

    /// A big and a small trout at the same place, at noon and at dusk: by day the big one lies deep and close to its lie, at dusk it comes up. Logs/holding/<time>-sizes.
    public static void Sizes()
    {
        Open();
        var camp = player.transform.position;
        Object.FindAnyObjectByType<Trees>().Spawn();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-sizes";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > -0.05f) shore.x -= 0.2f;
        var home = shore;
        while (Ground(home) > -1.6f && home.x > shore.x - 15) home.x -= 0.2f; // where it is deep enough for both
        foreach (var (name, hour) in new[] { ("1-noon", 13f), ("2-dusk", 19.6f) })
        {
            Set(hour);
            Clear();
            var g = holding.Put(Species.Of("무지개송어"), Waters.Lake, home, 0, Vector3.left);
            var big = holding.Join(g, 2.2f, 26);
            var small = holding.Join(g, 0.25f, 3);
            Stand(shore + Vector3.right * 2, home);
            for (float t = 0; t < 12; t += Dt) life.Tick(Dt);
            var middle = (big.at + small.at) / 2;
            // From a little above, as from a high bank, so both can be seen through the surface.
            cam.transform.position = middle + new Vector3(2.2f, 3.2f, 0.4f);
            for (float t = 0; t < 1.5f; t += Dt) life.Tick(Dt); // their veils follow the new eye
            cam.transform.rotation = Quaternion.LookRotation(middle - cam.transform.position);
            cam.fieldOfView = 32;
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            Must(true, $"{name}: big {big.big:0.00} at depth {-big.at.y:0.00} m, {Flat(big.at - home):0.0} m from its lie; small {small.big:0.00} at depth {-small.at.y:0.00} m, {Flat(small.at - home):0.0} m off; water {-Ground(home):0.0} m");
        }
        Debug.Log("HOLDING SEEN");
    }

    /// A masu in a brook pool on a clear day and in the brown water after rain: in the spate it leaves the middle for the edge. Logs/holding/<time>-spate.
    public static void Brown()
    {
        Open();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-spate";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.35f, pool.at.y);
        int wet = 3;
        while (!(Weather.Of(wet).Comes && Weather.Of(wet).Strength > 0.5f && Weather.Of(wet).Long > 3)) wet++;
        var spell = Weather.Of(wet);
        foreach (var (name, at) in new[] { ("1-clear", 12.0 + 24 * (wet - 2)), ("2-brown-after-rain", spell.Start + spell.Long + 3) })
        {
            clock = at;
            Object.FindAnyObjectByType<Day>().Show(clock);
            Clear();
            Stand(CampLifePlay.Sight(life, lane, 4.5f, 9, -0.2f).Value, lane);
            var g = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
            var f = holding.Join(g, 0.3f, 4);
            for (float t = 0; t < 8; t += Dt) life.Tick(Dt);
            cam.transform.rotation = Quaternion.LookRotation(f.at - cam.transform.position);
            cam.fieldOfView = 24;
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            Must(true, $"{name}: spate {Spate.At(clock):0.00}, fish {Flat(f.at - lane):0.00} m from the middle of its lane, pool half width {pool.half:0.0} m");
        }
        Debug.Log("HOLDING SEEN");
    }

    /// Fish feeding where one can see it: a masu moving aside in its lane for what drifts, its flank flashing, and a trout tipping down to the bottom. Logs/holding/<time>-feeding.
    public static void Feeding()
    {
        Open();
        var camp = player.transform.position;
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-feeding";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        void Shot(string name, Vector3 at, float lens)
        {
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.fieldOfView = lens;
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 22);
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
        }
        Set(8);
        Clear();
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.35f, pool.at.y);
        Stand(CampLifePlay.Sight(life, lane, 4.5f, 9, -0.2f).Value, lane);
        var g = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
        var masu = holding.Join(g, 0.3f, 4);
        masu.feed = 3;
        float waited = 0;
        for (; waited < 30 && !(masu.taking > 0 && masu.taking < 0.3f); waited += Dt) life.Tick(Dt);
        Shot("1-masu-takes-in-its-lane", masu.at, 18);
        Must(masu.taking > 0, $"masu took after {waited:0.0} s, {Flat(masu.at - lane):0.00} m off its lie, roll {masu.roll:0.00}");

        Set(8);
        Clear();
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > -0.05f) shore.x -= 0.2f;
        var home = shore + Vector3.left * 4;
        var trout = holding.Put(Species.Of("무지개송어"), Waters.Lake, home, 0, Vector3.left);
        var t1 = holding.Join(trout, 0.7f, 7);
        t1.feed = 3;
        Stand(shore + Vector3.right * 2, home);
        waited = 0;
        for (; waited < 40 && t1.taking <= 0.5f; waited += Dt) life.Tick(Dt);
        cam.transform.position = t1.at + new Vector3(1.8f, 2.6f, 0.4f);
        for (float t = 0; t < 0.3f; t += Dt) life.Tick(Dt);
        Shot("2-trout-picks-off-the-bottom", t1.at, 30);
        Must(t1.taking > 0, $"trout tipped down after {waited:0.0} s");
        Debug.Log("HOLDING SEEN");
    }

    /// Reading the brook from its bank at dawn and dusk: a sip ring 10 and 25 m off on running water, a masu's feeding flash at each distance, and the midges.
    /// Tools/unity.sh HoldingCheck.BrookDawn "HOLDING SEEN" (and BrookDusk); pictures in Logs/holding/<time>-brook-<hour>.
    public static void BrookDawn() => Reading(5.6f);
    public static void BrookDusk() => Reading(19.3f);
    /// The brook's rings in steady rain, in the afternoon.
    public static void BrookRain() => Reading(15, 1);

    static void Reading(float hour, float wet = 0)
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        string folder = $"Logs/holding/{System.DateTime.Now:MMdd-HHmm}-brook-{hour:0.0}{(wet > 0 ? "-rain" : "")}";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Set(hour);
        if (wet > 0) ReadingCheck.Raining(wet);
        // A long reach of the lower brook: stand on its bank beside one node and look down the water to the nodes 10 and 25 m on.
        var run = global::Brook.Down;
        // Where rings are looked for: smooth glides and pools, not riffles. The 10 and 25 m points both on slow water, the reach as straight as can be.
        global::Brook.Node After(int i, float m) => run.First(n => n.s > run[i].s + m);
        int from = Enumerable.Range(0, run.Length).Where(i => run.Any(n => n.s > run[i].s + 26) && After(i, 10).speed < 0.6f && After(i, 25).speed < 0.6f && After(i, 10).half > 1 && After(i, 25).half > 1)
            .OrderBy(i => Vector2.Angle(run[i].along, After(i, 25).at - run[i].at)).First();
        var node = run[from];
        var side = new Vector3(-node.along.y, 0, node.along.x);
        var stand = new Vector3(node.at.x, 0, node.at.y);
        for (int k = 0; k < 80 && Ground(stand) < node.level + 0.05f; k++) stand += side * 0.1f;
        Vector3 On(float metres) { var n = run.First(q => q.s > node.s + metres); return new Vector3(n.at.x, n.level, n.at.y); }
        var near = On(10); var far_ = On(25);
        Stand(stand, (near + far_) / 2);
        foreach (var s in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) s.decalRegionAnchor = cam.transform;
        cam.fieldOfView = 50;
        cam.targetTexture = rt;
        cam.transform.rotation = Quaternion.LookRotation((near + far_) / 2 - cam.transform.position);
        void Shot(string name)
        {
            for (int i = 0; i < 21; i++) { ReadingCheck.RainFrame(); cam.Render(); }
            ReadingCheck.RainFrame();
            BodyCheck.Render(cam, 1);
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            Object.DestroyImmediate(image);
            RenderTexture.active = null;
        }
        Debug.Log($"HOLDING brook from node {from} ({node.s:0} m, {node.half:0.0} m half wide, speeds {On(10)} {run.First(q => q.s > node.s + 10).speed:0.00} {run.First(q => q.s > node.s + 25).speed:0.00} m/s), eye {cam.transform.position}, 10 m at {cam.WorldToViewportPoint(near)}, 25 m at {cam.WorldToViewportPoint(far_)}");
        var rings = life.Get<Rings>();
        typeof(Rings).GetField("wait", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rings, 1e9f);
        Clear();
        for (int i = 0; i < 30; i++) cam.Render();
        rings.Drop(near, 0.9f, 0.4f); rings.Drop(far_, 0.9f, 0.4f);
        for (float t = 0; t < 0.8f; t += Dt) life.Tick(Dt);
        Shot("1-sips-10-25m");
        for (float t = 0; t < 2; t += Dt) life.Tick(Dt);
        rings.Drop(near, 1.6f, 1); rings.Drop(far_, 1.6f, 1);
        for (float t = 0; t < 0.6f; t += Dt) life.Tick(Dt);
        Shot("2-rises-10-25m");
        if (wet > 0) { Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder)); return; }
        // A masu at each distance, feeding in its lane: pictured as it turns to take.
        foreach (var (name, at) in new[] { ("3-masu-flash-10m", near), ("4-masu-flash-25m", far_) })
        {
            Clear();
            var lane = at + Vector3.down * 0.3f;
            var g = holding.Put(Species.Of("산천어"), Waters.Stream, lane, at.y, -new Vector3(node.along.x, 0, node.along.y));
            var masu = holding.Join(g, 0.3f, 4);
            masu.feed = 3;
            float waited = 0;
            for (; waited < 30 && !(masu.taking > 0 && masu.taking < 0.3f); waited += Dt) life.Tick(Dt);
            Debug.Log($"HOLDING {name}: took {masu.taking > 0} after {waited:0.0} s, roll {masu.roll:0.00}, flash {masu.body.Flash:0.00}");
            Shot(name);
        }
        Clear();
        // The midges: one cloud over the water 10 m off, the other 25 m off, as Midges.Find puts them at dusk.
        var midges = life.Get<Midges>();
        var middle = (Vector3[])typeof(Midges).GetField("middle", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(midges);
        var shown = (float[])typeof(Midges).GetField("shown", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(midges);
        (middle[0], middle[1]) = (near + Vector3.up * 1.2f, far_ + Vector3.up * 1.2f);
        var look = cam.transform.rotation;
        cam.transform.rotation = Quaternion.Euler(-89, 0, 0); // queued drawings pile up outside play: look away until the frame that counts
        for (float t = 0; t < 3; t += Dt) { shown[0] = shown[1] = 1; life.Tick(Dt); }
        cam.transform.rotation = look;
        life.Tick(Dt);
        Debug.Log($"HOLDING midges at {middle[0]} {middle[1]}, shown {shown[0]:0.00} {shown[1]:0.00}");
        Shot("5-midges-10-25m");
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// The crucian spawn (Spawn): on the first spawning morning, from the bank 10 m off thick reeds, the splashing; the evening before; and the next afternoon, when they feed.
    /// Tools/unity.sh HoldingCheck.CrucianSpawn "HOLDING SEEN"; pictures in Logs/holding/<time>-spawn.
    public static void CrucianSpawn()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        string folder = $"Logs/holding/{System.DateTime.Now:MMdd-HHmm}-spawn";
        Directory.CreateDirectory(folder);
        int day = Enumerable.Range(3, 60).First(d => global::Spawn.Last(d) == d);
        clock = day * 24 + 6.5;
        Object.FindAnyObjectByType<Day>().Show(clock);
        Debug.Log($"HOLDING spawn on day {day} after the rain of day {day - 1} ({Weather.Of(day - 1).Start % 24:0.0} h for {Weather.Of(day - 1).Long:0.0} h), now {(global::Spawn.Now(clock))}");
        var cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt; cam.fieldOfView = 50;
        foreach (var s in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) s.decalRegionAnchor = cam.transform;
        void Shot(string name) { BodyCheck.Render(cam, 22); RenderTexture.active = rt; var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92)); Object.DestroyImmediate(image); RenderTexture.active = null; }
        // Thick reeds in water knee to thigh deep, and a dry place on the bank some ten metres off.
        var sh = Object.FindAnyObjectByType<Shallows>();
        var reeds = sh.stands.Select(t => t.at).Where(p => Shallows.At(p).weeds > 0.6f && life.Depth(p) is > 0.3f and < 1.1f).First(p => CampLifePlay.Sight(life, p, 9, 13, 0.3f) != null);
        Stand(CampLifePlay.Sight(life, reeds, 9, 13, 0.3f).Value, reeds);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(reeds.x, Wildlife.Still(reeds), reeds.z) - cam.transform.position);
        for (int i = 0; i < 30; i++) cam.Render();
        var signs = life.Get<Signs>();
        var soon = (System.Collections.IList)typeof(Signs).GetField("soon", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(signs);
        int shots = 0;
        for (float t = 0; t < 120 && shots < 3; t += Dt)
        {
            int had = soon.Count;
            life.Tick(Dt);
            if (soon.Count > had + 1) { for (float k = 0; k < 0.35f; k += Dt) life.Tick(Dt); Shot($"{++shots}-spawning-{t:0}s"); }
        }
        Debug.Log($"HOLDING spawning splashes pictured {shots}");
        // Their chance on a worm by the reeds at five in the evening: the usual day, then the day after the spawn.
        var spot = new Spot { waters = Waters.Lake, depth = 1.2f, hour = 17, weeds = 0.8f, offer = Offer.Worm };
        int Count(double at) { var s = spot; s.clock = at; var dice = new System.Random(9); return Enumerable.Range(0, 10000).Count(i => Species.Choose(s, () => (float)dice.NextDouble(), x => false, out float kg, out float pull)?.name == "붕어"); }
        Debug.Log($"HOLDING crucians of 10000 bites by the reeds at 17:00: usual {Count(0)}, spawning morning at 7 {Count(day * 24 + 7)}, the evening after {Count(day * 24 + 17)}");
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// The old masu's year, by its own methods and no pictures: a cast at noon, a spate, a fright, hooked and let go, back a month on, heavier, and the notebook's lines.
    /// Tools/unity.sh HoldingCheck.OldFish "HOLDING SEEN".
    public static void OldFish()
    {
        Open();
        var masu = Object.FindObjectsByType<OldTrout>(FindObjectsInactive.Include).FirstOrDefault(o => o.kind == "산천어");
        if (!masu)
        {
            // The scene is older than LiesBuilder's old masu: put it where LiesBuilder does.
            masu = new GameObject("Old masu").AddComponent<OldTrout>();
            var ledge = global::Brook.Place(-4, global::Brook.Landing + 2.2f);
            masu.transform.position = new Vector3(ledge.x, global::Brook.Floor, ledge.y);
            (masu.kind, masu.kg, masu.place) = ("산천어", 0.9f, "폭포 턱 밑");
        }
        OldTrout.All.Clear(); OldTrout.All.AddRange(Object.FindObjectsByType<OldTrout>(FindObjectsInactive.Include));
        typeof(OldTrout).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(masu, null);
        Angler.Catches.Clear();
        var call = typeof(OldTrout);
        object Get(string f) => call.GetField(f, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(masu);
        void Tick() => call.GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(masu, null);
        var lie = masu.transform.position;
        string Lines() => string.Join(" / ", OldTrout.Clues("산천어"));
        // A dry noon: no take, and a clue.
        int day = Enumerable.Range(3, 60).First(d => Spate.At(d * 24 + 13) < 0.05f);
        clock = day * 24 + 13;
        bool takes = masu.Takes(lie, Tackle.Fly);
        masu.Tried(lie);
        Must(!takes, "it takes a fly at a dry noon");
        Must(Lines().Contains("물이 불어"), "no clue about the hour: " + Lines());
        // A noon in a spate: it takes.
        int wet = Enumerable.Range(3, 60).First(d => Spate.At(d * 24 + 13) >= Wise.Spate);
        clock = wet * 24 + 13;
        Must(masu.Takes(lie, Tackle.Fly), $"it does not take at noon on day {wet} in a spate of {Spate.At(clock):0.00}");
        Must(!masu.Takes(lie, Tackle.Float), "it took a float");
        // A fright.
        call.GetMethod("Fright", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(masu, null);
        Must(!masu.Takes(lie, Tackle.Fly), "it takes just after a fright");
        Must(Lines().Contains("살며시"), "no clue about the fright: " + Lines());
        // Hooked two days on, landed and let go.
        clock += 50;
        float was = masu.kg;
        masu.Hooked();
        Angler.Catches.Add(new Catch { kind = "산천어", kg = was, hours = clock, released = true });
        Tick();
        Must(masu.kg > was, $"not heavier: {was} then {masu.kg}");
        clock += 24 * 10;
        Must(!masu.Takes(lie, Tackle.Fly) && OldTrout.Near(lie) != null, "back ten days after it was let go");
        clock = (int)(clock / 24 + Wise.Back) * 24 + 19;
        Must(masu.Takes(lie, Tackle.Fly), "not back a month on, at dusk");
        // Seen rolling again: the notebook says it came back.
        OldTrout.Seen.Add("산천어");
        call.GetMethod("Learn", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(masu, new object[] { Wise.Clue.Returned });
        Must(Lines().Contains("돌아왔다"), "no line about its return: " + Lines());
        Debug.Log($"HOLDING old masu {was:0.00} kg then {masu.kg:0.00} kg; the notebook: {OldTrout.Note("산천어", Angler.Catches)} / {Lines()}");
        // Hooked and lost: the line goes slack, nothing is landed.
        masu.Hooked();
        clock += 0.1;
        Tick();
        Must(Lines().Contains("이틀은"), "no line about the one that got away: " + Lines());
        clock += 50;
        // Kept this time: gone for good.
        masu.Hooked();
        Angler.Catches.Add(new Catch { kind = "산천어", kg = masu.kg, hours = clock, released = false });
        Tick();
        Must(!masu.Takes(lie, Tackle.Fly) && OldTrout.Note("산천어", Angler.Catches) == null && !OldTrout.Clues("산천어").Any(), "still there after it was kept");
        Debug.Log("HOLDING SEEN");
    }

    /// Crucians grubbing head down in water hardly deeper than they are long: their tails stand clear of the surface now and then.
    /// From the bank 10 m off at the player's eye, at 7:00 and at 19:00, each a sheet of 8 frames 0.35 s apart. Tools/unity.sh HoldingCheck.Tailing "HOLDING SEEN".
    public static void Tailing()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        string folder = $"Logs/holding/{System.DateTime.Now:MMdd-HHmm}-tailing";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        cam.fieldOfView = 60;
        foreach (var s in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) s.decalRegionAnchor = cam.transform;
        // Out from the camp's shore to water 22 cm deep, and back onto the bank 10 m from there.
        var spot = new Vector3(player.transform.position.x, 0, player.transform.position.z);
        for (int i = 0; i < 400 && Ground(spot) > -0.22f; i++) spot.x -= 0.1f;
        var home = new Vector3(spot.x, -0.12f, spot.z);
        var bank = spot; for (int i = 0; i < 300 && (Ground(bank) < 0.05f || bank.x - spot.x < 10); i++) bank.x += 0.1f;
        foreach (float hour in new[] { 7f, 19f })
        {
            Set(hour);
            Clear();
            Stand(bank, home);
            var g = holding.Put(Species.Of("붕어"), Waters.Lake, home, 0, Vector3.forward);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.5f, 5);
            for (int i = 0; i < 20; i++) cam.Render();
            for (float t = 0; t < 10; t += Dt) life.Tick(Dt);
            cam.transform.LookAt(home + Vector3.up * 0.1f);
            var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
            var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = small;
            int up = 0;
            for (int k = 0; k < 8; k++)
            {
                for (float t = 0; t < 0.35f; t += Dt) life.Tick(Dt);
                if (g.fish.Exists(f => f.tailUp > 0)) up++;
                BodyCheck.Render(cam, k == 0 ? 12 : 3); // about 30 renders for the strip (Tools/AGENT_RULES.md)
                RenderTexture.active = small;
                var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                sheet.SetPixels(960 * (k % 4), 540 * (1 - k / 4), 960, 540, frame.GetPixels());
                Object.DestroyImmediate(frame);
            }
            RenderTexture.active = null;
            File.WriteAllBytes($"{folder}/tailing-{hour:00}h.jpg", sheet.EncodeToJPG(90));
            var f0 = g.fish[0];
            Debug.Log($"HOLDING tailing {hour}h: {life.Depth(f0.at):0.00} m deep, fish {f0.body.Length:0.00} m, from {Vector3.Distance(cam.transform.position, f0.at):0.0} m; tail up in {up} of 8 frames, tail at {f0.body.Stem.position.y:0.00}, snout {f0.body.transform.position.y:0.00}, pitch {Mathf.Asin(-f0.body.transform.forward.y) * Mathf.Rad2Deg:0}, doing {f0.doing}, ground {Ground(f0.at):0.00}");
        }
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// A fish nosing at the float's bait, from the bank at the player's eye with the sun high: once a crucian that was seen before (Holding meets it
    /// to the bait), once one the angler sends unseen. Each a sheet of 8 frames 0.3 s apart from the moment it comes; the report counts the fish
    /// drawn within 1.5 m of the hook in every frame, which must be exactly one. Frames 0.45 s apart, struck at the take from the sixth on. Tools/unity.sh HoldingCheck.Nosing "HOLDING SEEN".
    public static void Nosing()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        angler.enabled = true;
        string folder = $"Logs/holding/{System.DateTime.Now:MMdd-HHmm}-nosing";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        Set(11.5f);
        angler.Tick(Dt);
        var (home, bank) = Place("붕어");
        foreach (var (name, meet) in new[] { ("meet", true), ("send", false) })
        {
            angler.Reel = true; Step(4); angler.Reel = false; Step(1); // the last fish off the rig and out of Holding's hands before its bodies go
            Clear();
            Stand(bank, home);
            if (meet) Settle("붕어", Waters.Lake, home, 3, 0.4f);
            float hold = 0.2f, time = 0;
            int casts = 0;
            while (time < 400 && angler.Sim.Fish != FishState.Approaching)
            {
                var sim = angler.Sim;
                if (meet) Set("wait", 99f); // only the seen ones
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    Step(Dt * 2); angler.Reel = false; Step(0.6f);
                    angler.Hold = true; Step(hold); angler.Hold = false; Step(3);
                    time += 4; casts++;
                    float off = new Vector2(angler.Sim.FloatPosition.x - bank.x, angler.Sim.FloatPosition.z - bank.z).magnitude, want = (home - bank).magnitude + (meet ? 1.5f : 0);
                    hold = Mathf.Clamp(hold + (want - off) * 0.03f, 0.05f, 1);
                    if (!meet && Of<float>("wait") > 4) Set("wait", 4f);
                    continue;
                }
                angler.Reel = sim.Fish == FishState.None && time % 50 > 45;
                Step(Dt); time += Dt;
            }
            var hook = angler.Sim.HookPosition;
            float deep = -Ground(hook);
            int Near() => Object.FindObjectsByType<Fish>(FindObjectsInactive.Exclude).Count(f => f.gameObject.activeInHierarchy && Vector3.Distance(f.transform.position, angler.Sim.HookPosition) < 1.5f);
            Debug.Log($"HOLDING nosing {name}: {Of<string>("kind")} comes after {time:0} s, {casts} casts; float {Vector3.Distance(cam.transform.position, hook):0.0} m off, {deep:0.00} m of water; shown by Holding {angler.Shown}");
            cam.transform.LookAt(hook);
            cam.fieldOfView = 40;
            var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
            var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = small;
            var counts = new System.Text.StringBuilder();
            for (int k = 0; k < 8; k++)
            {
                Step(0.45f);
                if (angler.Sim.Fish == FishState.Taking && k >= 5) { angler.Hold = true; Step(Dt * 2); angler.Hold = false; } // struck, to see it through the take
                counts.Append($"{angler.Sim.Fish}:{Near()} ");
                cam.transform.LookAt(angler.Sim.HookPosition);
                BodyCheck.Render(cam, k == 0 ? 12 : 3); // about 30 renders for the strip (Tools/AGENT_RULES.md)
                RenderTexture.active = small;
                var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                sheet.SetPixels(960 * (k % 4), 540 * (1 - k / 4), 960, 540, frame.GetPixels());
                Object.DestroyImmediate(frame);
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes($"{folder}/nosing-{name}.jpg", sheet.EncodeToJPG(90));
            Debug.Log($"HOLDING nosing {name} frames: {counts}");
            Must(!counts.ToString().Split(' ').Where(c => c.Length > 0).Any(c => int.Parse(c[(c.IndexOf(':') + 1)..]) > 1), "never two fish at the bait (0 is one still on its way, or unseen)");
        }
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// Steps, splashes and the float alone, after the other rods were in the hand.
    public static void Float()
    {
        Open();
        angler.enabled = false;
        Object.FindAnyObjectByType<Trees>().Spawn();
        Stalk();
        Debug.Log("HOLDING SEEN");
    }

    /// The world anew, and all but Heights, with the pictures of Sights.
    public static void Everything()
    {
        WorldBuilder.Build();
        ShallowsCheck.Ask();
        Rods();
        Stalk();
        Sights();
    }

    /// The two rods and the pictures of Sights.
    public static void RodsAndSights() { Rods(); Sights(); }

    /// The two rods, and the game for Tools/check_shallows.sh in the same turn.
    public static void RodsAndGame()
    {
        Rods();
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Builder.Mac();
    }

    public static void Look()
    {
        System.Type.GetType("TestRun, WildCamping.Tests").GetMethod("All").Invoke(null, null); // an assembly of its own that nothing may refer to
        Open();
        Who();
        Stalk();
        Tackled();
        Pictures();
        Debug.Log("HOLDING SEEN");
    }

    /// The unit tests and the mandarin's picture alone.
    public static void Rock()
    {
        System.Type.GetType("TestRun, WildCamping.Tests").GetMethod("All").Invoke(null, null);
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        Pictures("쏘가리");
        Debug.Log("HOLDING SEEN");
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static void Must(bool good, string what) => Debug.Log((good ? "HOLDING ok " : "HOLDING WRONG ") + what);

    static void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        life = Object.FindAnyObjectByType<Wildlife>();
        Save.Clock = () => clock;
        GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>().absorptionDistance = 12; // as WorldBuilder now builds it; the saved scene may be older
        Wildlife.Hour = () => (float)(clock % 24);
        Object.FindAnyObjectByType<Shallows>().Sow();
        angler = player.GetComponent<Angler>();
        angler.bot = true;
        angler.GetType().GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(angler, null);
        life.Begin();
        // It looked for the animals before there were any.
        typeof(Angler).GetField("life", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, life);
        holding = life.Get<Holding>();
    }

    /// The first dry day's hour.
    static void Set(float hour) { int d = 1; while (Weather.Of(d - 1).Comes || Weather.Of(d).Comes || Weather.Of(d + 1).Comes) d++; clock = d * 24 + hour; Object.FindAnyObjectByType<Day>().Show(clock); }

    static void Stand(Vector3 p, Vector3 look)
    {
        p.y = Mathf.Max(Ground(p), Wildlife.Still(p) - 0.8f);
        player.transform.position = p;
        var way = look - p; way.y = 0;
        player.transform.rotation = Quaternion.LookRotation(way);
        Camera.main.transform.localRotation = Quaternion.identity;
        Physics.SyncTransforms();
    }

    static void Step(float seconds, System.Action each = null)
    {
        for (float t = 0; t < seconds; t += Dt) { clock += Dt / 100; life.Tick(Dt); angler.Tick(Dt); each?.Invoke(); }
    }

    static void Clear() { foreach (var g in holding.groups) foreach (var f in g.fish) Object.DestroyImmediate(f.body.gameObject); holding.groups.Clear(); typeof(Holding).GetField("spare", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(holding, new Dictionary<string, Stack<Fish>>()); }

    /// Stands along the shore at several hours and counts whom the search finds by itself.
    static void Who()
    {
        Object.FindAnyObjectByType<Trees>().Spawn();
        var spots = Object.FindAnyObjectByType<Shallows>().stands.Where((_, i) => i % 190 == 0).Select(s => s.at).Where(p => p.x > 800)
            .Concat(BoulderBuilder.Heaps.Select(h => new Vector3(h.x, 0, h.y))).ToArray();
        float day = 0;
        foreach (float hour in new[] { 5.5f, 9.6f, 11, 13, 15.5f, 18.8f })
        {
            Set(hour);
            int with = 0;
            var found = new List<string>();
            foreach (var spot in spots)
            {
                Clear();
                var bank = spot;
                for (int i = 0; i < 200 && Ground(bank) < 0.3f; i++) bank += (new Vector3(1400, 0, spot.z + 100) - bank).normalized * 0.25f;
                Stand(bank, bank + Vector3.right);
                Physics.SyncTransforms();
                Step(3);
                if (holding.groups.Count > 0) with++;
                found.AddRange(holding.groups.Select(g => $"{(g.rests ? "resting " : "")}{g.who.name} x{g.fish.Count} {g.fish[0].kg:0.00} kg {-Ground(g.home):0.0} m deep"));
                foreach (var g in holding.groups) if (!g.rests && !g.who.haunts.Any(h => h.Fits(new Spot { waters = g.waters, depth = life.Depth(g.home), hour = Wildlife.Hour() }))) Must(false, $"{g.who.name} where the table has none, {g.home}");
            }
            if (hour is > 9 and < 17) day += with / (spots.Length * 4f);
            Debug.Log($"HOLDING at {hour}: fish seen from {with} of {spots.Length} places: {string.Join(", ", found)}");
        }
        Must(day is > 0.2f and < 0.5f, $"by day {day:0.00} of the places show something");
        Clear();
    }

    /// Where a kind is put for the trials: a place of that kind of cover, and the bank it is seen from.
    static (Vector3 home, Vector3 bank) Place(string kind)
    {
        var s = Object.FindAnyObjectByType<Shallows>();
        var dice = new System.Random(5);
        Vector3 home = default, bank = default;
        for (int i = 0; i < 20000; i++)
        {
            if (kind == "붕어" && i >= s.stands.Length) break;
            var (middle, reach) = kind == "붕어" ? (s.stands[i].at, 0.5f) : kind == "잉어" ? (new Vector3(960, 0, 372), 30f) : kind == "쏘가리" ? (new Vector3(BoulderBuilder.Heaps[0].x, 0, BoulderBuilder.Heaps[0].y), 4f) : (default, 0f);
            var p = middle + Quaternion.Euler(0, (float)dice.NextDouble() * 360, 0) * Vector3.forward * ((float)dice.NextDouble() * reach);
            float depth = -Ground(p);
            var c = Shallows.At(p);
            bool good = kind switch { "붕어" => p.x > 800 && depth is > 0.88f and < 1.4f && c.weeds > 0.3f, "잉어" => depth is > 1.2f and < 2.4f && c.weeds < 0.3f, _ => depth > 1.3f };
            if (!good) continue;
            for (int a = 0; a < 36; a++)
                for (float d = 6; d < 13; d += 0.5f)
                {
                    var b = p + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * d;
                    if (Ground(b) is > 0.05f and < 0.5f && Shallows.At(b).weeds < 0.3f && Shallows.At((b + p) / 2).weeds < 1) { (home, bank) = (p, b); i = int.MaxValue - 1; a = 99; break; }
                }
        }
        Must(home != default, $"a place for {kind}: {home}, {Ground(home):0.0}, from {bank}, {(home - bank).magnitude:0.0} m");
        return (home, bank);
    }

    static Holding.Group Settle(string kind, Waters waters, Vector3 home, int many, float kg)
    {
        var who = Species.Of(kind);
        var face = Vector3.zero;
        if (Wary.HabitOf(who, waters) == Habit.Still)
        {
            var with = new object[] { home, face, false };
            Must((bool)typeof(Holding).GetMethod("Beside", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(holding, with), "room beside the rock");
            (home, face) = ((Vector3)with[0], (Vector3)with[1]);
            Must(Holding.Clear(home) && Holding.Clear(home - face * 0.45f), $"and it is not inside a stone, {home}");
        }
        var g = holding.Put(who, waters, home, 0, face);
        for (int i = 0; i < many; i++) holding.Join(g, kg * (1 - 0.2f * i), who.might + who.pull * kg);
        return g;
    }

    static void Stalk()
    {
        angler.enabled = true; // the trial of the rods leaves it off, and then nothing is bait
        Set(5.6f);
        angler.Tick(Dt);
        var (home, bank) = Place("붕어");

        // Standing still they stay; walking up they go, and they are back some minutes later.
        Clear();
        Stand(bank, home);
        var g = Settle("붕어", Waters.Lake, home, 3, 0.4f);
        Step(30);
        Must(g.fish.All(f => f.Seen && f.doing == Holding.Doing.Idle), $"they bear one who stands still at {(home - bank).magnitude:0.0} m");
        float strayed = g.fish.Max(f => new Vector2(f.at.x - home.x, f.at.z - home.z).magnitude);
        Must(strayed < 2.2f && g.fish.All(f => f.at.y > Ground(f.at) && f.at.y < -0.1f && f.at.y > -0.9f), $"and stay in their weed, {strayed:0.0} m off at most");
        var start = player.transform.position;
        float went = 0, bolted = -1;
        Step(4, () => { if (bolted >= 0) return; went += 2.4f * Dt; player.transform.position = start + (home - bank).normalized * went; if (g.fish.Any(f => f.doing == Holding.Doing.Bolt)) bolted = (home - player.transform.position).magnitude; });
        Must(bolted > 0, $"someone who walks up sends them off at {bolted:0.0} m");
        player.transform.position = start;
        Step(6);
        Must(g.fish.All(f => !f.Seen), "gone");
        Step(200);
        Must(g.fish.All(f => f.Seen), "back when it has been quiet");

        // A hundred floats each way, as numbers: hard on the head, and softly a few metres beyond.
        foreach (var (name, off, speed) in new[] { ("hard on the head", 0.4f, 14f), ("hard, 4.5 m beyond", 4.5f, 14f), ("soft, 2 m beyond", 2, 5) })
        {
            Clear();
            g = Settle("붕어", Waters.Lake, home, 1, 0.4f);
            typeof(Holding).GetField("fall", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(holding, speed);
            holding.Startle(g.fish[0].at + Vector3.forward * off, 5);
            Debug.Log($"HOLDING a float {name}: {g.fish[0].doing}, alarm {g.fish[0].alarm:0.00}");
        }

        // With the real rod, from the bank, until one is landed: the same fish, weight and all.
        Clear();
        int takes = 0, turns = 0, casts = 0;
        bool same = false, shown = true;
        float time = 0;
        Stand(bank, home);
        g = Settle("붕어", Waters.Lake, home, 3, 0.4f);
        var weights = g.fish.Select(f => f.kg).ToArray();
        float hold = 0.2f, lies = 0;
        var last = FishState.None;
        int had = Angler.Catches.Count;
        while (time < 600 && Angler.Catches.Count == had)
        {
            var sim = angler.Sim;
            typeof(Angler).GetField("wait", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, 99f); // nobody unseen
            if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
            {
                Step(Dt * 2); angler.Reel = false; Step(0.6f); // the angler has to see it wound in before the button is let go
                angler.Hold = true; Step(hold); angler.Hold = false; Step(3);
                time += 4; casts++; lies = 0;
                float off = new Vector2(angler.Sim.FloatPosition.x - bank.x, angler.Sim.FloatPosition.z - bank.z).magnitude, want = (home - bank).magnitude + 3;
                hold = Mathf.Clamp(hold + (want - off) * 0.03f, 0.05f, 1);
                if (casts < 5) Debug.Log($"HOLDING cast {casts}: {off:0.0} m of {want:0.0}, {string.Join(" ", g.fish.Select(f => $"{f.doing} {f.alarm:0.0}"))}, \"{angler.Note}\"");
                continue;
            }
            if (sim.Fish != last)
            {
                if (sim.Fish == FishState.Approaching) { takes++; same = weights.Contains(g.fish.First(f => f.doing == Holding.Doing.OnHook).kg); }
                if (last is FishState.Approaching or FishState.Nibbling && sim.Fish == FishState.Taking) shown = g.fish.Where(f => f.doing == Holding.Doing.OnHook).All(f => f.Seen) || shown;
                last = sim.Fish;
            }
            turns = g.fish.Count(f => f.turned > 0);
            if (sim.Fish == FishState.Taking) { lies += Dt; if (lies > 0.8f) { lies = 0; angler.Hold = true; Step(Dt * 2); angler.Hold = false; } }
            else if (sim.Fish == FishState.None) lies += Dt;
            angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && lies > 60;
            Step(Dt); time += Dt;
        }
        bool caught = Angler.Catches.Count > had;
        Must(caught && weights.Contains(Angler.Catches[^1].kg) && Angler.Catches[^1].kind == "붕어" && same, $"one of the three is landed after {time:0} s, {casts} casts, {takes} takes, {turns} turned away: {(caught ? Angler.Catches[^1].kg : 0):0.00} kg of {string.Join(" ", weights)}");
        angler.Reel = false; Step(2); angler.Hold = true; Step(Dt * 2); angler.Hold = false; Step(1);
        Must(g.fish.Count == 2, $"and is missing from the weed once it is kept, {g.fish.Count} left");
        angler.enabled = false;
    }

    /// Whether a shoal sent off by a splash comes back and takes again, or stays locked: four crucians in their weed at 10:30, the float cast
    /// every 26 s to land inside Notices of them, 20 seeds of 6 minutes each, until the first take. Per seed the cast it came on, and for the
    /// dead ones what every fish was doing at each cast. Tools/unity.sh HoldingCheck.Recast "HOLDING SEEN"
    public static void Recast()
    {
        Open();
        angler.enabled = true;
        Object.FindAnyObjectByType<Trees>().Spawn();
        Set(10.5f);
        angler.Tick(Dt);
        var (home, bank) = Place("붕어");
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var back = new List<string>();
        int bit = 0, seeds = 20;
        for (int seed = 0; seed < seeds; seed++)
        {
            Random.InitState(seed * 7919 + 1);
            Clear();
            Memory.All.Clear();
            Stand(bank, home);
            var g = Settle("붕어", Waters.Lake, home, 4, 0.4f);
            Step(20);
            float time = 0, hold = 0.2f, lies = 0, took = -1;
            int casts = 0, scatters = 0;
            bool wasAway = false;
            var log = new System.Text.StringBuilder();
            while (time < 360 && took < 0)
            {
                var sim = angler.Sim;
                typeof(Angler).GetField("wait", flags).SetValue(angler, 99f); // only the shoal, no unseen fish sent
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    Step(Dt * 2); angler.Reel = false; Step(0.6f);
                    angler.Hold = true; Step(hold); angler.Hold = false; Step(3);
                    time += 3.6f + hold; casts++; lies = 0;
                    float off = new Vector2(angler.Sim.FloatPosition.x - bank.x, angler.Sim.FloatPosition.z - bank.z).magnitude, want = (home - bank).magnitude + 2;
                    hold = Mathf.Clamp(hold + (want - off) * 0.03f, 0.05f, 1);
                    float fromShoal = g.fish.Count > 0 ? g.fish.Min(f => Vector3.Distance(f.at, angler.Sim.HookPosition)) : -1;
                    log.Append($"\n  cast {casts} at {time:0}s, float {fromShoal:0.0} m from the nearest, back in {g.back - life.Now:0}s, memory {Memory.Wariness(g.home, Save.Clock()):0.00}, keen {(typeof(Holding).GetField("keen", flags).GetValue(holding) != null)}, hooked {(typeof(Holding).GetField("hooked", flags).GetValue(holding) != null)}, fish: {string.Join(", ", g.fish.Select(f => $"{f.doing} alarm {f.alarm:0.00} turned {Mathf.Max(0, f.turned - life.Now):0}s {Vector3.Distance(f.at, g.home):0.0}m from home"))}");
                    continue;
                }
                bool away = g.fish.Any(f => f.doing is Holding.Doing.Bolt or Holding.Doing.Away);
                if (away && !wasAway) scatters++;
                wasAway = away;
                if (sim.Fish is FishState.Approaching or FishState.Nibbling or FishState.Taking) { took = time; break; }
                lies += Dt;
                angler.Reel = lies > 22;
                Step(Dt); time += Dt;
            }
            if (took >= 0) bit++;
            Debug.Log($"HOLDING recast seed {seed}: {(took >= 0 ? $"take after {took:0} s on cast {casts}" : $"no take in {casts} casts")}, scattered {scatters} times, groups {holding.groups.Count}{(took < 0 && seed < 6 ? log.ToString() : "")}");
            // Let a take run out unstruck, so that no fish is left on the bait when the next seed clears them.
            angler.Reel = false;
            for (float t = 0; t < 60 && angler.Sim.Fish != FishState.None; t += 1) Step(1);
            angler.Reel = true; Step(4); angler.Reel = false;
        }
        Debug.Log($"HOLDING recast: {bit} of {seeds} seeds had a take within 6 minutes");
        Debug.Log("HOLDING SEEN");
    }

    /// A crucian coming to the float's bait, seen from the eye: 8 frames a second apart from the moment one notices it, then the 4 s around
    /// the take a half second apart. Its gestures: it stops and turns to it, comes, hangs nose to it, and takes. Logs/holding/<time>-coming.
    /// What clear water now shows of the fish moving, each as a strip of 8 frames 0.35 s apart from where a player stands, by day: trout cruising
    /// off the bank, a crucian shoal coming after a hooked one, and the crucians spawning in the reeds. Each frame logs what the fish are doing.
    /// Tools/unity.sh HoldingCheck.Motion "HOLDING SEEN" -> Logs/holding/<time>-motion.
    public static void Motion()
    {
        Open();
        angler.enabled = true;
        Object.FindAnyObjectByType<Trees>().Spawn();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-motion";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        float gap = 0.35f;
        var phaseOf = typeof(global::Fish).GetField("phase", flags);
        // Over `seconds`, for every shown fish each frame: the angle between its body and its way through the water (the current taken off in a brook),
        // how fast it turns when nearly still, and tail beats a second against body lengths a second through the water.
        void Gaits(string name, Holding.Group g, float seconds, bool brook)
        {
            var last = g.fish.ToDictionary(f => f, f => (pos: f.body.transform.position, yaw: f.body.transform.eulerAngles.y, phase: (float)phaseOf.GetValue(f.body)));
            int moving = 0, slips = 0, still = 0, spins = 0, beatsLow = 0, beatsHigh = 0, all = 0;
            var lines = new List<string>();
            for (float t = 0; t < seconds; t += Dt)
            {
                Step(Dt);
                foreach (var f in g.fish)
                {
                    if (!f.Seen || !last.ContainsKey(f)) continue;
                    var (pos, yaw, ph) = last[f];
                    var now = f.body.transform.position;
                    var through = (now - pos) / Dt - (brook ? Brook.Drift(now) : Vector3.zero);
                    through.y = 0;
                    float speed = through.magnitude, lengths = speed / f.body.Length;
                    var axis = f.body.transform.forward; axis.y = 0;
                    float slip = speed > 0.08f ? Vector3.Angle(axis, through) : 0, turn = Mathf.Abs(Mathf.DeltaAngle(yaw, f.body.transform.eulerAngles.y)) / Dt;
                    float beats = ((float)phaseOf.GetValue(f.body) - ph) / (2 * Mathf.PI) / Dt;
                    all++;
                    if (speed > 0.08f) { moving++; if (slip > 25) slips++; }
                    else { still++; if (turn > 60) spins++; }
                    // A trout beats about 1 + 0.75 a body length a second; far less, the body glides on nothing; far more, it churns standing.
                    float want = 1.1f + 0.75f * Mathf.Min(lengths, 6);
                    if (beats < want * 0.5f && f.doing != Holding.Doing.Away) beatsLow++;
                    if (beats > want * 2.2f) beatsHigh++;
                    if (all % 600 == 1) lines.Add($"{f.doing} through the water {speed:0.00} m/s ({lengths:0.0} L/s), slip {slip:0} deg, turn {turn:0} deg/s, beats {beats:0.0}/s against {want:0.0}");
                    last[f] = (now, f.body.transform.eulerAngles.y, (float)phaseOf.GetValue(f.body));
                }
            }
            string Share(int n, int of) => of > 0 ? $"{100f * n / of:0}%" : "-";
            Debug.Log($"HOLDING gaits {name}: {all} fish-frames; moving {moving}, of them sliding over 25 deg {Share(slips, moving)}; nearly still {still}, of them turning over 60 deg/s {Share(spins, still)}; tail beats under half of a real trout's {Share(beatsLow, all)}, over twice {Share(beatsHigh, all)}\n  {string.Join("\n  ", lines)}");
        }
        void Strip(string name, System.Func<Vector3> aim, float lens, System.Func<string> state)
        {
            var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
            var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = small; cam.fieldOfView = lens;
            var log = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                if (i > 0) Step(gap);
                foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false; // the rod and the float are not looked at here
                cam.transform.rotation = Quaternion.LookRotation(aim() - cam.transform.position);
                BodyCheck.Render(cam, i == 0 ? 24 : 6);
                RenderTexture.active = small;
                var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                sheet.SetPixels(960 * (i % 4), 540 * (1 - i / 4), 960, 540, frame.GetPixels());
                Object.DestroyImmediate(frame);
                log.Add(state());
            }
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{folder}/{name}.jpg", sheet.EncodeToJPG(88));
            Object.DestroyImmediate(sheet); small.Release();
            Debug.Log($"HOLDING motion {name}:\n  {string.Join("\n  ", log)}");
        }
        string Fish(Holding.Group g) => string.Join(" | ", g.fish.Select(f => $"{f.doing} {f.speed:0.00} m/s, {f.at.y - life.GroundAt(f.at):0.00} over the ground, {(f.Seen ? "shown" : "hidden")}"));
        Vector3 Middle(Holding.Group g) => g.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / Mathf.Max(1, g.fish.Count);

        // 1. Trout cruising some 6 m off the open shore below the camp, at noon.
        Set(12);
        angler.Tick(Dt);
        var camp = player.transform.position;
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > -0.2f) shore.x -= 0.2f;
        var out6 = shore + Vector3.left * 4.5f;
        Clear();
        var trout = holding.Put(Species.Of("무지개송어"), Waters.Lake, new Vector3(out6.x, 0, out6.z), 0, Vector3.forward);
        holding.Join(trout, 0.8f, 8); holding.Join(trout, 0.6f, 6);
        Stand(shore + Vector3.right * 1.5f, out6);
        Step(6);
        Debug.Log($"HOLDING motion trout: habit {trout.habit}, {Vector3.Distance(cam.transform.position, Middle(trout)):0.0} m off, {life.Depth(out6):0.0} m deep");
        gap = 0.28f;
        Strip("1-cruising-trout", () => Middle(trout), 25, () => Fish(trout));
        gap = 0.35f;
        Gaits("lake trout", trout, 30, false);

        // 2. A crucian shoal in its weed, one of them hooked close by: the others come after it.
        var (home, bank) = Place("붕어");
        bank = home + Vector3.Scale(bank - home, new Vector3(1, 0, 1)).normalized * 5.5f; // close, as Coming
        Clear();
        Stand(bank, home);
        var g = Settle("붕어", Waters.Lake, home, 4, 0.4f);
        Step(10);
        typeof(Angler).GetMethod("NewRig", flags).Invoke(angler, null);
        typeof(Angler).GetMethod("Be", flags).Invoke(angler, new object[] { Species.Of("붕어"), 0.4f });
        foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, flags).SetValue(angler, true);
        var at = home + (bank - home).normalized * 1.5f; at.y = -0.5f;
        Debug.Log($"HOLDING motion hooked {angler.Sim.Hook(at, 0.4f, 3, Species.Of("붕어").nature)}");
        var tired = typeof(FishingSim).GetProperty("Stamina");
        for (float t = 0; t < 2.5f; t += Dt) { tired.SetValue(angler.Sim, 0.6f); Step(Dt); }
        Strip("2-shoal-following", () => angler.Sim.FishPosition, 30, () => $"hooked {angler.Sim.Fish} at {angler.Sim.FishPosition - home}, shoal {Fish(g)}");
        angler.Reel = false;
        typeof(Angler).GetMethod("NewRig", flags).Invoke(angler, null);

        // 3. Masu holding in the current of the deepest slow brook pool: the same numbers, through the water.
        Set(9);
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        Clear();
        var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.5f, pool.at.y);
        var masu = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
        holding.Join(masu, 0.3f, 3); holding.Join(masu, 0.25f, 2.5f);
        Stand(lane + new Vector3(-pool.along.y, 0, pool.along.x) * (pool.half + 2), lane);
        Step(5);
        Gaits("brook masu", masu, 30, true);

        // 4. The crucians spawning, as CrucianSpawn looks at them, and close up where the splash just was.
        int day = Enumerable.Range(3, 60).First(d => global::Spawn.Last(d) == d);
        clock = day * 24 + 8.5;
        Object.FindAnyObjectByType<Day>().Show(clock);
        Clear();
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (var sf in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) sf.decalRegionAnchor = cam.transform;
        void Shot(string name, float lens) { cam.targetTexture = rt; cam.fieldOfView = lens; BodyCheck.Render(cam, 22); RenderTexture.active = rt; var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92)); Object.DestroyImmediate(image); RenderTexture.active = null; cam.targetTexture = null; }
        var sh = Object.FindAnyObjectByType<Shallows>();
        var reeds = sh.stands.Select(t => t.at).Where(p => Shallows.At(p).weeds > 0.6f && life.Depth(p) is > 0.3f and < 1.1f).First(p => CampLifePlay.Sight(life, p, 9, 13, 0.3f) != null);
        Stand(CampLifePlay.Sight(life, reeds, 9, 13, 0.3f).Value, reeds);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(reeds.x, Wildlife.Still(reeds), reeds.z) - cam.transform.position);
        for (int i = 0; i < 30; i++) cam.Render();
        var signs = life.Get<Signs>();
        var soon = (System.Collections.IList)typeof(Signs).GetField("soon", flags).GetValue(signs);
        var breaking = (System.Collections.IList)typeof(Signs).GetField("breaking", flags).GetValue(signs);
        int shots = 0;
        for (float t = 0; t < 150 && shots < 4; t += Dt)
        {
            int had = soon.Count;
            life.Tick(Dt);
            if (soon.Count <= had + 1) continue;
            var where = ((System.ValueTuple<float, Vector3, float, float>)soon[soon.Count - 1]).Item2;
            for (float k = 0; k < 0.2f; k += Dt) life.Tick(Dt);
            var look = cam.transform.rotation;
            Shot($"spawn-{++shots}-wide", 50);
            cam.transform.rotation = Quaternion.LookRotation(where - cam.transform.position);
            Shot($"spawn-{shots}-close", 16);
            cam.transform.rotation = look;
            Debug.Log($"HOLDING spawn {shots}: splash {Vector3.Distance(where, cam.transform.position):0.0} m off, bodies breaking the surface {breaking.Count}");
        }
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// The surface up close: a fish's ring on the lake at 8, 15 and 25 m by day, at dusk and by moonlight, and in a brook pool; then a spawning
    /// crucian's back put 8 m off in the reeds, twice. Logs/holding/<time>-surface.
    public static void Surface()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-surface";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (var sf in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) sf.decalRegionAnchor = cam.transform;
        void Shot(string name, Vector3 at, float lens)
        {
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.targetTexture = rt; cam.fieldOfView = lens; BodyCheck.Render(cam, 12);
            RenderTexture.active = rt; var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92)); Object.DestroyImmediate(image); RenderTexture.active = null; cam.targetTexture = null;
        }
        var rings = life.Get<Rings>();
        var camp = player.transform.position;
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > 0.05f) shore.x -= 0.2f;
        foreach (var (hour, when) in new[] { (12f, "day"), (19.6f, "dusk"), (23.5f, "night") })
        {
            Set(hour);
            Clear();
            Stand(shore + Vector3.right * 1.5f, shore + Vector3.left * 10);
            foreach (var off in new[] { 8f, 15f, 25f })
            {
                var at = shore + Vector3.left * off + Vector3.forward * (off * 0.1f);
                at.y = 0;
                rings.Drop(at, 1.0f, 0.8f);
                Step(0.6f);
                Shot($"ring-{when}-{off}m", at, off < 10 ? 20 : 12);
            }
        }
        // A rise in the brook's deepest slow pool, from its bank.
        Set(12);
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var mid = new Vector3(pool.at.x, pool.level, pool.at.y);
        Stand(mid + new Vector3(-pool.along.y, 0, pool.along.x) * (pool.half + 3), mid);
        rings.Drop(mid, 0.8f, 0.8f);
        Step(0.5f);
        Shot("ring-brook-day", mid, 25);

        // A spawning crucian's back, 8 m off in the reeds, in the middle of a splash, twice.
        int day = Enumerable.Range(3, 60).First(d => global::Spawn.Last(d) == d);
        clock = day * 24 + 8.5;
        Object.FindAnyObjectByType<Day>().Show(clock);
        var sh = Object.FindAnyObjectByType<Shallows>();
        var reeds = sh.stands.Select(t => t.at).Where(p => Shallows.At(p).weeds > 0.6f && life.Depth(p) is > 0.3f and < 1.1f).First(p => CampLifePlay.Sight(life, p, 7, 9, 0.3f) != null);
        Stand(CampLifePlay.Sight(life, reeds, 7, 9, 0.3f).Value, reeds);
        var signs = life.Get<Signs>();
        var breakIt = typeof(Signs).GetMethod("Break", flags);
        var spot = new Vector3(reeds.x, Wildlife.Still(reeds), reeds.z);
        foreach (var name in new[] { "back-1", "back-2" })
        {
            rings.Spray(spot, 7, Rings.Heft(0.5f, 1));
            rings.Drop(spot, 1.1f, 0.8f);
            breakIt.Invoke(signs, new object[] { spot });
            for (float t = 0; t < 0.25f; t += Dt) life.Tick(Dt);
            Shot($"spawn-{name}-8m", spot, 14);
            for (float t = 0; t < 2; t += Dt) life.Tick(Dt);
        }
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// The rings of Surface on the lake in real rain, its curtain and drops drawn, at noon or at dusk, with the float 12 m out; and all at once as the eye sees it. Logs/holding/<time>-rings-light, -full.
    public static void LightRainRings() => RainRings("light", 12, r => r is > 0.2f and < 0.36f);
    public static void FullRainRings() => RainRings("full", 12, r => r > 0.9f);
    public static void LightRainDusk() => RainRings("light", 19.6f, r => r is > 0.2f and < 0.36f);
    public static void FullRainDusk() => RainRings("full", 19.6f, r => r > 0.9f);

    /// What the angler has to find in the rain, all of it 25 m off as the eye sees it: the float on the left, then a sip, a roll and a splash. Half a second on, and when the drops' own rings of that moment are long gone.
    public static void CalmRainFar() => RainRings("calm-far", 39, null);
    public static void StrongRainFar() => RainRings("strong-far", 37.3f, null);

    static void RainRings(string rain, float hour, System.Func<float, bool> wanted)
    {
        bool afar = wanted == null; // `hour` is the clock itself
        var (wide, high) = afar ? (2560, 1440) : (1920, 1080);
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-rings-" + rain;
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Tell(object on, string what, params object[] with) => on.GetType().GetMethod(what, flags).Invoke(on, with);
        var fire = Object.FindAnyObjectByType<Campfire>();
        Tell(fire, "Begin");
        var drops = Object.FindAnyObjectByType<Rain>();
        drops.puddle = new Material(drops.puddle);
        life.water.decalRegionAnchor = cam.transform;
        life.water.deformationRes = WildlifeBuilder.LakeRings;
        foreach (var sf in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) sf.decalRegionAnchor = cam.transform;
        var profile = Object.FindAnyObjectByType<Wind>().GetComponent<UnityEngine.Rendering.Volume>().profile;
        if (profile.TryGet(out UnityEngine.Rendering.HighDefinition.Exposure exposure)) exposure.adaptationMode.Override(UnityEngine.Rendering.HighDefinition.AdaptationMode.Fixed);
        var rings = life.Get<Rings>();
        typeof(Rings).GetField("wait", flags).SetValue(rings, 1e9f);
        var bobber = (Transform)typeof(Angler).GetField("bobber", flags).GetValue(angler);
        bobber.SetParent(null);
        foreach (var r in bobber.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
        var rt = cam.targetTexture = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(wide, high, TextureFormat.RGB24, false);
        var shore = new Vector3(player.transform.position.x, 0, player.transform.position.z);
        while (Ground(shore) > 0.05f) shore.x -= 0.2f;
        Stand(shore + Vector3.right * 1.5f, shore + Vector3.left * 10);
        Vector3 At(float off, float aside) => new(shore.x - off, 0, shore.z + off * aside);
        float seconds = 40;
        string when = hour < 18 ? "day" : "dusk";
        {
            float late = Rain.Late(cam.transform.position);
            clock = afar ? hour : Enumerable.Range(2, 2000).Select(d => d * 24.0 + hour).First(c => wanted(Weather.At(c, late).Rain) && Weather.At(c, late).Cloud > 0.95f);
            Object.FindAnyObjectByType<Day>().Show(clock);
            Tell(fire, "LightSmoke", 0f);
            var sky = Weather.Now;
            var spell = Weather.Near(clock);
            Tell(drops, "Awake");
            for (int i = 0; i < 20; i++) Tell(drops, "Chart", cam.transform.position);
            Tell(drops, "Update"); // asked for once: no frame ends here, and the curtain would be painted over itself
            Shader.SetGlobalVector("_Rain", new Vector4(sky.Rain, sky.Puddles, sky.Drip, sky.Steam));
            Shader.SetGlobalFloat("_Wetness", sky.Wet);
            Shader.SetGlobalVector("_Spell", new Vector4((float)(clock - spell.Start), spell.Long, spell.Strength, sky.Steam));
            Debug.Log($"HOLDING rings {when}: clock {clock:0.0}, rain {sky.Rain:0.00}, cloud {sky.Cloud:0.00}");
            var way = At(afar ? 25 : 12, afar ? -0.2f : -0.12f);
            bobber.gameObject.SetActive(true);
            bobber.SetPositionAndRotation(way, Quaternion.identity);
            bobber.localScale = Vector3.one * (Vector3.Distance(cam.transform.position, way) / 3.5f);
            void Shot(string name, Vector3 at, float lens, int frames)
            {
                cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
                cam.fieldOfView = lens;
                for (int i = 0; i < frames; i++)
                {
                    (UnityEngine.Rendering.RenderPipelineManager.currentPipeline as UnityEngine.Rendering.HighDefinition.HDRenderPipeline)?.RequestSkyEnvironmentUpdate();
                    var move = Shader.GetGlobalVector("_RainMove");
                    Shader.SetGlobalVector("_RainMove", new Vector4(move.x, move.y - 0.1f, move.z, seconds += 1 / 60f));
                    cam.Render();
                }
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            }
            void Tick(float t) { for (; t > 0; t -= Dt) life.Tick(Dt); }
            MirrorBuilder.Take(cam);
            if (afar)
            {
                rings.Drop(At(25, 0), 0.9f, 0.4f); rings.Drop(At(25, 0.2f), 1.3f, 0.5f); rings.Drop(At(25, 0.4f), 1.8f, 1); // as Risers does
                Tick(0.6f); Shot("0.6s", At(25, 0.1f), 65, 24);
                Tick(0.9f); Shot("1.5s", At(25, 0.1f), 65, 12);
                cam.targetTexture = null;
                Debug.Log($"HOLDING SEEN {Path.GetFullPath(folder)} rain {sky.Rain:0.00} wind {Wind.Force:0.0}");
                return;
            }
            Shot($"{when}-float-12m", way, 12, 24);
            foreach (var off in new[] { 8f, 15f, 25f })
            {
                var at = At(off, 0.1f);
                rings.Drop(at, 1.0f, 0.8f);
                Tick(0.6f);
                Shot($"{when}-ring-{off}m", at, off < 10 ? 20 : 12, 12);
                Tick(4);
            }
            foreach (var off in new[] { 8f, 15f, 25f }) rings.Drop(At(off, 0.1f), 1.0f, 0.8f);
            Tick(0.6f);
            Shot($"{when}-all", At(15, 0), 65, 12);
            Tick(4);
        }
        cam.targetTexture = null;
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// What a player standing where he would stand can make out, as strips of 8 frames 0.3 s apart: the crucian shoal after a hooked one, crucians
    /// spawning in the reeds, the smelt off the island from the boat, a masu in its brook lane taking; each calm and in a light wind, or at noon and
    /// in the evening. The log gives each fish's Glimpse (1 plain, 0 lost). Tools/unity.sh HoldingCheck.Seen "HOLDING SEEN" -> Logs/holding/<time>-seen.
    public static void Seen()
    {
        Open();
        angler.enabled = true;
        Object.FindAnyObjectByType<Trees>().Spawn();
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-seen";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var lake = GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>();
        foreach (var sf in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) sf.decalRegionAnchor = cam.transform;
        void Weather(bool windy)
        {
            Shader.SetGlobalVector("_Wind", new Vector4(0.8f, 0.6f, windy ? 3 : 0.4f, 0));
            (lake.largeWindSpeed, lake.ripplesWindSpeed) = windy ? (7f, 4f) : (2f, 1f);
        }
        Vector3? eyeAt = null;
        void Strip(string name, System.Func<Vector3> aim, float lens, System.Func<string> state)
        {
            var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
            var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = small; cam.fieldOfView = lens;
            var log = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                if (i > 0) Step(0.3f);
                foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
                foreach (var r in Of<Transform>("bobber").GetComponentsInChildren<Renderer>()) r.enabled = false;
                if (eyeAt is Vector3 e) cam.transform.position = e;
                cam.transform.rotation = Quaternion.LookRotation(aim() - cam.transform.position);
                BodyCheck.Render(cam, i == 0 ? 24 : 6);
                RenderTexture.active = small;
                var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                sheet.SetPixels(960 * (i % 4), 540 * (1 - i / 4), 960, 540, frame.GetPixels());
                Object.DestroyImmediate(frame);
                if (i % 3 == 0) log.Add(state());
            }
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{folder}/{name}.jpg", sheet.EncodeToJPG(88));
            Object.DestroyImmediate(sheet); small.Release();
            Debug.Log($"HOLDING seen {name}:\n  {string.Join("\n  ", log)}");
        }
        string Fish(Holding.Group g) => string.Join(" | ", g.fish.Select(f => $"{f.doing} {Vector3.Distance(f.at, cam.transform.position):0.0} m, {g.level - f.at.y:0.00} down, glimpse {f.sight.seen:0.00}{(f.Seen ? "" : " hidden")}"));
        Vector3 Middle(Holding.Group g) => g.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / Mathf.Max(1, g.fish.Count);

        // 1. The crucian shoal after a hooked one, from 5.5 m on the bank.
        foreach (var (hour, windy, name) in new[] { (12f, false, "noon-calm"), (18.5f, true, "evening-wind") })
        {
            Set(hour); Weather(windy); angler.Tick(Dt);
            var (home, bank) = Place("붕어");
            bank = home + Vector3.Scale(bank - home, new Vector3(1, 0, 1)).normalized * 5.5f;
            Clear(); eyeAt = null;
            typeof(Angler).GetMethod("NewRig", flags).Invoke(angler, null);
            Stand(bank, home);
            var g = Settle("붕어", Waters.Lake, home, 4, 0.4f);
            Step(10);
            typeof(Angler).GetMethod("Be", flags).Invoke(angler, new object[] { Species.Of("붕어"), 0.4f });
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, flags).SetValue(angler, true);
            var at = home + (bank - home).normalized * 1.2f; at.y = -0.45f;
            angler.Sim.Hook(at, 0.4f, 3, Species.Of("붕어").nature);
            var tired = typeof(FishingSim).GetProperty("Stamina");
            for (float t = 0; t < 2; t += Dt) { tired.SetValue(angler.Sim, 0.6f); Step(Dt); }
            Strip($"1-following-{name}", () => angler.Sim.FishPosition, 30, () => $"hooked {angler.Sim.Fish} {Vector3.Distance(angler.Sim.FishPosition, cam.transform.position):0.0} m; shoal {Fish(g)}");
            typeof(Angler).GetMethod("NewRig", flags).Invoke(angler, null);
        }

        // 2. A masu in its brook lane, taking what drifts, from the bank.
        foreach (var (hour, name) in new[] { (12f, "noon"), (18.5f, "evening") })
        {
            Set(hour); Weather(false);
            Clear(); eyeAt = null;
            var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
            var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.35f, pool.at.y);
            Stand(CampLifePlay.Sight(life, lane, 4.5f, 9, -0.2f).Value, lane);
            var g = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y));
            var masu = holding.Join(g, 0.3f, 4);
            masu.feed = 1.5f;
            for (float w8 = 0; w8 < 20 && masu.taking <= 0; w8 += Dt) life.Tick(Dt);
            Strip($"2-masu-lane-{name}", () => masu.at, 22, () => $"masu {Fish(g)}, taking {masu.taking:0.00}");
        }

        // 3. Crucians spawning in the reeds 8 m off, at half past eight, calm and in a light wind: a few splashes put there.
        int day = Enumerable.Range(3, 60).First(d => global::Spawn.Last(d) == d);
        var signs = life.Get<Signs>();
        var breakIt = typeof(Signs).GetMethod("Break", flags);
        var rings = life.Get<Rings>();
        foreach (var (windy, name) in new[] { (false, "calm"), (true, "wind") })
        {
            clock = day * 24 + 8.5; Object.FindAnyObjectByType<Day>().Show(clock); Weather(windy);
            Clear(); eyeAt = null;
            var sh = Object.FindAnyObjectByType<Shallows>();
            var reeds = sh.stands.Select(t => t.at).Where(p => Shallows.At(p).weeds > 0.6f && life.Depth(p) is > 0.3f and < 1.1f).First(p => CampLifePlay.Sight(life, p, 7, 9, 0.3f) != null);
            Stand(CampLifePlay.Sight(life, reeds, 7, 9, 0.3f).Value, reeds);
            var spot = new Vector3(reeds.x, Wildlife.Still(reeds), reeds.z);
            int k = 0;
            Strip($"3-spawning-{name}", () => { if (k++ % 3 == 0) { var p = spot + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f)); rings.Spray(p, 7, Rings.Heft(0.5f, 1)); rings.Drop(p, 1.1f, 0.8f); breakIt.Invoke(signs, new object[] { p }); } return spot; }, 20, () => "spawning splashes put every 0.9 s");
        }

        // 4. The smelt off the island at eight, from a boat 12 m off them, the eye a metre over the water.
        var shoalField = typeof(Shoal).GetField("fish", flags | BindingFlags.Public);
        foreach (var (windy, name) in new[] { (false, "calm"), (true, "wind") })
        {
            Set(8); Weather(windy);
            Clear();
            var smelt = life.Get<Smelt>();
            var near = new Vector3(Island.Centre.x, 0, Island.Centre.y) + new Vector3(Island.Reach + 15, 0, 0);
            player.transform.position = near; Physics.SyncTransforms();
            eyeAt = near + Vector3.up;
            cam.transform.position = eyeAt.Value;
            var list = (System.Collections.IList)shoalField.GetValue(smelt);
            // They come out of sight at random; here they are put 12 m off, over the deep where they keep.
            if (list.Count == 0) { var spot = near + Vector3.left * 12; for (int i = 0; i < 40 && !(life.GroundAt(spot) is < -2.4f and > -9); i++) spot += Vector3.left; typeof(Shoal).GetMethod("Settle").Invoke(smelt, new object[] { spot }); }
            for (float t = 0; t < 6; t += Dt) life.Tick(Dt);
            Vector3 Mid() { var sum = Vector3.zero; int n = 0; foreach (var o in list) { sum += (Vector3)o.GetType().GetField("at").GetValue(o); n++; } return n > 0 ? sum / n : near + Vector3.left * 12; }
            // The boat 10 m off them, the eye a metre over the water.
            var them = Mid();
            var boatAt = them + Vector3.Scale(near - them, new Vector3(1, 0, 1)).normalized * 10; boatAt.y = 0;
            player.transform.position = boatAt; Physics.SyncTransforms();
            eyeAt = boatAt + Vector3.up;
            for (float t = 0; t < 2; t += Dt) life.Tick(Dt);
            // Their dimples: how many rings are spreading just now, and the newest one through a long lens.
            var pool = (System.Array)typeof(Rings).GetField("pool", flags).GetValue(life.Get<Rings>());
            Vector3? Newest() { Vector3? best = null; float young = 9; foreach (var o in pool) { float age = (float)o.GetType().GetField("age").GetValue(o), lifeOf = (float)o.GetType().GetField("life").GetValue(o); var d = (UnityEngine.Rendering.HighDefinition.WaterDecal)o.GetType().GetField("decal").GetValue(o); if (age <= lifeOf && age < young && d.gameObject.activeSelf) (young, best) = (age, d.transform.position); } return best; }
            int Live() { int n = 0; foreach (var o in pool) if ((float)o.GetType().GetField("age").GetValue(o) <= (float)o.GetType().GetField("life").GetValue(o)) n++; return n; }
            Strip($"4-smelt-dimple-{name}", () => Newest() ?? Mid(), 10, () => $"rings spreading {Live()}, newest {(Newest() is Vector3 r ? Vector3.Distance(r, cam.transform.position).ToString("0.0") + " m" : "none")}");
            Strip($"4-smelt-boat-{name}", Mid, 30, () => $"smelt {list.Count}, {Vector3.Distance(Mid(), cam.transform.position):0.0} m off");
        }
        eyeAt = null;
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// The shore's small fish and groundbait at noon in a calm: a handful 5.5 m from the eye in water 0.5 to 1 m deep, a shoal settled 8 m off it,
    /// and one strip over the next minute (8 frames 8.5 s apart), with Pouch's own Drift played each frame (it ticks only in play): the shoal coming
    /// and the dimples over the cloud thickening once it is there. Tools/unity.sh HoldingCheck.Groundbait "HOLDING SEEN".
    public static void Groundbait()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-groundbait";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        Set(12);
        Shader.SetGlobalVector("_Wind", new Vector4(0.8f, 0.6f, 0.4f, 0));
        var lake = GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>();
        (lake.largeWindSpeed, lake.ripplesWindSpeed) = (2f, 1f);
        foreach (var sf in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) sf.decalRegionAnchor = cam.transform;
        Clear();
        Chum.Clear();
        // A handful 5 to 6 m out from where one stands, in water 0.5 to 1 m deep.
        var camp = player.transform.position;
        var shore = new Vector3(camp.x, 0, camp.z);
        while (Ground(shore) > 0.05f) shore.x -= 0.2f;
        var spot = shore; spot.y = 0;
        while (life.Depth(spot) < 0.5f && spot.x > shore.x - 30) spot.x -= 0.25f;
        var stand = spot + Vector3.right * 5.5f;
        Stand(stand, spot);
        var minnows = life.Get<Shoal>();
        var from = spot + Vector3.forward * 8;
        for (int i = 0; i < 30 && life.Depth(from) < 0.4f; i++) from += Vector3.left * 0.5f;
        minnows.Settle(from);
        // Pouch ticks only in play; here its own Drift is played each frame: the Gather and the dimples over the cloud.
        var pouch = player.GetComponent<Pouch>();
        typeof(Chore).GetField("eye", flags).SetValue(pouch, cam.transform); // as Chore.Begin gives it
        var drift = typeof(Pouch).GetMethod("Drift", flags);
        Step(3);
        Debug.Log($"HOLDING groundbait: spot {Vector3.Distance(cam.transform.position, spot):0.0} m from the eye, {life.Depth(spot):0.0} m deep; shoal {minnows.fish.Count} fish, {Flat(minnows.Centre - spot):0.0} m off");
        Chum.Throw(spot, Save.Clock(), 1);
        var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        for (int k = 0; k < 8; k++)
        {
            for (float t = 0; t < (k == 0 ? 0 : 8.5f); t += Dt)
            {
                // To prove the picture shows rings at all: an ordinary fish rise 2.5 m to the side, just before each picture.
                if (t + Dt >= 8.5f - 0.6f && t < 8.5f - 0.6f) life.Get<Rings>().Drop(new Vector3(spot.x, Wildlife.Still(spot), spot.z + 2.5f), 1, 1);
                drift.Invoke(pouch, new object[] { Dt }); Step(Dt);
            }
            foreach (var r in Of<Transform>("bobber").GetComponentsInChildren<Renderer>()) r.enabled = false;
            cam.transform.rotation = Quaternion.LookRotation(spot - cam.transform.position);
            (cam.targetTexture, cam.fieldOfView) = (small, 40);
            BodyCheck.Render(cam, k == 0 ? 12 : 3); // about 30 renders for the strip (Tools/AGENT_RULES.md)
            RenderTexture.active = small;
            var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            sheet.SetPixels(960 * (k % 4), 540 * (1 - k / 4), 960, 540, frame.GetPixels());
            Object.DestroyImmediate(frame);
            Debug.Log($"HOLDING groundbait {k * 8.5f:0} s: cloud {Chum.Cloud(spot, Save.Clock()):0.00}, shoal {Flat(minnows.Centre - spot):0.0} m off, {minnows.Here(spot, 2) * 100:0}% within 2 m; on screen {cam.WorldToViewportPoint(minnows.fish[0].at)}, top of the first {minnows.fish[0].at.y - Wildlife.Still(minnows.fish[0].at):0.000} m, drawn {minnows.fish[0].body.gameObject.activeInHierarchy} {minnows.fish[0].body.transform.lossyScale.x:0.00}");
        }
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes($"{folder}/groundbait-a-minute.jpg", sheet.EncodeToJPG(88));
        Debug.Log($"HOLDING groundbait rings dropped: {typeof(Rings).GetField("next", flags).GetValue(life.Get<Rings>())}");
        // Near by, looking down from 2.5 m: there the fish themselves show. Four pictures two seconds apart.
        Stand(spot + Vector3.right * 2.5f, spot);
        var near = new Texture2D(960 * 4, 540, TextureFormat.RGB24, false);
        for (int k = 0; k < 4; k++)
        {
            for (float t = 0; t < 2; t += Dt) { drift.Invoke(pouch, new object[] { Dt }); Step(Dt); }
            cam.transform.rotation = Quaternion.LookRotation(spot - cam.transform.position);
            (cam.targetTexture, cam.fieldOfView) = (small, 50);
            BodyCheck.Render(cam, 4);
            RenderTexture.active = small;
            var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            near.SetPixels(960 * k, 0, 960, 540, frame.GetPixels());
            Object.DestroyImmediate(frame);
        }
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes($"{folder}/groundbait-near.jpg", near.EncodeToJPG(88));
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// The world built anew (the line's material as the build has it), then Coming.
    public static void ComingFresh() { WorldBuilder.Build(); Coming(); }

    public static void Coming()
    {
        Open();
        angler.enabled = true;
        Object.FindAnyObjectByType<Trees>().Spawn();
        Set(10.5f);
        angler.Tick(Dt);
        var (home, bank) = Place("붕어");
        bank = home + Vector3.Scale(bank - home, new Vector3(1, 0, 1)).normalized * 5.5f; // close, as one sight-fishing stands; standing still they bear it
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-coming";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        float lens = 22;
        void Sheet(string name, float gap)
        {
            var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
            var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = small; cam.fieldOfView = lens;
            for (int i = 0; i < 8; i++)
            {
                if (i > 0) Step(gap);
                cam.transform.rotation = Quaternion.LookRotation(angler.Sim.HookPosition + Vector3.up * 0.2f - cam.transform.position);
                BodyCheck.Render(cam, i == 0 ? 24 : 6);
                RenderTexture.active = small;
                var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                sheet.SetPixels(960 * (i % 4), 540 * (1 - i / 4), 960, 540, frame.GetPixels());
                Object.DestroyImmediate(frame);
            }
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{folder}/{name}.jpg", sheet.EncodeToJPG(88));
            Object.DestroyImmediate(sheet); small.Release();
        }
        for (int seed = 0; seed < 12; seed++)
        {
            Random.InitState(seed * 31 + 7);
            Clear(); Memory.All.Clear();
            Stand(bank, home);
            var g = Settle("붕어", Waters.Lake, home, 3, 0.4f);
            Step(20);
            // A soft cast that lands 2.5 m beyond the shoal, as a careful angler does.
            float hold = 0.08f, time = 0;
            bool shot = false;
            for (int cast = 0; cast < 8 && !shot; cast++)
            {
                angler.Reel = true; for (float t = 0; t < 20 && angler.Sim.LineLength > 1.2f; t += Dt) Step(Dt); Step(Dt * 2); angler.Reel = false; Step(0.6f);
                angler.Hold = true; Step(hold); angler.Hold = false; Step(3);
                float off = new Vector2(angler.Sim.FloatPosition.x - bank.x, angler.Sim.FloatPosition.z - bank.z).magnitude, want = (home - bank).magnitude + 3.5f;
                hold = Mathf.Clamp(hold + (want - off) * 0.03f, 0.05f, 1);
                // Then wound back gently over them, as a careful angler does, until it lies some 2.5 m from the nearest.
                for (float t = 0; t < 15 && g.fish.Min(f => Vector3.Distance(f.at, angler.Sim.HookPosition)) > 1.6f; t += Dt) { angler.Reel = true; Step(Dt); }
                angler.Reel = false;
                Debug.Log($"HOLDING coming seed {seed} cast {cast + 1}: {off:0.0} m of {want:0.0}, float {g.fish.Min(f => Vector3.Distance(f.at, angler.Sim.HookPosition)):0.0} m from the nearest, line {angler.Sim.LineLength:0.0}, {angler.Sim.Fish}, fish {string.Join(" ", g.fish.Select(f => $"{f.doing} {f.alarm:0.0}"))}, \"{angler.Note}\"");
                for (time = 0; time < 40 && !shot; time += Dt)
                {
                    typeof(Angler).GetField("wait", flags).SetValue(angler, 99f);
                    Step(Dt);
                    // The take: from the moment one has the bait (OnHook), 8 frames 0.15 s apart: the mouth at the bait and the float answering.
                    if (g.fish.Any(f => f.doing == Holding.Doing.OnHook))
                    {
                        var drawnFish = typeof(Angler).GetField("fish", flags).GetValue(angler) as Fish;
                        var gaps = new List<string>();
                        var one = g.fish.First(f => f.doing == Holding.Doing.OnHook);
                        gaps.Add($"holding's body {Vector3.Distance(one.body.transform.position, angler.Sim.HookPosition):0.00} m (shown {one.Seen}), angler's {(drawnFish && drawnFish.gameObject.activeSelf ? Vector3.Distance(drawnFish.transform.position, angler.Sim.HookPosition).ToString("0.00") : "hidden")}, sim fish {Vector3.Distance(angler.Sim.FishPosition, angler.Sim.HookPosition):0.00}");
                        lens = 12;
                        Sheet($"seed{seed}-take", 0.15f);
                        Debug.Log($"HOLDING take: mouth to the hook at the take: {string.Join("; ", gaps)}, state {angler.Sim.Fish}");
                        // On to the moment the float goes (Taking): where the drawn mouth is then, and its picture.
                        for (float t = 0; t < 15 && angler.Sim.Fish is FishState.Approaching or FishState.Nibbling; t += Dt) Step(Dt);
                        var shown = new[] { drawnFish, one.body }.FirstOrDefault(b => b && b.gameObject.activeInHierarchy);
                        Debug.Log($"HOLDING take: at {angler.Sim.Fish} the drawn mouth is {(shown ? Vector3.Distance(shown.transform.position, angler.Sim.HookPosition).ToString("0.00") : "nowhere")} m from the hook ({(shown == drawnFish ? "angler's" : "holding's")}), sim fish {Vector3.Distance(angler.Sim.FishPosition, angler.Sim.HookPosition):0.00} m");
                        Sheet($"seed{seed}-taking", 0.1f);
                        // The same in a wind: the lake's waves as at 6 m/s, the line lying on them.
                        var lake = GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>();
                        (lake.largeWindSpeed, lake.ripplesWindSpeed) = (6 * 3.6f, 15); // km/h: 6 m/s, ripples near their most
                        Step(1);
                        Sheet($"seed{seed}-taking-wind", 0.1f);
                        Debug.Log($"HOLDING coming seed {seed}, cast {cast + 1}: took; {string.Join(", ", g.fish.Select(f => f.doing))}, sim {angler.Sim.Fish}");
                        shot = true;
                    }
                }
            }
            if (shot) break;
        }
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    /// One cast and the line under the float: each point's height against the water, and a picture at the game's lens. Logs/holding/<time>-line.
    public static void LineProbe()
    {
        Open();
        angler.enabled = true;
        Set(10.5f);
        angler.Tick(Dt);
        var (home, bank) = Place("붕어");
        bank = home + Vector3.Scale(bank - home, new Vector3(1, 0, 1)).normalized * 5.5f;
        Clear();
        Stand(bank, home);
        Step(2);
        angler.Reel = false; Step(0.6f); angler.Hold = true; Step(0.15f); angler.Hold = false; Step(4);
        var line = Of<LineRenderer>("line");
        float water = Of<float>("waterAt");
        var ys = new List<string>();
        for (int i = 0; i < line.positionCount; i++) ys.Add($"{line.GetPosition(i).y - water:0.00}");
        Debug.Log($"HOLDING line: splashed {Of<bool>("splashed")}, water {water:0.00}, float {angler.Sim.FloatPosition.y - water:0.00}, hook {angler.Sim.HookPosition.y - water:0.00}, points over the water {string.Join(" ", ys)}, material {line.sharedMaterial.name} queue {line.sharedMaterial.renderQueue}");
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm") + "-line";
        Directory.CreateDirectory(folder);
        var cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (var lens in new[] { 60f, 20f })
        {
            cam.targetTexture = rt; cam.fieldOfView = lens;
            cam.transform.rotation = Quaternion.LookRotation(angler.Sim.FloatPosition - cam.transform.position);
            BodyCheck.Render(cam, 24);
            RenderTexture.active = rt;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            File.WriteAllBytes($"{folder}/float-{lens}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
        }
        cam.targetTexture = null;
        Debug.Log("HOLDING SEEN " + Path.GetFullPath(folder));
    }

    static T Of<T>(string field) => (T)typeof(Angler).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(angler);
    static void Set(string field, object to) => typeof(Angler).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, to);

    /// Fly and lure with the real rods. The fish is put where the fly has come down or the lure will pass, so that the trial is about the fish and not about the aim.
    static void Tackled()
    {
        angler.enabled = true;
        Set(18.6f);
        // Up the wide lower brook from its bank.
        Vector3 stand = default, target = default;
        Clear();
        angler.TakeUp(Tackle.Fly, true);
        var line = Of<FlyLine>("cast");
        bool Cast(int which)
        {
            var node = Brook.Down[^(120 + which * 4)];
            var bank = node.at + node.along * 4 + new Vector2(-node.along.y, node.along.x) * (node.half + 0.5f);
            var aim = node.at - node.along * 8;
            (stand, target) = (new Vector3(bank.x, 0, bank.y), new Vector3(aim.x, node.level, aim.y));
            // Every other one into the pool under the fall, which is wide.
            if (which % 2 == 1) { Vector2 low = Brook.Place(-4 + which * 0.3f, 18.8f), high = Brook.Place(0, 8); (stand, target) = (new Vector3(low.x, 0, low.y), new Vector3(high.x, Brook.Floor, high.y)); }
            Stand(stand, target);
            Step(1.5f);
            for (int stroke = 0; stroke < 2; stroke++)
            {
                angler.Hold = stroke % 2 == 0;
                for (float t = 0; t < 0.45f || t < 1.7f && line.Straight < 0.8f && stroke < 1; t += Dt) Step(Dt);
            }
            for (float t = 0; t < 3 && angler.Worked == null; t += Dt) Step(Dt);
            if (angler.Worked == null) Debug.Log($"HOLDING no fly on the water from node {which}: length {line.Length:0.0}, wet {line.Wet}, fly {line.Fly}, level {Brook.Level(line.Fly):0.00}, ground {Ground(line.Fly):0.00}, {(line.Fly - stand).magnitude:0.0} m off, \"{angler.Note}\"");
            return angler.Worked != null;
        }
        Holding.Group Trout(Vector3 at, float down)
        {
            Clear();
            var flow = Brook.Push(new Vector3(at.x, at.y - 0.6f, at.z), out _); flow.y = 0;
            if (flow.magnitude < 0.02f) flow = target - stand;
            var home = at + flow.normalized * down;
            float level = Brook.Level(home);
            if (float.IsNaN(level) || level - Ground(home) < 0.3f) return null;
            home.y = level - Mathf.Min(0.45f, (level - Ground(home)) * 0.6f);
            var g = holding.Put(Species.Of("산천어"), Waters.Stream, home, level, -flow);
            holding.Join(g, 0.22f, 3.3f);
            return g;
        }
        foreach (bool drags in new[] { false, true })
        {
            int casts = 0, rose = 0, took = 0, back = 0, bolted = 0, landed = 0;
            for (int i = 0; i < 30; i++)
            {
                if (!Cast(i)) { Set("over", 0f); continue; }
                var g = Trout(angler.Worked.Value, 1.1f);
                if (g == null) continue;
                var f = g.fish[0];
                casts++;
                bool up = false, taken = false;
                for (float t = 0; t < 6 && f.doing != Holding.Doing.Bolt; t += Dt)
                {
                    angler.Reel = drags;
                    Step(Dt);
                    if (f.doing == Holding.Doing.OnHook && !up) { up = true; rose++; Must(!f.Seen && Of<Fish>("fish").gameObject.activeSelf, "one body at a time while it rises"); }
                    if (angler.Pursuit?.State == ChaseState.Taken && angler.Pursuit.Since > 0.4f && !taken) { taken = true; took++; angler.Hold = true; Step(Dt * 2); angler.Hold = false; if (angler.Sim.Fish == FishState.Hooked && Of<float>("kg") == f.kg) landed++; break; }
                    if (up && f.doing == Holding.Doing.Idle) { back++; break; }
                }
                if (f.doing == Holding.Doing.Bolt) bolted++;
                angler.Reel = false;
                typeof(Angler).GetMethod("NewRig", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(angler, null);
                Step(0.1f);
            }
            Debug.Log($"HOLDING fly, {(drags ? "dragged" : "drifting")}: {casts} over a trout, {rose} rose, {took} took, {landed} hooked as itself, {back} turned back to its place, {bolted} bolted");
            if (!drags) Must(casts > 5 && rose > 0 && took > 0 && landed == took, "a trout in its lane takes the fly that drifts, and is the one on the hook");
            else Must(took * 3 <= Mathf.Max(casts, 3), "and seldom one that drags"); // pulled in short strips it does not drag for long
        }

        // The line itself on the fish's back.
        int lined = 0, over = 0;
        for (int i = 1; i < 12; i += 2)
        {
            if (!Cast(i) || !angler.LineAt(2, out var back)) continue;
            var g = Trout(back, 0);
            if (g == null) continue;
            over++;
            for (float t = 0; t < 1 && g.fish[0].doing != Holding.Doing.Bolt; t += Dt) Step(Dt);
            if (g.fish[0].doing == Holding.Doing.Bolt) lined++;
            else Debug.Log($"HOLDING unmoved by the line: {g.fish[0].doing}, alarm {g.fish[0].alarm:0.00}, at {g.fish[0].at}, the line {(angler.LineAt(2, out var now) ? $"on the water at {now}" : "off the water")}, worked {angler.Worked != null}, wet {line.Wet}");
            typeof(Angler).GetMethod("NewRig", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(angler, null);
        }
        Must(over > 0 && lined == over, $"the fly line across its back sends a trout off, {lined} of {over}");

        // From the camp's shore into the lake.
        stand = Object.FindAnyObjectByType<Boat>().home.position + new Vector3(0, 0, 14);
        for (int i = 0; i < 200 && Ground(stand) < 0.1f; i++) stand.x += 0.2f;
        target = stand + Vector3.left * 20;
        angler.TakeUp(Tackle.Lure, true);
        foreach (var (kind, off) in new[] { ("쏘가리", 1f), ("쏘가리", 3f), ("잉어", 0.8f), ("무지개송어", 1.8f) })
        {
            int went = 0, took = 0, bolted = 0, tries = 0;
            float quickest = 99;
            for (int i = 0; i < 8; i++)
            {
                Clear();
                Stand(stand, target);
                angler.Reel = false; Step(1.2f);
                angler.Hold = true; Step(0.75f); angler.Hold = false;
                for (float t = 0; t < 5 && !Of<bool>("splashed"); t += Dt) Step(Dt);
                Step(kind == "잉어" ? 0.05f : 0.8f); // past a carp near the surface, where it swims
                var at = angler.Sim.FloatPosition;
                var way = stand - at; way.y = 0; way.Normalize();
                var who = Species.Of(kind);
                var home = at + way * 4 + Vector3.Cross(way, Vector3.up) * off;
                home.y = Mathf.Max(at.y, Ground(home) + 0.3f);
                var g = holding.Put(who, Waters.Lake, home, 0, way);
                holding.Join(g, 1, who.might + who.pull);
                var f = g.fish[0];
                tries++;
                angler.Reel = true;
                bool up = false;
                float began = 0;
                for (float t = 0; t < 14 && f.doing != Holding.Doing.Bolt; t += Dt)
                {
                    if (kind == "무지개송어") angler.Reel = t % 3 < 2.2f; // stop and go
                    Step(Dt);
                    if (f.doing == Holding.Doing.OnHook && !up) { up = true; began = t; went++; }
                    if (angler.Pursuit?.State == ChaseState.Taken) { took++; quickest = Mathf.Min(quickest, t - began); break; }
                    if (angler.Sim.LineLength < 1.5f) break;
                }
                if (f.doing == Holding.Doing.Bolt) bolted++;
                angler.Reel = false;
                typeof(Angler).GetMethod("NewRig", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(angler, null);
                Step(0.1f);
            }
            Debug.Log($"HOLDING lure {off:0.0} m past a {kind}: {tries} casts, {went} went for it, {took} took, the quickest after {quickest:0.0} s, {bolted} bolted");
            if (kind == "쏘가리") Must(off < 2 ? took > 0 && quickest < 1.5f : went == 0, off < 2 ? "a mandarin darts at a lure close by" : "and lets one far off pass");
            else if (kind == "잉어") Must(went == 0 && bolted > 2, "a carp only flees from it");
            else Must(went > 0, "a trout follows");
        }
        angler.TakeUp(Tackle.Float, true);
        angler.enabled = false;
        Clear();
    }

    /// The same crucians some nine metres off: from the bank, from a boulder, with the light behind one and in one's face, and from the boat.
    public static void Heights()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        Pictures("heights");
        Debug.Log("HOLDING SEEN");
    }

    static void Pictures(string only = null)
    {
        Directory.CreateDirectory("Logs/holding");
        string folder = "Logs/holding/" + System.DateTime.Now.ToString("MMdd-HHmm");
        Directory.CreateDirectory(folder);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        Shader.SetGlobalVector("_Walker", new Vector4(1e6f, 0, 1e6f, 55));
        Shader.SetGlobalVector("_ShallowsHull", new Vector4(1e6f, 1e6f, 0, 1));
        var cam = Camera.main;
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var s = Object.FindAnyObjectByType<Shallows>();
        foreach (var r in angler.GetComponentsInChildren<Renderer>()) r.enabled = false;

        void Shot(string name, string kind, Waters waters, float hour, int many, float kg, float away, float high, float lens, float turn = 110)
        {
            if (only != null && kind != only && only != "heights") return;
            Clear();
            Set(hour);
            var (home, bank) = Place(kind);
            Stand(bank + (bank - home).normalized * 15, home); // nobody near, and not so far that they are put away
            for (float t = 0; t < 2; t += Dt) life.Tick(Dt); // being set down there was no walk
            var g = Settle(kind, waters, home, many, kg);
            for (float t = 0; t < 9; t += Dt) life.Tick(Dt);
            var mid = g.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / g.fish.Count;
            var side = g.habit == Habit.Still ? Quaternion.Euler(0, -75, 0) * g.face : Quaternion.Euler(0, turn, 0) * new Vector3(life.Sunward.x, 0, life.Sunward.z).normalized; // the rock is behind a mandarin; the others with the sun from the side
            var from = mid + side * away; from.y = high;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(mid - from));
            cam.fieldOfView = lens;
            cam.targetTexture = rt;
            foreach (var f in g.fish)
            {
                var skin = f.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
                string between = Physics.Linecast(from, f.at, out var hit) ? $"{hit.collider.name} at {hit.point}" : "nothing";
                Must(f.Seen && skin.bounds.Contains(f.at) && between == "nothing", $"{kind} is there to be seen: {f.doing}, alarm {f.alarm:0.00}, {skin.name} {skin.bounds}, active {skin.gameObject.activeInHierarchy} {skin.enabled}, on the screen at {cam.WorldToViewportPoint(f.at)}, between: {between}");
            }
            if (name.EndsWith("dry")) life.water.enabled = false;
            var plants = ShallowsCheck.Plant(s, from);
            BodyCheck.Render(cam, 24);
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
            Object.DestroyImmediate(plants);
            Debug.Log($"HOLDING picture {folder}/{name}: {kind} {string.Join(" ", g.fish.Select(f => $"{f.kg:0.0} kg at {f.at}"))}, floor {Ground(mid):0.0}, from {from}");
        }
        if (only == "heights")
        {
            Shot("1-bank-side", "붕어", Waters.Lake, 9.5f, 3, 0.8f, 9, 1.8f, 40);
            Shot("2-boulder-side", "붕어", Waters.Lake, 9.5f, 3, 0.8f, 9, 3.4f, 40);
            Shot("3-bank-from-light", "붕어", Waters.Lake, 9.5f, 3, 0.8f, 9, 1.8f, 40, 0);
            Shot("4-bank-into-light", "붕어", Waters.Lake, 9.5f, 3, 0.8f, 9, 1.8f, 40, 180);
            Shot("5-boat", "붕어", Waters.Lake, 9.5f, 3, 0.8f, 5, 1.25f, 55, 0);
            return;
        }
        Shot("1-crucian-bank", "붕어", Waters.Lake, 8.8f, 3, 0.8f, 4, 1.8f, 60);
        Shot("2-crucian-close", "붕어", Waters.Lake, 10, 3, 0.8f, 1.8f, 1.5f, 45);
        Shot("3-carp-boat", "잉어", Waters.Lake | Waters.Bay, 13.5f, 2, 4, 3, 1.15f, 60);
        Shot("4-carp-evening", "잉어", Waters.Lake | Waters.Bay, 17.5f, 2, 4, 5, 2, 50);
        Shot("5-mandarin-rock", "쏘가리", Waters.Lake | Waters.Rocks, 17.6f, 1, 1.4f, 2.6f, 2, 50);
        if (only == null) return;
        Shot("6-mandarin-close", "쏘가리", Waters.Lake | Waters.Rocks, 17.6f, 1, 1.4f, 1.4f, 1.6f, 45);
        Shot("7-mandarin-dry", "쏘가리", Waters.Lake | Waters.Rocks, 17.6f, 1, 1.4f, 1.4f, 1.6f, 45);
    }
}
