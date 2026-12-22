using System.Collections;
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

        IEnumerator Moon_()
        {
            On<Angler>().enabled = false;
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
            }
            // The evening sign on a new moon's evening.
            double dark = Enumerable.Range(2, 60).Select(d => d * 24 + 20.0).First(c => Moon.Lit(c) < 0.05f);
            day.Show(dark);
            yield return Wait(4);
            yield return Shot("moon-evening-sign");
        }

        IEnumerator Spawn_()
        {
            var angler = On<Angler>();
            angler.enabled = false;
            var day = FindAnyObjectByType<Day>();
            int spawnDay = Enumerable.Range(3, 60).First(d => Spawn.Last(d) == d);
            // The evening before: the sign.
            day.Show((spawnDay - 1) * 24 + 19.5);
            var reeds = FindAnyObjectByType<Shallows>().stands.Select(t => t.at).Where(p => Shallows.At(p).weeds > 0.6f && -Ground(p) is > 0.3f and < 1.1f).OrderBy(p => (p - player.transform.position).sqrMagnitude).First();
            Shore(reeds, out var stand, 9, 16);
            yield return Go(stand, new Vector3(reeds.x, 0.6f, reeds.z));
            yield return Wait(4);
            yield return Shot("spawn-0-evening-before");
            day.Show(spawnDay * 24 + 6.5);
            Log($"spawn on day {spawnDay}, now {Spawn.Now(Save.Clock())}; reeds at {reeds}, {Shallows.At(reeds).weeds:0.00} thick, {-Ground(reeds):0.0} m deep; stands {stand}");
            var signs = FindAnyObjectByType<Wildlife>().Get<Signs>();
            var soon = (IList)typeof(Signs).GetField("soon", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(signs);
            int shots = 0;
            float begun = Time.time;
            while (shots < 3 && Time.time - begun < 60)
            {
                int had = soon.Count;
                yield return null;
                if (soon.Count > had + 1) { yield return Wait(0.3f); yield return Shot($"spawn-{++shots}-splashing"); }
            }
            Expect(shots > 0, "splashing in the reeds");
            // Late that afternoon, they feed: a worm by the reeds.
            day.Show(spawnDay * 24 + 17);
            Log($"at 17: {Spawn.Now(Save.Clock())}");
            yield return Wait(3);
            yield return Shot("spawn-4-afternoon");
        }

        /// `fish-alive`: each kind swimming its own way in clear shallow water off the camp's shore, seen from the bank at three moments,
        /// then crucians tailing in the shallows. Only pictures: the motion is what to look at, so they come in quick threes.
        IEnumerator Alive()
        {
            On<Angler>().enabled = false;
            var day = FindAnyObjectByType<Day>();
            day.Show(24 + 11);
            var spot = player.transform.position;
            for (int i = 0; i < 400 && Ground(spot) > -0.5f; i++) spot.x -= 0.1f;
            var bank = spot; for (int i = 0; i < 200 && Ground(bank) < 0.1f; i++) bank.x += 0.1f;
            yield return Go(bank + Vector3.right * 1.5f, new Vector3(spot.x, -0.3f, spot.z));
            var angler = On<Angler>();
            var shoal = Of<Fish[]>(angler, "shoal");
            string[] kinds = { "trout", "eel", "catfish", "carp", "minnow", "mandarin" };
            var swimmers = kinds.Select(k => Instantiate(shoal[System.Array.IndexOf(Species.Models, k)])).ToList();
            for (int i = 0; i < swimmers.Count; i++) { swimmers[i].gameObject.SetActive(true); swimmers[i].Weigh(kinds[i] == "minnow" ? 0.2f : 0.7f); }
            float begun = Time.time;
            int shots = 0;
            while (shots < 3)
            {
                float t = Time.time - begun;
                for (int i = 0; i < swimmers.Count; i++)
                {
                    var at = spot + new Vector3(Mathf.Sin(t * 0.25f + i) * 0.8f, -0.3f, (i - 2.5f) * 0.55f + Mathf.Cos(t * 0.25f + i) * 0.3f);
                    swimmers[i].Swim(at, 0, Time.deltaTime);
                }
                if (t > 2 + shots * 0.35f) { yield return Shot($"alive-swimming-{++shots}"); continue; }
                yield return null;
            }
            foreach (var f in swimmers) Destroy(f.gameObject);
            // Crucians tailing in water hardly deeper than they are long.
            var shallow = player.transform.position;
            for (int i = 0; i < 400 && Ground(shallow) > -0.35f; i++) shallow.x -= 0.1f;
            var holding = FindAnyObjectByType<Wildlife>().Get<Holding>();
            var g = holding.Put(Species.Of("붕어"), Waters.Lake, new Vector3(shallow.x, -0.2f, shallow.z), 0, Vector3.right);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.6f, 6);
            day.Show(24 + 7);
            yield return Go(bank, new Vector3(shallow.x, 0, shallow.z));
            yield return Wait(8);
            for (int i = 0; i < 3; i++) { yield return Shot($"alive-tailing-{i + 1}"); yield return Wait(0.6f); }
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
            Log("clues: " + string.Join(" / ", OldTrout.Clues("산천어")) + " | note: " + OldTrout.Note("산천어", Angler.Catches));
            while (On<Walker>().HandsFull) yield return null;
            yield return Wait(1);
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < 3; i++)
            {
                yield return Big($"clues-notebook-{i + 1}", 1);
                yield return Press(Key.E); yield return Wait(1);
            }
        }
    }
}
