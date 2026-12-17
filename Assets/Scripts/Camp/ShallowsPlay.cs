using System.Collections;
using System.Linq;
using UnityEngine;

/// Stages of `-campcheck`: `shallows` walks into the reeds and lays the boat among the lilies, `holding` looks at the fish one can see, frightens them and catches one. Tools/check_shallows.sh
/// Every picture first makes sure that the eye is the player's and that what it is about is in view, so the title or a fall cannot pass for a result.
public static partial class CampLifePlay
{
    partial class Runner
    {
        Wildlife Life => FindAnyObjectByType<Wildlife>();

        /// `about` is what the picture is to show.
        IEnumerator See(string name, Vector3 about, float lens = 0)
        {
            var cam = Camera.main;
            float was = cam.fieldOfView;
            if (lens > 0) { cam.fieldOfView = lens; yield return Wait(0.5f); }
            var view = cam.WorldToViewportPoint(about);
            float off = Vector3.Distance(Eye.position, player.transform.position + Vector3.up * 1.65f);
            Expect(On<Walker>().enabled && off < 0.5f, $"{name}: the eye is the player's, {off:0.00} m off, walking {On<Walker>().enabled}");
            Expect(view.z is > 0 and < 30 && view.x is > 0.05f and < 0.95f && view.y is > 0.05f and < 0.95f, $"{name}: in view at {view}");
            yield return Shot(name);
            cam.fieldOfView = was;
        }

        /// Dry or wadable ground so far from a place, nearest first, from where nothing thick stands between.
        Vector3? Bank(Vector3 to, float near, float far, float deepest)
        {
            for (float d = near; d < far; d += 0.5f)
                for (int a = 0; a < 36; a++)
                {
                    var p = to + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * d;
                    float y = Life.GroundAt(p);
                    if (y > deepest && y < 0.6f && Shallows.At(p).weeds < 0.3f) return new Vector3(p.x, y, p.z);
                }
            return null;
        }

        IEnumerator InTheShallows()
        {
            StartCoroutine(Guard());
            FindAnyObjectByType<Day>().Show(24 + 9.5f);
            var s = FindAnyObjectByType<Shallows>();
            var boat = FindAnyObjectByType<Boat>();
            bool Is(Shallows.Stand t, Shallows.Kind kind) => s.plants[t.plant].kind == kind;

            var reeds = s.stands.Where(t => Is(t, Shallows.Kind.Reed)).ToArray();
            var reed = reeds.First(t => t.at.y is < -0.2f and > -0.6f && t.at.x > 800 && reeds.Count(o => (o.at - t.at).sqrMagnitude < 4) is > 5 and < 14 && Bank(t.at, 3, 6, -0.5f) != null).at;
            var bank = Bank(reed, 3, 6, -0.5f).Value;
            yield return Go(bank, reed + Vector3.up);
            yield return See("1-before-reeds", reed + Vector3.up);
            yield return Wait(0.8f); yield return See("1-before-reeds-later", reed + Vector3.up);
            yield return Go(reed, reed + (reed - bank).normalized * 1.2f + Vector3.up * 0.3f);
            yield return See("2-in-the-reeds", reed + (reed - bank).normalized * 1.2f + Vector3.up * 0.3f);
            Expect(Shallows.At(player.transform.position).weeds > 0.2f, $"cover in the reeds {Shallows.At(player.transform.position).weeds:0.00}");
            Expect((player.transform.position - reed).magnitude < 1, $"stands among them, {(player.transform.position - reed).magnitude:0.0} m off");

            var lilies = s.stands.Where(t => Is(t, Shallows.Kind.Lily)).ToArray();
            var lily = lilies.First(t => t.at.x > 800 && lilies.Count(o => (o.at - t.at).sqrMagnitude < 6) > 6 && Bank(t.at, 3, 6.5f, -0.7f) != null).at;
            bank = Bank(lily, 3, 6.5f, -0.7f).Value;
            yield return Go(bank, lily);
            yield return See("3-lilies", lily);
            var along = Vector3.Cross(lily - bank, Vector3.up).normalized;
            boat.Lay(new Pose(new Vector3(lily.x, 0, lily.z), Quaternion.LookRotation(along)));
            yield return Wait(1.5f);
            yield return See("4-boat-among-lilies", lily);
            Expect((boat.transform.position - lily).magnitude < 1.5f, $"the boat lies there, {(boat.transform.position - lily).magnitude:0.0} m off");
            boat.Lay(new Pose(new Vector3(lily.x, 0, lily.z) + along * 5, Quaternion.LookRotation(along)));
            yield return Wait(1.5f);
            yield return See("5-after-the-boat", lily);
            boat.Lay(boat.home);
        }

        IEnumerator InSight()
        {
            StartCoroutine(Guard());
            var day = FindAnyObjectByType<Day>();
            var life = Life;
            var holding = life.Get<Holding>();
            var angler = On<Angler>();
            angler.bot = true;
            day.Show(24 + 8);
            yield return Wait(0.5f);

            var weed = FindAnyObjectByType<Shallows>().stands.Where(t => t.at.x > 800 && life.Depth(t.at) is > 0.88f and < 1.4f).Select(t => t.at).First(p => Bank(p, 6, 9, -0.1f) != null);
            var bank = Bank(weed, 6, 9, -0.1f).Value;
            var home = new Vector3(weed.x, 0, weed.z);
            yield return Go(bank, home);
            yield return Wait(1);
            var who = Species.Of("붕어");
            var way = (home - bank).normalized;
            foreach (var old in holding.groups.Where(o => (o.home - home).magnitude < 8).ToArray()) Log($"already there: {old.who.name} x{old.fish.Count}");
            var g = holding.Put(who, Waters.Lake, home, 0, way);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.6f - 0.1f * i, who.pull * 0.5f);
            yield return Wait(2);
            for (int i = 0; i < 2; i++) { yield return See($"1-nosing-{i}", g.fish[0].at, 35); yield return Wait(1.5f); }
            Expect(g.fish.All(f => f.Seen && f.doing == Holding.Doing.Idle), "they bear a still watcher");

            float begun = Time.time;
            var body = On<CharacterController>();
            while (Time.time - begun < 4 && !g.fish.Exists(f => f.doing == Holding.Doing.Bolt)) { body.Move(way * (2.4f * Time.deltaTime)); yield return null; }
            var fleeing = g.fish.Find(f => f.doing == Holding.Doing.Bolt);
            Expect(fleeing != null, $"walking up frightens them at {(home - player.transform.position).magnitude:0.0} m");
            if (fleeing != null) { Look(fleeing.at); yield return Wait(0.15f); yield return See("2-fleeing", fleeing.at); yield return Wait(0.25f); yield return See("2-fleeing-later", fleeing.at); }
            yield return Go(bank, home);
            g.back = life.Now + 5;
            yield return Wait(13);
            Expect(g.fish.All(f => f.Seen), "they come back");
            yield return See("3-back", g.fish[0].at, 35);

            // The trout of the brook, where the table and the pools put it.
            var run = Brook.Down;
            var pool = run.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
            int at = System.Array.FindIndex(run, n => n.s >= pool.s) + 14;
            yield return Go(new(run[at].at.x - run[at].along.y * (run[at].half + 0.8f), 0, run[at].at.y + run[at].along.x * (run[at].half + 0.8f)), new(pool.at.x, pool.level, pool.at.y));
            yield return Wait(1.5f);
            var trout = holding.groups.Find(o => o.habit == Habit.Current);
            Log(trout != null ? $"a trout was there by itself, {trout.fish[0].kg:0.00} kg" : "no trout there by itself, one is put in");
            if (trout == null) { trout = holding.Put(Species.Of("산천어"), Waters.Stream, new(pool.at.x, pool.level - pool.deep * 0.5f, pool.at.y), pool.level, -new Vector3(pool.along.x, 0, pool.along.y)); holding.Join(trout, 0.25f, 3); }
            Look(trout.fish[0].at); yield return Wait(1);
            Expect(trout.fish.Count > 0 && trout.fish[0].Seen, "a trout holds in the brook");
            yield return See("4-brook-trout", trout.fish[0].at, 30);

            // Smelt off the island in the morning.
            day.Show(24 + 7);
            var isle = new Vector3(Island.Centre.x, 0, Island.Centre.y);
            var rock = Enumerable.Range(0, 36).SelectMany(a => Enumerable.Range(8, 50).Select(d => isle + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * d)).First(p => life.GroundAt(p) is > 0 and < 0.8f && life.Depth(p + (p - isle).normalized * 6) > 2.6f);
            var out_ = (rock - isle).normalized;
            yield return Go(rock, rock + out_ * 8);
            var shoal = life.Get<Smelt>();
            shoal.Settle(rock + out_ * 6);
            yield return Wait(2.5f);
            var mid = shoal.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / Mathf.Max(1, shoal.fish.Count);
            Look(mid); yield return Wait(0.3f);
            Expect(shoal.fish.Count > 20, $"{shoal.fish.Count} smelt");
            yield return See("5-smelt", mid, 40);

            // One of the crucians on the hook, with what time is left.
            day.Show(24 + 7.5f);
            yield return Go(bank, home);
            if (!holding.groups.Contains(g)) { g = holding.Put(who, Waters.Lake, home, 0, way); for (int i = 0; i < 3; i++) holding.Join(g, 0.6f - 0.1f * i, who.pull * 0.5f); }
            int had = Angler.Catches.Count;
            float hold = 0.25f, lies = 0, far = new Vector2(home.x - bank.x, home.z - bank.z).magnitude + 3;
            bool looked = false, took = false;
            while (Angler.Catches.Count == had && Time.realtimeSinceStartup < 140)
            {
                var sim = angler.Sim;
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    yield return null; yield return null; angler.Reel = false; yield return Wait(0.5f);
                    angler.Hold = true; yield return Wait(hold); angler.Hold = false; yield return Wait(3);
                    var f = angler.Sim.FloatPosition; float off = new Vector2(f.x - bank.x, f.z - bank.z).magnitude;
                    Log($"float {off:0.0} m out of {far:0.0}");
                    hold = Mathf.Clamp(hold + (far - off) * 0.03f, 0.13f, 1); lies = 0;
                    continue;
                }
                lies += Time.deltaTime;
                var near = g.fish.Find(f => f.doing == Holding.Doing.Look);
                if (near != null && !looked) { looked = true; Look(near.at); yield return null; yield return See("6-looking", near.at, 35); }
                if (sim.Fish == FishState.Taking) { if (!took) { took = true; Look(sim.FishPosition); yield return Wait(0.7f); yield return See("7-take", sim.FishPosition, 35); } angler.Hold = true; yield return null; yield return null; angler.Hold = false; }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && lies > 35;
                yield return null;
            }
            angler.Reel = false;
            Log(Angler.Catches.Count > had ? $"landed {Angler.Catches[^1].kind} {Angler.Catches[^1].kg:0.00} kg" : "none landed in the time that was left");
        }
    }
}
