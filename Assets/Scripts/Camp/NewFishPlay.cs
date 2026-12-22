using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// Stages of `-campcheck` for the newest fish-side things, seen as a player sees them: `fish-eel` (a rainy night on the brook, the ledger),
/// `fish-follow` (a crucian's shoal following the hooked one), `fish-moon` (the moon new, half and full over the lake), `fish-spawn`
/// (the crucians in the reeds the morning after a warm rain) and `fish-clues` (the old masu's lines in the notebook). Tools/check_species.sh.
public static partial class CampLifePlay
{
    partial class Runner
    {
        /// The first night, from day 3 on, when the brook is up after rain.
        static double EelNight() => Enumerable.Range(3, 80).Select(d => d * 24 + 23.0).First(c => Spate.At(c) >= 0.45f && Weather.At(c).Rain < 0.3f);

        /// Past the first sight of the lake, the rod away and staying away: the camp's hands would take it up again.
        IEnumerator Unarmed()
        {
            while (On<Walker>().HandsFull) yield return null;
            On<Camper>().enabled = On<Angler>().enabled = false;
        }

        IEnumerator Moon_()
        {
            yield return Unarmed();
            float light = 0;
            var day = FindAnyObjectByType<Day>();
            var shore = player.transform.position;
            for (int i = 0; i < 40 && Ground(shore) > 0.05f; i++) shore.x -= 0.5f;
            shore.x += 1.5f;
            foreach (float want in new[] { 0f, 0.5f, 1f })
            {
                double clock = Enumerable.Range(2, 60).Select(d => d * 24 + 22.5).Where(c => Weather.At(c).Cloud < 0.2f).OrderBy(c => Mathf.Abs(Moon.Lit(c) - want)).First();
                day.Show(clock);
                var toMoon = -day.moon.transform.forward;
                yield return Go(shore, shore + new Vector3(toMoon.x, 0, toMoon.z).normalized * 30 + Vector3.up * 8);
                yield return Wait(12); // the eye needs this long after the jump from day to night
                yield return Shot($"moon-{Moon.Lit(clock):0.00}-day-{(int)(clock / 24)}");
                Log($"lit {Moon.Lit(clock):0.00} on day {(int)(clock / 24)}, moon {day.moon.intensity:0.000} lux, {Mathf.Asin(toMoon.y) * Mathf.Rad2Deg:0} degrees up, named {Moon.Named(clock) ?? "-"}");
                var seen = Camera.main.WorldToViewportPoint(Eye.position - day.moon.transform.forward * 1000);
                Expect(Mathf.Abs(Moon.Lit(clock) - want) < 0.1f, $"a clear night with {want:0.0} of the moon lit");
                Expect(seen.z > 0 && seen.x is > 0 and < 1 && seen.y is > 0 and < 1, $"the moon in view at {seen}");
                Expect(day.moon.intensity > light + 0.1f, $"more light than under the smaller moon, {light:0.000}");
                light = day.moon.intensity;
            }
            // The evening sign on a new moon's evening.
            double dark = Enumerable.Range(2, 60).Select(d => d * 24 + 20.0).First(c => Moon.Lit(c) < 0.05f);
            day.Show(dark);
            yield return Wait(4);
            yield return Shot("moon-evening-sign");
        }

        IEnumerator Spawn_()
        {
            yield return Unarmed();
            var day = FindAnyObjectByType<Day>();
            int spawnDay = Enumerable.Range(3, 60).First(d => Spawn.Last(d) == d);
            // The evening before: the sign.
            day.Show((spawnDay - 1) * 24 + 19.5);
            var reeds = FindAnyObjectByType<Shallows>().stands.Select(t => t.at).Where(p => Shallows.At(p).weeds > 0.6f && -Ground(p) is > 0.3f and < 1.1f).OrderBy(p => (p - player.transform.position).sqrMagnitude).First();
            Shore(reeds, out var stand, 9, 16);
            yield return Go(stand, new Vector3(reeds.x, 0.6f, reeds.z));
            yield return Wait(4);
            yield return Shot("spawn-0-evening-before");
            Expect(Spawn.Tomorrow(Save.Clock()), "the evening tells of it");
            day.Show(spawnDay * 24 + 6.5);
            Log($"spawn on day {spawnDay}, now {Spawn.Now(Save.Clock())}; reeds at {reeds}, {Shallows.At(reeds).weeds:0.00} thick, {-Ground(reeds):0.0} m deep; stands {stand}");
            Expect(Spawn.Now(Save.Clock()) == Spawn.Phase.Spawning, "they spawn at half past six");
            var signs = FindAnyObjectByType<Wildlife>().Get<Signs>();
            var soon = (List<(float at, Vector3 where, float reach, float force)>)typeof(Signs).GetField("soon", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(signs);
            int shots = 0;
            float begun = Time.time;
            // Splashes come anywhere in the reeds 6 to 28 m before the walker: wait for one near and in view, look at it, and make a sheet of it.
            var near = float.MaxValue;
            while (shots < 1 && Time.time - begun < 90)
            {
                yield return null;
                // Only the crucians strike the water like this (Signs.Spawning); the other signs of the lake go through the same list.
                int hit = soon.FindIndex(s => s.force == 0.8f && s.reach < 1.5f);
                if (hit < 0) continue;
                var at = soon[hit].where;
                float far = Vector3.Distance(Eye.position, at);
                near = Mathf.Min(near, far);
                if (far > 16 && Time.time - begun < 60) continue;
                Look(at);
                Log($"spawn splash {far:0.0} m off");
                yield return Sheet("spawn-splashing", 0.25f);
                shots++;
            }
            Log($"nearest splash {near:0.0} m");
            Expect(near <= 16, "a splash within 16 m to picture");
            Expect(shots > 0, "splashing in the reeds");
            // Late that afternoon, they feed: a worm by the reeds.
            day.Show(spawnDay * 24 + 17);
            Expect(Spawn.Now(Save.Clock()) == Spawn.Phase.Hungry, $"at 17: {Spawn.Now(Save.Clock())}");
            yield return Wait(3);
            yield return Shot("spawn-4-afternoon");
        }

        /// A sheet of 8 frames `gap` seconds apart, 4 across and 2 down, each the screen at half size: movement judged from one picture.
        IEnumerator Sheet(string name, float gap, System.Action<float> each = null)
        {
            int w = Screen.width / 2, h = Screen.height / 2;
            var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
            var half = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = Camera.main;
            for (int k = 0; k < 8; k++)
            {
                for (float t = 0; t < gap; t += Time.deltaTime) { each?.Invoke(Time.deltaTime); yield return null; }
                yield return new WaitForEndOfFrame();
                cam.targetTexture = half; cam.Render(); cam.targetTexture = null; // what the eye sees, without the words on the screen
                var was = RenderTexture.active;
                RenderTexture.active = half;
                sheet.ReadPixels(new Rect(0, 0, w, h), w * (k % 4), h * (1 - k / 4));
                RenderTexture.active = was;
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".jpg"), sheet.EncodeToJPG(88));
            Destroy(sheet); half.Release();
        }

        /// `fish-alive`: each kind swimming its own way, one at a time, across clear water half a metre deep 3.5 m before a player
        /// who stands at the edge and looks down at it, as a sheet of 8 frames 0.15 s apart; then crucians tailing in 22 cm of water from 10 m.
        IEnumerator Alive()
        {
            yield return Unarmed();
            var day = FindAnyObjectByType<Day>();
            day.Show(24 + 11.5f);
            var edge = player.transform.position;
            for (int i = 0; i < 400 && Ground(edge) > 0.02f; i++) edge.x -= 0.1f;
            var spot = edge; for (int i = 0; i < 400 && Ground(spot) > -0.5f; i++) spot.x -= 0.1f;
            var stand = spot + Vector3.right * 3.5f;
            yield return Go(stand, new Vector3(spot.x, -0.4f, spot.z));
            yield return Wait(3);
            var angler = On<Angler>();
            var shoal = Of<Fish[]>(angler, "shoal");
            foreach (var kind in new[] { "trout", "eel", "catfish", "carp", "minnow", "mandarin", "crucian" })
            {
                var f = Instantiate(shoal[System.Array.IndexOf(Species.Models, kind)]);
                f.gameObject.SetActive(true);
                f.Weigh(kind == "minnow" ? 0.15f : 0.8f);
                float along = -1.2f;
                var bed = Ground(spot);
                System.Action<float> swim = dt => { along += dt * 0.5f * f.Length; f.Swim(new Vector3(spot.x, bed * 0.5f, spot.z) + Vector3.forward * along, 0, dt); };
                for (float t = 0; t < 1.5f; t += Time.deltaTime) { swim(Time.deltaTime); yield return null; }
                Look(f.transform.position);
                InView(f.transform.position, 6, $"the swimming {kind}");
                yield return Sheet($"alive-swim-{kind}", 0.15f, swim);
                Destroy(f.gameObject);
            }
            // Crucians tailing in water hardly deeper than they are long.
            var shallow = edge; for (int i = 0; i < 400 && Ground(shallow) > -0.22f; i++) shallow.x -= 0.1f;
            var holding = FindAnyObjectByType<Wildlife>().Get<Holding>();
            var g = holding.Put(Species.Of("붕어"), Waters.Lake, new Vector3(shallow.x, -0.12f, shallow.z), 0, Vector3.forward);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.5f, 5);
            day.Show(24 + 7);
            yield return Go(shallow + Vector3.right * 10, new Vector3(shallow.x, 0, shallow.z));
            yield return Wait(10);
            Look(new Vector3(shallow.x, 0.05f, shallow.z));
            Holding.One up = null;
            for (float t = 0; t < 30 && up == null; t += Time.deltaTime) { yield return null; up = g.fish.Find(f => f.Seen && f.body.Stem.position.y > 0.03f); }
            Expect(up != null, "a crucian's tail stands out of the water" + (up == null ? $"; they are {string.Join(", ", g.fish.Select(f => $"{f.doing} seen {f.Seen} tail at {(f.body ? f.body.Stem.position.y : 0):0.00}"))}" : ""));
            yield return Sheet("alive-tailing", 0.35f);
        }

        /// The water half a metre deep before the camp's shore, and a place on the bank `back` metres from it, the eye on it.
        IEnumerator ShallowBefore(float back, float deep)
        {
            var edge = player.transform.position;
            for (int i = 0; i < 400 && Ground(edge) > 0.02f; i++) edge.x -= 0.1f;
            shallow = edge; for (int i = 0; i < 400 && Ground(shallow) > -deep; i++) shallow.x -= 0.1f;
            yield return Go(shallow + Vector3.right * back, new Vector3(shallow.x, -deep * 0.5f, shallow.z));
        }
        Vector3 shallow;

        /// A picture that has to show something says WRONG when it is not within `far` metres and inside the middle of the view.
        void InView(Vector3 at, float far, string what)
        {
            var v = Camera.main.WorldToViewportPoint(at);
            Expect(v.z > 0 && v.z < far && v.x is > 0.15f and < 0.85f && v.y is > 0.15f and < 0.85f, $"{what} in view, {v.z:0.0} m off, at {v.x:0.00} {v.y:0.00} of the picture");
        }

        Fish Body(string kind, float kg)
        {
            var shoal = Of<Fish[]>(On<Angler>(), "shoal");
            var f = Instantiate(shoal[System.Array.IndexOf(Species.Models, kind)]);
            f.gameObject.SetActive(true);
            f.Weigh(kg);
            return f;
        }

        /// `fish-fights`: each kind on the line just under the surface 4 m off, pulling hard (fight 0.9), as a sheet of 8 frames 0.12 s apart.
        /// Right: the eel spins about itself, the catfish rolls to show its pale belly and back by turns, the carp turns its flank up, the trout stays upright and shakes its head.
        IEnumerator Fights()
        {
            On<Angler>().enabled = false;
            FindAnyObjectByType<Day>().Show(24 + 11.5f);
            yield return ShallowBefore(4, 0.6f);
            yield return Wait(3);
            foreach (var (kind, kg) in new[] { ("eel", 0.8f), ("catfish", 1.5f), ("carp", 1.5f), ("trout", 1) })
            {
                var f = Body(kind, kg);
                float t = 0;
                System.Action<float> pull = dt => { t += dt; f.Swim(new Vector3(shallow.x + Mathf.Sin(t * 0.8f) * 0.4f, -0.15f, shallow.z + Mathf.Cos(t * 0.6f) * 0.5f), 0.9f, dt); };
                for (float s = 0; s < 2; s += Time.deltaTime) { pull(Time.deltaTime); yield return null; }
                Look(f.transform.position);
                InView(f.transform.position, 6, $"the hooked {kind}");
                yield return Sheet($"fight-{kind}", 0.12f, pull);
                Destroy(f.gameObject);
            }
        }

        /// `fish-lean`: a trout circling to its right just under the surface, seen from behind and above, 8 frames 0.15 s apart.
        /// Right: its back tips towards the inside of the circle, the right; never outwards.
        IEnumerator Lean()
        {
            On<Angler>().enabled = false;
            FindAnyObjectByType<Day>().Show(24 + 11.5f);
            yield return ShallowBefore(3, 0.6f);
            yield return Wait(3);
            var f = Body("trout", 1);
            float a = 0;
            // Clockwise seen from above (a right turn), 0.6 m round, a full turn in 2.4 s.
            System.Action<float> circle = dt => { a += dt * 2.6f; f.Swim(new Vector3(shallow.x + Mathf.Sin(a) * 0.6f, -0.2f, shallow.z + Mathf.Cos(a) * 0.6f), 0, dt); };
            for (float s = 0; s < 2; s += Time.deltaTime) { circle(Time.deltaTime); yield return null; }
            Look(new Vector3(shallow.x, -0.2f, shallow.z));
            InView(f.transform.position, 5, "the circling trout");
            yield return Sheet("lean-right-turn", 0.15f, circle);
            Destroy(f.gameObject);
        }

        /// `fish-moonlit`: trout lying in 0.6 m of clear water 4 m off, at 23:00 under a full moon and under a new one, each 8 frames 0.3 s apart.
        /// Right: under the full moon the fish are faint grey shapes over the bed, under the new moon nothing; the eye has 12 s to settle.
        float brightSeen;
        IEnumerator Moonlit()
        {
            On<Angler>().enabled = false;
            var day = FindAnyObjectByType<Day>();
            var holding = FindAnyObjectByType<Wildlife>().Get<Holding>();
            foreach (float want in new[] { 1f, 0f })
            {
                double night = Enumerable.Range(2, 60).Select(d => d * 24 + 23.0).Where(c => Weather.At(c).Cloud < 0.2f).OrderBy(c => Mathf.Abs(Moon.Lit(c) - want)).First();
                day.Show(night);
                yield return ShallowBefore(4, 0.6f);
                var g = holding.Put(Species.Of("무지개송어"), Waters.Lake, new Vector3(shallow.x, -0.35f, shallow.z), 0, Vector3.forward);
                for (int i = 0; i < 2; i++) holding.Join(g, 0.8f, 8);
                yield return Wait(12);
                Look(new Vector3(shallow.x, -0.35f, shallow.z));
                Log($"moonlit lit {Moon.Lit(night):0.00}: seen {g.fish.Count(x => x.Seen)}, hidden {string.Join(" ", g.fish.Select(x => x.sight.seen.ToString("0.00")))}");
                if (g.fish.Count > 0) InView(g.fish[0].at, 6, "a trout in the shallows");
                float shows = g.fish.Count > 0 ? g.fish.Max(x => x.sight.seen) : 0;
                if (want > 0.5f) brightSeen = shows; else Expect(brightSeen > shows + 0.05f, $"seen better under the full moon ({brightSeen:0.00}) than the new ({shows:0.00})");
                yield return Sheet($"moonlit-{(want > 0.5f ? "full" : "new")}", 0.3f);
            }
        }

        IEnumerator Clues()
        {
            var angler = On<Angler>();
            angler.enabled = false;
            var day = FindAnyObjectByType<Day>();
            var masu = OldTrout.All.Find(o => o.kind == "산천어");
            Expect(masu, "an old masu under the fall's ledge");
            if (!masu) yield break;
            var lie = masu.transform.position;
            // Seen rolling, a cast at noon on clear water, a fright: what the player would have lived through.
            day.Show(3 * 24 + 13);
            OldTrout.Seen.Add("산천어");
            masu.Tried(lie);
            typeof(OldTrout).GetMethod("Fright", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(masu, null);
            Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = 3 * 24 + 7, where = "폭포 밑" });
            var clues = OldTrout.Clues("산천어").ToList();
            string note = OldTrout.Note("산천어", Angler.Catches);
            Expect(clues.Count == 2, "a fright and the wrong hour are each noted: " + string.Join(" / ", clues));
            Expect(note != null, "the smaller one kept does not pass for it: " + note);
            while (On<Walker>().HandsFull) yield return null;
            yield return Wait(1);
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < Notebook.Spreads; i++)
            {
                Expect(On<Notebook>().Body && On<Notebook>().Body.gameObject.activeInHierarchy, $"the notebook open at spread {i + 1}");
                yield return Big($"clues-notebook-{i + 1}", 1);
                yield return Press(Key.E); yield return Wait(1);
            }
        }
    }
}
