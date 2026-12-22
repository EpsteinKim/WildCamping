using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// Stages `fish-hands-bank`, `fish-hands-boat`, `fish-hands-dusk` and `fish-hands-net` of `-campcheck`: a tired fish brought in on the line, into the hands,
/// kept or let go, in sheets of 8 frames of the player's own screen (exposure and mirrored water as they are in play). Tools/check_species.sh hands-bank ...
/// WRONG when a hand is off the fish that it holds, when a kept fish or the rod is left without a hand, or when the fish jumps.
public static partial class CampLifePlay
{
    partial class Runner
    {
        const float Off = 0.04f, Quick = 5; // m between fingers and body; m/s, the lift from the net goes at 3.5

        enum Grasp { None, Hands, Water, Kept }
        Grasp how;
        float held, worstLeft, worstRight, worstKept, worstRod, fastest, longest;
        int watched, judged;
        Vector3 mouthWas;
        bool follows;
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
            bool landed = angler.Sim.Fish == FishState.Landed;
            if (!landed && !angler.Kneeling && !angler.Keeping) { (how, follows) = (Grasp.None, false); return; }

            var body = angler.Caught;
            float step = Vector3.Distance(body.position, mouthWas);
            if (follows)
            {
                longest = Mathf.Max(longest, step);
                fastest = Mathf.Max(fastest, step / Mathf.Min(Time.deltaTime, 0.1f)); // the game's own longest step
            }
            (mouthWas, follows) = (body.position, true);

            var now = angler.Keeping ? Grasp.Kept
                : angler.Kneeling ? angler.Drawing >= 1 && angler.Unhooking <= 0 && angler.Opened <= 0 ? Grasp.Water : Grasp.None
                : angler.Lifted >= 1 ? Grasp.Hands : Grasp.None;
            held = now == how ? held + Time.deltaTime : 0;
            how = now;
            if (how == Grasp.None) return;
            var fish = body.GetComponent<Fish>();
            var tail = body.position - body.forward * fish.Length;
            float left = Finger(0, body.position, tail) - angler.Girth, right = Finger(1, body.position, tail) - angler.Girth;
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
            Expect(fastest < Quick, $"{what}: no jump, the longest step in a frame {longest * 100:0.0} cm, at most {fastest:0.0} m/s");
            (worstLeft, worstRight, worstKept, worstRod, fastest, longest, judged) = (0, 0, 0, 0, 0, 0, 0);
        }

        /// 8 frames of the screen itself, `gap` seconds apart: Sheet's own render would start exposure and mirrored water afresh.
        IEnumerator Strip(string name, float gap)
        {
            int w = Screen.width, h = Screen.height;
            var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
            for (int k = 0; k < 8; k++)
            {
                yield return Wait(gap);
                yield return new WaitForEndOfFrame();
                sheet.ReadPixels(new Rect(0, 0, w, h), w * (k % 4), h * (1 - k / 4), false);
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

        /// A tired fish on the hook four metres out, wound in until it is landed; `net`: over the sunk net.
        IEnumerator Bring(string kind, float kg, bool net = false)
        {
            var angler = On<Angler>();
            angler.Hold = angler.Reel = false;
            Call(angler, "NewRig");
            yield return Wait(0.5f);
            Call(angler, "Be", Species.Of(kind), kg);
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Give(angler, yes, true);
            var at = player.transform.position + player.transform.forward * 4;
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
