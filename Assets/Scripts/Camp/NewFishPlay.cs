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
            while (shots < 3 && Time.time - begun < 60)
            {
                yield return null;
                // Only the crucians strike the water like this (Signs.Spawning); the other signs of the lake go through the same list.
                int hit = soon.FindIndex(s => s.force == 0.8f && s.reach < 1.5f);
                if (hit < 0) continue;
                Look(soon[hit].where); yield return Wait(0.3f); yield return Shot($"spawn-{++shots}-splashing");
                yield return Wait(2); // the same thrash is over
            }
            Expect(shots == 3, $"seen splashing in the reeds {shots} times of 3 in a minute");
            // Late that afternoon, they feed: a worm by the reeds.
            day.Show(spawnDay * 24 + 17);
            Expect(Spawn.Now(Save.Clock()) == Spawn.Phase.Hungry, $"at 17: {Spawn.Now(Save.Clock())}");
            yield return Wait(3);
            yield return Shot("spawn-4-afternoon");
        }

        /// `fish-alive`: each kind swimming its own way in clear shallow water off the camp's shore, seen from close by at three moments,
        /// then crucians tailing in the shallows. The motion is what to look at, so the pictures come in quick threes.
        IEnumerator Alive()
        {
            yield return Unarmed();
            var day = FindAnyObjectByType<Day>();
            day.Show(24 + 11);
            var spot = player.transform.position;
            for (int i = 0; i < 400 && Ground(spot) > -0.5f; i++) spot.x -= 0.1f;
            yield return Go(spot + Vector3.right * 2.5f, new Vector3(spot.x, -0.3f, spot.z)); // from the bank the water only mirrors the sky
            var angler = On<Angler>();
            var shoal = Of<Fish[]>(angler, "shoal");
            string[] kinds = { "trout", "eel", "catfish", "carp", "minnow", "mandarin" };
            var swimmers = kinds.Select(k => Instantiate(shoal[System.Array.IndexOf(Species.Models, k)])).ToList();
            for (int i = 0; i < swimmers.Count; i++) { swimmers[i].gameObject.SetActive(true); swimmers[i].Weigh(kinds[i] == "minnow" ? 0.2f : 0.7f); }
            float begun = Time.time;
            int shots = 0;
            var (right, left_, lean, shown) = (new float[kinds.Length], new float[kinds.Length], new float[kinds.Length], new bool[kinds.Length]);
            while (shots < 3)
            {
                float t = Time.time - begun;
                for (int i = 0; i < swimmers.Count; i++)
                {
                    var at = spot + new Vector3(Mathf.Sin(t * 0.25f + i) * 0.8f, -0.3f, (i - 2.5f) * 0.55f + Mathf.Cos(t * 0.25f + i) * 0.3f);
                    swimmers[i].Swim(at, 0, Time.deltaTime);
                    if (t < 0.5f) continue;
                    // How far the tail goes to either side, as a share of its length.
                    float side = swimmers[i].transform.InverseTransformPoint(swimmers[i].Stem.position).x;
                    (right[i], left_[i]) = (Mathf.Max(right[i], side), Mathf.Min(left_[i], side));
                    lean[i] = Mathf.Max(lean[i], Vector3.Angle(swimmers[i].transform.up, Vector3.up));
                    var seen = Camera.main.WorldToViewportPoint(at);
                    shown[i] = seen.z > 0 && seen.x is > 0 and < 1 && seen.y is > 0 and < 1;
                }
                if (t > 3 + shots * 0.35f) { yield return Shot($"alive-swimming-{++shots}"); continue; }
                yield return null;
            }
            for (int i = 0; i < kinds.Length; i++)
                Expect(shown[i] && swimmers[i].Looks.isVisible && right[i] - left_[i] > 0.02f && lean[i] < 30, $"{kinds[i]} swims before the eye: in view {shown[i]}, tail beats over {(right[i] - left_[i]) * 100:0.0} % of its length, leans up to {lean[i]:0} degrees");
            foreach (var f in swimmers) Destroy(f.gameObject);
            // Crucians tailing in water less deep than they are long, from ten metres off.
            var shallow = player.transform.position;
            for (int i = 0; i < 100 && Ground(shallow) < 0; i++) shallow.x += 0.1f;
            for (int i = 0; i < 400 && Ground(shallow) > -0.22f; i++) shallow.x -= 0.1f;
            var bank = shallow; for (int i = 0; i < 300 && (Ground(bank) < 0.05f || bank.x - shallow.x < 10); i++) bank.x += 0.1f;
            var holding = FindAnyObjectByType<Wildlife>().Get<Holding>();
            var g = holding.Put(Species.Of("붕어"), Waters.Lake, new Vector3(shallow.x, -0.12f, shallow.z), 0, Vector3.forward);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.5f, 5);
            day.Show(24 + 7);
            yield return Go(bank, new Vector3(shallow.x, 0, shallow.z));
            Camera.main.fieldOfView = 20;
            Holding.One up = null;
            for (float t = 0; t < 30 && up == null; t += Time.deltaTime) { yield return null; up = g.fish.Find(f => f.Seen && f.body.Stem.position.y > 0.03f); }
            Expect(up != null, "a crucian's tail stands out of the water" + (up == null ? $"; they are {string.Join(", ", g.fish.Select(f => $"{f.doing} seen {f.Seen} tail at {(f.body ? f.body.Stem.position.y : 0):0.00}"))}" : ""));
            for (int i = 0; i < 3; i++) { yield return Shot($"alive-tailing-{i + 1}"); yield return Wait(0.3f); }
            Camera.main.fieldOfView = 60;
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
