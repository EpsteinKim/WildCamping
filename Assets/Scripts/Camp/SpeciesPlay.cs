using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// Stages `fish-<model>` of `-campcheck`: goes where a kind lives at its hour, catches one by itself, holds it up for a picture, and keeps it or lets it go.
/// `fish-notebook` shows the notebook full, `fish-signs` what the water tells. Each ends by itself within three minutes and at the first exception. Tools/check_species.sh
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator Guard()
        {
            Application.logMessageReceived += (_, _, type) => { if (type == LogType.Exception) Application.Quit(); };
            yield return new WaitForSecondsRealtime(150);
            Log("WRONG out of time");
            Application.Quit();
        }

        IEnumerator Species_(string what)
        {
            StartCoroutine(Guard());
            return what switch { "notebook" => FullNotebook(), "signs" => ShowSigns(), _ => CatchKind(Species.All.First(s => s.model == what)) };
        }

        /// From a place in the water to the nearest standing ground, and how far that is.
        bool Shore(Vector3 target, out Vector3 stand, float near = 7, float far = 17)
        {
            stand = default;
            for (float r = near; r < far; r += 0.7f)
                for (int a = 0; a < 24; a++)
                {
                    var p = target + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * r;
                    if (Ground(p) is > 0.05f and < 0.5f) { stand = p; return true; }
                }
            return false;
        }

        (Vector3 stand, Vector3 target, float hour) Place(string model)
        {
            var dice = new System.Random(4);
            Vector3 Around(Vector2 c, float reach) { float a = (float)dice.NextDouble() * 6.28f, r = Mathf.Sqrt((float)dice.NextDouble()) * reach; return new(c.x + Mathf.Cos(a) * r, 0, c.y + Mathf.Sin(a) * r); }
            (Vector3, Vector3, float) Find(Vector2 c, float reach, float least, float most, float hour)
            {
                for (int i = 0; i < 4000; i++)
                {
                    var p = Around(c, reach);
                    if (-Ground(p) > least && -Ground(p) < most && Shore(p, out var s)) return (s, p, hour);
                }
                throw new System.Exception("no place for " + model);
            }
            switch (model)
            {
                case "crucian": return Find(Sites.Bay, 80, 1.1f, 1.5f, 5.5f);
                case "carp": return Find(Sites.Bay, 75, 1.8f, 4, 16);
                case "smelt": return Find(Island.Centre, 60, 2.6f, 9, 6.3f);
                case "mandarin":
                    var woods = FindAnyObjectByType<Wildlife>().Woods;
                    var home = player.transform.position;
                    foreach (int i in Enumerable.Range(0, Land.terrainData.treeInstanceCount).Where(i => woods.IsRock(i) && woods[i].widthScale > 0.9f && Ground(woods.At(i)) is > -1.6f and < -0.2f).OrderBy(i => (woods.At(i) - home).sqrMagnitude))
                        for (int a = 0; a < 12; a++)
                        {
                            var p = woods.At(i) + Quaternion.Euler(0, a * 30, 0) * Vector3.forward * 4.5f;
                            if (-Ground(p) > 1.5f && Shore(p, out var s)) return (s, p, 18.8f);
                        }
                    throw new System.Exception("no boulder in the water");
                case "masu":
                    var run = Brook.Down;
                    int best = Enumerable.Range(40, run.Length - 120).OrderByDescending(i => Enumerable.Range(i - 4, 9).Min(k => run[k].deep) - run[i].speed * 0.15f).First();
                    var n = run[best];
                    var below = run[best + 25]; // the shortest cast goes some twelve metres
                    return (new(below.at.x - below.along.y * (below.half + 0.6f), 0, below.at.y + below.along.x * (below.half + 0.6f)), new(n.at.x, n.level, n.at.y), 19);
                case "lenok": return (new(Brook.Place(-6, 19.5f).x, 0, Brook.Place(-6, 19.5f).y), Brook.Pool, 6);
                case "taimen": return (new(800, 0, 40), new(780, 0, 40), 22);
            }
            throw new System.ArgumentException(model);
        }

        IEnumerator CatchKind(Species s)
        {
            var angler = On<Angler>();
            var camper = On<Camper>();
            var day = FindAnyObjectByType<Day>();
            var (stand, target, hour) = Place(s.model);
            day.Show(24 + hour);
            angler.bot = true;
            angler.only = s.name;
            if (s.model == "taimen")
            {
                var boat = FindAnyObjectByType<Boat>();
                boat.Crewed = true;
                boat.Lay(new Pose(stand, Quaternion.Euler(0, -90, 0)));
                yield return Wait(2);
                Look(target + Vector3.up * 1.5f);
            }
            else yield return Go(stand, new Vector3(target.x, Ground(stand) + 1.2f, target.z));
            yield return Wait(1);
            var wait = typeof(Angler).GetField("wait", BindingFlags.NonPublic | BindingFlags.Instance);
            float far = Vector3.Distance(stand, target), hold = Mathf.Clamp(far * 0.045f - 0.2f, 0.14f, 1.1f), since = 0, took = 0, strike = 0, highest = -9, lowest = 9, rest = 0, hooked = 0;
            int plucks = 0, leaps = 0, casts = 0;
            FishingSim watched = null;
            var last = FishState.None;
            Log($"{s.name}: stands at {player.transform.position}, the place is {far:0.0} m off and {-Ground(target):0.0} m deep");
            while (angler.Sim.Fish != FishState.Landed)
            {
                var sim = angler.Sim;
                if (sim != watched) { watched = sim; sim.Happened += e => { if (e == FishingEvent.Nibble) plucks++; if (e == FishingEvent.Leapt) leaps++; if (e is not FishingEvent.Nibble) Log($"  {Time.time:0.0} {e}"); }; }
                Time.timeScale = sim.Fish is FishState.None or FishState.Approaching or FishState.Hooked ? 3 : 1;
                if (sim.Fish != last) { if (sim.Fish == FishState.Taking) took = Time.time; if (sim.Fish == FishState.Hooked) hooked = Time.time; last = sim.Fish; }
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    angler.Reel = false;
                    yield return Wait(0.5f);
                    Time.timeScale = 1;
                    angler.Hold = true; yield return Wait(hold); angler.Hold = false;
                    yield return Wait(3.5f);
                    var f = angler.Sim.FloatPosition;
                    float went = new Vector2(f.x - player.transform.position.x, f.z - player.transform.position.z).magnitude;
                    Log($"  cast {++casts}, held {hold:0.00} s, went {went:0.0} m, ground {f.y - Ground(f):0.0} m below the float, \"{angler.Note}\"");
                    hold = Mathf.Clamp(hold + (far - went) * 0.04f, 0.14f, 1.1f);
                    since = Time.time;
                    rest = f.y;
                    if ((float)wait.GetValue(angler) > 2) wait.SetValue(angler, 2f);
                    continue;
                }
                if (sim.Fish is FishState.Nibbling or FishState.Taking) { highest = Mathf.Max(highest, sim.FloatPosition.y - rest); lowest = Mathf.Min(lowest, sim.FloatPosition.y - rest); }
                if (sim.Fish == FishState.Taking && Time.time - took > s.nature.keeps.x * 0.75f && Time.time - strike > 1) { strike = Time.time; yield return Shot($"{s.model}-1-take"); angler.Hold = true; yield return null; yield return null; angler.Hold = false; }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && Time.time - since > 12;
                yield return null;
            }
            angler.Reel = false;
            Time.timeScale = 1;
            Log($"{Angler.Catches[^1].kind} {angler.CaughtKg:0.000} kg at {Angler.Catches[^1].where}, {casts} casts, {plucks} plucks, float from {lowest:0.000} to {highest:0.000} m, {leaps} leaps, fight {Time.time - hooked:0} s");
            Expect(Angler.Catches[^1].kind == s.name, "the kind that was meant");
            day.Show(24 + 9.5f);
            yield return Wait(2.2f);
            yield return Big($"{s.model}-2-hand", 1);
            int had = camper.FishInBag;
            angler.Hold = true; yield return null; yield return null; angler.Hold = false; yield return Wait(1);
            if (s.spared) Expect(camper.FishInBag == had && Angler.Catches[^1].released, $"cannot be kept; kneels {angler.Kneeling}, \"{angler.Note}\"");
            else Expect(camper.FishInBag == had + 1 && !Angler.Catches[^1].released, "kept");
            if (angler.Kneeling) { yield return Wait(2.2f); yield return Shot($"{s.model}-3-let-go"); while (angler.Kneeling) yield return null; }
            if (s.spared) yield break;
            Save.Write(); Save.Continue(); yield return null;
            Expect(camper.FishInBag == had + 1 && Angler.Catches[^1].kind == s.name, "read back from the save");
            var fire = FindAnyObjectByType<Campfire>();
            var hearth = fire.transform.position;
            fire.Light(); fire.Sim.Tick(60);
            yield return Go(hearth + new Vector3(0.9f, 0, 0.9f), hearth + Vector3.up * 0.4f);
            yield return Press(Key.E); yield return Wait(2);
            Expect(camper.Cooking != null, "on the stick");
            camper.Cooking?.Tick(40, 70, 70);
            yield return Shot($"{s.model}-4-stick");
        }

        IEnumerator FullNotebook()
        {
            FindAnyObjectByType<Day>().Show(24 + 12);
            var dice = new System.Random(2);
            foreach (var s in Species.All)
                for (int i = 0; i < (s.single ? 1 : 3); i++)
                    Angler.Catches.Add(new Catch { kind = s.name, kg = Mathf.Lerp(s.haunts[0].small, s.haunts[0].large, (float)dice.NextDouble()), hours = 24 + s.haunts[0].from + 0.6f, where = "섬", released = s.spared || i == 1 });
            yield return Wait(1);
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < Notebook.Spreads; i++) { yield return Big($"notebook-{i + 1}", 1); yield return Press(Key.E); yield return Wait(1); }
            yield return Press(Key.N); yield return Wait(0.3f);
            Expect(!On<Walker>().HandsFull, "put away");
        }

        IEnumerator ShowSigns()
        {
            var day = FindAnyObjectByType<Day>();
            On<Angler>().enabled = false;
            day.Show(24 + 7);
            var place = Brook.Place(-4, 15.5f);
            yield return Go(new(place.x, 0, place.y), new(Brook.Foot.x, Brook.Floor + 1, Brook.Foot.y));
            var life = FindAnyObjectByType<Wildlife>();
            var signs = life.Get<Signs>();
            T Get<T>(string name) => (T)typeof(Signs).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(signs);
            typeof(Signs).GetField("leap", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(signs, 3f);
            float begun = Time.time;
            while (Get<float>("flown") < 0.35f && Time.time - begun < 30) yield return null;
            yield return Shot("signs-1-lenok");
            Expect(Get<float>("flown") >= 0, "a lenok jumps at the fall");

            var run = Brook.Down;
            var pool = Get<List<Brook.Node>>("pools").OrderByDescending(n => n.deep).First();
            int at = System.Array.FindIndex(run, n => n.s >= pool.s) + 22;
            yield return Go(new(run[at].at.x - run[at].along.y * (run[at].half + 1), 0, run[at].at.y + run[at].along.x * (run[at].half + 1)), new(pool.at.x, pool.level, pool.at.y));
            begun = Time.time;
            while (!(Get<global::Fish>("holder") is { } h && h && h.gameObject.activeSelf) && Time.time - begun < 12) yield return null;
            var trout = Get<global::Fish>("holder");
            Expect(trout && trout.gameObject.activeSelf, $"a trout holds in the brook, of {Get<List<Brook.Node>>("pools").Count} pools");
            if (trout) { Look(trout.transform.position); Camera.main.fieldOfView = 20; yield return Wait(1.5f); yield return Shot("signs-2-brook"); Camera.main.fieldOfView = 60; }

            var (stand, target, _) = Place("smelt");
            yield return Go(stand, target);
            begun = Time.time;
            while (life.Get<Smelt>().fish.Count == 0 && Time.time - begun < 25) { player.transform.Rotate(0, 60 * Time.deltaTime, 0); yield return null; }
            Expect(life.Get<Smelt>().fish.Count > 0, "a shoal off the island");
            if (life.Get<Smelt>().fish.Count > 0) { Look(life.Get<Smelt>().fish[0].at); yield return Wait(2.5f); Look(life.Get<Smelt>().fish[0].at); Camera.main.fieldOfView = 35; yield return null; yield return null; yield return Shot("signs-3-smelt"); Camera.main.fieldOfView = 60; }

            (stand, target, _) = Place("carp");
            day.Show(24 + 16);
            yield return Go(stand, target);
            typeof(Signs).GetField("wait", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(signs, 0.5f);
            yield return Wait(1.8f);
            yield return Shot("signs-4-carp");
        }
    }
}
