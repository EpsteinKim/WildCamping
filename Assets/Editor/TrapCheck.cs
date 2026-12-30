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
    /// Only the hands let go under water, the sleeve with several shares of the wet's dark, and one picture of the morning.
    static bool Brief;
    public static void Short() { Brief = true; Look(); }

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
        foreach (var old in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (old.name == "Forked stick")
        {
            var t = old.transform; // of an older world: as PlacesBuilder sets them now
            PlacesBuilder.Fork(t.parent, t.position, Quaternion.Euler(0, t.eulerAngles.y, 0) * Quaternion.Euler(4, 25, -5));
            Object.DestroyImmediate(old.gameObject);
        }
        if (!player.GetComponent<Rests>()) CampLifeBuilder.Forks(player); // a world built before the rests has none, and the trap no stake
        Step("wildlife", () => Object.FindAnyObjectByType<Wildlife>().Begin());
        foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Trap or Stool or Rests or Anchoring)) Object.DestroyImmediate(other); // as HandsCheck: the boat's Rower and the like cannot begin outside play
        Step("camper", camper.Begin);
        var trap = player.GetComponent<Trap>();
        double clock = 24 + 19;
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
        // The open end of a sleeve must not be seen: whether the ball at the shoulder comes into the picture, every frame.
        int ends = 0, frames = 0; bool offered = false; float short_ = 0; string shortAt = ""; var wanted = new HandPose(); float worst = 1; string when = "";
        void Sleeves(string what)
        {
            frames++;
            float ty = Mathf.Tan(Settings.Now.fieldOfView * Mathf.Deg2Rad / 2), tx = ty * Wide / High;
            foreach (var arm in (Arm[])typeof(Hands).GetField("arms", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(hands))
            {
                if (!arm.gameObject.activeInHierarchy) continue;
                var p = eye.InverseTransformPoint(((Transform)typeof(Arm).GetField("ball", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(arm)).position);
                float outside = Mathf.Max((Mathf.Abs(p.x) - tx * p.z) / Mathf.Sqrt(1 + tx * tx), (Mathf.Abs(p.y) - ty * p.z) / Mathf.Sqrt(1 + ty * ty)) - 0.059f; // metres past the picture's edge
                int h = arm.side < 0 ? 0 : 1;
                if (offered && camper.Held[h] is { Closed: >= 1 } hold && ((float[])typeof(Hands).GetField("passing", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(hands))[h] <= Dt) // not on its way from one to the next
                {
                    hold.Place(arm.side, wanted);
                    float gap = Vector3.Distance(wanted.Wrist, ((Transform)typeof(Arm).GetField("hand", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(arm)).position);
                    if (gap > 0.02f && frames % 8 == 0) Debug.Log($"TRAP hand off its hold {what}: {arm.side}, {gap * 100:0.0} cm");
                    if (gap > short_) (short_, shortAt) = (gap, what);
                }
                if (outside < worst) (worst, when) = (outside, what);
                if (outside < 0) { ends++; if (ends % 6 == 1) Debug.Log($"TRAP sleeve end in view {what}: {arm.side}, {outside * 100:0.0} cm, pitch {walker.Pitch:0}, at {p}"); }
            }
        }
        float ran = 0;
        void Play(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { camper.Held[0] = camper.Held[1] = null; trap.Tick(Dt, default); eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); hands.Draw(Dt); if (trap.Busy) Sleeves($"playing {ran += Dt:0.00}"); } }
        var rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        void Shot(string name)
        {
            Eye(name);
            if (Object.FindAnyObjectByType<Guide>() is { glow: { } glow }) glow.enabled = Glow.Tick(1);
            // As the game has them, and WalkCheck: the eye opened for this picture, and the hands in the light Bounce gives them by it. Without it the skin was chalk (run 6).
            if (Object.FindAnyObjectByType<Wind>().GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.HighDefinition.Exposure exposure)) exposure.adaptationMode.Override(UnityEngine.Rendering.HighDefinition.AdaptationMode.Fixed);
            cam.targetTexture = rt;
            var bounce = player.GetComponent<Bounce>();
            for (int i = 0; i < 3; i++) { BodyCheck.Render(cam, 3); typeof(Bounce).GetField("fresh", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, true); bounce.Refresh(); }
            BodyCheck.Render(cam, 10); RenderTexture.active = rt;
            Debug.Log($"TRAP LIGHT {name}: arms keep {typeof(Bounce).GetField("burnt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bounce):0.00}, opened {typeof(Bounce).GetField("opened", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)}");
            image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null;
            Debug.Log($"TRAP SHOT {name}");
        }

        // 19:00: carried there from the fire, the water looked at, E.
        day.Show(clock);
        var aim = standFlat + over * far;
        Vector3 aim3;
        Step("lay", () =>
        {
            trap.TakeUp();
            Play(0.7f);
            LookAt(new Vector3(aim.x, Brook.Bed(aim, out float ay) ? ay : Bed(aim), aim.y));
            Eye("before laying");
            Play(0.1f);
            offered = true;
            Debug.Log($"TRAP offered: {trap.Offer(null)}");
            trap.Use(null);
            if (trap.State.where == 1 && !trap.Busy) Debug.LogError($"TRAP refused at {aim}: {trap.Why}");
            float now = 0;
            foreach (float at in Brief ? new[] { 1.48f, 1.7f, 3.4f } : new[] { 1.3f, 1.48f, 1.58f, 1.7f, 3.4f }) { Play(at - now); now = at; if (Brief && at > 3) break; if (Brief && at < 1.5f) { float was = Arm.Sunk; foreach (float sunk in new[] { 1.3f }) { Arm.Sunk = sunk; foreach (var arm in Object.FindObjectsByType<Arm>(FindObjectsSortMode.None)) typeof(Arm).GetField("cuffShown", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(arm, -1f); hands.Draw(0); Shot($"1-lay-sunk-{sunk:0.0}"); } Arm.Sunk = was; foreach (var arm in Object.FindObjectsByType<Arm>(FindObjectsSortMode.None)) typeof(Arm).GetField("cuffShown", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(arm, -1f); hands.Draw(0); } if (at > 3) LookAt(aim3 = Vector3.Lerp(trap.State.at, trap.State.bank, 0.6f)); Shot($"1-lay-1900-{at:0.00}s"); }
        });
        if (!trap.Set) Step("laid by hand", () => trap.Place(new Vector3(aim.x, Brook.Bed(aim, out float by) ? by : Bed(aim), aim.y), Mathf.Atan2(-k.along.x, -k.along.y) * Mathf.Rad2Deg, clock, true, 4711, stand + new Vector3(over.x, 0, over.y) * 0.6f));
        var laid = trap.State;
        Debug.Log($"TRAP laid in {k.level - laid.at.y:0.00} m of water at {laid.at}, peg {laid.bank}, mouth to {laid.yaw:0}");
        if (!Brief) Step("stake", () => { var high = eye.localPosition; eye.localPosition = high - Vector3.up * 0.7f; LookAt(laid.bank + Vector3.up * 0.12f); Shot("2-stake"); eye.localPosition = high; });
        Settings.Now.guide = 1; // the minnows' outline
        // 06:30: three fish in it. Lifted by the cord, from the stand.
        int seed = 1; while (TrapDice.Caught(seed, laid.laid, 24 + 30.5, true) != 3) seed++;
        trap.Place(laid.at, laid.yaw, laid.laid, true, seed, laid.bank);
        clock = 24 + 30.5; day.Show(clock);
        player.transform.position = stand; Physics.SyncTransforms();
        LookAt(laid.at + Vector3.up * 0.1f);
        Step("lift", () => { trap.Use(null); if (!trap.Busy) { Debug.Log("TRAP Use did not lift it (not looked at within 2.5 m?): lifted directly"); trap.LiftNow(); } });
        if (trap.Busy) Debug.Log("TRAP lifted by E");
        int drawn = (int)typeof(Trap).GetField("strokes", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(trap); float up = 0.8f + 0.6f * drawn;
        Debug.Log($"TRAP {drawn} strokes");
        float[] at = { up + 0.8f, up + 1.35f, up + 1.5f, up + 1.65f, up + 4.2f, up + 4.95f, up + 5.12f, up + 5.35f, up + 5.65f, up + 6.0f, up + 6.2f, up + 6.55f };
        float now = 0;
        if (Brief) at = new[] { up + 1.35f };
        for (int i = 0; i < at.Length; i++)
        {
            int frame = i;
            Step($"strip {i + 1}", () =>
            {
                for (; now < at[frame] - 1e-4f; now += Dt)
                {
                    camper.Held[0] = camper.Held[1] = null; trap.Tick(Dt, default);
                    eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); // Walker does it in play
                    hands.Draw(Dt); Sleeves($"lifting {now:0.00}");
                }
                Shot($"3-lift-0630-{frame + 1}-{at[frame]:0.00}s");
            });
            now = Mathf.Max(now, at[i]);
        }
        if (!Brief) Step("end", () => { Play(2.2f); Shot("4-in-the-arms"); });
        Debug.Log($"TRAP lifted {TrapDice.Caught(seed, laid.laid, 24 + 30.5, true)} fish, in the arms again: {trap.State.where == 1}, bag {camper.FishInBag}");
        Debug.Log($"TRAP sleeve ends in view in {ends} of {frames} frames; nearest {worst * 100:0.0} cm past the edge at {when}; a hand at most {short_ * 100:0.0} cm off its hold at {shortAt}");
        Debug.Log("TRAP SEEN " + Path.GetFullPath(folder));
    }
}
