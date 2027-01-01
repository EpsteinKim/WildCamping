using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// What the hands do in each fishing action, without play mode: one sheet of small pictures in time order for each, in a new folder Logs/hands/NN. The scene is not saved.
/// Tools/unity.sh HandsCheck.Some "HANDS DONE" makes the sheets named in Logs/hands/what.txt (Rod Fly Bait Tie Others Screen Change Small Eel Big Lay FightFloat FightLure FightFly Net Rock Held Rig Reel Likeness Walk MoveFloat MoveFly Catch Scenes Throw Chores Places Climb), or all of them.
public static partial class HandsCheck
{
    const BindingFlags Own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Dt = 1 / 60f;
    static int Wide = 800, High = 600, Columns = 4;
    static Camera cam;
    static RenderTexture rt;
    static Angler angler;
    static Hands hands;
    static Camper camper;
    static GameObject player;
    static Terrain ground;
    static string folder;
    static readonly System.Collections.Generic.List<Texture2D> panels = new();

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static void Set(object on, string field, object to) => on.GetType().GetField(field, Own).SetValue(on, to);
    static T Of<T>(object on, string field) => (T)on.GetType().GetField(field, Own).GetValue(on);
    static void Call(object on, string what, params object[] with) => on.GetType().GetMethod(what, Own).Invoke(on, with);

    /// The world anew first: the saved scene must be as new as the code.
    public static void Whole() { WorldBuilder.Build(); Some(); }
    /// And the chores of the camp, which share the arms.
    public static void Everything() { CampLifeCheck.Handwork(); Some(); } // after CampLifeCheck.Prepare

    public static void Some()
    {
        const string what = "Logs/hands/what.txt";
        var names = File.Exists(what) ? File.ReadAllText(what).Split((char[])null, StringSplitOptions.RemoveEmptyEntries) : new[] { "Rod", "Fly", "Bait", "Tie", "Change", "Small", "Big", "Lay" };
        int n = 1;
        while (Directory.Exists(folder = $"Logs/hands/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        foreach (string name in names)
        {
            try { typeof(HandsCheck).GetMethod(name, Own, null, System.Type.EmptyTypes, null).Invoke(null, null); }
            catch (Exception e) { Debug.LogError($"Exception: HANDS {name}: {e.InnerException ?? e}"); }
            Debug.Log($"HANDS {name}, {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB");
        }
        Debug.Log($"HANDS DONE {Path.GetFullPath(folder)}");
    }

    static void Run(Action look)
    {
        panels.Clear();
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Day>().Show(11);
        cam = Camera.main;
        Settings.Apply(); // the sun's near shadow map as sharp as in the game: without it no hand, fish or net cast a shadow in these pictures
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        angler = player.GetComponent<Angler>();
        hands = player.GetComponent<Hands>();
        camper = player.GetComponent<Camper>();
        angler.bot = true;
        Object.FindAnyObjectByType<Wildlife>().Begin();
        angler.rods = RodBuilder.Ways.Select(w => UnityEditor.AssetDatabase.LoadAssetAtPath<RodModel>($"Assets/Art/Rods/rod_{w}.prefab")).ToArray(); // however old the saved scene is
        angler.fishes = fishes ??= BodyBuilder.Fishes(); // likewise, with their girths
        Call(angler, "Start");
        if (!made) { BodyBuilder.ArmPrefab("arm_L", -1); BodyBuilder.ArmPrefab("arm_R", 1); made = true; }
        hands.Setup();
        foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Forage or Baiting or Tying or Rods or Rests or Anchoring or Lantern)) Object.DestroyImmediate(other);
        if (!player.GetComponent<Rests>()) player.AddComponent<Rests>(); // the shelf asks for them (Shelf.PutUp), an older saved scene has none
        foreach (var c in player.GetComponents<Chore>()) c.GetType().GetMethod("Awake", Own)?.Invoke(c, null);
        camper.Begin();
        var p = player.transform.position;
        while (Ground(p) > -0.1f) p.x -= 0.2f;
        p.y = Ground(p);
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -90, 0));
        cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch = 8, 0, 0); // both, or the view leapt as Step first took it from Walker
        Physics.SyncTransforms();
        Step(1.5f);
        look();
    }

    static bool made;
    static Fish[] fishes;

    static void Take(Tackle way)
    {
        if (way == Tackle.Float) return;
        angler.TakeUp(way, true);
    }

    static FoamLane lane; // where a strip shows the scum part round the arms
    static void Step(float seconds)
    {
        // A picture waits some frames for the sky: to the fly line it looked as if the rod had been away, and it hung anew from the tip.
        if (Of<int>(angler, "flown") > 0) Set(angler, "flown", Time.frameCount);
        for (float t = 0; t < seconds - 1e-4f; t += Dt)
        {
            var walker = player.GetComponent<Walker>(); float was = walker.Pitch;
            if (angler.isActiveAndEnabled) angler.Tick(Dt);
            cam.transform.localRotation *= Quaternion.Euler(walker.Pitch - was, 0, 0); // what the Angler adds to the look: Walker does this in play
            if (angler.Kneeling) { cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); Call(camper, "Bend", Dt); } // Walker and Camper do this in play
            hands.Draw(Dt);
            if (lane) lane.Tick(Dt);
        }
    }

    static void Chore(Chore chore, float seconds)
    {
        for (float t = 0; t < seconds - 1e-4f; t += Dt) { camper.Held[0] = camper.Held[1] = null; chore.Tick(Dt, default); Call(camper, "Bend", Dt); hands.Draw(Dt); }
    }

    static Vector3 Wrist(int i) => Of<Arm[]>(hands, "arms")[i].GetComponentsInChildren<Transform>().First(t => t.name == "middle_1").position;

    /// How wide the player sees now, bent over fine work or not.
    static float Eyes => Settings.Now.fieldOfView * Settings.Steady;
    /// As the player sees it.
    static void Seen(float lens = 60) => Shot(null, null, lens);
    /// The same eyes turned to a place, or a camera beside it: `from` is in the view's own axes.
    static void Near(Vector3 at, Vector3? from = null, float lens = 32) => Shot(from is { } f ? at + cam.transform.TransformDirection(f) : cam.transform.position, at, lens);

    static void Shot(Vector3? from, Vector3? to, float lens)
    {
        var t = cam.transform;
        var (p, r) = (t.position, t.rotation);
        // No time passes here: the arms kept the light of where they were when the hour was set, and by the lantern they were black in the water.
        cam.targetTexture = rt;
        BodyCheck.Render(cam, 1); // the arms' bounds, by which their light is reckoned, are new only once drawn
        player.GetComponent<Bounce>().Refresh(); // once: each asks the GPU for the exposure, and with many in a run Unity stood still in SkyWait's wait. One scene a run
        var held = t.Cast<Transform>().ToArray();
        foreach (var child in held) child.SetParent(null, true); // the rod stays where it is
        if (from != null) t.SetPositionAndRotation(from.Value, Quaternion.LookRotation(to.Value - from.Value));
        (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (rt, lens, 0.02f);
        BodyCheck.Render(cam, panels.Count == 0 ? 20 : 6);
        RenderTexture.active = rt;
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave }; // outlives another scene
        image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        RenderTexture.active = null;
        panels.Add(image);
        // How far each hand is bent against its forearm: past some 60 degrees no wrist goes.
        var bent = Of<Arm[]>(hands, "arms").Select(a => a.gameObject.activeSelf ? $"{Vector3.Angle(Of<Transform>(a, "hand").position - Of<Transform>(a, "fore").position, a.GetComponentsInChildren<Transform>().First(b => b.name == "middle_1").position - Of<Transform>(a, "hand").position):0}" : "-");
        Debug.Log($"WRIST {panels.Count} left {string.Join(" right ", bent)}");
        // Which way the rod hand is bent: to its back, to the little finger (below 0: to the palm, to the thumb); and where its forearm comes from, in the view.
        var rodHand = Of<HandPose>(hands, "holding"); var fore = Quaternion.Inverse(rodHand.Rotation) * (rodHand.Wrist - rodHand.Elbow);
        Debug.Log($"BENT {panels.Count} back {Mathf.Atan2(-fore.y, new Vector2(fore.x, fore.z).magnitude) * Mathf.Rad2Deg:0} little {Mathf.Atan2(-fore.x, fore.z) * Mathf.Rad2Deg:0}, elbow {Quaternion.Euler(0, -cam.transform.eulerAngles.y, 0) * (rodHand.Elbow - rodHand.Wrist).normalized:0.00}");
        t.SetPositionAndRotation(p, r);
        foreach (var child in held) child.SetParent(t, true);
    }

    static void Sheet(string name)
    {
        int rows = (panels.Count + Columns - 1) / Columns;
        var all = new Texture2D(Wide * Columns, High * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < panels.Count; i++) all.SetPixels32(i % Columns * Wide, (rows - 1 - i / Columns) * High, Wide, High, panels[i].GetPixels32());
        File.WriteAllBytes($"{folder}/{name}.jpg", all.EncodeToJPG(88));
        foreach (var p in panels) Object.DestroyImmediate(p);
        Object.DestroyImmediate(all);
        panels.Clear();
    }

    static readonly Vector3 Left = new(-0.35f, 0.08f, -0.05f), Above = new(0.02f, 0.34f, -0.12f), Right = new(0.35f, 0.08f, -0.05f), Front = new(-0.12f, 0.03f, 0.36f);

    /// Each rod of RodBuilder in the hands, before the eye at rest and close: at eleven, at seven in the evening, and by the lantern at night.
    /// The other checks that judge the hands, for one run of Unity: Places Climb.
    static void Places() => LandingCheck.HandsPlaces();
    static void Climb() => ClimbBuilder.Check();
    static void Handwork() => CampLifeCheck.Handwork();
    static void Chop() => CampLifeCheck.Chopped();
    static void Lamp() => CampLifeCheck.Lamp();
    static void Fire() => CampLifeCheck.Fire();
    static void Match() => CampLifeCheck.Match();
    static void Girths() => BodyBuilder.Girths();
    static void Strips() => CampLifeCheck.Strips();
    static void Wood() => NightCheck.Wood();

    /// The light of an hour on scene and hands, with the exposure set by it.
    static void Hour(float hour)
    {
        Object.FindAnyObjectByType<Day>().Show(hour);
        if (hour > 20)
        {
            // Set down on the stones beside the angler, as for a night by the water.
            var lantern = player.GetComponent<Lantern>();
            lantern.Begin(camper);
            var at = cam.transform.position + player.transform.rotation * new Vector3(-0.8f, 0, 1.5f);
            at.y = Mathf.Max(Ground(at), 0);
            Call(lantern, "Drop", new Pose(at, Quaternion.identity));
            Call(lantern, "Light", true);
        }
        cam.targetTexture = rt;
        Settle(cam, player);
    }

    /// No time passes here, so the light of the sky is asked for and waited for; the hands take theirs from it, and the eye follows.
    internal static void Settle(Camera cam, GameObject player)
    {
        HDCamera.GetOrCreate(cam).Reset();
        for (int i = 0; i < 30; i++)
        {
            if (i < 24) (RenderPipelineManager.currentPipeline as HDRenderPipeline)?.RequestSkyEnvironmentUpdate();
            BodyCheck.Render(cam, 1);
            player.GetComponent<Bounce>().Refresh();
        }
    }

    /// The hand with a spinning rod from the player's eye and close by. A row each: waiting at noon and at dusk, drawn back, the frame of the throw, winding a lure at noon and at dusk, a fish held.
    static void Seat() => Run(() => { SeatRows(Tackle.Float); });
    static void SeatLure() => Run(() => { Take(Tackle.Lure); SeatRows(Tackle.Lure); });
    static void SeatFly() => Run(() => { Take(Tackle.Fly); SeatRows(Tackle.Fly); });
    /// The twelve fish in the hands, each as the player sees it and close by; those that come small and large in both sizes.
    static void SeatFish() => SeatFishes(("빙어", 0.02f), ("피라미", 0.03f), ("붕어", 0.15f), ("붕어", 0.4f), ("산천어", 0.2f), ("곤들매기", 0.4f), ("열목어", 0.4f), ("잉어", 0.4f), ("쏘가리", 0.4f), (Species.Catfish, 0.4f), ("무지개송어", 0.35f), (Species.Eel, 0.6f));
    /// In both hands: a run of its own, or Unity takes 12 GB.
    static void SeatBig() => SeatFishes(("쏘가리", 1.2f), (Species.Catfish, 2f), ("무지개송어", 1.2f), ("열목어", 1.5f), (Species.Taimen, 6f), ("잉어", 3f));
    /// Small fish in one hand and larger ones in both, four pictures each close by from the player's eye.
    static void SeatClose() => Closely("seat-close", ("피라미", 0.03f), ("붕어", 0.15f), ("산천어", 0.2f), ("무지개송어", 0.4f));
    static void SeatBoth() => Closely("seat-both", ("무지개송어", 1.2f), ("잉어", 3), ("쏘가리", 1.2f), (Species.Catfish, 2));
    static void Closely(string name, params (string kind, float kg)[] all) => Run(() =>
    {
        (Wide, High, Columns) = (1280, 720, 2);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (var (kind, kg) in all) { Land(kind, kg); Step(3); Near(angler.Cradle, null, 34); Step(6); }
        Sheet(name);
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void SeatFishes(params (string kind, float kg)[] all) => Run(() =>
    {
        (Wide, High, Columns) = (1280, 720, 4);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (var (kind, kg) in all)
        {
            Land(kind, kg); Step(3); Seen(Eyes); Near(angler.Cradle, null, 34); Step(6);
        }
        Sheet("seat-fish" + (all[0].kg > 1 ? "-big" : ""));
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void SeatRows(Tackle way)
    {
        (Wide, High, Columns) = (1280, 720, 2);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        void Look() { Seen(Eyes); Near(angler.Rod.TransformPoint(new Vector3(0, 0, 0.155f)), null, 22); }
        Step(1.5f);
        Hour(12);
        if (way != Tackle.Lure) { Look(); Hour(19.4f); Look(); Hour(12); }
        angler.Hold = true; Step(1.3f); Look();
        angler.Hold = false; Step(2 * Dt); Look();
        Step(4);
        if (way == Tackle.Lure) { angler.Reel = true; Step(1.5f); Look(); Hour(19.4f); Look(); Hour(8); Look(); Hour(12); angler.Reel = false; }
        if (way == Tackle.Fly) 
        {
            // Resting, the rod down along the line: straight ahead, and as one who looks down a little.
            Seen(Eyes); cam.transform.localRotation = Quaternion.Euler(24, 0, 0); Step(1); Seen(Eyes); Elbow(); cam.transform.localRotation = Quaternion.identity; Step(1);
            // As the player looks down at both hands, and the line hand close by.
            angler.Reel = true;
            foreach (float wait in new[] { 0.3f, 0.2f, 0.25f, 0.2f })
            {
                Step(wait); Near((angler.LineHand + angler.Rod.position) / 2, null, 60); Near(angler.LineHand, null, 24);
                var arm = ((Arm[])hands.GetType().GetField("arms", Own).GetValue(hands))[0];
                float bent = Vector3.Angle(Of<Transform>(hands, "eye").rotation * Of<HandPose>(hands, "now").Rotation * Vector3.forward, Of<Transform>(arm, "hand").position - Of<Transform>(arm, "fore").position);
                Debug.Log($"STRIP {Of<float>(angler, "strip"):0.00} open {angler.LineOpen:0.00} wrist bent {bent:0} hand {Of<Transform>(hands, "eye").InverseTransformPoint(angler.LineHand):0.00}");
            }
            angler.Reel = false;
        }
        Hooked(2.8f, 9);
        Set(angler, "swingSpeed", 420f); Step(1.5f); angler.Reel = true; Step(1); Look(); angler.Reel = false;
        Sheet("seat-" + way.ToString().ToLower());
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// The lure rod from the player's eye. crank: one turn of the handle in eight, the view and close by; pose: into the winding, out of it by a strike and by stopping, every 0.1 s.
    static void Crank() => Run(() =>
    {
        Take(Tackle.Lure);
        (Wide, High, Columns) = (960, 540, 4);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Step(1.5f);
        void Strip(string what, int times) { Debug.Log($"FILM {what}"); for (int i = 0; i < times; i++) { Seen(Eyes); Step(0.1f); } }
        angler.Hold = true; Step(1.3f); angler.Hold = false;
        for (int i = 0; i < 300 && Of<float>(angler, "retrieving") <= 0; i++) Step(Dt);
        Strip("in", 8);
        angler.Reel = true; Strip("winds", 8);
        angler.Reel = false; Strip("stops", 20);
        Sheet("pose-in-stop");
        angler.Reel = true; Step(1.5f);
        var hub = angler.Knob.parent;
        for (int k = 0; k < 8; k++)
        {
            for (int i = 0; i < 240; i++)
            {
                var round = angler.Rod.InverseTransformVector(angler.Knob.position - hub.position);
                if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(round.z, round.y) * Mathf.Rad2Deg, k * -45)) < 12) break;
                Step(Dt);
            }
            Seen(Eyes); Near(angler.Knob.position, null, 22);
        }
        Sheet("crank");
        Hooked(2.8f, 9); Set(angler, "swingSpeed", 420f); Strip("strike", 8);
        Sheet("pose-strike");
        (Wide, High, Columns) = (800, 600, 4);
        // Drawing in a fly line, and how fast the hand goes: a real one starts soft, pulls and comes back for more.
        Take(Tackle.Fly);
        (Wide, High, Columns) = (960, 540, 4);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Step(1.5f);
        angler.Hold = true; Step(1.3f); angler.Hold = false; Step(4);
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
        angler.Reel = true;
        var pace = "STRIP PACE cm/s:";
        for (int i = 0; i < 24; i++)
        {
            Seen(Eyes);
            var was = cam.transform.InverseTransformPoint(Wrist(0));
            Step(0.1f);
            pace += $" {Vector3.Distance(was, cam.transform.InverseTransformPoint(Wrist(0))) * 1000:0}";
        }
        Debug.Log(pace);
        angler.Reel = false;
        Sheet("strip-fly");
    });

    static void Held()
    {
        foreach (var (way, name) in new[] { (Tackle.Float, "float"), (Tackle.Lure, "lure"), (Tackle.Fly, "fly") })
        {
            (Wide, High) = (1280, 720);
            Run(() =>
            {
                Take(way);
                Step(1.5f);
                if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
                foreach (float hour in new[] { 11f, 19.4f, 23.5f })
                {
                    Hour(hour);
                    if (hour > 20) { var lamp = player.GetComponent<Lantern>().flame; Debug.Log($"LAMP {lamp.isActiveAndEnabled} {lamp.intensity} cd, {lamp.transform.position - Wrist(1)} from the hand"); }
                    var grip = angler.Rod.TransformPoint(new Vector3(0, 0, way == Tackle.Fly ? 0.13f : 0.155f));
                    Seen(Eyes); Near(grip, null, 20); Near(grip, Left); Near(grip, Right);
                }
                Sheet("held_" + name);
            });
        }
        (Wide, High) = (800, 600);
    }

    /// The arm by itself in its furthest poses, over the water before the eye: hand from the back and the palm, fist, thumb to little finger, a bar, the wrist both ways, the forearm's turn, the elbow.
    static void Rig() => Run(() =>
    {
        Away();
        cam.transform.localRotation = Quaternion.Euler(-4, 0, 0);
        foreach (var a in Of<Arm[]>(hands, "arms")) a.gameObject.SetActive(false);
        var arm = Of<Arm[]>(hands, "arms")[1];
        arm.gameObject.SetActive(true);
        var eye = cam.transform;
        (Columns, Wide, High) = (4, 640, 640);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bar.transform.localScale = new Vector3(0.0256f, 0.11f, 0.0256f);
        bar.SetActive(false);
        void One(HandPose pose, Quaternion view, float bow = 0, float turn = 0, float elbow = 40, float lens = 24, float aim = 0.09f) { Before(arm, pose, view, bow, turn, elbow, lens, aim); }
        Quaternion none = Quaternion.identity, palm = Quaternion.Euler(0, 180, 0), side = Quaternion.Euler(0, 90, 0), other = Quaternion.Euler(0, -90, 0);
        One(Open(), none); One(Open(), palm); One(Open(), side); One(Closed(0.004f), none);
        One(Closed(0.004f), palm); One(Closed(0.004f), side); One(Closed(0.004f), other); One(Meet(), palm);
        One(Meet(), Quaternion.Euler(0, 130, 0));
        bar.SetActive(true);
        var on = Closed(0.0128f); var (at, held) = (on.Wrist, on.Rotation);
        void Bar(Quaternion view) { var h = Closed(0.0128f); One(h, view); bar.transform.SetPositionAndRotation(h.Wrist - h.Rotation * Quaternion.Inverse(held) * at, h.Rotation * Quaternion.Inverse(held) * Quaternion.Euler(90, 0, 0)); panels.RemoveAt(panels.Count - 1); Shot(eye.position, h.Wrist + h.Rotation * Vector3.forward * 0.06f, 24); }
        Bar(none); Bar(palm); Bar(other);
        bar.SetActive(false);
        One(Open(), side, 85, 0, 40, 30, 0.02f); One(Open(), side, -70, 0, 40, 30, 0.02f); One(Closed(0.004f), other, 60, 0, 40, 30, 0.02f); One(Open(), none, 85, 0, 40, 30, 0.02f);
        foreach (float turn in new[] { -90f, 0f, 80f }) One(Open(), none, 0, turn, 60, 44, -0.08f);
        One(Open(), palm, 0, 80, 60, 44, -0.08f);
        foreach (float elbow in new[] { 5f, 65f, 100f, 135f }) One(Closed(0.0128f), none, 0, 0, elbow, 62, -0.16f);
        Sheet("rig");
        (Columns, Wide, High) = (4, 800, 600);
    });

    /// `view` turns the hand before the eye: fingers up and the back of the hand towards us at none. `bow`: the wrist to the palm. `turn`: the forearm from the thumb up. `elbow`: how far it is bent.
    static void Before(Arm arm, HandPose pose, Quaternion view, float bow = 0, float turn = 0, float elbow = 40, float lens = 24, float aim = 0.09f)
    {
        var eye = cam.transform;
        var fore = eye.rotation * view * Quaternion.LookRotation(Vector3.up, Vector3.back);
        pose.Wrist = eye.position + eye.forward * 0.62f - eye.up * 0.07f;
        pose.Rotation = fore * Quaternion.Euler(bow, 0, 0);
        pose.Elbow = pose.Wrist - fore * Vector3.forward * HandShape.Forearm;
        var thumb = fore * Quaternion.Euler(0, 0, -turn) * Vector3.left;
        pose.Shoulder = pose.Elbow + (Quaternion.AngleAxis(-elbow, Vector3.Cross(-(fore * Vector3.forward), thumb)) * (fore * Vector3.back) is var up && Vector3.Dot(up, thumb) >= 0 ? up : Quaternion.AngleAxis(elbow, Vector3.Cross(-(fore * Vector3.forward), thumb)) * (fore * Vector3.back)) * HandShape.UpperArm;
        arm.Pose(pose);
        Shot(eye.position, pose.Wrist + fore * Vector3.forward * aim, lens);
    }

    static HandPose Open() { var h = new HandPose(); for (int f = 1; f < 5; f++) (h.Bend[f, 0], h.Bend[f, 1], h.Bend[f, 2]) = (4, 7, 4); return h; }
    static HandPose Closed(float radius) { var h = new HandPose(); Grips.Fist(h, 1, radius); return h; }

    /// The hand in the poses of the reference photographs, in the light of a clear and an overcast noon and of dusk: open from the back and the palm,
    /// the fist from the palm and from ahead, thumb to little finger; before them the fly rod held, from the side and as the player sees it.
    static void Likeness() => Run(() =>
    {
        Take(Tackle.Fly);
        Step(1.5f);
        (Columns, Wide, High) = (7, 640, 640);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        var (all, meet) = (Of<Arm[]>(hands, "arms"), Meet());
        double grey = Enumerable.Range(2, 400).Select(d => d * 24 + 12.0).First(c => Weather.At(c) is var w && w.Cloud > 0.8f && w.Wet == 0);
        foreach (double hour in new[] { 11.0, grey, 19.0 })
        {
            Object.FindAnyObjectByType<Day>().Show(hour);
            // The sun over the viewer's shoulder.
            var sun = Vector3.ProjectOnPlane(Day.ToSun(hour), Vector3.up);
            player.transform.rotation = Quaternion.LookRotation(-sun) * Quaternion.Euler(0, 40, 0);
            cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
            Step(0.5f);
            cam.targetTexture = rt;
            HDCamera.GetOrCreate(cam).Reset();
            for (int i = 0; i < 30; i++)
            {
                if (i < 24) (RenderPipelineManager.currentPipeline as HDRenderPipeline)?.RequestSkyEnvironmentUpdate();
                BodyCheck.Render(cam, 1);
                player.GetComponent<Bounce>().Refresh();
            }
            Near(Wrist(1), new Vector3(-0.42f, 0.02f, 0.1f), 30); Seen(Eyes);
            angler.Rod.gameObject.SetActive(false);
            all[0].gameObject.SetActive(false);
            Quaternion none = Quaternion.identity, palm = Quaternion.Euler(0, 180, 0);
            Before(all[1], Open(), none); Before(all[1], Open(), palm); Before(all[1], Closed(0.004f), palm); Before(all[1], Closed(0.004f), Quaternion.Euler(-80, 0, 0) * palm); Before(all[1], meet, palm);
            all[0].gameObject.SetActive(true);
            angler.Rod.gameObject.SetActive(true);
        }
        Sheet("likeness");
        (Columns, Wide, High) = (4, 800, 600);
    });

    /// Thumb and little finger brought together, the pads against each other, by trial.
    static HandPose Meet()
    {
        var dice = new System.Random(3);
        var (joints, turns, others, theirs) = (new Vector3[4], new Quaternion[3], new Vector3[4], new Quaternion[3]);
        HandPose best = null;
        float least = 1e9f;
        for (int round = 0; round < 60000; round++)
        {
            float wide = round < 20000 ? 1 : 0.12f;
            float Near(float was, float low, float high) => round < 20000 ? Mathf.Lerp(low, high, (float)dice.NextDouble()) : Mathf.Clamp(was + (high - low) * wide * ((float)dice.NextDouble() - 0.5f), low, high);
            var h = new HandPose { Cup = Near(best?.Cup ?? 0, 0, 22), Thumb = new Vector3(Near(best?.Thumb.x ?? 0, 0, 0.6f), Near(best?.Thumb.y ?? 0, -1, -0.2f), Near(best?.Thumb.z ?? 0, 0.2f, 1)) };
            for (int f = 1; f < 4; f++) (h.Bend[f, 0], h.Bend[f, 1], h.Bend[f, 2]) = (6 + 5 * f, 10 + 3 * f, 6);
            float[] most = { 75, 80, 40 }, thumb = { 25, 45, 40 };
            for (int j = 0; j < 3; j++) (h.Bend[4, j], h.Bend[0, j]) = (Near(best?.Bend[4, j] ?? 0, 0, most[j]), Near(best?.Bend[0, j] ?? 0, 0, thumb[j]));
            h.Splay[0] = Near(best?.Splay[0] ?? 0, 0, 65);
            HandShape.Finger(h, 1, 0, joints, turns);
            HandShape.Finger(h, 1, 4, others, theirs);
            Vector3 a = joints[3] - turns[2] * Vector3.forward * 0.008f, b = others[3] - theirs[2] * Vector3.forward * 0.007f, way = b - a;
            float bad = Mathf.Abs(way.magnitude - 0.0135f) * 300 - Vector3.Dot(turns[2] * Vector3.down, way.normalized) + Vector3.Dot(theirs[2] * Vector3.down, way.normalized) + (h.Bend[4, 0] + h.Bend[4, 1] + h.Bend[0, 0] + h.Bend[0, 1]) * 0.001f;
            if (bad < least) (least, best) = (bad, h);
        }
        Debug.Log($"MEET {least:0.00} cup {best.Cup:0} thumb {best.Thumb}");
        return best;
    }

    /// The float rod: at rest, a turn of the reel, a cast. Each time the view, then close.
    static void Rod() => Run(() =>
    {
        Seen(); Near(Wrist(1), Left); Near(Wrist(1), Above); Near(Wrist(0), Left);
        angler.Sim.Cast(new Vector3(-9, 7, 0)); Set(angler, "thrown", true); Set(angler, "splashed", true);
        Step(3);
        angler.Reel = true;
        Step(0.4f);
        for (int i = 0; i < 4; i++) { Step(0.19f); Near(Wrist(0), Left); }
        for (int i = 0; i < 4; i++) { Step(0.19f); Near(Wrist(0)); }
        Sheet("reel");
        angler.Reel = false;
        Call(angler, "NewRig");
        Step(1);
        angler.Hold = true;
        foreach (float wait in new[] { 0.1f, 0.15f, 0.25f, 0.6f }) { Step(wait); Seen(75); Near(Wrist(1), Left, 45); }
        angler.Hold = false;
        foreach (float wait in new[] { 0.05f, 0.06f, 0.15f, 0.3f }) { Step(wait); Seen(75); Near(Wrist(1), Left, 45); }
        Sheet("cast");
    });

    static void Fly() => Run(() =>
    {
        Take(Tackle.Fly);
        Step(1.5f);
        Seen(); Near(Wrist(1), Left); Near(Wrist(0), Left); Near(Wrist(0));
        for (int stroke = 0; stroke < 3; stroke++) { angler.Hold = stroke % 2 == 0; Step(0.12f); if (stroke > 0) { Seen(75); Near(Wrist(0), Left, 45); } Step(0.6f); if (stroke > 0) { Seen(75); Near(Wrist(0), Left, 45); } }
        angler.Hold = false; Step(3);
        angler.Reel = true;
        for (int i = 0; i < 5; i++) { Step(0.17f); Seen(); Near(Wrist(0), Left); }
        Sheet("fly");
    });

    /// Movements as a player sees them, a picture every 0.05 s, eight in a row: the cast, the strike, winding, a run, and letting go.
    static void MoveFloat() => Move(Tackle.Float);

    /// Setting off, 1.4 s of walking and standing still again, a picture every 0.066 s; then both hands just out of the water.
    static void Walk()
    {
        (Wide, High, Columns) = (480, 300, 8);
        Run(() =>
        {
            Take(Tackle.Float);
            Step(1.5f);
            var feet = player.GetComponent<Footsteps>();
            float gone = 0;
            for (int i = 0; i < 32; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    float pace = i < 22 ? 2.4f : 0;
                    if (pace > 0) gone += pace * Dt / 1.2f;
                    player.transform.position += player.transform.right * (pace * Dt);
                    Set(feet, "walked", gone % 1);
                    Set(feet, "foot", (int)gone % 2 == 0 ? 1 : -1);
                    typeof(Footsteps).GetProperty("Pace").SetValue(feet, pace);
                    Step(Dt);
                }
                Seen(Eyes);
            }
            Sheet("walk");
            (Wide, High, Columns) = (800, 600, 2);
            rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Near(Wrist(1)); Near(Wrist(1), new Vector3(-0.42f, 0.02f, 0.1f), 30);
            foreach (var arm in Of<Arm[]>(hands, "arms")) { arm.Wet(1); Set(arm, "cuffWetAt", Time.time); }
            Step(0.05f);
            Near(Wrist(1)); Near(Wrist(1), new Vector3(-0.42f, 0.02f, 0.1f), 30);
            Sheet("wet");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void MoveFly() => Move(Tackle.Fly);

    /// Every 0.1 s from the throw to the first turns of the handle.
    static void Elbow() { var held = Of<HandPose>(hands, "holding"); Debug.Log($"ELBOW {held.Elbow.y - held.Wrist.y:0.00} m over the hand, {cam.transform.InverseTransformPoint(held.Elbow):0.00}, wrist {cam.transform.InverseTransformPoint(held.Wrist):0.00}, shoulder {cam.transform.InverseTransformPoint(held.Shoulder):0.00}, rod {-angler.Rod.eulerAngles.x:0} degrees, hand axis {(held.Rotation * Vector3.forward):0.00} back {(held.Rotation * Vector3.up):0.00}, wrist bent {Vector3.Angle(held.Rotation * Vector3.forward, held.Wrist - held.Elbow):0}"); }
    static void Throw()
    {
        (Wide, High, Columns) = (640, 400, 6);
        foreach (var way in new[] { Tackle.Float, Tackle.Lure })
            Run(() =>
            {
                Take(way);
                Step(1.5f);
                angler.Hold = true; Step(1.3f);
                angler.Hold = false;
                for (int i = 0; i < 30; i++) { angler.Reel = i >= 23; Step(0.1f); Seen(Eyes); if (i < 14) Elbow(); }
                angler.Reel = false;
                Sheet("throw-" + way.ToString().ToLower());
                // Looking round quickly the rod comes after the view (Angler.HeldYaw): a third of a turn each way in 0.3 s.
                Step(3);
                foreach (int side in new[] { 1, -1 })
                    for (int i = 0; i < 12; i++)
                    {
                        for (int k = 0; k < 4; k++) { if (i is >= 1 and < 6) player.transform.Rotate(0, side * 110 / 20f, 0); Step(Dt); }
                        Seen(Eyes); Elbow();
                    }
                Sheet("turn-" + way.ToString().ToLower());
            });
        (Wide, High, Columns) = (800, 600, 4);
    }

    static void Move(Tackle way)
    {
        (Wide, High, Columns) = (480, 300, 8);
        string name = "move-" + way.ToString().ToLower() + "-";
        void Film(string what, float seconds, float every = 0.1f)
        {
            Debug.Log($"FILM {way} {what}");
            for (float t = 0; t < seconds - 1e-3f; t += every) { Step(every); Seen(Eyes); }
        }
        Run(() =>
        {
            Take(way);
            Step(1.5f);
            if (way == Tackle.Fly)
            {
                for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; if (stroke < 2) Step(0.72f); else Film("stroke " + stroke, 0.7f); }
                Film("after", 0.8f);
                Sheet(name + "cast");
                Step(2);
                angler.Reel = true; Film("strip", 1.2f); angler.Reel = false; Film("strip ends", 0.8f);
                Sheet(name + "strip");
            }
            else
            {
                angler.Hold = true; Film("load", 1.6f);
                angler.Hold = false; Film("throw", 1.6f);
                Sheet(name + "cast");
                Step(3);
            }
            Hooked(2.8f, 9);
            Step(0.3f);
            Set(angler, "swingSpeed", 420f); Film("strike", 0.6f);
            angler.Reel = true; Film("wind", 1);
            Sheet(name + "strike");
            Set(angler.Sim, "running", true); Film("run against the handle", 0.6f);
            angler.Reel = false; Film("run", 1);
            Sheet(name + "run");
            if (way == Tackle.Fly) return;
            Land("무지개송어", 0.7f); Step(2.2f);
            angler.Reel = true; Step(Dt); angler.Reel = false;
            Film("down, hook out", 3.2f, 0.1f); Step(0.4f);
            Film("goes", 1.6f);
            Sheet(name + "letting-go");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// A carp on the line so far out, not running.
    static void Hooked(float kg, float far, float right = 0, float strength = 26, string kind = "잉어")
    {
        Call(angler, "Be", Species.Of(kind), kg);
        foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
        var at = player.transform.position + new Vector3(-far, 0, right);
        at.y = Of<float>(angler, "waterAt") - 0.5f;
        if (!angler.Sim.Hook(at, kg, strength)) Debug.LogError("Exception: not hooked");
        Set(angler.Sim, "running", false); Set(angler.Sim, "timer", 99f);
    }

    static void FightFloat() => Run(() => Fight(Tackle.Float));
    static void FightLure() => Run(() => Fight(Tackle.Lure));
    static void FightFly() => Run(() => Fight(Tackle.Fly));

    /// What is seen most of all, for one rod: the wait, the cast, the strike, reeling in, a run while the button is held, and holding on through a run. Each time the view, then the left hand.
    /// The log tells how far the handle went and how much line came in meanwhile.
    static void Fight(Tackle way)
    {
        void Look() { Seen(); Near(Wrist(0), Left, 45); }
        void Watch(string what, int times, float every)
        {
            for (int i = 0; i < times; i++)
            {
                float line = angler.Sim.LineLength, turns = 0;
                for (float t = 0; t < every - 1e-4f; t += Dt) { Step(Dt); turns += Of<float>(angler, "winding") * Dt; }
                Debug.Log($"REEL {way} {what} {i}: line in {line - angler.Sim.LineLength:0.00} m, handle {turns:0.00} turns, load {angler.Sim.Tension:0.0} N");
                Look();
            }
        }
        Take(way);
        Step(1.5f);
        Look();
        if (way == Tackle.Fly)
        {
            for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; Step(0.12f); if (stroke > 1) Look(); Step(0.6f); }
            angler.Hold = false; Step(2.5f);
            angler.Reel = true; Watch("strip", 4, 0.2f); angler.Reel = false; Step(1);
        }
        else
        {
            angler.Hold = true; Step(0.9f); Look();
            angler.Hold = false; Step(0.08f); Look(); Step(0.15f); Look(); Step(4); Look();
        }
        Hooked(2.8f, 9);
        void Run(bool runs) { Set(angler.Sim, "running", runs); Set(angler.Sim, "timer", 99f); }
        Set(angler, "swingSpeed", 420f);
        Watch("strike", 3, 0.12f);
        Step(0.5f);
        angler.Reel = true; Step(0.5f);
        Watch("reel", 5, 0.15f);
        Run(true); Watch("run against the handle", 3, 0.3f);
        angler.Reel = false; Watch("run", 3, 0.4f);
        Sheet("fight-" + way.ToString().ToLower());
    }

    /// The left hand on the crank of each new rod: at rest after winding, then in a fight at each quarter of a turn. A row each: the player's eye, from the left, from above, from the front.
    /// The log tells how far thumb, index and middle finger are from the knob, below 0 pressed in.
    static void Reel() { Reel(Tackle.Float); Reel(Tackle.Lure); } // all three in one run take 12 GB
    static void ReelFly() => Reel(Tackle.Fly);
    static void Reel(Tackle way)
    {
        Run(() =>
        {
            Take(way);
            var skin = new Mesh();
            void Look(string what)
            {
                Seen(Eyes); var at = angler.Knob.position; Near((at + angler.Rod.position) / 2, null, 50); Near(at, Above, 32); Near(at, Front, 32);
                // The knob's own outline (make_rods.py), millimetres from its middle along the pin and out from it.
                var along = way == Tackle.Fly ? new Keyframe[] { new(-10, 4), new(-7, 4.9f), new(-4, 4.1f), new(0.6f, 3.7f), new(5.6f, 4.4f), new(9, 3.6f) }
                    : new Keyframe[] { new(-13, 4), new(-11.2f, 7.8f), new(-6.5f, 9.9f), new(-2, 10.5f), new(2, 10.3f), new(7, 9.2f), new(11, 7.7f), new(13.8f, 5.4f) };
                var body = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin");
                body.BakeMesh(skin, true);
                var (v, w, names) = (skin.vertices, body.sharedMesh.boneWeights, body.bones.Select(b => b.name).ToArray());
                var text = "";
                foreach (string tip in new[] { "thumb_3", "index_3", "middle_3" })
                {
                    float least = 99;
                    for (int i = 0; i < v.Length; i++)
                    {
                        if (names[w[i].boneIndex0] != tip) continue;
                        var q = angler.Rod.InverseTransformVector(body.transform.TransformPoint(v[i]) - at) * 1000;
                        float r = new Vector2(q.y, q.z).magnitude, beyond = Mathf.Max(0, Mathf.Abs(q.x) - 13);
                        int k = 1; while (k < along.Length - 1 && along[k].time < q.x) k++;
                        float d = r - Mathf.Lerp(along[k - 1].value, along[k].value, Mathf.InverseLerp(along[k - 1].time, along[k].time, q.x));
                        least = Mathf.Min(least, beyond > 0 ? new Vector2(Mathf.Max(0, d), beyond).magnitude : d);
                    }
                    text += $" {tip} {least:0.0}";
                }
                var arm = Of<Arm[]>(hands, "arms")[0];
                Vector3 elbow = cam.transform.InverseTransformPoint(Of<Transform>(arm, "fore").position), hand = cam.transform.InverseTransformPoint(Of<Transform>(arm, "hand").position);
                var other = Of<Arm[]>(hands, "arms")[1].GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin");
                var left = v.Where((_, i) => i % 3 == 0).Select(body.transform.TransformPoint).ToArray();
                other.BakeMesh(skin, true);
                var right = skin.vertices.Where((_, i) => i % 3 == 0).Select(other.transform.TransformPoint).ToArray();
                var (a, b) = (left[0], right[0]);
                foreach (var l in left) foreach (var r in right) if ((l - r).sqrMagnitude < (a - b).sqrMagnitude) (a, b) = (l, r);
                int near = System.Array.IndexOf(left, a) * 3, to = System.Array.IndexOf(right, b) * 3;
                text += $"; hands apart {(a - b).magnitude * 1000:0} ({names[w[near].boneIndex0]} from {other.bones[other.sharedMesh.boneWeights[to].boneIndex0].name}, from the knob {angler.Rod.InverseTransformVector(a - at) * 1000:0} and {angler.Rod.InverseTransformVector(b - at) * 1000:0} mm)";
                Debug.Log($"KNOB {way} {what} mm:{text}; elbow {elbow:0.00}, wrist {hand:0.00} in the view");
            }
            angler.Reel = true; Step(1.4f); angler.Reel = false; Step(0.5f);
            Look("at rest");
            Hooked(2.8f, 9);
            Step(1);
            angler.Reel = true; Step(0.8f);
            var hub = angler.Knob.parent;
            for (int quarter = 0; quarter < 4; quarter++)
            {
                for (int i = 0; i < 240; i++)
                {
                    var round = angler.Rod.InverseTransformVector(angler.Knob.position - hub.position);
                    if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(round.z, round.y) * Mathf.Rad2Deg, quarter * 90)) < 14) break;
                    Set(angler.Sim, "running", false); Step(Dt);
                }
                Look($"fight {quarter * 90}");
            }
            Sheet("reel-" + way.ToString().ToLower());
        });
    }

    /// The landing net fetched, laid on the water, the hand to the reel and back, the fish lifted in it: a big one, then one that hangs from the line.
    static void Net() => Run(() =>
    {
        // Looking down at the net, out to where the water under the hoop is deep enough for it.
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
        Step(Dt);
        object Reached() => typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null);
        for (int i = 0; i < 80 && Reached() == null; i++)
        {
            var p = player.transform.position + Vector3.left * 0.1f;
            p.y = Ground(p);
            player.transform.position = p;
            Step(Dt);
        }
        if (Reached() == null) Debug.LogError("Exception: no water for the net");
        foreach (float kg in new[] { 2.4f, 1.2f })
        {
            Call(angler, "NewRig");
            cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
            Call(angler, "Be", Species.Of("무지개송어"), kg);
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            var at = player.transform.position + new Vector3(-3.6f, 0, 0);
            at.y = Of<float>(angler, "waterAt") - 0.25f;
            if (!angler.Sim.Hook(at, kg, 26)) Debug.LogError("Exception: not hooked");
            var tired = typeof(FishingSim).GetProperty("Stamina");
            void Go(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { tired.SetValue(angler.Sim, Of<bool>(angler, "netDown") ? 0.05f : 0.2f); Step(Dt); } } // spent before the net is sunk, it would come out at the tip
            Go(0.5f); Seen();
            Set(angler, "netDown", true);
            foreach (float wait in new[] { 0.12f, 0.12f, 0.12f, 0.12f, 0.12f, 0.3f }) { Go(wait); Seen(); }
            Near(Wrist(0), Above, 45);
            angler.Reel = true;
            foreach (float wait in new[] { 0.12f, 0.12f, 0.15f, 0.3f }) { Go(wait); Seen(); }
            angler.Reel = false;
            foreach (float wait in new[] { 0.5f, 0.15f, 0.15f, 0.4f }) { Go(wait); Seen(); }
            angler.Reel = true;
            for (int i = 0; i < 60 * 25 && angler.Sim.Fish == FishState.Hooked; i++) { Go(Dt); if (i == 60) Seen(); }
            var hoop = Of<Transform>(angler, "net").position;
            Debug.Log($"NET {kg} kg: {angler.Sim.Fish}, fish from the hoop {angler.Sim.FishPosition - hoop}, tip from the hoop {angler.Sim.Line[0] - hoop}, line {angler.Sim.LineLength:0.00} m");
            if (angler.Sim.Fish == FishState.Hooked) // it hung beside the hoop, where a player would step or turn; the lift is what is looked at here
            {
                typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Landed);
                Set(angler, "air", 0f); Call(angler, "Brought");
            }
            angler.Reel = false; Seen();
            Sheet($"net-{kg:0.0}");
            // fish: its first 0.35 s in the bag, close, to see that the body is folded in and not through the mesh. Its own sheet; the lift's clock below starts after it.
            for (int i = 0; i < 8; i++) { if (i > 0) Step(0.05f); Near(Of<Fish>(angler, "fish").transform.position, null, 22); }
            Sheet($"net-close-{kg:0.0}");
            // The lift, and closely the moment the fish goes from the bag to the hands: how far fish and hands move in one frame, to find a jump.
            var body = Of<Fish>(angler, "fish").transform;
            float gone = 0.35f, most = 0, when = 0;
            Vector3 last = body.position;
            void Lift(float seconds)
            {
                for (float t = 0; t < seconds - 1e-4f; t += Dt)
                {
                    Step(Dt); gone += Dt;
                    float moved = Vector3.Distance(body.position, last);
                    if (gone > 0.1f && moved > most) (most, when) = (moved, gone);
                    last = body.position;
                }
                Seen();
                Debug.Log($"NETLIFT {kg} kg {gone:0.00} s: lift {angler.Lifted:0.00}, on net {angler.OnNet}, carried {angler.Carried:0.00}, fish {cam.transform.InverseTransformPoint(body.position)}, left {cam.transform.InverseTransformPoint(Wrist(0))}, right {cam.transform.InverseTransformPoint(Wrist(1))}");
            }
            Lift(kg < 1.5f ? 0.3f : 0.7f);
            for (int i = 0; i < 10; i++) Lift(0.08f);
            Lift(0.4f); Lift(0.6f);
            Debug.Log($"NETLIFT {kg} kg: the fish moves at most {most * 100:0.0} cm in a frame, at {when:0.00} s");
            Sheet($"net-lift-{kg:0.0}");
            angler.Hold = true; Step(Dt); angler.Hold = false; Step(2); // kept
        }
    });

    /// The net fetched with the winding button held all the time: no line comes in before the hoop is in the water, and then it does again.
    static void Fetch() { Fetched(11); Fetched(22); Fetched(11, true); }
    /// In water to the hips, at noon and at dusk: one run each, or Unity takes 12 GB.
    static void Waist() => Fetched(12, stand: 0.88f);
    static void WaistDusk() => Fetched(19.5f, stand: 0.88f);
    /// runs: once led to the net, the fish gets its strength back for a second and a half.
    /// stand: how deep the angler stands in the water.
    static void Fetched(float hour, bool runs = false, float stand = 0) => Run(() =>
    {
        (Wide, High, Columns) = (640, 360, 6);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        ToWater();
        for (int i = 0; i < 200 && Of<float>(angler, "waterAt") - Ground(player.transform.position) < stand; i++)
        {
            var p = player.transform.position + Vector3.left * 0.1f;
            p.y = Ground(p);
            player.transform.position = p;
            Step(Dt);
        }
        var walker = player.GetComponent<Walker>();
        void Level(float down) => cam.transform.localRotation = Quaternion.Euler(walker.Pitch = down, 0, 0); // looking across the lake, as one who fights a fish does
        Level(2);
        if (hour != 11) Hour(hour);
        Call(angler, "NewRig");
        Call(angler, "Be", Species.Of("무지개송어"), 2.4f);
        foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
        var at = player.transform.position + new Vector3(-9, 0, 0);
        at.y = Of<float>(angler, "waterAt") - 0.25f;
        angler.Sim.Hook(at, 2.4f, 26);
        float led = 0;
        var life = Of<Wildlife>(angler, "life");
        var rings = life.Get<Rings>();
        var drops = Of<ParticleSystem>(rings, "spray");
        life.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
        angler.Sim.Happened += e => Debug.Log($"FETCH event {e}, led {led:0.0} s, line {angler.Sim.LineLength:0.00} m, pull {angler.Sim.Tension:0.0} N, worn {angler.Sim.Worn:0.00}");
        void Wind(float seconds)
        {
            for (float t = 0; t < seconds - 1e-4f; t += 0.1f)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (angler.Leads || led > 0) led += Dt;
                    if (angler.Sim.Fish == FishState.Hooked) typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, runs && led is > 0.8f and < 2.3f ? 0.6f : angler.Sim.Net == null ? 0.21f : 0.05f);
                    angler.Reel = angler.Sim.Fish == FishState.Hooked;
                    Step(Dt);
                    rings.Tick(Dt);
                    drops.Simulate(Dt, true, false, false);
                    cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); // Walker does this in play
                }
                Seen(Eyes);
            }
        }
        Wind(0.4f);
        Set(angler, "netDown", true);
        float before = angler.Sim.LineLength, took = 0;
        Wind(0.1f);
        while (angler.Sim.Net == null && took < 2) { Wind(0.1f); took += 0.1f; }
        float sunk = angler.Sim.LineLength;
        Wind(0.6f);
        float after = angler.Sim.LineLength;
        Debug.Log($"{(before - sunk < 0.1f && sunk - after > 0.1f && took < 1.6f ? "FETCH right" : "Exception: FETCH wrong")}: line {before:0.00} m at the key, {sunk:0.00} m with the hoop in the water after {took + 0.1f:0.0} s, {after:0.00} m 0.6 s later");
        for (int i = 0; i < 100 && angler.Sim.Fish == FishState.Hooked; i++) Wind(0.1f);
        Debug.Log($"FETCH {angler.Sim.Fish}, {angler.NetWhy}, after {panels.Count * 0.1f:0.0} s, the eyes {walker.Pitch:0} degrees down");
        Wind(3.5f);
        Sheet($"net-{hour:0}{(runs ? "-runs" : "")}{(stand > 0 ? "-deep" : "")}");
        angler.Reel = false;
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// Along the bank until the net has water under it.
    static void ToWater()
    {
        Step(Dt);
        for (int i = 0; i < 80 && typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) == null; i++)
        {
            var p = player.transform.position + Vector3.left * 0.1f;
            p.y = Ground(p);
            player.transform.position = p;
            Step(Dt);
        }
    }

    /// From the net, the line and the water into the hands, every 0.1 s from the eye. Nothing may move the fish but what holds it.
    static void Handover() => Run(() =>
    {
        (Wide, High, Columns) = (800, 450, 5);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
        ToWater();
        foreach (var (kind, kg, net) in new[] { ("산천어", 0.3f, false), ("무지개송어", 2.4f, true), ("붕어", 0.5f, false), (Species.Eel, 0.6f, false), ("잉어", 5f, false) })
        {
            cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
            if (net)
            {
                Call(angler, "NewRig");
                Call(angler, "Be", Species.Of(kind), kg);
                foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
                var at = player.transform.position + new Vector3(-3.6f, 0, 0);
                at.y = Of<float>(angler, "waterAt") - 0.25f;
                angler.Sim.Hook(at, kg, 26);
                var tired = typeof(FishingSim).GetProperty("Stamina");
                void Film(float seconds) { for (float t = 0; t < seconds; t += 0.1f) { for (int i = 0; i < 6; i++) { tired.SetValue(angler.Sim, 0.2f); Step(Dt); } Seen(Eyes); } }
                Film(0.5f);
                Set(angler, "netDown", true); Film(1.2f);
                Set(angler, "netDown", false); Film(1);
                Sheet($"net-in-out-{kg:0.0}");
                Set(angler, "netDown", true);
                angler.Reel = true;
                for (int i = 0; i < 60 * 25 && angler.Sim.Fish == FishState.Hooked; i++) { typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.05f); Step(Dt); }
                if (angler.Sim.Fish == FishState.Hooked) { typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Landed); Set(angler, "air", 0f); Call(angler, "Brought"); }
                angler.Reel = false;
            }
            else { Step(2); Land(kind, kg); }
            var body = angler.Caught;
            float went = 0, off = 0, late = -1;
            for (float t = 0, done = 0; t < 5 && done < 0.35f; t += 0.1f)
            {
                for (int i = 0; i < 6; i++)
                {
                    Step(Dt);
                    cam.transform.localRotation = Quaternion.Euler(24 - Of<float>(angler, "eyeLifted"), 0, 0); // Walker does this in play
                    if (!angler.InHand) went = t; else if (angler.TailFirst) off = Mathf.Max(off, Vector3.Distance(Of<HandPose>(hands, "fist").Wrist, Of<HandPose>(hands, "holding").Wrist));
                    if (late < 0 && Of<object>(hands, "job").ToString() == "Water" && Of<float>(hands, "crossed") >= 1) late = t;
                }
                if (angler.Lifted >= 1) done += 0.1f;
                Seen(Eyes);
            }
            Debug.Log($"HANDOVER {kind} {kg} kg, net {net}: held after {went:0.0} s, the left hand under it at {late:0.0} s, the right hand at most {off * 1000:0} mm out of reach of the tail");
            Sheet($"handover-{kg:0.0}{(net ? "-net" : "")}");
            Step(1);
            if (kg > 0.5f) { angler.Hold = true; Step(Dt); angler.Hold = false; Step(2); continue; }
            // Down to the water, off the hook and away: out of the same hold.
            angler.Reel = true; Step(Dt); angler.Reel = false;
            if (!angler.Kneeling) Debug.LogError($"Exception: {kind} was not let go");
            for (float t = 0; t < 6; t += 0.1f)
            {
                for (int i = 0; i < 6; i++) { Step(Dt); cam.transform.localRotation = Quaternion.Euler(angler.Kneeling ? player.GetComponent<Walker>().Pitch : 24, 0, 0); }
                Seen(Eyes);
            }
            Sheet($"let-go-{kg:0.0}");
            for (int i = 0; i < 1800 && angler.Kneeling; i++) Step(Dt);
        }
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// The net sunk from 0, 0.3, 0.5 and 0.75 m over the water, as from a rock: fetched, sunk, seen looking down and from the left, winding, and lifted with the fish.
    static void Rock() => Run(() =>
    {
        var shore = player.transform.position;
        while (Ground(shore) > -0.5f) shore.x -= 0.1f; // the hoop lies nearer to a rock than to a flat bank
        foreach (float high in new[] { 0, 0.3f, 0.5f, 0.75f })
        {
            Call(angler, "NewRig");
            float water = Of<float>(angler, "waterAt");
            player.transform.position = new Vector3(shore.x + 0.9f, water + high, shore.z);
            cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
            Step(0.5f);
            Call(angler, "Be", Species.Of("무지개송어"), 2.4f);
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            if (!angler.Sim.Hook(player.transform.position + new Vector3(-3.6f, -high - 0.25f, 0), 2.4f, 26)) Debug.LogError("Exception: not hooked");
            var tired = typeof(FishingSim).GetProperty("Stamina");
            void Go(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { tired.SetValue(angler.Sim, angler.Sim.NetOnly ? 0.05f : 0.2f); Step(Dt); } }
            Go(0.5f);
            Set(angler, "netDown", true);
            foreach (float wait in new[] { 0.25f, 0.25f, 0.25f, 0.5f }) { Go(wait); Seen(); }
            var hold = angler.NetHold;
            Debug.Log($"ROCK {high} m: bend {angler.NetBend:0.00}, hand from the grip {Vector3.Distance(Wrist(0), hold.position) * 100:0.0} cm, hand below the eye {cam.transform.position.y - Wrist(0).y:0.00} m, net {Of<Transform>(angler, "net").position - player.transform.position}");
            // The drawn hoop has to lie where the fish is caught, wherever the eyes look, and the hand has to be on the pole.
            foreach (float pitch in new[] { -40f, 0, 20, 55 })
            {
                cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0); Go(0.4f);
                if (pitch == 0 || pitch == 55) Seen();
                float off = angler.Sim.Net is { } at ? Vector3.Distance(at, Of<Transform>(angler, "net").position) : 9, hand = Vector3.Distance(Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>().First(t => t.name == "middle_1").position, angler.NetHold.position);
                Debug.Log($"ROCK {high} m, {pitch} degrees down: {(off < 0.02f && hand < 0.06f ? "ok" : "WRONG")}, hoop {off * 100:0.0} cm from where it catches, hand {hand * 100:0.0} cm from the pole");
            }
            Near(Wrist(0), new Vector3(-0.9f, 0.3f, -0.3f), 70);
            cam.transform.localRotation = Quaternion.Euler(24, 0, 0); Go(0.5f);
            angler.Reel = true; Go(0.5f); Seen();
            for (int i = 0; i < 60 * 25 && angler.Sim.Fish == FishState.Hooked; i++) Go(Dt);
            angler.Reel = false;
            Debug.Log($"ROCK {high} m: {angler.Sim.Fish}, in the net {Of<bool>(angler, "netted")}");
            foreach (float wait in new[] { 0.05f, 0.4f, 0.4f, 0.3f, 0.2f, 0.2f, 0.2f, 0.5f, 0.5f }) { Step(wait); Seen(); }
            Sheet($"rock-{high:0.00}");
            angler.Hold = true; Step(Dt); angler.Hold = false; Step(2); // kept
        }
    });

    static void Away() { angler.enabled = false; Call(angler, "Stow", false); }

    /// All the hands do before the line lies in the water, every 0.1 s from the eye: bait, fly and lure, rod for rod, down on the forked rests and up, the throws. By day, and what is done most by the lantern.
    static void Prelude() { foreach (float hour in new[] { 11f, 22f }) Preluded(hour); }
    static void Preluded(float hour)
    {
        bool day = hour < 20;
        string dark = day ? "" : "-night";
        void Film(string name, int frames, Action<float> step)
        {
            for (int i = 0; i < frames; i++) { step(0.1f); Seen(Eyes); }
            Sheet(name + dark);
        }
        void Start(float down)
        {
            (Wide, High, Columns) = (640, 360, 6);
            rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.transform.localRotation = Quaternion.Euler(down, 0, 0);
            if (!day) Hour(hour);
            Step(0.5f);
        }
        void Throw(string name)
        {
            angler.Hold = true; Step(0.1f);
            Film(name, 42, s => { if (panels.Count == 9) angler.Hold = false; if (panels.Count == 30) angler.Reel = true; Step(s); });
            angler.Reel = false; Call(angler, "NewRig"); Step(1);
        }
        Run(() =>
        {
            Start(12);
            Away();
            var baiting = player.GetComponent<Baiting>();
            baiting.Begin(Food.Worm);
            Film("before-bait", 30, s => Chore(baiting, s));
            Chore(baiting, 0.3f); angler.enabled = true; Call(angler, "Stow", true); Step(1.5f);
            Throw("before-cast-float");
            if (!day) return;
            Set(angler, "<Ledger>k__BackingField", true); Call(angler, "NewRig");
            angler.Sim.Cast(new Vector3(-9, 7, 0));
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            Step(4); cam.transform.localRotation = Quaternion.Euler(24, 0, 0); Step(0.5f);
            // The eyes follow the hand down, as Walker does it in play.
            var walker = player.GetComponent<Walker>();
            walker.Pitch = 24;
            void Followed(float s) { Step(s); cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
            Call(angler, "Lay"); Film("before-lay", 18, Followed);
            Set(angler, "laid", false); Film("before-take", 18, _ => Followed(0.05f));
            Set(angler, "<Ledger>k__BackingField", false); Set(angler, "fitting", 0.55f); Set(angler, "fitted", 1f); Call(angler, "NewRig"); Film("before-to-float", 12, Step);
        });
        Run(() =>
        {
            Start(12);
            angler.Change(Tackle.Lure); Film("before-float-to-lure", 16, Step); Step(1);
            Throw("before-cast-lure");
            if (!day) return;
            angler.Tie(true); Film("before-lure", 16, Step); Step(1);
            angler.Change(Tackle.Fly); Film("before-lure-to-fly", 16, Step); Step(1);
            Set(angler, "fitting", 0.55f); Set(angler, "fitted", 1f); angler.Tie(2); Film("before-fly-box", 16, Step); Step(1);
            angler.Change(Tackle.Float); Film("before-fly-to-float", 16, Step); Step(1);
            Away();
            var tying = player.GetComponent<Tying>();
            tying.Begin();
            Film("before-tie", 34, s => Chore(tying, s));
        });
        (Wide, High, Columns) = (800, 600, 4);
    }

    static void Bait() => Run(() =>
    {
        Away();
        var baiting = player.GetComponent<Baiting>();
        baiting.Begin(Food.Worm);
        float t = 0;
        foreach (float at in new[] { 0.3f, 0.6f, 0.85f, 1.1f, 1.5f, 1.9f, 2.3f, 2.6f, 2.9f }) { Chore(baiting, at - t); t = at; Seen(Eyes); Near(GameObject.Find("Hook in hand").transform.position, null, 18); }
        Sheet("bait");
        // And as it then hangs on the float's rig.
        Chore(baiting, 0.5f); angler.enabled = true; Call(angler, "Stow", true); Set(angler, "over", 1e9f); Step(1.5f); Seen(); Near(angler.Sim.HookPosition, null, 5); Near(angler.Sim.HookPosition, new Vector3(0.25f, 0, 0), 24);
        Sheet("bait-rig");
    });

    /// A 1280x720 screen, pixel for pixel: the plain view, then the head bent over the work.
    static void Screen() => Run(() =>
    {
        var (was, small) = (rt, (Wide, High, Columns));
        (Wide, High, Columns) = (1280, 720, 2);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Away();
        var baiting = player.GetComponent<Baiting>();
        baiting.Begin(Food.Worm);
        Chore(baiting, 1.5f); Seen(Settings.Now.fieldOfView); Seen(Eyes);
        Chore(baiting, 3);
        var tying = player.GetComponent<Tying>();
        tying.Begin();
        Chore(tying, 2); Seen(Settings.Now.fieldOfView); Seen(Eyes);
        Call(tying, "End", false);
        Sheet("screen");
        (rt, (Wide, High, Columns)) = (was, small);
    });

    /// The other baits, on their way over the point, let go, and on the rig; and the small and the large fly half done and finished.
    static void Others() => Run(() =>
    {
        Away();
        var baiting = player.GetComponent<Baiting>();
        foreach (var food in new[] { Food.Caddis, Food.Hopper, Food.Scrap })
        {
            baiting.Begin(food);
            float t = 0;
            foreach (float at in new[] { 1.1f, 1.6f, 2.2f, 2.6f }) { Chore(baiting, at - t); t = at; Near(GameObject.Find("Hook in hand").transform.position, null, 14); }
            Chore(baiting, 1);
        }
        Sheet("other-baits");
        var tying = player.GetComponent<Tying>();
        foreach (int size in new[] { 0, 2 })
        {
            tying.Begin();
            Set(tying, "choice", size);
            float t = 0;
            foreach (float at in new[] { 0.7f, 1.5f, 2, 2.9f }) { Chore(tying, at - t); t = at; Near(GameObject.Find("Fly in the vice").transform.position, null, 14); }
            Call(tying, "End", false);
        }
        Sheet("other-flies");
    });

    static void Tie() => Run(() =>
    {
        Away();
        var tying = player.GetComponent<Tying>();
        tying.Begin();
        float t = 0;
        foreach (float at in new[] { 0.4f, 0.8f, 1.1f, 1.25f, 1.45f, 1.65f, 1.85f, 2.05f, 2.25f, 2.6f, 3 }) { Chore(tying, at - t); t = at; Seen(Eyes); Near(GameObject.Find("Fly in the vice").transform.position, null, 18); }
        Sheet("tie");
    });

    /// Another rod, another lure, the lead for the float, another fly.
    static void Change() => Run(() =>
    {
        void Watch(string name, params float[] at) { float t = 0; foreach (float a in at) { Step(a - t); t = a; Seen(); } Sheet(name); }
        angler.Change(Tackle.Lure);
        Watch("rod", 0.15f, 0.3f, 0.45f, 0.6f, 0.8f, 0.95f, 1.1f, 1.4f);
        angler.Tie(true);
        Watch("lure", 0.15f, 0.3f, 0.45f, 0.6f, 0.8f, 0.95f, 1.1f, 1.4f);
        Take(Tackle.Fly);
        Step(1.5f);
        Set(angler, "fitting", 0.55f); angler.Tie(2);
        Watch("fly-box", 0.1f, 0.2f, 0.3f, 0.45f, 0.55f, 0.7f, 0.9f, 1.2f);
        angler.TakeUp(Tackle.Float, true);
        Step(1.5f);
        Set(angler, "<Ledger>k__BackingField", true); Set(angler, "fitting", 0.55f); Call(angler, "NewRig");
        Watch("lead", 0.1f, 0.2f, 0.3f, 0.45f, 0.55f, 0.7f, 0.9f, 1.2f);
    });

    /// As if it had just been drawn to the feet.
    static void Land(string kind, float kg)
    {
        Call(angler, "NewRig");
        var who = Species.Of(kind);
        Set(angler, "kind", kind);
        Set(angler, "kg", kg);
        Of<Fish>(angler, "fish").gameObject.SetActive(false);
        Set(angler, "fish", Of<Fish[]>(angler, "shoal")[Array.IndexOf(Species.Models, who.model)]);
        Set(angler, "over", 1e9f); Set(angler, "letting", -1f); // still kneeling over the last one, the new fish was never weighed (Show returns before it)
        Angler.Catches.Add(new Catch { kind = kind, kg = kg, released = who.spared });
        Set(angler.Sim, "mass", kg); Set(angler.Sim, "strength", 10 * kg);
        Set(angler.Sim, "fish", Of<object>(angler.Sim, "hook")); // it hangs there, or the line would break
        typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Landed);
        Set(angler, "air", 0f); // the Landed event does this in play
        Call(angler, "Brought");
    }

    static void Landing(string kind, float kg)
    {
        string size = kind == Species.Eel ? "eel-" : kg < Angler.Heavy ? "small-" : "big-";
        Land(kind, kg);
        float t = 0;
        foreach (float at in new[] { 0.3f, 0.6f, 0.8f, 1, 1.3f, 2.2f }) { Step(at - t); t = at; Seen(); Near(angler.Mouth); }
        Sheet(size + "landed");
        angler.Reel = true; Step(Dt); angler.Reel = false;
        t = 0;
        foreach (float at in new[] { 0.3f, 0.7f, 1, 1.3f, 1.5f, 1.65f, 1.8f, 1.95f, 2.1f, 2.4f, 3, 4.2f, 5.2f, 6.2f, 7.2f, 8.2f }) { Step(at - t); t = at; Seen(); if (at is > 1.6f and < 6) Near(angler.Cradle, null, 26); }
        Sheet(size + "letting-go");
        Step(6);
        Land(kind, kg);
        Step(3);
        Seen(); angler.Hold = true; Step(Dt); angler.Hold = false;
        for (int i = 0; i < 11; i++) { Step(0.1f); Seen(); }
        Sheet(size + "kept");
    }

    /// Fish of all sizes as they lie in the hands: from the eye, the belly and the tail close, and the belly from the other side.
    static void Catch() => Run(() =>
    {
        foreach (var (kind, kg) in new[] { ("피라미", 0.03f), ("붕어", 0.3f), ("붕어", 0.7f), ("무지개송어", 0.7f), ("잉어", 2.8f) })
        {
            Land(kind, kg); Step(3.5f);
            Seen(); Near(angler.Cradle, null, 24); Near(angler.InArms ? angler.Stem.position : angler.Mouth, null, 24); Near(angler.Cradle, new Vector3(-0.1f, 0.1f, 0.42f), 32);
        }
        Sheet("catch");
    });

    /// One moment each, the eye turned to the hands: held, the hook drawn, upright in the water, the hand opening, gone, on its way into the bag.
    static void Scenes() => Run(() =>
    {
        Columns = 7;
        foreach (var (kind, kg) in new[] { ("피라미", 0.03f), ("붕어", 0.3f), ("무지개송어", 0.8f), ("잉어", 2.8f) })
        {
            Land(kind, kg); Step(3);
            Near(angler.Cradle, null, 34);
            angler.Reel = true; Step(Dt); angler.Reel = false;
            Step(1.55f); Near(angler.Mouth, null, 34); Step(0.25f); Near(angler.Mouth, null, 34);
            Step(1.35f); Near(angler.Cradle, null, 34);
            float free = (float)typeof(Angler).GetProperty("Swims", Own).GetValue(angler);
            Step(free + 0.15f - 3.15f); Near(angler.Cradle, null, 34);
            Step(0.5f); Near(angler.Cradle, null, 34);
            Step(9);
            Land(kind, kg); Step(3); angler.Hold = true; Step(Dt); angler.Hold = false; Step(0.3f); Near(angler.Cradle, null, 34);
            Step(4);
        }
        Sheet("scenes");
        Columns = 4;
    });

    static (Boat, Rower) AtTheOars()
    {
        var boat = Object.FindAnyObjectByType<Boat>();
        Call(boat, "Awake");
        boat.Lay(new Pose(new Vector3(800, 0, 40), Quaternion.Euler(0, -90, 0)));
        typeof(Rower).GetProperty("Under", Own).SetValue(null, boat);
        var rower = player.AddComponent<Rower>();
        rower.boat = boat;
        rower.Begin(camper);
        Set(rower, "act", Enum.Parse(typeof(Rower).GetNestedType("Act", Own), "Row"));
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        Set(rower, "yawWas", boat.Sim.Yaw);
        boat.Stowed = 0;
        return (boat, rower);
    }

    static void Pull(Boat boat, Rower rower, float seconds, float down)
    {
        for (float s = 0; s < seconds; s += Dt) { boat.Sim.Row(1, 1); boat.Tick(Dt); cam.transform.localRotation = Quaternion.Euler(down, 0, 0); Call(rower, "Sit", Dt); Chore(rower, Dt); }
    }

    /// Two strokes, a picture every 0.12 s, then both hands close by.
    static void Oars() => Run(() =>
    {
        (Wide, High, Columns) = (800, 450, 5);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Away();
        var (boat, rower) = AtTheOars();
        Pull(boat, rower, 1.5f, 14);
        for (int i = 0; i < 25; i++) { Pull(boat, rower, 0.12f, 14); Seen(65); if (i % 8 == 7) { Near(Wrist(0), null, 26); Near(Wrist(1), null, 26); } }
        Sheet("oars");
        (Wide, High, Columns) = (800, 600, 4);
        typeof(Rower).GetProperty("Under", Own).SetValue(null, null);
    });

    /// The other close work, one or two moments each: lure, worm, fly, oars, a pinch of bait thrown in, the stick over the fire, the hatchet.
    static void Chores()
    {
        Run(() =>
        {
            Take(Tackle.Lure); Step(1.5f);
            angler.Tie(true); Step(0.45f); Near(Wrist(0), null, 34); Step(0.35f); Near(Wrist(0), null, 34);
            Step(2); Away();
            var baiting = player.GetComponent<Baiting>();
            baiting.Begin(Food.Worm);
            Chore(baiting, 1.1f); Near(GameObject.Find("Hook in hand").transform.position, null, 26); Chore(baiting, 0.8f); Near(GameObject.Find("Hook in hand").transform.position, null, 26);
            Chore(baiting, 3);
            var tying = player.GetComponent<Tying>();
            tying.Begin();
            foreach (float wait in new[] { 1.25f, 1 }) { Chore(tying, wait); Near(GameObject.Find("Fly in the vice").transform.position, null, 26); }
            Call(tying, "End", false);
            var (boat, rower) = AtTheOars();
            foreach (float wait in new[] { 1.5f, 0.6f })
            {
                Pull(boat, rower, wait, 24);
                Seen(); Near(Wrist(0), null, 26); Near(Wrist(1), null, 26);
            }
            typeof(Rower).GetProperty("Under", Own).SetValue(null, null);
        });
        CampLifeCheck.Open();
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); // the other went with its scene
        (cam, player) = (Camera.main, GameObject.Find("Player"));
        (hands, camper) = (player.GetComponent<Hands>(), player.GetComponent<Camper>());
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Berries, Food.Garlic, Food.Berries }) pouch.Put(f);
        CampLifeCheck.Look(cam.transform.position + new Vector3(1, -0.45f, 1));
        CampLifeCheck.Play(0.2f); CampLifeCheck.Play(1.4f, tab: true); Seen();
        foreach (var (name, to) in new (string, object)[] { ("tossed", Food.Worm), ("tossTo", cam.transform.position + cam.transform.forward * 5), ("tossFrom", cam.transform.position), ("pinchFrom", cam.transform.TransformPoint(0, -0.2f, 0.4f)), ("tossing", 0f) }) Set(pouch, name, to);
        CampLifeCheck.Play(0.28f); Near(Wrist(1), null, 34);
        CampLifeCheck.Play(1); CampLifeCheck.Play(0.8f, tab: true);
        camper.GiveFish(0.6f);
        CampLifeCheck.Burn();
        CampLifeCheck.Stand(CampLifeCheck.Hearth + new Vector3(-0.9f, 0, -0.9f), CampLifeCheck.Hearth + Vector3.up * 0.2f);
        CampLifeCheck.Play(0.2f); CampLifeCheck.Play(1.2f, use: true); CampLifeCheck.Look(CampLifeCheck.Hearth + Vector3.up * 0.55f); CampLifeCheck.Play(3, hold: true);
        Near(Wrist(1), null, 26);
        CampLifeCheck.Open();
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        (cam, player) = (Camera.main, GameObject.Find("Player"));
        hands = player.GetComponent<Hands>();
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        CampLifeCheck.Stand(top + new Vector3(-0.85f, 0, -0.5f), top);
        CampLifeCheck.Play(0.1f); CampLifeCheck.Play(0.8f, use: true); CampLifeCheck.Look(top + Vector3.up * 0.34f); CampLifeCheck.Play(0.8f);
        Near(Wrist(1), null, 34);
        Sheet("chores");
    }

    static void Small() => Run(() => Landing("무지개송어", 0.7f));
    static void Eel() => Run(() => Landing(Species.Eel, 0.6f));
    static void Big() => Run(() => Landing("잉어", 2.8f));

    /// The ledger rod laid on its rest and taken up again.
    static void Lay() => Run(() =>
    {
        Set(angler, "<Ledger>k__BackingField", true);
        Call(angler, "NewRig");
        angler.Sim.Cast(new Vector3(-9, 7, 0));
        foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
        Step(4);
        cam.transform.localRotation = Quaternion.Euler(28, 0, 0);
        Step(0.5f);
        Seen(); Call(angler, "Lay");
        foreach (float wait in new[] { 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.15f, 0.6f }) { Step(wait); Seen(); }
        Set(angler, "laid", false);
        foreach (float wait in new[] { 0.05f, 0.05f, 0.05f, 0.4f }) { Step(wait); Seen(); }
        Sheet("lay");
    });
}
