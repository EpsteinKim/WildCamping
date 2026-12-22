using System.Collections;
using System.Linq;
using UnityEngine;

/// Stages of `-campcheck`: `shallows` walks into the reeds and lays the boat among the lilies, `holding` looks at the fish one can see, frightens them and catches one. Tools/check_shallows.sh
/// Every picture first makes sure that the eye is the player's and that what it is about is in view, so the title or a fall cannot pass for a result.
public static partial class CampLifePlay
{
    /// Nothing solid and no reeds between the eye and something in the water.
    public static bool Sees(Vector3 eye, Vector3 thing) => !(Physics.Linecast(eye, thing + Vector3.up * 0.1f, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider is not CharacterController) && Shallows.Open(eye, thing);

    /// No lily pads over it.
    public static bool Uncovered(Vector3 thing) => !Shallows.Shaded(thing) && !Shallows.Shaded(thing + Vector3.right) && !Shallows.Shaded(thing + Vector3.left) && !Shallows.Shaded(thing + Vector3.forward) && !Shallows.Shaded(thing + Vector3.back);

    /// Where to stand, nearest first, to look at something in the water; wading down to `deepest`.
    public static Vector3? Sight(Wildlife life, Vector3 thing, float near, float far, float deepest)
    {
        float level = Brook.Level(thing) is var stream && float.IsNaN(stream) ? Wildlife.Still(thing) : stream;
        for (float d = near; d < far; d += 0.5f)
            for (int a = 0; a < 36; a++)
            {
                var p = thing + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * d;
                p.y = life.GroundAt(p);
                if (p.y > level + deepest && p.y < level + 2.5f && Sees(p + Vector3.up * 1.65f, thing) && !Physics.CheckSphere(p + Vector3.up * 1.1f, 0.45f)) return p;
            }
        return null;
    }

    /// On the island's shore, and the smelt before it.
    public static (Vector3 stand, Vector3 smelt) SmeltStand(Wildlife life, Vector3 isle)
    {
        for (float d = 18; d < 60; d += 1)
            for (int a = 0; a < 36; a++)
            {
                var p = isle + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * d;
                if (life.Depth(p) is < 2.6f or > 8) continue;
                p.y = -0.35f;
                if (Sight(life, p, 3.5f, 8, -0.6f) is { } stand) return (stand, p);
            }
        throw new System.Exception("no stand for the smelt");
    }

    partial class Runner
    {
        Wildlife Life => FindAnyObjectByType<Wildlife>();

        /// `about` is what the picture is to show.
        IEnumerator See(string name, Vector3 about, float lens = 0, bool fish = false)
        {
            var cam = Camera.main;
            float was = cam.fieldOfView;
            if (lens > 0) { cam.fieldOfView = lens; yield return Wait(0.5f); }
            var view = cam.WorldToViewportPoint(about);
            float off = Vector3.Distance(Eye.position, player.transform.position + Vector3.up * 1.65f);
            Expect(On<Walker>().enabled && off < 0.5f, $"{name}: the eye is the player's, {off:0.00} m off, walking {On<Walker>().enabled}");
            Expect(view.z is > 0 and < 30 && view.x is > 0.05f and < 0.95f && view.y is > 0.05f and < 0.95f, $"{name}: in view at {view}");
            if (fish) Expect(Sees(Eye.position, about), $"{name}: nothing stands between");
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

            var weed = FindAnyObjectByType<Shallows>().stands.Where(t => t.at.x > 800 && life.Depth(t.at) is > 0.88f and < 1.4f).Select(t => t.at).First(p => Uncovered(p) && Sight(life, new Vector3(p.x, -0.5f, p.z), 3.5f, 5.5f, -0.7f) != null);
            var bank = Sight(life, new Vector3(weed.x, -0.5f, weed.z), 3.5f, 5.5f, -0.7f).Value;
            var home = new Vector3(weed.x, 0, weed.z);
            yield return Go(bank, home);
            yield return Wait(1);
            var who = Species.Of("붕어");
            var way = (home - bank).normalized;
            foreach (var old in holding.groups.Where(o => (o.home - home).magnitude < 8).ToArray()) Log($"already there: {old.who.name} x{old.fish.Count}");
            var g = holding.Put(who, Waters.Lake, home, 0, way);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.6f - 0.1f * i, who.pull * 0.5f);
            yield return Wait(2);
            for (int i = 0; i < 2; i++) { yield return See($"1-nosing-{i}", g.fish[0].at, 30, true); yield return Wait(1.5f); }
            Expect(g.fish.All(f => f.Seen && f.doing == Holding.Doing.Idle), "they bear a still watcher");

            float begun = Time.time;
            var body = On<CharacterController>();
            while (Time.time - begun < 4 && !g.fish.Exists(f => f.doing == Holding.Doing.Bolt)) { body.Move(way * (2.4f * Time.deltaTime)); yield return null; }
            var fleeing = g.fish.Find(f => f.doing == Holding.Doing.Bolt);
            Expect(fleeing != null, $"walking up frightens them at {(home - player.transform.position).magnitude:0.0} m");
            if (fleeing != null) { Look(fleeing.at); yield return Wait(0.15f); yield return See("2-fleeing", fleeing.at, 0, true); yield return Wait(0.25f); yield return See("2-fleeing-later", fleeing.at); }
            yield return Go(bank, home);
            g.back = life.Now + 5;
            yield return Wait(13);
            Expect(g.fish.All(f => f.Seen), "they come back");
            yield return See("3-back", g.fish[0].at, 30, true);

            // The trout of the brook, where the table and the pools put it.
            var run = Brook.Down;
            var pool = run.Where(n => n.half > 1.5f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
            var lane = new Vector3(pool.at.x, pool.level - pool.deep * 0.35f, pool.at.y);
            yield return Go(Sight(life, lane, 4.5f, 9, -0.2f).Value, lane);
            yield return Wait(1.5f);
            var trout = holding.groups.Find(o => o.habit == Habit.Current);
            Log(trout != null ? $"a trout was there by itself, {trout.fish[0].kg:0.00} kg" : "no trout there by itself, one is put in");
            if (trout == null) { trout = holding.Put(Species.Of("산천어"), Waters.Stream, lane, pool.level, -new Vector3(pool.along.x, 0, pool.along.y)); holding.Join(trout, 0.25f, 3); }
            Look(trout.fish[0].at); yield return Wait(1);
            Expect(trout.fish.Count > 0 && trout.fish[0].Seen, "a trout holds in the brook");
            yield return See("4-brook-trout", trout.fish[0].at, 18, true);

            // Smelt off the island in the morning.
            day.Show(24 + 7);
            var isle = new Vector3(Island.Centre.x, 0, Island.Centre.y);
            var (stand, off_) = SmeltStand(life, isle);
            yield return Go(stand, off_);
            var shoal = life.Get<Smelt>();
            shoal.Settle(off_);
            yield return Wait(2.5f);
            var mid = shoal.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / Mathf.Max(1, shoal.fish.Count);
            Look(mid); yield return Wait(0.3f);
            Expect(shoal.fish.Count > 20, $"{shoal.fish.Count} smelt");
            yield return See("5-smelt", mid, 40, true);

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
                if (near != null && !looked) { looked = true; Look(near.at); yield return null; yield return See("6-looking", near.at, 30, true); }
                if (sim.Fish == FishState.Taking) { if (!took) { took = true; Look(sim.FishPosition); yield return Wait(0.7f); yield return See("7-take", sim.FishPosition, 35); } angler.Hold = true; yield return null; yield return null; angler.Hold = false; }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && lies > 35;
                yield return null;
            }
            angler.Reel = false;
            Expect(looked || took, "one of them comes to the bait");
            Log(Angler.Catches.Count > had ? $"landed {Angler.Catches[^1].kind} {Angler.Catches[^1].kg:0.00} kg" : "none landed in the time that was left");
        }
    }
}
