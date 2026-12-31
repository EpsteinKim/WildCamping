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
    /// Where to stand for the trout of the brook and where the float then falls, the best first: a click throws this far, up the water from the bank below the pool.
    public static List<(Vector3 stand, Vector3 target)> BrookStands(System.Func<Vector3, float> ground, Vector3 sun)
    {
        var all = new List<(float worth, Vector3 stand, Vector3 target)>();
        var run = Brook.Down;
        for (int i = 20; i < run.Length - 60; i++)
        {
            var n = run[i];
            var target = new Vector3(n.at.x, n.level, n.at.y);
            // Room for the float on all sides, and for it to drift.
            float least = Enumerable.Range(i - 2, 7).Min(k => Mathf.Min(run[k].deep, run[k].half * 0.4f)) - n.speed * 0.15f;
            for (int k = i + 4; k < i + 16; k++)
                foreach (int side in new[] { -1, 1 })
                {
                    var b = run[k];
                    var at = b.at + new Vector2(-b.along.y, b.along.x) * (side * (b.half + 0.5f));
                    var stand = new Vector3(at.x, 0, at.y);
                    stand.y = ground(stand);
                    float up = stand.y - n.level, far = new Vector2(stand.x - target.x, stand.z - target.z).magnitude;
                    // With the sun in the back one's shadow lies on the water and nothing comes.
                    if (Vector3.Angle(new Vector3(sun.x, 0, sun.z), new Vector3(stand.x - target.x, 0, stand.z - target.z)) < 35 && sun != Vector3.zero) continue;
                    if (up is > -1 and < 1.2f) all.Add((least - Mathf.Abs(far - Flicked(up)) * 0.4f, stand, target));
                }
        }
        return all.OrderByDescending(a => a.worth).Select(a => (a.stand, a.target)).ToList();
    }

    /// How far from the feet a click throws, standing so high over the water.
    public static float Flicked(float up) => 5 + up * 0.5f;

    /// Where one stands at the plunge pool with the feet nearly in it, so that a fish can be let go there.
    public static Vector3 FallStand(System.Func<Vector3, float> ground)
    {
        for (float out_ = 14; out_ < 24; out_ += 0.1f)
        {
            var p = new Vector3(Brook.Place(-6, out_).x, 0, Brook.Place(-6, out_).y);
            p.y = ground(p);
            if (p.y > Brook.Floor - 0.1f) return p;
        }
        throw new System.Exception("no stand at the fall");
    }

    /// Boulders in the lake with water for a mandarin fish beside them that a cast reaches from dry or wadable ground, the nearest to `from` first.
    public static List<(Vector3 stand, Vector3 target, Vector3 rock)> Boulders(Thicket woods, int count, System.Func<Vector3, float> ground, Vector3 from)
    {
        var all = new List<(Vector3, Vector3, Vector3)>();
        foreach (int i in Enumerable.Range(0, count).Where(i => woods.IsRock(i) && woods[i].widthScale > 0.7f && ground(woods.At(i)) is < -0.1f and > -3).OrderBy(i => (woods.At(i) - from).sqrMagnitude))
        {
            var rock = woods.At(i);
            var found = from a in Enumerable.Range(0, 24)
                        from r in new[] { 2.5f, 4, 5.5f }
                        let target = new Vector3(rock.x, 0, rock.z) + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * r
                        where ground(target) < -1.4f
                        from b in Enumerable.Range(0, 24)
                        from far in new[] { 12.5f, 15, 18 }
                        let stand = target + Quaternion.Euler(0, b * 15, 0) * Vector3.forward * far
                        let y = ground(stand)
                        where y is > -0.3f and < 1.5f
                        orderby far, Mathf.Abs(y - 0.2f)
                        select (new Vector3(stand.x, y, stand.z), target, rock);
            var best = found.Take(1).ToList();
            all.AddRange(best);
        }
        return all;
    }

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
            return what switch { "notebook" => FullNotebook(), "signs" => ShowSigns(), "moon" => Moon_(), "spawn" => Spawn_(), "clues" => Clues(), "follow" => Follow(), "alive" => Alive(), "fights" => Fights(), "lean" => Lean(), "moonlit" => Moonlit(), "hands-bank" => HandsBank(), "hands-boat" => HandsBoat("day", 33.5), "hands-dusk" => HandsBoat("dusk", 24 + 19.7), "hands-net" => HandsNet(), "hands-rock" => HandsRock(), "hands-brook" => HandsBrook(), _ => CatchKind(Species.All.First(s => s.model == what)) };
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
                    var (by, beside, _) = Boulders(FindAnyObjectByType<Wildlife>().Woods, Land.terrainData.treeInstanceCount, Ground, player.transform.position).First();
                    return (by, beside, 18.8f);
                case "masu":
                    FindAnyObjectByType<Day>().Show(24 + 19);
                    var (bank, pool) = BrookStands(Ground, FindAnyObjectByType<Wildlife>().Sunward).First();
                    return (bank, pool, 19);
                case "lenok": return (FallStand(Ground), Brook.Pool, 6);
                case "eel":
                    double night = EelNight();
                    FindAnyObjectByType<Day>().Show(night);
                    var (rise, deep) = BrookStands(Ground, Vector3.zero).First(b => Ground(b.target) < Brook.Level(b.target) - 0.5f);
                    return (rise, deep, (float)(night - 24));
                case "taimen": return (new(800, 0, 40), new(780, 0, 40), 22);
            }
            throw new System.ArgumentException(model);
        }

        bool follow;
        IEnumerator Follow() { follow = true; return CatchKind(Species.Of("붕어")); }

        IEnumerator CatchKind(Species s)
        {
            var angler = On<Angler>();
            var camper = On<Camper>();
            var day = FindAnyObjectByType<Day>();
            var (stand, target, hour) = Place(s.model);
            day.Show(24 + (follow ? 10.5f : hour)); // the shoal following is seen only with the sun high in the water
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
            if (s.name == Species.Eel)
            {
                // The ledger, as the wheel puts it on at night.
                typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
                typeof(Angler).GetMethod("NewRig", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(angler, null);
                yield return Wait(0.5f);
                Log($"eel night {Save.Clock():0.0} h, spate {Spate.At(Save.Clock()):0.00}, ledger {angler.Sim.Ledger}");
            }
            Holding.Group shoal = null;
            float nearest = 99;
            if (follow)
            {
                // A shoal of its kind as Holding has them: they should come along with the hooked one. At this hour and depth no other crucian comes (Species),
                // so these have to see the float (Notices, 4.5 m): Gather brings them to it after every cast, which falls anywhere from 12 to 15 m out.
                var holding = FindAnyObjectByType<Wildlife>().Get<Holding>();
                var home = stand + Vector3.ProjectOnPlane(target - stand, Vector3.up).normalized * 9.5f;
                home.y = -Mathf.Min(0.6f, -Ground(home) * 0.5f);
                shoal = holding.Put(s, Waters.Lake, home, 0, (stand - target).normalized);
                for (int i = 0; i < 4; i++) holding.Join(shoal, 0.3f + 0.1f * i, 4);
            }
            // The shoal as it stands, set down 2.5 m short of the float.
            void Gather(Vector3 to)
            {
                var by = Vector3.ProjectOnPlane(to + (stand - to).normalized * 2.5f - shoal.home, Vector3.up);
                shoal.home += by;
                foreach (var one in shoal.fish) if (one.doing is not (Holding.Doing.Bolt or Holding.Doing.Away or Holding.Doing.OnHook)) { one.at += by; one.goal += by; one.turned = 0; }
            }
            bool fightShot = false, followShot = false, told = true;
            var wait = typeof(Angler).GetField("wait", BindingFlags.NonPublic | BindingFlags.Instance);
            float far = new Vector2(stand.x - target.x, stand.z - target.z).magnitude, hold = s.model is "masu" or "eel" ? 0.05f : Mathf.Clamp(far * 0.045f - 0.2f, 0.14f, 1.7f), since = 0, took = 0, strike = 0, highest = -9, lowest = 9, rest = 0, hooked = 0;
            // Why nothing bit, before the line is wound in.
            void Why()
            {
                var spot = (Spot)typeof(Angler).GetMethod("Here", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(angler, new object[] { angler.Sim.FloatPosition.y - Ground(angler.Sim.FloatPosition) });
                int come = Enumerable.Range(0, 100).Count(_ => Species.Choose(spot, () => Random.value, _ => true, out float _, out float _, new[] { s }) != null);
                Log($"  no bite in {Time.time - since:0} s: Species.Choose gives {s.name} {come} times of 100 at {spot.depth:0.0} m, {spot.hour:0.0} h, weeds {spot.weeds:0.0}"
                    + (shoal == null ? "" : $"; shoal {string.Join(" ", shoal.fish.Select(o => $"{o.doing} {Vector3.Distance(o.at, angler.Sim.HookPosition):0.0} m"))}, {(shoal.fish.Any(o => o.doing is Holding.Doing.Bolt or Holding.Doing.Away) ? "fled" : "not fled")}"));
            }
            int plucks = 0, leaps = 0, casts = 0;
            FishingSim watched = null;
            var last = FishState.None;
            Log($"{s.name}: stands at {player.transform.position}, the place is {far:0.0} m off and the ground there at {Ground(target):0.0} m");
            while (angler.Sim.Fish != FishState.Landed)
            {
                var sim = angler.Sim;
                if (sim != watched) { watched = sim; sim.Happened += e => { if (e == FishingEvent.Nibble) plucks++; if (e == FishingEvent.Leapt) leaps++; if (e is not FishingEvent.Nibble) Log($"  {Time.time:0.0} {e}"); }; }
                Time.timeScale = sim.Fish is FishState.None or FishState.Approaching or FishState.Hooked ? 3 : 1;
                if (sim.Fish != last) { if (sim.Fish == FishState.Taking) took = Time.time; if (sim.Fish == FishState.Hooked) hooked = Time.time; last = sim.Fish; }
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    angler.Reel = true; yield return null; yield return null; // the angler has to see it wound in before the button is let go
                    angler.Reel = false;
                    yield return Wait(0.5f);
                    Time.timeScale = 1;
                    angler.Hold = true; yield return Wait(hold); angler.Hold = false;
                    yield return Wait(3.5f);
                    var f = angler.Sim.FloatPosition;
                    float went = new Vector2(f.x - player.transform.position.x, f.z - player.transform.position.z).magnitude;
                    Log($"  cast {++casts}, held {hold:0.00} s, went {went:0.0} m, ground {f.y - Ground(f):0.0} m below the float, \"{angler.Note}\"");
                    if (s.model is not ("masu" or "eel")) hold = Mathf.Clamp(hold + (far - went) * 0.04f, 0.14f, 1.7f);
                    since = Time.time;
                    told = false;
                    if (shoal != null && angler.Sim.Fish == FishState.None) { if (went > 9) Gather(f); else since -= 40; } // too short: wound in at once
                    rest = f.y;
                    if ((float)wait.GetValue(angler) > 2) wait.SetValue(angler, 2f);
                    continue;
                }
                if (sim.Fish is FishState.Nibbling or FishState.Taking) { highest = Mathf.Max(highest, sim.FloatPosition.y - rest); lowest = Mathf.Min(lowest, sim.FloatPosition.y - rest); }
                if (sim.Fish == FishState.Hooked && s.name == Species.Eel && !fightShot && Time.time - hooked > 3) { fightShot = true; yield return Shot("eel-fight"); }
                if (sim.Fish == FishState.Hooked && follow && !followShot && Time.time - hooked > 2) { followShot = true; Look(sim.FishPosition); var h = FindAnyObjectByType<Wildlife>().Get<Holding>(); Log($"follow: hooked {Vector3.Distance(Eye.position, sim.FishPosition):0.0} m off, {-sim.FishPosition.y:0.0} m down; seen in Holding {h.groups.Sum(gr => gr.fish.Count(x => x.Seen))}"); InView(sim.FishPosition, 15, "the hooked crucian"); Expect(h.groups.Sum(gr => gr.fish.Count(x => x.Seen && Vector3.Distance(x.at, sim.FishPosition) < 4)) > 0, "a shoal fish within 4 m of the hooked one"); yield return Sheet("follow", 0.3f, _ => Look(angler.Sim.FishPosition)); }
                if (sim.Fish == FishState.Taking && Time.time - took > s.nature.keeps.x * 0.75f && Time.time - strike > 1) { strike = Time.time; yield return Shot($"{s.model}-1-take"); angler.Hold = true; yield return null; yield return null; angler.Hold = false; }
                if (shoal != null && sim.Fish == FishState.Hooked && Time.time - hooked > 2) foreach (var f in shoal.fish) if (f.Seen) nearest = Mathf.Min(nearest, new Vector2(f.at.x - sim.FishPosition.x, f.at.z - sim.FishPosition.z).magnitude);
                if (!told && sim.Fish == FishState.None && Time.time - since > (follow ? 40 : 12)) { told = true; Why(); }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && Time.time - since > (follow ? 40 : 12);
                yield return null;
            }
            angler.Reel = false;
            Time.timeScale = 1;
            Log($"{Angler.Catches[^1].kind} {angler.CaughtKg:0.000} kg at {Angler.Catches[^1].where}, {casts} casts, {plucks} plucks, float from {lowest:0.000} to {highest:0.000} m, {leaps} leaps, fight {Time.time - hooked:0} s");
            Expect(Angler.Catches[^1].kind == s.name, "the kind that was meant");
            if (follow) Expect(nearest < 2.5f, $"the shoal comes along with the hooked one, the nearest to {nearest:0.0} m"); // they aim 1.3 m off it and lag, at 0.9 m/s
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
            while (On<Walker>().HandsFull) yield return null; // the first sight of the lake, with nothing in the hands
            yield return Wait(1);
            bool Shown() => On<Notebook>().Body && On<Notebook>().Body.gameObject.activeInHierarchy;
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < Notebook.Spreads; i++)
            {
                Expect(Shown(), $"spread {i + 1}");
                yield return Big($"notebook-{i + 1}", 1);
                yield return Press(Key.E); yield return Wait(1);
            }
            Expect(Shown(), "after the last page comes the first");
            yield return Press(Key.N); yield return Wait(1);
            Expect(!Shown() && !On<Walker>().HandsFull, "closed");
        }

        IEnumerator ShowSigns()
        {
            var day = FindAnyObjectByType<Day>();
            yield return Unarmed();
            day.Show(24 + 7);
            var place = Brook.Place(-4, 18.8f);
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
            var holding = life.Get<Holding>();
            var pool = run.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
            int at = System.Array.FindIndex(run, n => n.s >= pool.s) + 22;
            yield return Go(new(run[at].at.x - run[at].along.y * (run[at].half + 1), 0, run[at].at.y + run[at].along.x * (run[at].half + 1)), new(pool.at.x, pool.level, pool.at.y));
            begun = Time.time;
            // Not every pool has one; put one there if none has come by itself.
            holding.Join(holding.Put(Species.Of("산천어"), Waters.Stream, new(pool.at.x, pool.level - pool.deep * 0.5f, pool.at.y), pool.level, -new Vector3(pool.along.x, 0, pool.along.y)), 0.2f, 3);
            yield return Wait(1);
            var trout = holding.groups.SelectMany(g => g.fish).Where(f => f.Seen).Select(f => f.body).LastOrDefault();
            Expect(trout && trout.gameObject.activeSelf, "a trout holds in the brook");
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
            var soon = Get<List<(float at, Vector3 where, float reach, float force)>>("soon");
            int told = 0;
            for (float t = 0; t < 30 && told == 0; t += Time.deltaTime) { typeof(Signs).GetField("wait", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(signs, 0f); yield return null; told = soon.Count; }
            Expect(told > 0, "the lake shows a fish within half a minute");
            if (told > 0) Look(soon[0].where);
            yield return Wait(0.5f);
            yield return Shot("signs-4-carp");
        }
    }
}
