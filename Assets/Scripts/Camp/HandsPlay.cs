using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// Stages `fish-hands-bank`, `-boat`, `-dusk`, `-net`, `-rock` and `-brook` of `-campcheck`: a tired fish brought in on the line, into the hands,
/// kept or let go, in sheets of 8 frames of the player's own screen (exposure and mirrored water as they are in play). Tools/check_species.sh hands-bank ...
/// WRONG when a hand is off the fish or the net's pole that it holds, when the drawn hoop is not where the fish is caught, when a kept fish or the rod is left without a hand, or when the fish jumps.
public static partial class CampLifePlay
{
    /// At the deepest pool of the brook, the feet at the water's edge on one bank (1 or -1), and the way to the water; `seen`: the ground one sees.
    public static (Vector3 at, Vector3 ahead) BrookBank(int bank, System.Func<Vector3, float> seen)
    {
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed > 0.3f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var side = new Vector3(-pool.along.y, 0, pool.along.x) * bank;
        var at = new Vector3(pool.at.x, 0, pool.at.y);
        for (int k = 0; k < 60 && seen(at) < pool.level + 0.03f; k++) at += side * 0.1f;
        at.y = seen(at);
        return (at, -side);
    }

    /// The nearest level top of a rock, wide enough for the feet, 0.4 to 0.75 m over the lake with open water before it, and the way to that water.
    /// Every rock is felt all over: rays sent out from `near` met or missed these small tops by where one happened to stand.
    public static (Vector3 at, Vector3 ahead)? NetRock(Vector3 near)
    {
        static bool Top(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, 4, p.z), Vector3.down, out hit, 12, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<Boat>() && hit.collider is not CharacterController;
        var rocks = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Select(c => c.bounds)
            .Where(b => b.max.y > 0.4f && b.min.y < 0.75f && Mathf.Max(b.size.x, b.size.z) < 15 && (b.center - near).magnitude < 300).OrderBy(b => (b.center - near).sqrMagnitude);
        foreach (var b in rocks)
            for (float x = b.min.x; x < b.max.x; x += 0.2f)
                for (float z = b.min.z; z < b.max.z; z += 0.2f)
                {
                    var p = new Vector3(x, 0, z);
                    if (!Top(p, out var top) || top.point.y is < 0.4f or > 0.75f || top.normal.y < 0.9f) continue;
                    if (!new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }.All(s => Top(p + s * 0.2f, out var by) && Mathf.Abs(by.point.y - top.point.y) < 0.12f)) continue;
                    for (int w = 0; w < 24; w++)
                    {
                        var way = Quaternion.Euler(0, w * 15, 0) * Vector3.forward;
                        if (new[] { 1.1f, 1.4f, 1.7f, 3 }.All(f => Top(p + Quaternion.Euler(0, -9, 0) * way * f, out var bed) && bed.point.y < -0.4f)) return (top.point, way);
                    }
                }
        return null;
    }

    /// How far a step in one frame is from going on as before, as a part of what a hand or a swinging line can do in it: over 1 is a jump.
    /// Not the step itself: a fish swung in from four metres goes 10 m/s, and smoothly.
    public static float Jump(Vector3 step, Vector3 speed, float dt) => (step - speed * dt).magnitude / (0.05f + 60 * dt * dt);

    partial class Runner
    {
        const float Off = 0.04f; // m between fingers and body

        enum Grasp { None, Hands, Water, Kept }
        Grasp how;
        float held, onPole, worstLeft, worstRight, worstKept, worstRod, worstPole, worstHoop, jump, landedFor, burnt;
        int watched, judged, netted;
        Vector3 mouthWas, speed;
        string jumped = "";
        bool follows, changed;
        Transform[][] fingers;

        /// How far the nearest finger bone of a hand (0 left, 1 right) is from the line `from` to `to`.
        float Finger(int hand, Vector3 from, Vector3 to) => fingers[hand].Min(b =>
        {
            var way = to - from;
            return Vector3.Distance(b.position, from + way * Mathf.Clamp01(Vector3.Dot(b.position - from, way) / way.sqrMagnitude));
        });

        /// Once a frame when everything has moved, as it is about to be drawn.
        void Watch(ScriptableRenderContext _, System.Collections.Generic.List<Camera> __)
        {
            var angler = On<Angler>();
            if (watched == Time.frameCount || Time.deltaTime <= 0 || angler.Sim == null) return;
            watched = Time.frameCount;
            changed |= angler.Changed;
            bool landed = angler.Sim.Fish == FishState.Landed;
            onPole = angler.OnNet && !landed ? onPole + Time.deltaTime : 0;
            if (onPole > 0.8f && angler.Sim.Net is { } hoop) // fetched and in the water
            {
                worstPole = Mathf.Max(worstPole, Vector3.Distance(fingers[0].First(t => t.name == "middle_1").position, angler.NetHold.position));
                worstHoop = Mathf.Max(worstHoop, Vector3.Distance(Of<Transform>(angler, "net").position, hoop));
                netted++;
            }
            if (!landed && !angler.Kneeling && !angler.Keeping) { (how, follows) = (Grasp.None, false); return; }

            var body = angler.Caught;
            float dt = Mathf.Min(Time.deltaTime, 0.1f); // the game's own longest step
            var step = body.position - mouthWas;
            landedFor = follows ? landedFor + dt : 0;
            if (follows) // in the first step from rest: there the net threw the fish 17 cm aside
            {
                float beyond = Jump(step, speed, dt);
                if (beyond > jump)
                {
                    var seen = Camera.main.WorldToViewportPoint(body.position);
                    (jump, jumped) = (beyond, $"the snout, {landedFor:0.00} s after landing, {(angler.Keeping ? "being kept" : angler.Kneeling ? "being let go" : angler.OnNet ? "in the net" : $"on the way to the hands, lifted {angler.Lifted:0.00}")}, {step.magnitude * 100:0.0} cm in {dt * 1000:0} ms after {speed.magnitude * dt * 100:0.0}, {(seen.z > 0 && seen.x is > 0 and < 1 && seen.y is > 0 and < 1 ? "on" : "off")} the picture");
                }
            }
            (speed, mouthWas, follows) = (follows ? step / dt : Vector3.zero, body.position, true);

            var now = angler.Keeping ? Grasp.Kept
                : angler.Kneeling ? angler.Drawing >= 1 && angler.Unhooking <= 0 && angler.Opened <= 0 ? Grasp.Water : Grasp.None
                : angler.Lifted >= 1 ? Grasp.Hands : Grasp.None;
            held = now == how ? held + Time.deltaTime : 0;
            how = now;
            if (how == Grasp.None) return;
            var fish = body.GetComponent<Fish>();
            var tail = body.position - body.forward * fish.Length;
            float left = Finger(0, body.position, tail) - angler.BellySize.x, right = Finger(1, body.position, tail) - angler.TailSize.x;
            var rod = angler.Rod;
            float onRod = Finger(1, rod.position - rod.forward * 0.3f, rod.position + rod.forward * 0.6f);
            if (how == Grasp.Kept)
            {
                worstKept = Mathf.Max(worstKept, left);
                if (held > 0.4f) worstRod = Mathf.Max(worstRod, onRod);
                judged++;
            }
            else if (held > 0.6f) // the hands have had time to cross over
            {
                worstLeft = Mathf.Max(worstLeft, left);
                if (angler.InArms) worstRight = Mathf.Max(worstRight, right); else worstRod = Mathf.Max(worstRod, onRod);
                judged++;
            }
        }

        void Judge(string what)
        {
            Expect(judged > 0, $"{what}: {judged} frames with the fish held");
            Expect(worstLeft < Off && worstRight < Off, $"{what}: hands on the fish, at worst left {worstLeft * 100:0.0}, right {worstRight * 100:0.0} cm off");
            Expect(worstKept < Off, $"{what}: the left hand on the kept fish, at worst {worstKept * 100:0.0} cm off");
            Expect(worstRod < Off + 0.02f, $"{what}: the right hand on the rod, at worst {worstRod * 100:0.0} cm from its middle");
            Expect(jump < 1, $"{what}: no jump, {jump:0.00} of what is allowed at worst: {jumped}");
            if (netted > 0) Expect(worstPole < 0.07f && worstHoop < 0.03f, $"{what}: {netted} frames with the net, the hand at worst {worstPole * 100:0.0} cm from the middle of the pole (4 is a grip), the hoop {worstHoop * 100:0.0} cm from where it catches");
            (worstLeft, worstRight, worstKept, worstRod, worstPole, worstHoop, jump, jumped, judged, netted) = (0, 0, 0, 0, 0, 0, 0, "", 0, 0);
        }

        /// 8 frames of the screen itself, `gap` seconds apart: Sheet's own render would start exposure and mirrored water afresh.
        IEnumerator Strip(string name, float gap)
        {
            int w = Screen.width, h = Screen.height;
            burnt = 0;
            var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
            for (int k = 0; k < 8; k++)
            {
                yield return Wait(gap);
                yield return new WaitForEndOfFrame();
                sheet.ReadPixels(new Rect(0, 0, w, h), w * (k % 4), h * (1 - k / 4), false);
                burnt = Mathf.Max(burnt, sheet.GetPixels(w * (k % 4), h * (1 - k / 4), w, h).Count(c => c.r > 0.88f && c.g > 0.88f && c.b > 0.88f) / (float)(w * h));
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".jpg"), sheet.EncodeToJPG(88));
            Destroy(sheet);
        }

        static void Give(object on, string field, object to) => on.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(on, to);
        static object Call(object on, string what, params object[] with) => on.GetType().GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, with);

        void WatchHands()
        {
            var angler = On<Angler>();
            angler.bot = true;
            fingers = Of<Arm[]>(On<Hands>(), "arms").Select(a => a.GetComponentsInChildren<Transform>().Where(t => t.name.Contains("_")).ToArray()).ToArray();
            RenderPipelineManager.beginContextRendering += Watch;
        }

        /// A tired fish on the hook `far` metres out, wound in until it is landed; `net`: over the sunk net.
        IEnumerator Bring(string kind, float kg, bool net = false, float far = 4)
        {
            var angler = On<Angler>();
            angler.Hold = angler.Reel = false;
            Call(angler, "NewRig");
            yield return Wait(0.5f);
            Call(angler, "Be", Species.Of(kind), kg);
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Give(angler, yes, true);
            var at = player.transform.position + player.transform.forward * far;
            at.y = Of<float>(angler, "waterAt") - 0.25f;
            bool on = angler.Sim.Hook(at, kg, 10 + 8 * kg, Species.Of(kind).nature);
            var tired = typeof(FishingSim).GetProperty("Stamina");
            if (net)
            {
                for (float t = 0; t < 1; t += Time.deltaTime) { tired.SetValue(angler.Sim, 0.2f); yield return null; } // spent before the net is sunk, it would come out at the tip
                yield return Press(Key.F);
                Expect(Of<bool>(angler, "netDown"), "the net goes down");
            }
            float begun = Time.time;
            while (angler.Sim.Fish == FishState.Hooked && Time.time - begun < 30)
            {
                tired.SetValue(angler.Sim, 0.05f);
                angler.Reel = angler.Sim.Tension < 7;
                yield return null;
            }
            angler.Reel = false;
            Expect(on && angler.Sim.Fish == FishState.Landed && (!net || Of<bool>(angler, "netted")), $"{kind} {kg} kg {(net ? "in the net" : "landed")} after {Time.time - begun:0.0} s: {angler.Sim.Fish}");
        }

        /// Kept, and the button pressed again as soon as the game takes it: the cast has to go out.
        IEnumerator KeepAndCast()
        {
            var angler = On<Angler>();
            foreach (bool press in new[] { true, false }) { angler.Hold = press; yield return null; yield return null; }
            angler.Hold = true; yield return Wait(0.6f); angler.Hold = false;
        }

        IEnumerator LetIn(string name, float gap)
        {
            var angler = On<Angler>();
            angler.Reel = true; yield return null; yield return null; angler.Reel = false;
            Expect(angler.Kneeling, $"{name}: kneels to let it go");
            yield return Strip(name, gap);
            for (float t = 0; angler.Kneeling && t < 15; t += Time.deltaTime) yield return null;
        }

        /// In the water before the camp, where `reached` is true, looking out over the lake.
        IEnumerator Wade(System.Func<bool> reached)
        {
            while (On<Walker>().HandsFull) yield return null;
            var stand = player.transform.position;
            while (Ground(stand) > -0.1f) stand.x -= 0.2f;
            for (int i = 0; i < 12; i++, stand.x -= 0.2f)
            {
                yield return Go(stand, stand + new Vector3(-10, 0, 0));
                Turn(-90, 20);
                yield return null; yield return null;
                if (reached()) break;
            }
            Expect(reached(), $"a place to stand at {player.transform.position}, the ground {Ground(player.transform.position):0.00}");
        }

        /// Go puts the feet on the terrain; a rock's top and a brook's stones are over it.
        IEnumerator StandOn(Vector3 at, Vector3 ahead)
        {
            while (On<Walker>().HandsFull) yield return null;
            On<Walker>().enabled = On<CharacterController>().enabled = false;
            player.transform.position = at + Vector3.up * 0.05f;
            yield return Wait(0.1f);
            On<Walker>().enabled = On<CharacterController>().enabled = true;
            yield return Wait(0.5f);
            Turn(Quaternion.LookRotation(ahead).eulerAngles.y, 20);
            yield return Wait(0.3f);
            float slid = Vector3.Distance(player.transform.position, at);
            Expect(slid < 0.3f, $"stands at {at}, {slid:0.00} m from it");
        }

        IEnumerator HandsRock()
        {
            FindAnyObjectByType<Day>().Show(33.5);
            yield return Wait(1);
            var found = NetRock(player.transform.position);
            Expect(found != null, $"a rock over deep water from {player.transform.position}: {found}, {FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Length} mesh colliders");
            if (found is not var (at, ahead)) yield break;
            yield return StandOn(at, ahead);
            WatchHands();
            var angler = On<Angler>();
            yield return Wait(0.5f);
            Expect(Call(angler, "NetHoop") != null && angler.NetBend > 0.15f, $"the net reaches the water, bending down {angler.NetBend:0.00} m");
            yield return Bring("무지개송어", 1.5f, true);
            yield return Strip("rock-net", 0.2f);
            yield return Wait(1.5f);
            Judge("trout from the rock");
        }

        IEnumerator HandsBrook()
        {
            FindAnyObjectByType<Day>().Show(33.5);
            WatchHands();
            int turned = 0;
            foreach (int bank in new[] { 1, -1 })
            {
                var (at, ahead) = BrookBank(bank, On<Angler>().SeenBed);
                yield return StandOn(at, ahead);
                yield return Bring("산천어", 0.8f, false, 2);
                yield return Wait(2);
                string name = "brook-" + (bank > 0 ? "a" : "b");
                yield return LetIn(name, 0.7f);
                Judge(name);
                if (changed) turned++;
                changed = false;
            }
            Expect(turned == 1, $"the hands change jobs on one bank of two, where upstream is to the right: on {turned}");
        }

        IEnumerator HandsBank()
        {
            FindAnyObjectByType<Day>().Show(33.5);
            yield return Wade(() => Ground(player.transform.position + Vector3.left * 1.3f) < -0.25f);
            WatchHands();
            var angler = On<Angler>();

            yield return Bring("무지개송어", 0.8f);
            yield return Strip("bank-trout-landed", 0.2f);
            yield return Wait(1.5f);
            StartCoroutine(KeepAndCast());
            yield return Strip("bank-trout-kept-and-cast", 0.1f);
            yield return Wait(1);
            Expect(angler.Sim.LineLength > 2, $"cast at once after keeping, {angler.Sim.LineLength:0.0} m of line out");
            Judge("trout on the bank");

            foreach (var (kind, kg, gap) in new[] { ("피라미", 0.06f, 0.8f), ("잉어", 3, 1.1f) })
            {
                string name = "bank-" + Species.Of(kind).model;
                yield return Bring(kind, kg);
                yield return Strip(name + "-landed", kg > 1.5f ? 0.3f : 0.2f);
                yield return Wait(1);
                yield return LetIn(name + "-let-go", gap);
                Judge(kind + " on the bank");
            }
        }

        IEnumerator HandsBoat(string when, double clock)
        {
            FindAnyObjectByType<Day>().Show(clock);
            while (On<Walker>().HandsFull) yield return null;
            var boat = FindAnyObjectByType<Boat>();
            boat.Crewed = true;
            boat.Lay(new Pose(new(800, 0, 40), Quaternion.Euler(0, -90, 0)));
            yield return Wait(8); // the eye needs this long after a jump of the hour
            Turn(-40, 20);
            yield return Wait(0.5f);
            WatchHands();
            yield return Bring("무지개송어", 0.8f);
            yield return Strip($"boat-{when}-held", 0.3f);
            yield return LetIn($"boat-{when}-over-the-rail", 0.4f);
            Expect(burnt < 0.0015f, $"hands and sleeves keep their colour over the dark water, at worst {burnt * 100:0.00} % of the picture burnt white"); // 0.55 when the eye opened up for the water
            Judge("trout in the boat, " + when);
        }

        IEnumerator HandsNet()
        {
            FindAnyObjectByType<Day>().Show(33.5);
            yield return Wade(() => Call(On<Angler>(), "NetHoop") != null);
            WatchHands();
            foreach (float kg in new[] { 1.2f, 2.4f })
            {
                yield return Bring("무지개송어", kg, true);
                yield return Strip($"net-{kg:0.0}", kg < 1.5f ? 0.15f : 0.25f);
                yield return Wait(1.5f);
                StartCoroutine(KeepAndCast());
                yield return Wait(2.5f);
                Judge($"trout of {kg} kg from the net");
            }
        }
    }
}
