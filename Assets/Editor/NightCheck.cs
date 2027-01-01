using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// Dusk and night as the player sees them, 2560 x 1440 at the game's lens, without play mode, in Logs/night/<NN>. The scene is not saved.
/// Tools/unity.sh NightCheck.Dusk "NIGHT SEEN": from the shore, the camp, the way to the brook and the boat. Late and Cloud (21:30), Moon and Dark (24:00), Dawn (04:30).
/// NightCheck.Lamp: with the lantern at the feet, in the hand and in the boat, then the float and the bell rod's tip 15 m off, on the darkest clear night.
public static class NightCheck
{
    const BindingFlags Own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Dt = 1 / 60f;
    const int Wide = 2560, High = 1440;
    static Camera cam;
    static GameObject player;
    static Terrain ground;
    static Angler angler;
    static Hands hands;
    static Lantern lantern;
    static Boat boat;
    static Camper camper;
    static Shallows shallows;
    static string folder, moment;
    static Vector3 home, shore;

    public static void Dusk() => Hour("1930", 19.5f, m => m is > 0.4f and < 0.75f);
    public static void Late() => Hour("2130", 21.5f, m => m is > 0.4f and < 0.75f);
    public static void Moon() => Hour("2400-moon", 24, m => m is > 0.45f and < 0.8f);
    public static void Dark() => Hour("2400-dark", 24, m => m < 0.05f);
    public static void Cloud() => Hour("2130-cloud", 21.5f, _ => true, true);
    public static void Full() => Hour("2400-full", 24, m => m > 0.93f);
    public static void Dawn() => Hour("0430", 28.5f, m => m is > 0.4f and < 0.75f);

    /// One place at noon, dusk, clear and overcast night.
    public static void Water()
    {
        Open("water-1230", 12.5f, _ => true);
        AtShore(); Cast(15);
        Call(angler, "NewRig");
        for (int i = 0; i < 60; i++) { angler.Tick(Dt); hands.Draw(Dt); }
        Shot("shore");
        var day = Object.FindAnyObjectByType<Day>();
        foreach (var (name, hour, cloud) in new[] { ("water-1924", 19.4f, false), ("water-2230", 22.5f, false), ("water-2230-dark", 22.5f, false), ("water-2130-cloud", 21.5f, true) })
        {
            At(day, name, hour, m => name.EndsWith("dark") ? m < 0.05f : cloud || m is > 0.4f and < 0.75f, cloud);
            if (name.EndsWith("dark")) { player.transform.rotation = Quaternion.Euler(0, -115, 0); cam.transform.localRotation = Quaternion.Euler(24, 0, 0); Shot("moon"); AtShore(); }
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// The float 15 m out at 21:00 by the moon and under closed cloud, and at 03:00 when the moon has set.
    public static void Float()
    {
        Open("float-2100", 21, m => m is > 0.4f and < 0.75f);
        AtShore(); Cast(15); Shot("shore");
        var day = Object.FindAnyObjectByType<Day>();
        At(day, "float-2100-cloud", 21, _ => true, true);
        At(day, "float-0300", 27, _ => true, false);
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// The tackle some 12 m out at 21:00 and 01:00 under a full moon and a new one, looked at towards the moon as far as the shore lets one.
    public static void FullFloat() => ByMoon(Tackle.Float);
    public static void FullLure() => ByMoon(Tackle.Lure);
    public static void FullFly() => ByMoon(Tackle.Fly);
    /// Two flies as they lie on the lake, at noon and at ten at night under half a moon. Tools/unity.sh NightCheck.OnWater1 (2: moth and caddis, 3: midge and mayfly)
    public static void OnWater1() => OnWater(new(0.35f, 1), new(Hatches.Larva, 1));
    public static void OnWater2() => OnWater(new(Hatches.Moth, 1.3f), new(Hatches.Caddis, 1));
    public static void OnWater3() => OnWater(new(0, 0.7f), new(1, 1.3f));
    static void OnWater(params Dressing[] flies)
    {
        Open($"water-{flies[0].shade}", 22, m => m is > 0.4f and < 0.75f, fires: false);
        var line = (FlyLine)typeof(Angler).GetField("cast", Own).GetValue(angler);
        void Wait(float seconds) { for (float t = 0; t < seconds; t += Dt) { angler.Tick(Dt); hands.Draw(Dt); } }
        foreach (int hour in new[] { 12, 22 })
            foreach (var fly in flies)
            {
                moment = $"water-{fly.shade}-{hour}";
                double clock = When(hour, m => hour == 12 || m is > 0.4f and < 0.75f, false);
                Save.Clock = () => clock;
                Object.FindAnyObjectByType<Day>().Show(clock);
                angler.TakeUp(Tackle.Fly, true);
                angler.Keep(fly);
                Wait(2.5f);
                Call(angler, "NewRig");
                var p = shore; p.y = Ground(p);
                Stand(p, -90, 10);
                for (int go = 0; go < 4 && (go == 0 || Vector3.Distance(line.Fly, cam.transform.position) < 10); go++) Cast(line, Wait); // a first cast often falls at one's feet
                var at = cam.WorldToViewportPoint(line.Fly);
                Debug.Log($"NIGHT {moment}: {Vector3.Distance(line.Fly, cam.transform.position):0.0} m off at {at.x * Wide:0} {(1 - at.y) * High:0}");
                HandsCheck.Settle(cam, player);
                Shot("shore");
            }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }
    /// Four strokes of the fly rod, and the line laid down.
    static void Cast(FlyLine line, System.Action<float> wait)
    {
        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += Dt) wait(Dt / 2); }
        angler.Hold = false; wait(3);
    }

    static void ByMoon(Tackle way)
    {
        Open($"full-{way}", 21, m => m > 0.93f, fires: false);
        var day = Object.FindAnyObjectByType<Day>();
        angler.TakeUp(way, true);
        var line = (FlyLine)typeof(Angler).GetField("cast", Own).GetValue(angler);
        void Wait(float seconds) { for (float t = 0; t < seconds; t += Dt) { angler.Tick(Dt); hands.Draw(Dt); } }
        Wait(2.5f); // the rod taken up, or the first fly falls at one's feet
        foreach (bool full in new[] { true, false })
            foreach (int hour in new[] { 21, 25 })
            {
                double clock = When(hour, m => full ? m > 0.93f : m < 0.05f, false);
                moment = $"full-{way}-{hour % 24:00}00-{(full ? "full" : "new")}";
                Save.Clock = () => clock;
                day.Show(clock);
                var moon = -day.moon.transform.forward;
                float yaw = -90 + (full ? Mathf.Clamp(Mathf.DeltaAngle(-90, Mathf.Atan2(moon.x, moon.z) * Mathf.Rad2Deg), -55, 40) : 0);
                Call(angler, "NewRig");
                var p = shore; p.y = Ground(p);
                Stand(p, yaw, 10);
                if (way == Tackle.Fly) Cast(line, Wait);
                else Cast(12, yaw);
                if (way == Tackle.Lure) { angler.Reel = true; Wait(1.5f); angler.Reel = false; }
                var bait = way == Tackle.Fly ? line.Fly : angler.Sim.FloatPosition;
                Debug.Log($"NIGHT {moment}: moon {Mathf.Asin(moon.y) * Mathf.Rad2Deg:0} degrees up at {Mathf.Atan2(moon.x, moon.z) * Mathf.Rad2Deg:0}, seen towards {yaw:0}, {way} {Vector3.Distance(bait, cam.transform.position):0.0} m off at {cam.WorldToViewportPoint(bait)}");
                day.Show(clock);
                HandsCheck.Settle(cam, player);
                Shot("shore");
            }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// Float and line before a bed of reeds, the float 13 and 19 m off.
    public static void Reeds()
    {
        Open("reeds-2100", 21, m => m is > 0.4f and < 0.75f);
        foreach (var (name, hour) in new[] { ("reeds-2100", 21), ("reeds-1200", 12) })
        {
            moment = name;
            double clock = When(hour, m => hour < 20 || m is > 0.4f and < 0.75f, false);
            Save.Clock = () => clock;
            Object.FindAnyObjectByType<Day>().Show(clock);
            foreach (var (place, far) in new[] { ("13m", 9f), ("19m", 17f) })
            {
                Call(angler, "NewRig");
                var p = new Vector3(1040, 0, 14);
                p.y = Ground(p);
                Stand(p, 235, 8); Cast(far, 235); HandsCheck.Settle(cam, player); Shot(place);
            }
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// The shore as one mostly finds it, the float 15 m out: under a dry closed sky at 10:00, and in rain at 15:00. A run each: rain stays in the pictures after it.
    public static void Grey() => Common("grey-cloud", 10, s => s.Cloud > 0.7f && s.Wet <= 0 && s.Rain <= 0);
    public static void Wet() => Common("grey-rain", 15, s => s.Rain > 0.6f);

    static void Common(string name, float hour, System.Func<Weather.Sky, bool> sky)
    {
        Open(name, hour, _ => true, true, false);
        AtShore(); Cast(15);
        double clock = Enumerable.Range(2, 400).Select(d => d * 24 + (double)hour).First(c => sky(Weather.At(c, Rain.Late(cam.transform.position)))); // rain comes to the lake earlier or later than to the camp
        moment = name;
        Save.Clock = () => clock;
        Object.FindAnyObjectByType<Day>().Show(clock);
        for (int i = 0; i < 60; i++) { angler.Tick(Dt); hands.Draw(Dt); }
        TreeCheck.TellRain(cam);
        Shot("shore");
        Debug.Log($"NIGHT {name}: day {clock / 24:0.0}, rain {Weather.Now.Rain:0.00}, cloud {Weather.Now.Cloud:0.00}");
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// Steady rain towards evening from the boat over the lake and from the shore, then a clear 17:00; 1920 x 1080, by the eye's own exposure. More than some twelve pictures of rain a run fill the memory.
    public static void Storm() => Storm(false);
    /// `HeldByNight`: hand, sleeve, cork and fish against boat and shore on open water, in rain and by the moon; then the share of the sky's light they get at other hours and by fire and lantern.
    public static void HeldByNight() => Storm(true);
    /// A trout in both hands on the shore at ten by the moon, there with the lantern on the ground, the rod in the boat and on the seat by its lantern (there without a moon too), and what a lantern lights in the camp. Tools/unity.sh NightCheck.FishByMoon "NIGHT SEEN"
    public static void FishByMoon()
    {
        Open("moonfish", 22, m => m is > 0.45f and < 0.8f, fires: false);
        var day = Object.FindAnyObjectByType<Day>();
        var bounce = player.GetComponent<Bounce>();
        void At(float hour) { double clock = When(hour, m => m is > 0.45f and < 0.8f, false); Save.Clock = () => clock; day.Show(clock); }
        void Take(string name) { typeof(Bounce).GetField("fresh", Own).SetValue(null, true); bounce.Refresh(); HandsCheck.Settle(cam, player); bounce.Refresh(); moment = "moonfish"; Shot(name); Debug.Log($"HELD {name}: " + string.Join(", ", new[] { "shared", "burnt", "mooned", "opened", "heat" }.Select(f => $"{f} {typeof(Bounce).GetField(f, Own).GetValue(bounce):0.000}")) + $", raise {Day.Raise:0.0}, moon {day.moon.intensity * day.moon.GetComponent<HDAdditionalLightData>().lightDimmer:0.00} lux {-day.moon.transform.forward}"); }
        AtShore();
        foreach (var f in new[] { "player", "ground", "cam", "angler", "hands", "camper" }) typeof(HandsCheck).GetField(f, Own).SetValue(null, typeof(NightCheck).GetField(f, Own).GetValue(null));
        typeof(HandsCheck).GetMethod("Land", Own).Invoke(null, new object[] { "무지개송어", 0.6f });
        for (int i = 0; i < 240; i++) { angler.Tick(Dt); hands.Draw(Dt); }
        At(22);
        void Told() { foreach (var r in (System.Collections.Generic.List<Renderer>)typeof(Bounce).GetField("held", Own).GetValue(bounce)) if (r && r.enabled && r.gameObject.activeInHierarchy && r.name is "skin" or "sleeve" or "jacket") Debug.Log($"HELD   {r.name} {lantern.Lux(r.bounds.center):0.00} lux, {(r.bounds.center - lantern.beam.transform.position).ToString("0.00")} from the beam, layers {r.renderingLayerMask}"); }
        Take("moon");
        Put(On(player.transform.position + new Vector3(-0.6f, 0, -0.9f)), 0); Take("lantern"); Told();
        Call(angler, "NewRig"); InBoat(); cam.transform.localRotation = Quaternion.Euler(14, 0, 0); Call(lantern, "Board", boat); Take("boat"); Told();
        Call(lantern, "Drop", new Pose(shore, Quaternion.identity));
        AtSeat(); Hang(); Take("seat"); Told();
        double dark = When(22, m => m < 0.05f, false); Save.Clock = () => dark; day.Show(dark); Take("seat-moonless");
        cam.transform.localPosition = Vector3.up * Camper.Standing;
        var hearth = Object.FindAnyObjectByType<Campfire>().transform.position; var way = Vector3.ProjectOnPlane(home - hearth, Vector3.up).normalized;
        Stand(On(hearth + way * 6), Quaternion.LookRotation(-way).eulerAngles.y, 0); Put(On(hearth + way * 2.5f), 0); Take("camp");
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// Sitting on one's own seat at the water, the lantern on its stick (Stool.Set, reckoned here: Open takes the stool away).
    static void AtSeat() { AtShore(); cam.transform.localPosition = Vector3.up * 1.115f; Stand(player.transform.position, -90, 14); }
    static void Hang()
    {
        var top = (float)typeof(Lantern).GetField("top", Own).GetValue(lantern);
        Put(player.transform.TransformPoint(-0.79f, 1.03f - top, 0.53f), 0);
        lantern.beam.cookie = (Texture)typeof(Lantern).GetField("roofed", Own).GetValue(lantern);
    }

    static void Storm(bool held)
    {
        EditorUtility.UnloadUnusedAssetsImmediate();
        Open("storm", 12, _ => true, true, held);
        var day = Object.FindAnyObjectByType<Day>();
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure);
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.HideAndDontSave };
        var picture = new Texture2D(1920, 1080, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
        double Find(float hour, bool rain) => Enumerable.Range(2, 400).Select(d => d * 24 + (double)hour).FirstOrDefault(c => Weather.At(c, Rain.Late(cam.transform.position)) is var s && (rain ? s.Rain > 0.6f && s.Puddles > 0.6f : s.Cloud <= 0 && s.High <= 0 && s.Wet <= 0));
        void Sky(float hour, bool rain = true)
        {
            double clock = Find(hour, rain);
            Save.Clock = () => clock;
            day.Show(clock);
            TreeCheck.TellRain(cam);
        }
        void Peek(string name)
        {
            (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (rt, Settings.Now.fieldOfView, 0.05f);
            MirrorBuilder.Take(cam);
            MirrorBuilder.Fresh();
            HandsCheck.Settle(cam, player);
            RenderTexture.active = rt;
            picture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{folder}/storm-{name}.png", picture.EncodeToPNG());
            Debug.Log($"STORM {name}: {Day.Clock:0.0}, rain {Weather.Now.Rain:0.00} cloud {Weather.Now.Cloud:0.00} wet {Weather.Now.Wet:0.00}, eye {Seen():0.00} EV of at most {exposure.limitMax.value:0.000}, {exposure.compensation.value:0.000}, raise {Day.Raise:0.000}");
            cam.targetTexture = null;
        }
        if (held)
        {
            var bounce = player.GetComponent<Bounce>();
            object Its(string f) => typeof(Bounce).GetField(f, Own).GetValue(bounce);
            void Told(string what) { bounce.Refresh(); Debug.Log($"HELD {what}: share {Its("shared"):0.000}, keeps {Its("burnt"):0.000}, moon {Its("mooned"):0.000}, moonlight {day.moon.intensity * day.moon.GetComponent<HDAdditionalLightData>().lightDimmer:0.00} lux, eye {Its("opened"):0.00}, fire {typeof(Bounce).GetField("heat", Own).GetValue(bounce):0.00} lux, raise {Day.Raise:0.0}, twilight {Day.Twilight:0.00}"); }
            void Both(string name) { Peek(name); Told(name); }
            InBoat(); Cast(10, -50); cam.transform.localRotation = Quaternion.Euler(14, 0, 0);
            Sky(20); Both("20-rain-boat");
            Sky(21, false); Both("21-clear-boat");
            double dark = When(21, m => m < 0.05f, false); Save.Clock = () => dark; day.Show(dark); TreeCheck.TellRain(cam); Both("21-moonless-boat");
            Call(angler, "NewRig"); AtShore(); Cast(15);
            Sky(23, false); Both("23-clear-shore");
            foreach (var f in new[] { "player", "ground", "cam", "angler", "hands", "camper" }) typeof(HandsCheck).GetField(f, Own).SetValue(null, typeof(NightCheck).GetField(f, Own).GetValue(null));
            typeof(HandsCheck).GetMethod("Land", Own).Invoke(null, new object[] { "무지개송어", 0.6f });
            for (int i = 0; i < 240; i++) { angler.Tick(Dt); hands.Draw(Dt); }
            Sky(21, false); Both("21-clear-fish");
            Call(angler, "NewRig");
            AtShore(); foreach (float hour in new[] { 12, 18.5f, 19.5f, 19.8f, 20, 4 }) { Sky(hour, false); Told($"shore {hour}"); }
            Sky(21, false);
            Put(On(player.transform.position + new Vector3(0.35f, 0, -0.75f)), 0); Told("lantern beside"); Peek("lantern-beside"); Call(lantern, "Light", false);
            var hearth = Object.FindAnyObjectByType<Campfire>().transform.position; var way = Vector3.ProjectOnPlane(home - hearth, Vector3.up).normalized;
            foreach (float far in new[] { 1.5f, 4, 8, 16 }) { Stand(On(hearth + way * far), Quaternion.LookRotation(-way).eulerAngles.y, 6); Told($"fire {far} m"); }
            Stand(On(new Vector3(1110, 0, 130)), 45, 4); Told("wood");
            InBoat(); cam.transform.localRotation = Quaternion.Euler(14, 0, 0); Call(lantern, "Board", boat); Call(lantern, "Light", true); Peek("lantern-boat"); Told("lantern in the boat");
            typeof(HandsCheck).GetField("folder", Own).SetValue(null, folder);
            typeof(HandsCheck).GetMethod("Stoop", Own).Invoke(null, new object[] { new[] { "carp" } });
            Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
            return;
        }
        foreach (var (hour, rain) in new[] { (17f, true), (18.5f, true), (17, false) }) if (Find(hour, rain) == 0) throw new System.Exception($"no {(rain ? "rain" : "clear sky")} at {hour}");
        InBoat(); Cast(10, -50);
        cam.transform.localRotation = Quaternion.Euler(14, 0, 0);
        foreach (float hour in new[] { 17, 18.5f }) { Sky(hour); Peek($"{hour}-boat"); }
        Call(angler, "NewRig"); AtShore(); Cast(15);
        foreach (float hour in new[] { 17, 18.5f }) { Sky(hour); Peek($"{hour}-shore"); }
        Sky(17, false); Peek("17-clear");
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    static void At(Day day, string name, float hour, System.Func<float, bool> moon, bool cloud)
    {
        moment = name;
        double clock = When(hour, moon, cloud);
        Save.Clock = () => clock;
        day.Show(clock);
        Shot("shore");
    }

    /// As the player does it: at the lantern, then 13 m off.
    static void LeaveLow()
    {
        Call(lantern, "Light", false);
        player.transform.position = lantern.lantern.position + Vector3.left * 2; lantern.Tick(Dt, default);
        player.transform.position = lantern.lantern.position + Vector3.left * 13; lantern.Tick(Dt, default);
        if (!lantern.Low || Lamplight.At != null) throw new System.Exception("the lantern was not left low, or gathers fish");
    }

    /// From the fire into the dark at new moon, 2.5 m a second for 8 s, the eye opening at the game's own pace: no time passes here, so its way is reckoned as HDRP does it and the exposure set to it.
    public static void Away()
    {
        Open("away", 24, m => m < 0.05f);
        LeaveLow();
        var hearth = Object.FindAnyObjectByType<Campfire>().transform.position;
        var out_ = Vector3.ProjectOnPlane(home - hearth, Vector3.up).normalized;
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure);
        float own = exposure.compensation.value, eye = 0, before = 0, at = 0;
        foreach (float t in new[] { 0f, 1, 2, 4, 8 })
        {
            // At 0 s one still looks into the fire, then turns and goes.
            var from = On(hearth + out_ * (2 + 2.5f * t));
            Stand(from, Quaternion.LookRotation(t == 0 ? -out_ : out_).eulerAngles.y, 6);
            exposure.compensation.value = own;
            Shot("target");
            float goal = Seen();
            if (t == 0) eye = goal;
            else for (float s = at; s < t; s += 0.02f) { float want = Mathf.Lerp(at == 0 ? goal : before, goal, (s - at) / (t - at)); eye += (want - eye) * (1 - Mathf.Pow(2, -0.02f * (want < eye ? exposure.adaptationSpeedLightToDark.value : exposure.adaptationSpeedDarkToLight.value))); }
            (before, at) = (goal, t);
            exposure.compensation.value = own + goal - eye;
            Shot($"{t:0}s");
            Debug.Log($"NIGHT away {t:0} s, {2 + 2.5f * t:0} m: the eye at {eye:0.0} EV on its way to {goal:0.0}, drawn at {Seen():0.0}");
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// The fire from where one sits (1.6 m off, eye at 1 m) and stands (2 m): high flames, a pot hung over them, coals; new moon, the first again under a full one.
    public static void Hearth()
    {
        Open("hearth", 24, m => m < 0.05f);
        LeaveLow();
        angler.enabled = false;
        Call(angler, "Stow", false);
        var fire = Object.FindAnyObjectByType<Campfire>();
        var pot = Object.FindAnyObjectByType<Pot>();
        var hearth = fire.transform.position;
        var way = Vector3.ProjectOnPlane(home - hearth, Vector3.up).normalized;
        pot.Begin();
        void Burn(float seconds)
        {
            for (float t = 0; t < seconds; t += 0.1f) { fire.Tick(0.1f); pot.Tick(0.1f); }
            foreach (var smoke in new[] { fire.smoke, fire.sparks }) smoke.Simulate(6, true, true);
        }
        void From(bool sitting, string name)
        {
            float far = sitting ? 1.6f : 2;
            var feet = On(hearth + way * far);
            float eye = sitting ? 1 : 1.62f;
            player.transform.SetPositionAndRotation(feet + Vector3.up * (eye - cam.transform.localPosition.y), Quaternion.LookRotation(-way));
            cam.transform.localRotation = Quaternion.Euler(Mathf.Atan2(eye - 0.3f, far) * Mathf.Rad2Deg - 8, 0, 0);
            Physics.SyncTransforms();
            for (int i = 0; i < 30; i++) hands.Draw(Dt);
            Shot(name);
            Debug.Log($"NIGHT fire {name}: flames {fire.Sim.Flame:0.00}, coals {fire.Sim.Coals:0.00}, {fire.Lit:0} cd at {fire.LightHeight:0.00} m, wood up to {fire.Top:0.00} m");
        }
        From(true, "1-sit-flames");
        From(false, "2-stand-flames");
        double clock = Save.Clock();
        double full = When(24, m => m > 0.93f, false);
        Save.Clock = () => full;
        Object.FindAnyObjectByType<Day>().Show(full);
        From(true, "3-sit-flames-fullmoon");
        Save.Clock = () => clock;
        Object.FindAnyObjectByType<Day>().Show(clock);
        pot.Sim.Fill();
        pot.Hang();
        Burn(3);
        From(false, "4-stand-pot");
        pot.Stand(new Pose(On(hearth - way * 1.2f), Quaternion.identity));
        for (int i = 0; i < 400 && fire.Sim.Flame > 0.05f; i++) Burn(5);
        From(true, "5-sit-coals");
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// How the flame moves, from where one sits: twenty pictures 0.05 s apart, three frames each as in play, ten at full burn and ten when only coals are left; then the same fire still at noon.
    public static void Flame()
    {
        Open("flame", 24, m => m < 0.05f);
        angler.enabled = false;
        Call(angler, "Stow", false);
        var fire = Object.FindAnyObjectByType<Campfire>();
        var hearth = fire.transform.position;
        var from = On(hearth + Vector3.ProjectOnPlane(home - hearth, Vector3.up).normalized * 1.6f) + Vector3.up;
        foreach (var part in player.GetComponentsInChildren<Renderer>()) part.enabled = false;
        // The middle of the player's own picture, point for point.
        const int wide = 480, high = 640;
        var rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (rt, Settings.Now.fieldOfView, 0.05f);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(hearth + Vector3.up * 0.42f - from));
        void Strip(string name)
        {
            BodyCheck.Render(cam, 10);
            var strip = new Texture2D(wide * 5, high * 2, TextureFormat.RGB24, false);
            for (int k = 0; k < 10; k++)
            {
                for (int i = 0; i < 3; i++) { fire.Tick(1 / 60f); MirrorBuilder.Fresh(); cam.Render(); }
                RenderTexture.active = rt;
                strip.ReadPixels(new Rect((Wide - wide) / 2, (High - high) / 2, wide, high), k % 5 * wide, k < 5 ? high : 0);
                RenderTexture.active = null;
            }
            File.WriteAllBytes($"{folder}/flame-{name}.png", strip.EncodeToPNG());
            Debug.Log($"NIGHT flame {name}: drawn {HDCamera.GetOrCreate(cam).actualWidth} points wide for {Wide}, exposure {Seen():0.0} EV");
            Object.DestroyImmediate(strip);
        }
        Strip("1-burning");
        double clock = When(12, _ => true, false);
        Save.Clock = () => clock;
        Object.FindAnyObjectByType<Day>().Show(clock);
        Strip("2-noon");
        clock = When(19, _ => true, false);
        Object.FindAnyObjectByType<Day>().Show(clock);
        Strip("4-dusk");
        clock = When(24, m => m < 0.05f, false);
        Object.FindAnyObjectByType<Day>().Show(clock);
        for (int i = 0; i < 20000 && fire.Sim.Flame > 0.15f; i++) fire.Tick(0.1f);
        Strip("3-coals");
        Debug.Log($"NIGHT flame at the end {fire.Sim.Flame:0.00}, coals {fire.Sim.Coals:0.00}");
        cam.targetTexture = null;
        rt.Release();
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    static float Seen()
    {
        float ev = float.NaN;
        var eye = typeof(HDCamera).GetProperty("currentExposureTextures", Own)?.GetValue(HDCamera.GetOrCreate(cam)) is { } both ? both.GetType().GetField("current", Own).GetValue(both) as RTHandle : null;
        if (eye != null) AsyncGPUReadback.Request(eye.rt, 0, TextureFormat.RGFloat, r => { if (!r.hasError) ev = r.GetData<Vector2>()[0].y; }).WaitForCompletion();
        return ev;
    }

    /// Without fire, the lantern left low: the water's edge from 10 m up the beach and the camp from the shore, at new moon and under closed cloud; the edge under a full moon.
    public static void Edge()
    {
        Open("edge", 24, m => m < 0.05f);
        Object.FindAnyObjectByType<Campfire>().gameObject.SetActive(false);
        LeaveLow();
        var day = Object.FindAnyObjectByType<Day>();
        foreach (var (name, hour, least, most, cloud) in new[] { ("edge-new", 24f, 0f, 0.05f, false), ("edge-cloud", 21.5f, 0f, 1f, true), ("edge-full", 24f, 0.93f, 1f, false) })
        {
            moment = name;
            double clock = When(hour, m => m >= least && m <= most, cloud);
            Save.Clock = () => clock;
            day.Show(clock);
            Stand(On(shore + Vector3.right * 9), -50, 8); Shot("water");
            if (name == "edge-full") continue;
            var at = On(shore + Vector3.right); var to = home - at;
            Stand(at, Quaternion.LookRotation(new Vector3(to.x, 0, to.z)).eulerAngles.y, 0); Shot("camp");
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// One rod in the hands at noon, overcast, dusk and by the fire, as the player sees it, and its handle and reel from the left at noon: five pictures a run.
    /// InHand makes the prefabs anew, so it goes first. Logs/night/NN/rods-*.
    public static void InHand() => InHand(Tackle.Float);
    public static void InHandLure() => InHand(Tackle.Lure);
    public static void InHandFly() => InHand(Tackle.Fly);

    static void InHand(Tackle way)
    {
        if (way == Tackle.Float) RodBuilder.Make();
        Open("rods", 12.5f, _ => true, false);
        AtShore();
        var day = Object.FindAnyObjectByType<Day>();
        foreach (var (light, hour, cloud) in new[] { ("1noon", 12.5f, false), ("2cloud", 13.5f, true), ("3dusk", 19.4f, false), ("4fire", 23f, false) })
        {
            double clock = When(hour, m => hour < 20 || m is > 0.3f and < 0.6f, cloud);
            Save.Clock = () => clock;
            day.Show(clock);
            Object.FindAnyObjectByType<Campfire>().Tick(0.1f); // its smoke takes the light of this hour
            if (hour > 20)
            {
                var hearth = Object.FindAnyObjectByType<Campfire>().transform.position;
                var from = On(hearth + (home - hearth).normalized * 1.9f);
                Stand(from, Quaternion.LookRotation(new Vector3(hearth.x - from.x, 0, hearth.z - from.z)).eulerAngles.y + 25, 12);
            }
            angler.TakeUp(way, true);
            for (int i = 0; i < 120; i++) { angler.Tick(Dt); hands.Draw(Dt); }
            string name = $"rods-{way}-{light}";
            Look(null, default, Settings.Now.fieldOfView, 2560, 1440, 12, name + "-eye");
            if (light != "1noon") continue;
            var held = player.GetComponentsInChildren<RodModel>().First(r => r.gameObject.activeInHierarchy).transform;
            var at = player.GetComponentsInChildren<RodModel>().First(r => r.gameObject.activeInHierarchy).foot.position + held.TransformVector(new Vector3(0, -0.03f, 0.06f));
            Look(at + held.TransformVector(new Vector3(-0.42f, 0.08f, -0.1f)), at, 36, 2560, 1440, 8, name + "-close");
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    static void Look(Vector3? from, Vector3 to, float lens, int wide, int high, int frames, string name)
    {
        var rt = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (rt, lens, 0.03f);
        var t = cam.transform;
        var (p, r) = (t.position, t.rotation);
        if (from == null) { angler.Tick(Dt); hands.Draw(Dt); } // the blank is drawn no thinner than this picture's points
        var own = t.Cast<Transform>().ToArray();
        foreach (var child in own) child.SetParent(null, true);
        if (from != null) t.SetPositionAndRotation(from.Value, Quaternion.LookRotation(to - from.Value));
        // Without play no frame ends, so what was moved before the picture counts as moving in every one, and the upscaler dots its edges.
        foreach (var part in own.SelectMany(o => o.GetComponentsInChildren<Renderer>())) part.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        if (from == null)
        {
            MirrorBuilder.Take(cam);
            for (int i = 0; i < 2; i++) { MirrorBuilder.Fresh(); cam.Render(); }
        }
        for (int i = 0; i < frames; i += 2) { BodyCheck.Render(cam, 2); player.GetComponent<Bounce>().Refresh(); }
        RenderTexture.active = rt;
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{name}.png", picture.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(picture);
        rt.Release();
        t.SetPositionAndRotation(p, r);
        foreach (var child in own) child.SetParent(t, true);
    }

    /// What water close by mirrors: the beached boat from 3.7 m and the nearest drowned twigs from 4 m, at noon and in the evening.
    public static void Hull()
    {
        Open("hull", 12, _ => true);
        Call(boat, "Awake");
        var day = Object.FindAnyObjectByType<Day>();
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var hull = boat.transform.position;
        var side = hull - Vector3.ProjectOnPlane(boat.transform.right, Vector3.up).normalized * 3.7f;
        var twigs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterial && r.sharedMaterial.name.Contains("wood") && r.bounds.min.y < -0.05f && r.bounds.max.y > 0.4f).OrderBy(r => (r.bounds.center - hull).sqrMagnitude).First().bounds.center;
        var near = twigs + Vector3.ProjectOnPlane(home - twigs, Vector3.up).normalized * 4;
        foreach (var (name, hour) in new[] { ("noon", 12f), ("dusk", 17.7f) })
        {
            double clock = When(hour, _ => true, false);
            Save.Clock = () => clock;
            day.Show(clock);
            foreach (var (what, from, to) in new[] { ("boat", side, hull), ("twigs", near, twigs) })
            {
                player.transform.position = On(from);
                Look(new Vector3(from.x, Mathf.Max(0, Ground(from)) + 1.6f, from.z), new Vector3(to.x, 0.1f, to.z), 50, 2560, 1440, 16, $"hull-{name}-{what}");
            }
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    internal static double When(float hour, System.Func<float, bool> moon, bool cloud) => Enumerable.Range(2, 400).Select(d => d * 24 + (double)hour).First(c => moon(global::Moon.Lit(c)) && Weather.At(c) is var w && (cloud ? w.Cloud > 0.7f : w.Cloud + w.High + w.Wet == 0 && Tomorrow.Mist(c) < 0.01f));

    /// In the wood with the rod in the hands: closed cloud, new moon, dusk.
    public static void Wood()
    {
        Open("wood", 21.5f, _ => true, true);
        var day = Object.FindAnyObjectByType<Day>();
        foreach (var (name, hour, cloud) in new[] { ("cloud", 21.5f, true), ("new", 24f, false), ("dusk", 19.5f, false) })
        {
            moment = "wood-" + name;
            double clock = When(hour, m => cloud || m < 0.05f, cloud);
            Save.Clock = () => clock;
            day.Show(clock);
            Stand(On(new Vector3(1110, 0, 130)), 45, 14);
            HandsCheck.Settle(cam, player); // or the eye is still adapted to the picture before, and the hand comes out black
            Shot("hands");
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    static void Hour(string name, float hour, System.Func<float, bool> moon, bool cloud = false)
    {
        Open(name, hour, moon, cloud);
        AtShore(); Cast(15); Shot("shore");
        AtCamp(); Shot("camp");
        OnTheWay(); Shot("way");
        InBoat(); Shot("boat");
        Stand(On(new Vector3(1110, 0, 130)), 45, 4); Shot("wood");
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// The float on the sun's road over the water in the evening, 10 and 16 m out, and beside the road.
    public static void Road()
    {
        Open("road", 17.7f, _ => true);
        var way = -Object.FindAnyObjectByType<Day>().sun.transform.forward;
        float sun = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        foreach (var (name, far, aside) in new[] { ("near", 10f, 0f), ("far", 16f, 0f), ("beside", 10f, -28f) })
        {
            var p = shore; p.y = Ground(p);
            Stand(p, sun + aside, 9);
            Cast(far, sun + aside);
            Shot(name);
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    public static void Lamp()
    {
        Open("lamp", 24, m => m < 0.05f);
        AtShore();
        Put(On(player.transform.position + new Vector3(0.35f, 0, -0.75f)), 0);
        cam.transform.localRotation = Quaternion.Euler(16, 0, 0);
        Call(player.GetComponent<LampOnWater>(), "Update");
        Shot("lamp-feet");
        player.GetComponent<LampOnWater>().glow.enabled = false;
        OnTheWay();
        angler.enabled = false;
        Call(angler, "Stow", false);
        lantern.lantern.position = cam.transform.TransformPoint(0, -1, 0.6f);
        lantern.Use(lantern.lantern.GetComponent<CampSpot>());
        for (int i = 0; i < 90; i++) { lantern.Tick(Dt, default); hands.Draw(Dt); }
        Shot("lamp-hand");
        angler.enabled = true;
        Call(angler, "Stow", true);
        camper.Held[0] = null;
        InBoat();
        Call(lantern, "Board", boat);
        Shot("lamp-boat");
        Call(lantern, "Light", false);
        // The ledger rod laid on its rest, from 12 m up the bank: only its tip tells of a bite.
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig");
        AtShore(); Cast(15); Call(angler, "Lay");
        for (int i = 0; i < 120; i++) { angler.Tick(Dt); hands.Draw(Dt); }
        Stand(On(shore + Vector3.right * 12), -90, 4);
        Debug.Log($"NIGHT bell rod laid {angler.Laid}, its bead {(typeof(Angler).GetField("bead", Own).GetValue(angler) as Transform)?.position} from the eye at {cam.transform.position}");
        Shot("bell");
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// The lantern beside the feet at the water's edge, at 21:00 and 03:00 under the moon: what both leave on the ripples, seen at rest and with the eye turned down.
    public static void Glints()
    {
        Open("glints-2100", 21, m => m > 0.4f, fires: false);
        var day = Object.FindAnyObjectByType<Day>();
        player.GetComponent<LampOnWater>().glow.GetComponent<HDAdditionalLightData>().affectsVolumetric = false; // as TackleBuilder has it, the saved scene may be older
        foreach (int hour in new[] { 21, 27 })
        {
            double clock = When(hour, m => m > 0.4f, false);
            moment = $"glints-{hour % 24:00}00";
            Save.Clock = () => clock;
            var p = shore; p.y = Ground(p);
            // At 21:00 the moon stands 40 degrees over the south, at 03:00 it goes down in the west. `side`: the lantern some way off along the shore, by the water.
            var along = p + Vector3.back * 5;
            while (Ground(along) > 0.02f) along.x -= 0.05f;
            while (Ground(along) < 0.02f) along.x += 0.05f;
            var off = along - p;
            foreach (var (name, yaw, pitch) in new[] { ("feet", hour == 21 ? -145f : -90f, 36f), ("side", Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg, 16f) })
            {
                Stand(p, yaw, pitch);
                Put(On(name == "side" ? along : p + Quaternion.Euler(0, yaw, 0) * new Vector3(0.7f, 0, 0.5f)), 0);
                Call(player.GetComponent<LampOnWater>(), "Update");
                day.Show(clock); // last, for the eye beside a lantern keeps its colours
                Shot(name);
            }
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    /// No moon and no fire: the lantern in the hand is all there is, at the water and on the path.
    public static void LampAlone()
    {
        Open("alone-2200", 22, m => m < 0.05f, fires: false);
        lantern.lantern.position = cam.transform.TransformPoint(0, -1, 0.6f);
        lantern.Use(lantern.lantern.GetComponent<CampSpot>());
        var day = Object.FindAnyObjectByType<Day>();
        foreach (var hour in new[] { 22, 27 })
        {
            double clock = When(hour, m => m < 0.05f, false);
            moment = $"alone-{hour % 24:00}00";
            Save.Clock = () => clock;
            foreach (bool shoreward in new[] { true, false })
            {
                angler.enabled = true;
                if (shoreward) AtShore(); else Stand(On(new Vector3(919.5f, 0, -167)), 140, 8);
                angler.enabled = false;
                Call(angler, "Stow", false); // by its OnDisable, which is not called here
                Call(lantern, "Light", true);
                for (int i = 0; i < 90; i++) { lantern.Tick(Dt, default); hands.Draw(Dt); }
                day.Show(clock); // last, for the eye beside a lantern keeps its colours
                Shot(shoreward ? "shore" : "way");
            }
        }
        Debug.Log("NIGHT SEEN " + Path.GetFullPath(folder));
    }

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static Vector3 On(Vector3 p) => new(p.x, Mathf.Max(Ground(p), Physics.Raycast(new Vector3(p.x, Ground(p) + 1.2f, p.z), Vector3.down, out var hit, 1.3f) && hit.collider.gameObject != player ? hit.point.y : -99), p.z);
    static void Set(object on, string field, object to) => on.GetType().GetField(field, Own).SetValue(on, to);
    static void Call(object on, string what, params object[] with) => on.GetType().GetMethod(what, Own).Invoke(on, with);

    static void Open(string name, float hour, System.Func<float, bool> moon, bool cloud = false, bool fires = true)
    {
        moment = name;
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        (cam, angler, hands, lantern) = (Camera.main, player.GetComponent<Angler>(), player.GetComponent<Hands>(), player.GetComponent<Lantern>());
        (boat, shallows) = (Object.FindAnyObjectByType<Boat>(), Object.FindAnyObjectByType<Shallows>());
        double clock = When(hour, moon, cloud);
        Save.Clock = () => clock;
        Wildlife.Hour = () => (float)(clock % 24);
        angler.rods = RodBuilder.Ways.Select(w => AssetDatabase.LoadAssetAtPath<RodModel>($"Assets/Art/Rods/rod_{w}.prefab")).ToArray(); // however old the saved scene is
        Object.FindAnyObjectByType<Trees>().Spawn();
        shallows.Sow();
        angler.bot = true;
        Object.FindAnyObjectByType<Wildlife>().Begin();
        Call(angler, "Start");
        hands.Setup();
        camper = player.GetComponent<Camper>();
        foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Forage or Baiting or Tying or Rods or Anchoring or Lantern)) Object.DestroyImmediate(other);
        foreach (var c in player.GetComponents<Chore>()) c.GetType().GetMethod("Awake", Own)?.Invoke(c, null);
        if (lantern.beam.type != LightType.Point) lantern.beam.type = LightType.Point; // the saved scene may be older than CampLifeBuilder
        camper.Begin();
        var fire = Object.FindAnyObjectByType<Campfire>();
        CampBuilder.camp = GameObject.Find("Camp").transform;
        (CampBuilder.land, CampBuilder.hearth) = (ground, CampBuilder.camp.position);
        CampBuilder.Coals(fire); // however old the saved scene is, as CampLook does
        CampBuilder.Soot();
        fire.logShapes = new[] { CampBuilder.Model("split_0"), CampBuilder.Model("split_1"), CampBuilder.Model("split_2") };
        fire.Begin();
        if (fires)
        {
            fire.Light();
            for (float t = 0; t < 60; t += 0.1f) fire.Tick(0.1f);
            foreach (var smoke in new[] { fire.smoke, fire.sparks }) smoke.Simulate(6, true, true);
        }
        Object.FindAnyObjectByType<Day>().Show(clock);
        fire.Tick(0.1f); // the smoke takes the sun's light as it is now
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure);
        exposure.adaptationMode.Override(AdaptationMode.Fixed); // no time passes here in which the eye could open
        if (Object.FindAnyObjectByType<GroundCover>() is { } cover) Call(cover, "Start");
        home = shore = player.transform.position;
        while (Ground(shore) > -0.1f) shore.x -= 0.2f;
        int n = 1;
        string last = Directory.Exists("Logs/night") ? Directory.GetDirectories("Logs/night", "??").OrderBy(f => f).LastOrDefault() : null;
        // Runs of different moments share a folder until one of them comes again.
        if (last != null) { n = int.Parse(Path.GetFileName(last)); if (Directory.GetFiles(last, name + "*").Length > 0) n++; }
        Directory.CreateDirectory(folder = $"Logs/night/{n:00}");
        float lit = global::Moon.Lit(clock);
        Debug.Log($"NIGHT {name}: clock {clock}, moon lit {lit:0.00} up {cam && Object.FindAnyObjectByType<Day>().moon.gameObject.activeInHierarchy}, weather sun {Weather.Now.Sun:0.000}, lens {Settings.Now.fieldOfView}");
    }

    static void Stand(Vector3 feet, float yaw, float pitch)
    {
        player.transform.SetPositionAndRotation(feet, Quaternion.Euler(0, yaw, 0));
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        Physics.SyncTransforms();
        for (int i = 0; i < 90; i++) { angler.Tick(Dt); hands.Draw(Dt); }
    }

    static void AtShore() { var p = shore; p.y = Ground(p); Stand(p, -90, 8); }

    static void AtCamp()
    {
        Call(angler, "NewRig");
        var hearth = Object.FindAnyObjectByType<Campfire>().transform.position;
        Call(lantern, "Light", true);
        var way = home - hearth; way.y = 0;
        var from = On(hearth + way.normalized * 7.5f);
        Stand(from, Quaternion.LookRotation(hearth - from).eulerAngles.y, 6);
    }

    /// Half way between the camp and the brook, towards the brook, without a light.
    static void OnTheWay()
    {
        Call(lantern, "Light", false);
        var flat = new Vector2(home.x, home.z);
        var brook = Brook.Down.OrderBy(k => (k.at - flat).sqrMagnitude).First().at;
        var from = On(new Vector3((flat.x + brook.x) / 2, 0, (flat.y + brook.y) / 2));
        Debug.Log($"NIGHT the brook is {(brook - flat).magnitude:0} m from the camp");
        Stand(from, Quaternion.LookRotation(new Vector3(brook.x - from.x, 0, brook.y - from.z)).eulerAngles.y, 8);
    }

    /// Afloat 25 m out at noon with someone rowing (HandsCheck.Chores): a stroke in five pictures, the eye turned down along the right side, to the oar and what the water mirrors of the hull.
    public static void Row()
    {
        BoatBuilder.Wake(); // as the builder makes it now
        Open("row", 12, _ => true);
        angler.enabled = false;
        Call(angler, "Stow", false);
        Call(boat, "Awake");
        boat.Crewed = true; // or it is held where it lies
        boat.Lay(new Pose(new Vector3(shore.x - 25, 0, shore.z), Quaternion.Euler(0, -50, 0)));
        player.transform.rotation = Quaternion.Euler(0, -50, 0);
        typeof(Rower).GetProperty("Under").SetValue(null, boat);
        var rower = player.AddComponent<Rower>();
        rower.boat = boat;
        rower.Begin(camper);
        Set(rower, "act", System.Enum.Parse(typeof(Rower).GetNestedType("Act", Own), "Row"));
        Set(rower, "yawWas", boat.Sim.Yaw);
        boat.Stowed = 0;
        foreach (var w in Object.FindObjectsByType<WaterSurface>()) w.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
        // Wildlife stands still here, so its rings and drops are moved on by hand.
        var life = Object.FindAnyObjectByType<Wildlife>();
        Set(boat, "life", life); // its Start does this
        var rings = life.Get<Rings>();
        Set(rings, "wait", float.MaxValue); // no rises
        var drops = (ParticleSystem)rings.GetType().GetField("spray", Own).GetValue(rings);
        float dipped = -1, lifted = -1;
        var look = Quaternion.Euler(38, 80, 0); // down along the side
        boat.Dipped += (_, _) => (dipped, lifted) = (0, -1);
        boat.Lifted += (_, _) => lifted = 0;
        void Go()
        {
            boat.Sim.Row(1, 1); boat.Tick(Dt); cam.transform.localRotation = look; Call(rower, "Sit", Dt); rower.Tick(Dt, default); hands.Draw(Dt);
            rings.Tick(Dt); drops.Simulate(Dt, true, false, false);
            if (dipped >= 0) dipped += Dt;
            if (lifted >= 0) lifted += Dt;
        }
        for (float t = 0; t < 6; t += Dt) Go();
        foreach (var (name, when) in new (string, System.Func<bool>)[] { ("0-dip", () => dipped is > 0.05f and < 0.1f), ("2-lift", () => lifted is > 0.08f and < 0.13f), ("3-drip", () => lifted > 0.4f), ("4-back", () => lifted > 0.8f), ("5-wake", () => dipped is > 0.3f and < 0.4f) })
        {
            if (name == "5-wake") look = Quaternion.Euler(16, 30, 0); // a rower faces aft: past the stern, along one arm of the wake
            for (int i = 0; i < 600 && !when(); i++) Go();
            Shot(name);
        }
        typeof(Rower).GetProperty("Under").SetValue(null, null);
        Debug.Log($"NIGHT SEEN {Path.GetFullPath(folder)}, {boat.Sim.Speed:0.0} m/s");
    }

    /// Seated 25 m out, looking along the shore.
    static void InBoat()
    {
        boat.transform.SetPositionAndRotation(new Vector3(shore.x - 25, 0, shore.z), Quaternion.Euler(0, -50, 0));
        var seat = boat.transform.TransformPoint(new Vector3(0, 0.94f, -0.03f)); // Rower.Seat
        Stand(seat - cam.transform.localPosition, -50, 14);
    }

    static void Put(Vector3 at, float yaw) { lantern.lantern.SetPositionAndRotation(at, Quaternion.Euler(0, player.transform.eulerAngles.y + 20, 0)); Call(lantern, "Light", true); }

    static void Cast(float far, float yaw = -90)
    {
        // A throw that comes down about there.
        float v = Mathf.Sqrt(far * 9.81f);
        angler.Sim.Cast(Quaternion.Euler(0, yaw, 0) * new Vector3(0, v * 0.6f, v * 0.72f)); Set(angler, "thrown", true); Set(angler, "splashed", true);
        for (int i = 0; i < 60 * 8; i++) { angler.Tick(Dt); hands.Draw(Dt); }
        Debug.Log($"NIGHT float {Vector3.Distance(angler.Sim.FloatPosition, cam.transform.position):0.0} m off");
    }

    static void Shot(string name)
    {
        var rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (rt, Settings.Now.fieldOfView, 0.05f);
        var feet = player.transform.position;
        Shader.SetGlobalVector("_Walker", new Vector4(feet.x, feet.y, feet.z, 55));
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Fog fog);
        Heights.Sea(fog, cam.transform.position.y);
        MirrorBuilder.Take(cam);
        var plants = ShallowsCheck.Plant(shallows, cam.transform.position);
        for (int i = 0; i < 2; i++) { MirrorBuilder.Fresh(); cam.Render(); }
        player.GetComponent<Bounce>().Refresh(); // the sky's light of this hour is there only after a picture
        BodyCheck.Render(cam, 14);
        RenderTexture.active = rt;
        var picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{moment}-{name}.png", picture.EncodeToPNG());
        // Lower half: how much of it a screen shows as plain black, and its middle grey.
        var low = picture.GetPixels32().Take(Wide * High / 2).Select(c => (c.r * 54 + c.g * 183 + c.b * 19) >> 8).OrderBy(v => v).ToArray();
        Debug.Log($"NIGHT {moment}-{name}: exposure {Seen():0.0} EV, lower half {100f * low.Count(v => v < 8) / low.Length:0} % under 8 of 255, median {low[low.Length / 2]}, brightest tenth from {low[low.Length * 9 / 10]}");
        cam.targetTexture = null;
        Object.DestroyImmediate(plants);
        Object.DestroyImmediate(picture);
        rt.Release();
    }
}
