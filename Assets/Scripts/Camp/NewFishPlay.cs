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
            // Splashes come anywhere in the reeds 6 to 28 m before the walker: wait for one near and in view, look at it, and make a sheet of it.
            var near = float.MaxValue;
            while (shots < 1 && Time.time - begun < 90)
            {
                int had = soon.Count;
                yield return null;
                if (soon.Count <= had + 1) continue;
                var at = ((System.ValueTuple<float, Vector3, float, float>)soon[soon.Count - 1]).Item2;
                float far = Vector3.Distance(Eye.position, at);
                near = Mathf.Min(near, far);
                if (far > 16 && Time.time - begun < 60) continue;
                Look(at);
                Log($"spawn splash {far:0.0} m off");
                yield return Sheet("spawn-splashing", 0.25f);
                shots++;
            }
            Log($"nearest splash {near:0.0} m");
            Expect(shots > 0, "splashing in the reeds");
            // Late that afternoon, they feed: a worm by the reeds.
            day.Show(spawnDay * 24 + 17);
            Log($"at 17: {Spawn.Now(Save.Clock())}");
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
            On<Angler>().enabled = false;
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
            yield return Sheet("alive-tailing", 0.35f);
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
