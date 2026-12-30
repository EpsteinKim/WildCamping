using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The willow trap at the deep bend as a player sets and lifts it: from the bend's stand (PlacesBuilder.Stands), laid with the same Use that E calls at 19:00,
/// seen standing and crouched; lifted at 06:30 by its cord, held, and tipped out, as a strip. "TRAP SEEN" -> Logs/trap/<n>.
public static class TrapCheck
{
    const int Wide = 1600, High = 900;
    const float Dt = 1 / 60f;

    public static void Look()
    {
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/trap/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Settings.Now.guide = 0;
        Settings.Apply();
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Trees>().Spawn();
        var day = Object.FindAnyObjectByType<Day>();
        var cam = Camera.main; var eye = cam.transform;
        var camper = player.GetComponent<Camper>();
        var walker = player.GetComponent<Walker>();
        var hands = player.GetComponent<Hands>();
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(walker, eye);
        bool Step(string what, System.Action act) { try { act(); return true; } catch (System.Exception e) { Debug.LogError($"TRAP STEP FAILED {what}: {e}"); return false; } }
        Step("hands", hands.Setup);
        Step("wildlife", () => Object.FindAnyObjectByType<Wildlife>().Begin());
        foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Trap or Stool or Rests)) Object.DestroyImmediate(other); // as HandsCheck: the boat's Rower and the like cannot begin outside play
        Step("camper", camper.Begin);
        var trap = player.GetComponent<Trap>();
        double clock = 24 + 18.9;
        Save.Clock = () => clock;
        var levels = Gear.Kept(); levels[(int)Gear.Thing.Trap] = 1; Gear.Restore(levels);
        float Bed(Vector2 f) => ground.SampleHeight(new Vector3(f.x, 0, f.y)) + ground.transform.position.y;

        // The bend's stand, as PlacesBuilder.Bank finds it: 1.1 m beyond the water's edge on the camp's side.
        var k = Brook.Down[Brook.Bend];
        var side = new Vector2(-k.along.y, k.along.x);
        var camp = new Vector2(camper.fire.transform.position.x, camper.fire.transform.position.z);
        var standFlat = k.at + side * ((k.half + 1.1f) * Mathf.Sign(Vector2.Dot(side, camp - k.at)));
        var over = (k.at - standFlat).normalized;
        var stand = new Vector3(standFlat.x, Bed(standFlat), standFlat.y);
        player.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(new Vector3(over.x, 0, over.y)));
        Physics.SyncTransforms();
        // From Brook's own bed (run 2026-12-30): 1.5 m before the feet 0.16 m of water, 1.9 m 0.37, 2.5 m 0.65, 3 m 0.84.
        float far = 2.6f;
        float Deep(float d) { var f = standFlat + over * d; return k.level - (Brook.Bed(f, out float y) ? y : Bed(f)); }
        Debug.Log($"TRAP fish in the trap look like {(camper.roasts is { Length: > 0 } ? Camper.RoastFor(camper.roasts, Trap.Minnow).kind : "nothing: no roasts")}");
        Debug.Log($"TRAP stand {standFlat}, water {k.level:0.00}, half {k.half:0.00}; depth 1.5 m before it {Deep(1.5f):0.00}, 1.9 m {Deep(1.9f):0.00}, 2.5 m {Deep(2.5f):0.00}, 3 m {Deep(3):0.00}");
        void Eye(string what) { if (eye.position.y < Bed(new Vector2(eye.position.x, eye.position.z)) + 0.3f || eye.position.y < k.level + 0.2f) throw new System.Exception($"TRAP the eye is in the ground or the water {what}: {eye.position}"); }
        void LookAt(Vector3 p) { var d = p - eye.position; player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
        void Play(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { camper.Held[0] = camper.Held[1] = null; trap.Tick(Dt, default); hands.Draw(Dt); } }
        var rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        void Shot(string name)
        {
            Eye(name);
            cam.targetTexture = rt; BodyCheck.Render(cam, 24); RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null;
            Debug.Log($"TRAP SHOT {name}");
        }

        // 19:00: carried there from the fire, the water looked at, E.
        day.Show(clock);
        var aim = standFlat + over * far;
        Step("lay", () =>
        {
            trap.TakeUp();
            Play(0.7f);
            LookAt(new Vector3(aim.x, Brook.Bed(aim, out float ay) ? ay : Bed(aim), aim.y));
            Eye("before laying");
            Play(0.1f);
            Debug.Log($"TRAP offered: {trap.Offer(null)}");
            trap.Use(null);
            if (trap.State.where == 1 && !trap.Busy) Debug.LogError($"TRAP refused at {aim}: {trap.Why}");
            Play(1.2f);
        });
        if (!trap.Set) Step("laid by hand", () => trap.Place(new Vector3(aim.x, Brook.Bed(aim, out float by) ? by : Bed(aim), aim.y), Mathf.Atan2(-k.along.x, -k.along.y) * Mathf.Rad2Deg, clock, true, 4711, stand + new Vector3(over.x, 0, over.y) * 0.6f));
        var laid = trap.State;
        Debug.Log($"TRAP laid in {k.level - laid.at.y:0.00} m of water at {laid.at}, peg {laid.bank}, mouth to {laid.yaw:0}");
        clock = 24 + 19; day.Show(clock);
        Step("standing", () => { LookAt(laid.at + Vector3.up * 0.15f + (laid.bank - laid.at) * 0.2f); Shot("1-laid-1900-standing"); });
        var rest = eye.localPosition;
        var near = Vector3.Lerp(stand, laid.bank, 0.7f); near.y = Bed(new Vector2(near.x, near.z));
        Step("crouched", () =>
        {
            player.transform.position = near; eye.localPosition = rest - Vector3.up * 0.8f; Physics.SyncTransforms();
            LookAt(laid.at + Vector3.up * 0.1f + (laid.bank - laid.at) * 0.3f);
            Shot("2-laid-1900-crouched");
        });
        eye.localPosition = rest;

        // 06:30: three fish in it. Lifted by the cord, from the stand.
        int seed = 1; while (TrapDice.Caught(seed, laid.laid, 24 + 30.5, true) != 3) seed++;
        trap.Place(laid.at, laid.yaw, laid.laid, true, seed, laid.bank);
        clock = 24 + 30.5; day.Show(clock);
        player.transform.position = stand; Physics.SyncTransforms();
        LookAt(laid.at + Vector3.up * 0.1f);
        Step("lift", () => { trap.Use(null); if (!trap.Busy) { Debug.Log("TRAP Use did not lift it (not looked at within 2.5 m?): lifted directly"); trap.LiftNow(); } });
        float[] at = { 0.3f, 0.8f, 1.15f, 1.8f, 2.6f, 3.2f, 3.8f, 4.5f };
        float now = 0;
        for (int i = 0; i < at.Length; i++)
        {
            int frame = i;
            Step($"strip {i + 1}", () =>
            {
                for (; now < at[frame] - 1e-4f; now += Dt)
                {
                    camper.Held[0] = camper.Held[1] = null; trap.Tick(Dt, default);
                    if (now < 1.2f) LookAt(Vector3.Lerp(laid.at, stand + Vector3.up * 0.6f, Mathf.Clamp01(now / 1.2f)) + Vector3.up * 0.1f);
                    else { walker.Pitch = Mathf.MoveTowards(walker.Pitch, now < 2.4f ? 38 : 58, 60 * Dt); eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
                    hands.Draw(Dt);
                }
                Shot($"3-lift-0630-{frame + 1}-{at[frame]:0.00}s");
            });
            now = Mathf.Max(now, at[i]);
        }
        Step("end", () => Play(1.2f));
        Debug.Log($"TRAP lifted {TrapDice.Caught(seed, laid.laid, 24 + 30.5, true)} fish, in the arms again: {trap.State.where == 1}, bag {camper.FishInBag}");
        Debug.Log("TRAP SEEN " + Path.GetFullPath(folder));
    }
}
