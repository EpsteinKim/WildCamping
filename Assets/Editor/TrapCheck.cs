using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The willow trap at the deep bend from the player's eye: laid at 19:00, lifted at 06:30 the next morning with what is in it. "TRAP SEEN" -> Logs/trap/<n>.
public static class TrapCheck
{
    public static void Look()
    {
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/trap/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Settings.Now.guide = 0;
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Trees>().Spawn();
        var day = Object.FindAnyObjectByType<Day>();
        var cam = Camera.main; var eye = cam.transform;
        var camper = player.GetComponent<Camper>();
        var walker = player.GetComponent<Walker>();
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(walker, eye);
        var trap = player.GetComponent<Trap>() ?? player.AddComponent<Trap>();
        trap.Begin(camper);
        var levels = Gear.Kept(); levels[(int)Gear.Thing.Trap] = 1; Gear.Restore(levels);
        var k = Brook.Down[Brook.Bend];
        var side = new Vector2(k.along.y, -k.along.x);
        float Bed(Vector2 f) => ground.SampleHeight(new Vector3(f.x, 0, f.y)) + ground.transform.position.y;
        // In the pool where the water is 0.5 to 0.8 m over the bed, seen from a place on the bank with no boulder between.
        Physics.SyncTransforms();
        Vector2 flat = k.at, standFlat = k.at; float best = 99;
        for (int i = -10; i <= 10; i++) for (int j = -6; j <= 6; j++)
        {
            var f = k.at + side * (k.half * i / 10f) + k.along * (j * 0.5f);
            float deep = k.level - Bed(f);
            if (deep is < 0.5f or > 0.8f) continue;
            float sg = i >= 0 ? 1 : -1;
            for (int a = -4; a <= 4; a++) for (float off = 1.2f; off <= 3.2f; off += 0.5f)
            {
                var sf = k.at + side * sg * (k.half + off) + k.along * (j * 0.5f + a * 0.6f);
                var e = new Vector3(sf.x, Bed(sf) + 1.65f, sf.y); var tp = new Vector3(f.x, Bed(f) + 0.12f, f.y);
                if (Bed(sf) < k.level + 0.05f || Physics.CheckSphere(e - Vector3.up * 0.8f, 0.3f) || Physics.Linecast(e, tp)) continue;
                float score = Mathf.Abs(deep - 0.65f) * 4 + Mathf.Abs((e - tp).magnitude - 3.2f);
                if (score < best) (best, flat, standFlat) = (score, f, sf);
            }
        }
        float sign = Vector2.Dot(standFlat - k.at, side) >= 0 ? 1 : -1;
        var at = new Vector3(flat.x, Bed(flat), flat.y);
        var bankFlat = k.at + side * sign * (k.half + 0.5f) + k.along * Vector2.Dot(flat - k.at, k.along);
        var peg = new Vector3(bankFlat.x, Bed(bankFlat), bankFlat.y);
        float yaw = Mathf.Atan2(-k.along.x, -k.along.y) * Mathf.Rad2Deg;
        trap.Place(at, yaw, 24 + 19, true, 4711, peg);
        var stand = new Vector3(standFlat.x, Bed(standFlat), standFlat.y);
        player.transform.position = stand;
        Debug.Log($"TRAP laid in {k.level - at.y:0.00} m of water at {at}, peg {peg}, seen from {stand} (score {best:0.00})");
        void LookAt(Vector3 p) { var d = p - eye.position; player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        void Shot(string name)
        {
            cam.targetTexture = rt; BodyCheck.Render(cam, 24); RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null;
            Debug.Log($"TRAP SHOT {name}");
        }
        day.Show(24 + 19); Physics.SyncTransforms(); LookAt(at + Vector3.up * 0.1f);
        Shot("1-laid-1900-bank");
        var near = Vector3.Lerp(stand, peg, 0.6f); near.y = Bed(new Vector2(near.x, near.z));
        player.transform.position = near; Physics.SyncTransforms(); LookAt(at + Vector3.up * 0.1f);
        Shot("2-laid-1900-near");
        day.Show(24 + 30.5); Shot("3-in-the-water-0630");
        void Lift(string name, int seed)
        {
            trap.Place(at, yaw, 24 + 19, true, seed, peg);
            player.transform.position = near; LookAt(at);
            trap.LiftNow();
            for (float t = 0; t < 0.35f; t += 0.05f) trap.Tick(0.05f, default);
            LookAt(at + Vector3.up * 0.3f); Shot(name + "-coming-up");
            for (float t = 0; t < 1.0f; t += 0.05f) { trap.Tick(0.05f, default); eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
            walker.Pitch = 28; eye.localRotation = Quaternion.Euler(28, 0, 0);
            for (float t = 0; t < 0.6f; t += 0.05f) trap.Tick(0.05f, default);
            Shot(name + "-looking-in");
            Debug.Log($"TRAP {name} caught {TrapDice.Caught(seed, 24 + 19, 24 + 30.5, true)}");
            for (float t = 0; t < 3f; t += 0.05f) trap.Tick(0.05f, default);
        }
        int empty = 1; while (TrapDice.Caught(empty, 24 + 19, 24 + 30.5, true) != 0) empty++;
        Lift("4-lift-0630", 4711);
        Lift("5-empty-0630", empty);
        Debug.Log($"TRAP caught {TrapDice.Caught(4711, 24 + 19, 24 + 30.5, true)} at the bend, {k.at}, water {k.level:0.00}");
        Debug.Log("TRAP SEEN " + Path.GetFullPath(folder));
    }
}
