using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// More stages of TacklePlay: what rarely happens by itself is brought about here, and from there on everything is the game's own.
public static partial class TacklePlay
{
    partial class Runner
    {
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        void Call(string name, params object[] with) => typeof(Angler).GetMethod(name, Hidden).Invoke(angler, with);

        /// A fish of that kind on the line at a place.
        void Bite(string kind, float kg, float strength, Vector3 at)
        {
            var who = Species.Of(kind);
            Call("Be", who, kg);
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, Hidden).SetValue(angler, true);
            angler.Sim.Carry(at, Eye.position, 0);
            Expect(angler.Sim.Hook(at, kg, strength, who.nature), $"{kind} {kg} kg on the {angler.Way}");
        }

        IEnumerator Turn(float to, float pitch, float seconds)
        {
            float from = player.transform.eulerAngles.y, was = player.GetComponent<Walker>().Pitch;
            for (float t = 0; t < 1; t += Time.deltaTime / seconds)
            {
                player.transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(from, to, t), 0);
                player.GetComponent<Walker>().Pitch = Mathf.Lerp(was, pitch, t);
                yield return null;
            }
        }

        IEnumerator Cast(float load) { angler.Hold = true; yield return Wait(load); angler.Hold = false; }

        IEnumerator Afloat()
        {
            FindAnyObjectByType<Day>().Show(17);
            var boat = FindAnyObjectByType<Boat>();
            var out_ = boat.home.rotation * Vector3.forward;
            boat.Lay(new Pose(boat.home.position + out_ * 45, boat.home.rotation));
            boat.Crewed = true;
            yield return Wait(2);
            Expect(Rower.Under, "sits in the boat");
            float yaw = boat.Sim.Yaw;
            yield return Turn(yaw + 70, 4, 1);
            yield return TakeUp(Tackle.Fly);
            yield return Cast(true);
            var cast = (FlyLine)Of("cast");
            Log($"fly {Vector3.Distance(cast.Fly, player.transform.position):0.0} m out, wet {cast.Wet}, drag {Of("drag"):0.00}");
            Expect(cast.Wet && (cast.Fly - player.transform.position).magnitude > 6, "a fly cast from the thwart lands on the water");
            yield return Turn(yaw + 70, 40, 0.6f); yield return Shot("boat-20-line-over-rail");
            for (int i = 0; i < line0.positionCount; i++) { var p = line0.GetPosition(i); if (i > 0 && boat.Round(p) != p) { Expect(false, $"the line runs through the hull at {p - boat.Sim.At}"); break; } }

            angler.Reel = true; yield return Wait(6); angler.Reel = false;
            yield return TakeUp(Tackle.Lure);
            yield return Turn(yaw + 60, 5, 0.6f);
            yield return Cast(1); yield return Wait(5);
            angler.Reel = true; yield return Wait(0.15f); angler.Reel = false;
            var start = boat.Sim.At; float fastest = 0; bool trailed = false;
            yield return Wait(4); // what the reel did is over
            for (float t = 0; t < 9; t += Time.deltaTime) { fastest = Mathf.Max(fastest, (float)Of("moving")); typeof(Angler).GetField("patience", Hidden).SetValue(angler, 99f); if (t > 6 && !trailed) { trailed = true; yield return Shot("boat-29-trail"); } yield return null; }
            Log($"drifted {(boat.Sim.At - start).magnitude:0.0} m, wind {Wind.Force:0.0}, the lure trails with up to {fastest:0.00} m/s at {angler.Sim.FloatPosition.y:0.0} m, line {angler.Sim.LineLength:0.0} m");
            yield return Shot("boat-30-trail");
            Call("Lose");

            var side = Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward;
            Bite("무지개송어", 1.9f, 15, boat.Sim.At + side * 3.5f + Vector3.down * 0.8f);
            float barred = 0, begun = Time.time; int crossings = 0; bool was = false, shown = false;
            while (angler.Sim.Fish == FishState.Hooked && Time.time - begun < 55)
            {
                bool now = angler.Sim.Barred;
                if (now && !was) crossings++;
                if (now && !shown) { shown = true; yield return Shot("boat-40-under"); }
                was = now;
                if (now)
                {
                    barred += Time.deltaTime;
                    // As one would: turn to the side it is on, and give line.
                    var to = angler.Sim.FishPosition - Eye.position;
                    player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, Quaternion.Euler(0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0), 80 * Time.deltaTime);
                }
                angler.Reel = angler.Sim.Tension < (now ? 3 : 8);
                yield return null;
            }
            angler.Reel = false;
            Log($"went under {crossings} times, {barred:0.0} s in all, then {angler.Sim.Fish}");
            Expect(angler.Sim.Fish == FishState.Landed, "landed over the gunwale");
            if (angler.Sim.Fish != FishState.Landed) yield break;
            yield return Wait(0.5f); yield return Shot("boat-50-over-rail"); yield return Wait(0.5f); yield return Shot("boat-51-over-rail"); yield return Wait(2); yield return Shot("boat-52-held");
            angler.Reel = true; yield return null; yield return null; angler.Reel = false;
            Expect(angler.Kneeling, "let go beside the boat");
            for (int i = 0; i < 4; i++) { yield return Wait(1.8f); yield return Shot("boat-6" + i + "-release"); }
            while (angler.Kneeling) yield return null;
            Expect(Rower.Under && angler.Idle, "sits again, rod in hand");
        }

        LineRenderer line0 => (LineRenderer)Of("line");

        IEnumerator Snagged()
        {
            FindAnyObjectByType<Day>().Show(15);
            // A trunk that stands in the water, and a shore from which it can be reached.
            var bay = new Vector3(Sites.Bay.x, 0, Sites.Bay.y);
            Collider trunk = null; Vector3 stand = default;
            foreach (var c in Physics.OverlapSphere(bay, 90, ~0, QueryTriggerInteraction.Ignore).Where(c => c is not (TerrainCollider or CharacterController) && Ground(c.bounds.center) < -0.9f && c.bounds.max.y > 0.5f && c.bounds.size.x < 3))
            {
                for (int a = 0; a < 24 && !trunk; a++)
                {
                    var p = c.bounds.center + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * 12;
                    if (Ground(p) is > -0.3f and < 0.5f) (trunk, stand) = (c, p);
                }
                if (trunk) break;
            }
            Expect(trunk, "a trunk in the water within reach" + (trunk ? ": " + trunk.name : ""));
            if (!trunk) yield break;
            yield return Go(stand, trunk.bounds.center);
            yield return TakeUp(Tackle.Lure);
            Vector3 Beside()
            {
                var from = Eye.position; var to = trunk.bounds.center; to.y = -0.5f;
                var way = (to - from); way.y = 0;
                for (float far = way.magnitude + 2; far > 1; far -= 0.02f) { var p = from + way.normalized * far; p.y = -0.5f; if (Physics.CheckSphere(p, 0.085f, ~0, QueryTriggerInteraction.Ignore) && Physics.OverlapSphere(p, 0.085f).Contains(trunk)) return p; }
                return to;
            }
            IEnumerator Hang()
            {
                // The lure is jiggled at least 0.15 m/s on average beside the trunk: slower, nothing catches it.
                yield return Cast(0.5f); yield return Wait(3);
                for (float t = 0; t < 10 && !angler.Sim.Stuck; t += Time.deltaTime) { angler.Reel = true; angler.Sim.Carry(Beside() + Eye.right * Mathf.Sin(t * 5) * 0.08f, (Vector3)Of("tip"), 0); yield return null; }
                angler.Reel = false;
                Expect(angler.Sim.Stuck && !angler.Bare, "the trunk holds the lure: " + angler.Note);
                typeof(Angler).GetField("hold", Hidden).SetValue(angler, Enum.ToObject(typeof(Angler).GetNestedType("Grab", Hidden), 0)); // wood, whatever grows beside it
            }
            yield return Hang();
            yield return Wait(0.4f); yield return Shot("snag-10-held");
            angler.Reel = true; for (float t = 0; t < 10 && angler.Sim.Stuck && angler.Sim.Tension < 12.5f; t += Time.deltaTime) yield return null;
            yield return Shot("snag-11-hauled"); Log($"hauled to {angler.Sim.Tension:0.0} N: {angler.Note}"); angler.Reel = false;
            yield return Wait(0.6f); Log($"let go again {angler.Sim.Tension:0.0} N");
            int twitches = 0;
            while (angler.Sim.Stuck && twitches < 40) { twitches++; yield return Click(); if (twitches == 1) yield return Shot("snag-12-shake"); yield return Wait(0.35f); }
            Expect(!angler.Sim.Stuck, $"shaken free after {twitches} twitches");
            yield return Bring();

            // Round to the other side.
            yield return Hang();
            var around = angler.Sim.FloatPosition; bool freed = false; // round what holds the lure: it may be weed some way from the trunk
            for (int a = 1; a < 26 && !freed; a++)
            {
                var off = Quaternion.Euler(0, a * 4, 0) * Vector3.ProjectOnPlane(stand - around, Vector3.up);
                var p = around + off; p.y = Mathf.Max(Ground(p), -0.6f) + 0.05f;
                player.GetComponent<Walker>().enabled = player.GetComponent<CharacterController>().enabled = false; player.transform.position = p; Look(around);
                // A slack line frees nothing: take it in until it pulls, then stop.
                angler.Reel = a * 4 >= 48; // nearer round it holds whatever: no need to wait on it there
                for (float t = 0; t < 8 && angler.Reel && angler.Sim.Stuck && angler.Sim.Tension < 3; t += Time.deltaTime) yield return null;
                angler.Reel = false;
                if (a * 4 >= 48) Log($"  {a * 4} degrees round: tension {angler.Sim.Tension:0.0} N, stuck {angler.Sim.Stuck}, line {angler.Sim.LineLength:0.0}, lure {angler.Sim.FloatPosition - around}");
                yield return Wait(0.15f);
                if (angler.Bare) { Expect(false, $"the line broke instead, {a * 4} degrees round: {angler.Note}"); break; }
                freed = !angler.Sim.Stuck;
                if (freed) Expect(true, $"came free {a * 4} degrees round: {angler.Note}");
            }
            player.GetComponent<Walker>().enabled = player.GetComponent<CharacterController>().enabled = true;
            Expect(freed, "pulled from another side it comes free");
            yield return Go(stand, trunk.bounds.center);
            yield return Bring();

            yield return Hang();
            angler.Reel = true; float long_ = 0;
            for (float t = 0; t < 30 && !angler.Sim.LineBroken; t += Time.deltaTime) { if (angler.Sim.Tension > 1) long_ += Time.deltaTime; yield return null; }
            angler.Reel = false;
            yield return Shot("snag-20-broken");
            Expect(angler.Bare && long_ > 3, $"the line broke after {long_:0.0} s of pulling, not at once: {angler.Note}");
            yield return Wait(3.5f);
            yield return Click(); yield return Wait(0.5f); yield return Shot("snag-21-bare"); Log("a click now says: " + angler.Note);
            Save.Write(); Save.Continue(); yield return Wait(0.5f);
            Expect(angler.Bare && angler.Way == Tackle.Lure, "the loss is in the save");
            var rods = player.GetComponent<Rods>();
            yield return Wait(0.5f);
            Expect(rods.lures.All(l => l.activeSelf), "both lures hang at the rest");
            var rest = GameObject.Find("Rod rest").transform;
            yield return Go(rest.position - rest.forward * 1.2f + rest.right * -0.4f, rods.lures[1].transform.position);
            yield return Shot("snag-30-rest"); yield return Use(); yield return Wait(1.6f);
            Expect(!angler.Bare && angler.Wooden, "a new lure on the line"); yield return Shot("snag-31-new");

            // Reeds.
            var shallows = FindAnyObjectByType<Shallows>();
            var reed = shallows.stands.Where(s => shallows.plants[s.plant].kind == Shallows.Kind.Reed && Ground(s.at) < -0.5f).OrderByDescending(s => Shallows.At(s.at).weeds).First();
            for (int a = 0; a < 24; a++) { var p = reed.at + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * 8; if (Ground(p) is > -0.4f and < 0.6f) { stand = p; break; } }
            yield return Go(stand, reed.at);
            yield return Cast(0.4f); yield return Wait(2.5f);
            for (float t = 0; t < 15 && !angler.Sim.Stuck; t += Time.deltaTime) { angler.Reel = true; angler.Sim.Carry(reed.at + new Vector3(Mathf.Sin(t * 4) * 0.2f, -0.2f - reed.at.y, 0), (Vector3)Of("tip"), 0); yield return null; }
            Expect(angler.Sim.Stuck, "the reeds hold it: " + angler.Note);
            yield return Wait(0.8f); yield return Shot("snag-40-reeds");
            for (float t = 0; t < 25 && angler.Sim.Stuck; t += Time.deltaTime) yield return null;
            angler.Reel = false;
            Expect(!angler.Sim.Stuck && !angler.Sim.LineBroken, "a steady pull tears it out: " + angler.Note);
        }

        IEnumerator Bring()
        {
            // Caught again on the way in: stop reeling and twitch, as the hint says; hauling on would break the line.
            for (float t = 0; t < 20 && angler.Sim.LineLength > 0.6f && !angler.Bare; t += Time.deltaTime)
            {
                angler.Reel = !angler.Sim.Stuck;
                if (angler.Sim.Stuck) { yield return Click(); yield return Wait(0.3f); t += 0.3f; }
                yield return null;
            }
            angler.Reel = false; yield return Wait(0.4f);
        }

        IEnumerator Release()
        {
            FindAnyObjectByType<Day>().Show(16);
            var edge = player.transform.position;
            while (Ground(edge) > -0.22f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 0.5f, 0));
            foreach (var (to, kind, kg) in new[] { (Tackle.Fly, "무지개송어", 0.45f), (Tackle.Lure, "무지개송어", 0.5f), (Tackle.Lure, "쏘가리", 2.1f) })
            {
                if (angler.Way != to) yield return TakeUp(to);
                while (!angler.Idle) yield return null;
                string name = $"{to}-{kg}";
                Bite(kind, kg, 3, edge + new Vector3(-5, -0.5f, 0));
                float begun = Time.time;
                while (angler.Sim.Fish == FishState.Hooked && Time.time - begun < 30) { angler.Reel = angler.Sim.Tension < 8; yield return null; }
                angler.Reel = false;
                Expect(angler.Sim.Fish == FishState.Landed, name + " landed");
                if (angler.Sim.Fish != FishState.Landed) continue;
                yield return Wait(2.4f); yield return Shot(name + "-1-held");
                angler.Reel = true; yield return null; yield return null; angler.Reel = false;
                Expect(angler.Kneeling, name + " let go");
                foreach (float wait in new[] { 1.5f, 0.9f, 1.5f, 1.2f }) { yield return Wait(wait); yield return Shot($"{name}-2-{Time.frameCount}"); }
                while (angler.Kneeling) yield return null;
                yield return Wait(0.5f); yield return Shot(name + "-3-after");
                Expect(angler.Idle && !angler.Bare && Angler.Catches[^1].released, name + " gone, rod ready");
            }
        }

        IEnumerator Risings()
        {
            FindAnyObjectByType<Day>().Show(18.4f);
            var edge = player.transform.position;
            while (Ground(edge) > -0.1f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 0.2f, 0));
            var risers = FindAnyObjectByType<Wildlife>().Get<Risers>();
            foreach (var (kind, kg, hour) in new[] { ("무지개송어", 0.35f, 18.4f), ("무지개송어", 1.4f, 18.4f), ("무지개송어", 1.8f, 13f), ("피라미", 0.06f, 13f), ("잉어", 4f, 14f), (Species.Catfish, 1.5f, 18.4f), ("쏘가리", 1.2f, 18.4f), (Species.Taimen, 6.5f, 19f) })
            {
                FindAnyObjectByType<Day>().Show(hour);
                yield return Wait(0.3f);
                var at = edge + new Vector3(kind == Species.Taimen ? -14 : -7.5f, 0, 0); at.y = 0;
                var how = Rises.Of(Species.Of(kind), kg, Save.Clock());
                Log($"{kind} {kg} kg at {hour}: {how}");
                var cam = Camera.main;
                var walker = player.GetComponent<Walker>();
                var (turn, was) = (cam.transform.localRotation, cam.fieldOfView);
                // Through a longer lens for judging the body, then once more as the eye sees it.
                foreach (bool near in new[] { true, false })
                {
                    walker.enabled = !near;
                    if (near) (cam.transform.rotation, cam.fieldOfView) = (Quaternion.LookRotation(at - cam.transform.position), 16);
                    yield return Wait(0.2f);
                    float until = risers.Show(at, Species.Of(kind), kg);
                    yield return Wait(Mathf.Max(0, until - 0.05f));
                    foreach (float wait in near ? new[] { 0.12f, 0.3f, 0.6f } : new[] { 0.3f, 0.7f }) { yield return Wait(wait * (how is Rise.Splash or Rise.Pop ? 0.6f : 1)); yield return Shot($"rise-{how}-{kg}-{(near ? "near" : "eye")}-{wait}"); }
                    (cam.transform.localRotation, cam.fieldOfView) = (turn, was);
                    walker.enabled = true;
                    yield return Wait(1.4f);
                }
            }
        }

        /// Beside a pool of the brook in the evening: fish must rise there, where a fly would be taken.
        IEnumerator Reading()
        {
            FindAnyObjectByType<Day>().Show(17.5f);
            var pool = Brook.Down.Where(n => n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f).Skip(3).First();
            var bank = pool.at + new Vector2(-pool.along.y, pool.along.x) * (pool.half + 1.5f) - pool.along * 5;
            yield return Go(new Vector3(bank.x, 0, bank.y), new Vector3(pool.at.x, pool.level, pool.at.y));
            // Only watching: the rod put away, or its float would hang wherever the last stage left it (it lay on the grass, 2026-12-21).
            angler.enabled = false;
            var rises = FindAnyObjectByType<Wildlife>().Get<BrookRises>();
            int before = rises.Shown;
            for (float t = 0; t < 100; t += 0.5f)
            {
                int was = rises.Shown;
                yield return Wait(0.5f);
                if (rises.Shown > was && rises.Shown - before <= 3) { yield return Wait(0.6f); yield return Near($"reading-rise-{rises.Shown - before}", rises.Last, 25); Log($"rise {rises.Shown - before} at {rises.Last}, {Vector3.Distance(rises.Last, player.transform.position):0.0} m"); }
            }
            Expect(rises.Shown > before, $"{rises.Shown - before} rises in the brook in 100 s");
            angler.enabled = true;
        }
    }
}