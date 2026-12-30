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
        var flat = k.at + side * (k.half * 0.55f);
        var at = new Vector3(flat.x, k.level - 0.12f, flat.y);
        trap.Place(at, Mathf.Atan2(-k.along.x, -k.along.y) * Mathf.Rad2Deg, 24 + 19, true, 4711);
        var bank = k.at + side * (k.half + 2.2f);
        var stand = new Vector3(bank.x, ground.SampleHeight(new Vector3(bank.x, 0, bank.y)) + ground.transform.position.y, bank.y);
        player.transform.position = stand;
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
        Shot("1-laid-1900");
        day.Show(24 + 30.5); LookAt(at + Vector3.up * 0.1f); Shot("2-in-the-water-0630");
        trap.LiftNow();
        for (float t = 0; t < 1.3f; t += 0.05f) { trap.Tick(0.05f, default); eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
        LookAt(eye.position + player.transform.forward * 0.5f + Vector3.down * 0.3f);
        Shot("3-lifted-0630");
        Debug.Log($"TRAP caught {TrapDice.Caught(4711, 24 + 19, 24 + 30.5, true)} at the bend, {k.at}, water {k.level:0.00}");
        Debug.Log("TRAP SEEN " + Path.GetFullPath(folder));
    }
}
