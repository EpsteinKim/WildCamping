using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// `-soundcheck <folder> -new`: the three rods with fish of several weights, every mark a fish leaves on the water, brook, reeds and tarn, the hours round a rain, and the hot stone.
public static partial class SoundCheck
{
    partial class Runner
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        IEnumerator New()
        {
            yield return null;
            var cam = Camera.main;
            cam.cullingMask = 0; // drawn empty but left on: Trees, Lamp and Trickle follow Camera.main, which an off camera is not
            Application.targetFrameRate = -1;
            var player = FindAnyObjectByType<Walker>().gameObject;
            player.GetComponent<Walker>().enabled = false;
            FindAnyObjectByType<Music>().enabled = false;
            var body = player.GetComponent<CharacterController>();
            var angler = player.GetComponent<Angler>();
            var ambience = FindAnyObjectByType<Ambience>().gameObject;
            // FishWater sits on that object: switching it off silenced every fish. Mute its loops instead.
            // The animals' calls and the birds' songs go off now and then and would be heard among the tackle.
            var animals = FindAnyObjectByType<AnimalSounds>();
            var wild = FindAnyObjectByType<Wildlife>();
            void Quiet(bool on)
            {
                foreach (var s in ambience.GetComponentsInChildren<AudioSource>(true)) s.mute = on;
                foreach (var b in ambience.GetComponents<MonoBehaviour>()) if (b is not FishWater) b.enabled = !on;
                animals.enabled = !on;
                wild.enabled = !on; // Risers say their rises to FishWater straight, past AnimalSounds

            }
            var day = FindAnyObjectByType<Day>();
            var ground = angler.ground;
            var home = player.transform.position;
            angler.bot = true;
            float High(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
            void Put(Vector3 p) { body.enabled = false; p.y = High(p) + 0.05f; player.transform.position = p; body.enabled = true; }
            void Expect(bool good, string what) => report.WriteLine((good ? "ok    " : "WRONG ") + what);
            int Times(string start) => heard.Where(h => h.Key.StartsWith(start)).Sum(h => h.Value.times);
            float Loudest(string start) => heard.Where(h => h.Key.StartsWith(start)).Select(h => h.Value.loudest).DefaultIfEmpty(0).Max();
            void Set(string field, object to) => typeof(Angler).GetField(field, Hidden).SetValue(angler, to);
            void Raise(TackleSound what, Vector3 at) => ((Action<TackleSound, Vector3>)typeof(Angler).GetField("Did", Hidden).GetValue(angler))?.Invoke(what, at);

            // --- fly
            var edge = home;
            while (High(edge) > -0.6f) edge.x -= 0.5f;
            Quiet(true);
            angler.enabled = false; Put(edge); player.transform.rotation = Quaternion.Euler(0, -90, 0);
            yield return For(0.5f);
            angler.enabled = true;
            angler.TakeUp(Tackle.Fly, true);
            yield return For(1.5f);
            var air = player.GetComponentsInChildren<AudioSource>().First(s => s.name == "Fly line in the air");
            Open();
            string trace = "";
            float told = 0, shut = 0;
            void Trace() { if ((told -= Time.deltaTime) > 0) return; told = 0.1f; trace += $"{(angler.Hold ? "b" : "f")}{(air.isPlaying ? air.volume * 100 : 0):0}@{angler.transform.InverseTransformPoint(air.transform.position).z:0} "; if (air.volume < 0.03f) shut++; }
            for (int i = 0; i < 4; i++)
            {
                angler.Hold = true;
                for (float t = 0; t < 1.6f && !(t > 0.5f && angler.FlyCast.Straight > 0.82f); t += Time.deltaTime) { Trace(); yield return null; }
                angler.Hold = false;
                for (float t = 0; t < (i == 3 ? 2.5f : 1.6f) && !(i < 3 && t > 0.5f && angler.FlyCast.Straight > 0.82f); t += Time.deltaTime) { Trace(); yield return null; }
            }
            yield return For(2); angler.Reel = true; yield return For(2.6f); angler.Reel = false;
            angler.Hold = true; yield return For(0.8f); angler.Hold = false; yield return For(2);
            Expect(Times("tug") >= 3, $"tugs {Times("tug")} in five back casts");
            Expect(Times("pickup") >= 1 && Times("flydown") >= 1 && Times("strip") >= 2, $"off the water {Times("pickup")}, down {Times("flydown")}, strips {Times("strip")}");
            Expect(Times("slack") + Times("nibble") + Times("cast") == 0, "nothing of the float's");
            Expect(shut > 3, $"the air falls silent between strokes ({shut / 10:0.0} s). volume@metres ahead: {trace}");
            Close("new-fly-casting");

            // --- fish of three weights, on the fly, the spoon and the minnow
            IEnumerator Fight(string name, string kind, float kg, float far, float seconds, bool hold)
            {
                var who = Species.Of(kind);
                var at = player.transform.position - Vector3.right * far;
                at.y = -0.6f;
                typeof(Angler).GetMethod("Be", Hidden).Invoke(angler, new object[] { who, kg });
                Set("thrown", true); Set("splashed", true); Set("deep", true);
                Open();
                Expect(angler.Sim.Hook(at, kg, who.might + (who.pull > 0 ? who.pull : 10) * kg, who.nature), name + " hooked");
                var sim = angler.Sim;
                if (hold) sim.Drag = 60;
                float most = 0, near = 0;
                yield return For(seconds, () => { if (angler.Sim != sim) return; angler.Reel = sim.Fish == FishState.Hooked && (hold || sim.Tension < 7.4f); most = Mathf.Max(most, sim.Tension); if ((sim.FishPosition - sim.Line[0]).magnitude < 6) near += Time.deltaTime; });
                angler.Reel = false;
                if (sim.Fish == FishState.Landed) { yield return For(6); Expect(Times("wriggle") >= 1 && Times("drop") >= 4, $"{name}: hanging from the line, twists {Times("wriggle")}, drips {Times("drop")}"); }
                report.WriteLine($"\n{name}: {kg} kg, ends {sim.Fish}, highest tension {most:0.0} N, {near:0} s near, burst {Times("burst")}, slap {Times("slap")}, bolt {Times("bolt")}, patter {Times("patter")}, thrash {Times("thrash")}");
                Expect(Times("burst") + Times("slap") + Times("patter") + Times("thrash") > 0, name + ": the fish is heard in the water");
                if (kg < 0.12f) Expect(Times("slap") == 0, name + ": no slap for a small fish");
                if (kg > 1.2f) Expect(Times("patter") == 0 && Times("slap") > 0, name + ": a large fish slaps and never patters"); // its leap out is a burst, its fall back the slap
                Close(name);
                typeof(Angler).GetMethod("NewRig", Hidden).Invoke(angler, null);
                yield return For(1);
            }
            yield return Fight("new-fight-fly", "무지개송어", 0.45f, 8, 16, false);
            angler.TakeUp(Tackle.Lure, true);
            yield return For(1);
            foreach (bool wooden in new[] { false, true })
            {
                angler.TakeUp(Tackle.Lure, true, wooden);
                yield return For(1);
                Open();
                angler.Hold = true; yield return For(1.1f); angler.Hold = false; yield return For(5);
                Set("patience", 99f);
                angler.Reel = true; yield return For(4); angler.Reel = false; yield return For(1);
                Expect(Times(wooden ? "minnow" : "spoon") == 1 && Times("plop") == 0, "its own splash");
                Expect(Loudest("throb") > 0.05f, $"beats in the rod, {Loudest("throb"):0.00}");
                Expect(Times("drag") == 0, "no drag while it sinks");
                Raise(TackleSound.Bump, angler.Sim.FloatPosition); yield return For(1);
                Raise(TackleSound.Take, angler.Sim.FloatPosition); yield return For(1);
                // Caught on the ground in the line's own direction, so that Snags does not let it slip out at once.
                var (tip, lure) = (angler.Sim.Line[0], angler.Sim.FloatPosition);
                Set("hold", Enum.Parse(typeof(Angler).GetField("hold", Hidden).FieldType, "Ground"));
                Set("caughtWay", new Vector3(tip.x - lure.x, 0, tip.z - lure.z));
                angler.Sim.Stuck = true; Raise(TackleSound.Snag, angler.Sim.FloatPosition); yield return For(1.2f);
                Raise(TackleSound.Snag, angler.Sim.Line[0]); yield return For(0.8f);
                Raise(TackleSound.Change, angler.Sim.Line[0]); angler.Sim.Stuck = false; yield return For(1.2f);
                Raise(TackleSound.Change, angler.Sim.Line[0]); yield return For(1);
                Expect(Times("knock") == 2 && Times("snag") == 1 && Times("shake") == 1 && Times("free") == 1 && Times("gear") == 1, $"knock {Times("knock")}, snag {Times("snag")}, shake {Times("shake")}, free {Times("free")}, gear {Times("gear")}");
                Close(wooden ? "new-minnow" : "new-spoon");
                typeof(Angler).GetMethod("NewRig", Hidden).Invoke(angler, null);
                yield return For(0.5f);
            }
            yield return Fight("new-fight-small", "피라미", 0.04f, 6, 6, false);
            yield return Fight("new-fight-large", "자치", 6.5f, 6, 22, false);
            yield return Fight("new-line-breaks", "자치", 6.5f, 9, 10, true);

            // --- every mark on the water, eight metres off, for a fish that makes such a mark
            angler.enabled = false;
            // What silence measures here, once the last of the tackle has settled, for the marks below.
            yield return For(2);
            Open(); yield return For(3); Close("new-silence"); double still = burst;
            Expect(order.Count == 0, $"silence holds no one-shot ({string.Join(", ", order)})");
            foreach (FishWater.Mark mark in Enum.GetValues(typeof(FishWater.Mark)))
            {
                float kg = mark switch { FishWater.Mark.Dimple => 0.05f, FishWater.Mark.Pop or FishWater.Mark.Patter => 0.05f, FishWater.Mark.Sip => 0.3f, FishWater.Mark.Slap => 5, FishWater.Mark.Swirl => 2, _ => 0.7f };
                Open();
                float off = mark == FishWater.Mark.Dimple ? 3 : 8; // a dimple is only heard close by
                for (int i = 0; i < 3; i++) { FishWater.Say(mark, cam.transform.position + cam.transform.forward * off, kg, 1); yield return For(1.6f); }
                string clip = mark.ToString().ToLower();
                int times = Times(clip);
                Close("new-mark-" + clip); double level = burst;
                Expect(times == 3 && level > still + 10, $"{clip}: {times} of 3, its loudest 50 ms {level - still:0} dB over those of silence");
            }

            // --- places
            Quiet(false);
            IEnumerator Stay(string name, Vector3 at, double hours, float seconds)
            {
                Put(at); day.Show(hours);
                yield return For(4);
                Open(); yield return For(seconds);
                report.WriteLine($"\n{name}: clock {Day.Clock:0.00}, gust {Wind.Gust(at):0.00}, force {Wind.Force:0.0}, rain {Weather.Now.Rain:0.00}, drip {Weather.Now.Drip:0.00}");
                Expect(Times("cast") == 0, $"{name}: wings {Times("wing")}, and no rod's whip for them");
                Close(name);
            }
            yield return Stay("new-place-shore", home, 17.8, 12);
            var shallows = FindAnyObjectByType<Shallows>();
            var reed = shallows.stands.Where(s => shallows.plants[s.plant].kind == Shallows.Kind.Reed).OrderBy(s => (s.at - home).sqrMagnitude).First().at;
            yield return Stay("new-place-reeds", reed + Vector3.right * 2, 13, 14);
            foreach (bool riffle in new[] { false, true })
            {
                var k = Brook.Down.Where(n => n.s is > 220 and < 420).OrderByDescending(n => riffle ? Waterside.Broken(n) - n.drop : -Waterside.Broken(n) + n.deep).First();
                var side = new Vector2(-k.along.y, k.along.x) * (k.half + 0.8f);
                yield return Stay(riffle ? "new-place-riffle" : "new-place-glide", new Vector3(k.at.x + side.x, 0, k.at.y + side.y), 13, 12);
                report.WriteLine($"  {k.deep:0.00} m deep, {k.pace:0.0} m/s, broken {Waterside.Broken(k):0.00}");
            }
            yield return Stay("new-place-tarn", new Vector3(-322, 0, 1783), 13, 16);

            // --- steps on a lying fir and on wet stones at the waterline
            var feet = player.GetComponent<Footsteps>();
            void Tread() => typeof(Footsteps).GetMethod("Step", Hidden).Invoke(feet, new object[] { 0.8f, 1f });
            var log = FindObjectsByType<CapsuleCollider>().Where(c => c.name.StartsWith("dead_fir")).OrderBy(c => (c.transform.position - home).sqrMagnitude).FirstOrDefault();
            if (log)
            {
                var top = log.ClosestPoint(log.bounds.center + Vector3.up * 5);
                body.enabled = false; player.transform.position = top + Vector3.up * 0.02f; body.enabled = true;
                yield return For(0.5f);
                Open(); for (int i = 0; i < 3; i++) { Tread(); yield return For(0.5f); }
                Expect(Times("log") == 3 && Times("forest") == 0, $"on a lying fir: log {Times("log")}, forest {Times("forest")}");
                Close("new-steps-log");
            }
            var shoreline = home;
            for (int i = 0; i < 400; i++, shoreline.x -= 0.1f) { float d = WaterLevel.Still(shoreline) - High(shoreline); if (d is > -0.25f and < -0.1f) break; }
            Put(shoreline); yield return For(0.5f);
            Open(); for (int i = 0; i < 3; i++) { Tread(); yield return For(0.5f); }
            Expect(Times("water") == 3, $"wet stones at the waterline ({WaterLevel.Still(shoreline) - High(shoreline):0.00} m): water {Times("water")}, pebble {Times("pebble")}, grass {Times("grass")}");
            Close("new-steps-waterline");

            // --- a lit lantern by the water at night: its hiss, and moths falling on the water
            var lamp = player.GetComponent<Lantern>();
            var night = FindAnyObjectByType<NightWater>();
            if (lamp && night)
            {
                day.Show(23);
                // On the bank nearest the camp with water deep enough for Lamplight (0.2 m within 2.5 m, every 30 degrees).
                bool ByWater(Vector3 q)
                {
                    float lvl = Wildlife.Still(q), h = High(q);
                    if (h < lvl + 0.02f || h > lvl + 0.6f) return false;
                    for (int k = 0; k < 12; k++) if (High(q + Quaternion.Euler(0, k * 30, 0) * Vector3.forward * 2.5f) < lvl - 0.2f) return true;
                    return false;
                }
                var stand = home; float nearest = float.MaxValue;
                for (float x = -60; x <= 60; x += 0.5f) for (float z = -60; z <= 60; z += 0.5f)
                {
                    var q = home + new Vector3(x, 0, z);
                    if (x * x + z * z < nearest && ByWater(q)) (nearest, stand) = (x * x + z * z, q);
                }
                report.WriteLine($"lantern spot {Mathf.Sqrt(nearest):0.0} m from the camp");
                lamp.lantern.position = new Vector3(stand.x, High(stand) + 0.1f, stand.z);
                Put(stand + Vector3.right * 1.5f);
                typeof(Lantern).GetMethod("Light", Hidden).Invoke(lamp, new object[] { true });
                yield return For(1);
                Open();
                for (int i = 0; i < 6; i++) { typeof(NightWater).GetField("next", Hidden).SetValue(night, 0f); yield return For(4); }
                Expect(Lamplight.At.HasValue && Loudest("lantern") > 0.05f && Times("moth") >= 2, $"by the lantern at night (Lamplight {Lamplight.At.HasValue}): hiss {Loudest("lantern"):0.00}, moths on the water {Times("moth")}, dimples {Times("dimple")}, force {Wind.Force:0.0}");
                report.WriteLine($"lantern: busy {lamp.Busy}, lit {lamp.flame.enabled}, at {lamp.lantern.position}, water {Wildlife.Still(lamp.lantern.position):0.00}, ground there {High(lamp.lantern.position):0.00}, clock {Save.Clock() % 24:0.0}");
                Close("new-night-lantern");
                typeof(Lantern).GetMethod("Light", Hidden).Invoke(lamp, new object[] { false });
            }

            // --- where one stands at the fall, and the kinds of lake shore
            IEnumerator At(string name, Vector3 at, float seconds)
            {
                body.enabled = false; player.transform.position = at; body.enabled = true; day.Show(13);
                yield return For(4);
                Open(); yield return For(seconds);
                report.WriteLine($"\n{name}: gust {Wind.Gust(at):0.00}, force {Wind.Force:0.0}, at {at}");
                Close(name);
            }
            var behind = Brook.Place(0, 1.2f);
            yield return At("new-fall-behind", new Vector3(behind.x, Brook.Ledge(0) + 0.05f, behind.y), 10);
            var bank = Brook.Place(Brook.PoolWide + 1.5f, Brook.PoolOut);
            yield return At("new-fall-pool", new Vector3(bank.x, High(new Vector3(bank.x, 0, bank.y)) + 0.05f, bank.y), 10);
            var below = Brook.Place(0, 60);
            yield return At("new-fall-60m", new Vector3(below.x, High(new Vector3(below.x, 0, below.y)) + 0.05f, below.y), 10);
            // The steepest dry ground within two metres of the lake.
            var data = ground.terrainData;
            Vector3 rocky = home; float steepest = 0;
            for (float x = -1500; x < 1500; x += 8) for (float z = -1500; z < 1500; z += 8)
            {
                float d = Landscape.ShoreDistance(x, z);
                if (d is < 0.5f or > 2.5f) continue;
                var q = new Vector3(x, 0, z) - ground.transform.position;
                float st = data.GetSteepness(q.x / data.size.x, q.z / data.size.z);
                if (st > steepest) (steepest, rocky) = (st, new Vector3(x, 0, z));
            }
            report.WriteLine($"rock shore: {steepest:0} degrees at {rocky}");
            rocky.y = High(rocky) + 0.05f;
            yield return At("new-shore-rock", rocky, 12);
            Expect(Times("slap") >= 2 && Times("pebbles") == 0, $"rock shore: slaps {Times("slap")}, pebbles {Times("pebbles")}");
            yield return At("new-shore-camp", new Vector3(home.x, High(home) + 0.05f, home.z), 12);
            report.WriteLine($"camp shore: slaps {Times("slap")}, pebbles {Times("pebbles")}");

            // --- a deer's alarm, a moth at the lamp, the camera
            Put(home); yield return For(1);
            Open();
            Wildlife.Say(WildSound.DeerAlarm, home + new Vector3(40, 1, 25), 0.8f); yield return For(2);
            Wildlife.Say(WildSound.MothTap, cam.transform.position + cam.transform.forward * 1.5f, 0.5f); yield return For(1);
            Wildlife.Say(WildSound.SwallowCall, cam.transform.position + new Vector3(4, 5, 6), 0.8f); yield return For(1);
            var photo = player.GetComponent<PhotoCamera>();
            foreach (var e in new[] { "Raised", "Focused", "Shot", "Lowered" }) { ((Action)typeof(PhotoCamera).GetField(e, Hidden).GetValue(photo))?.Invoke(); yield return For(1); }
            Expect(Times("deer") == 1 && Times("moth") == 1 && Times("swallow") >= 1, $"deer {Times("deer")}, moth {Times("moth")}, swallow {Times("swallow")}");
            Expect(Times("shutter") == 1 && Times("advance") == 1 && Times("focus") == 1 && Times("strap") == 2, $"shutter {Times("shutter")}, advance {Times("advance")}, focus {Times("focus")}, strap {Times("strap")}");
            Close("new-deer-moth-camera");

            // --- unhooking, the climbing that had no sound, a rill's mouth
            Open();
            Raise(TackleSound.Unhook, cam.transform.position + cam.transform.forward * 0.4f); yield return For(1);
            var climbing = player.GetComponent<ClimbSounds>();
            foreach (var e in new[] { ClimbEvent.PitonSet, ClimbEvent.PitonRipped, ClimbEvent.RopeCaught, ClimbEvent.Bump })
            { typeof(ClimbSounds).GetMethod("On", Hidden).Invoke(climbing, new object[] { e, cam.transform.position + cam.transform.forward, 3f }); yield return For(1.3f); }
            Expect(Times("unhook") == 1 && Times("clip") == 1 && Times("rip") == 1 && Times("rope") == 1 && Times("bump") == 1, $"unhook {Times("unhook")}, karabiner {Times("clip")}, piton torn {Times("rip")}, rope {Times("rope")}, bump {Times("bump")}");
            Close("new-unhook-climb");
            report.WriteLine($"rill mouths {Rill.Mouths.Count}");
            if (Rill.Mouths.Count > 0)
            {
                var mouth = Rill.Mouths[0];
                var dry = mouth + (mouth - new Vector3(Tarn.Centre.x, mouth.y, Tarn.Centre.y)).normalized * 3;
                Put(dry); yield return For(2);
                Open(); yield return For(3);
                Expect(Loudest("trickle") > 0.05f, $"a rill heard 3 m off, {Loudest("trickle"):0.00}");
                Close("new-rill");
            }

            // --- the hours round the first day's rain, in a wood, and a night there
            var woods = new Woods(ground);
            var wood = home; float dense = 0;
            for (float x = -1900; x < 1900; x += 60) for (float z = -1900; z < 1900; z += 60) { var p = new Vector3(x, 0, z); float y = High(p), d = woods.Density(p); if (y is > 2 and < 200 && d > dense && Ambience.Shore(p, out _) > 150) (dense, wood) = (d, p); }
            // By the clock of the wood: the rain reaches it later or earlier than the camp.
            var spell = Weather.Of(1);
            IEnumerator There(string name, double hours, float seconds) { day.Show(hours); return Stay(name, wood, hours + Rain.Late(wood), seconds); }
            float Hush() => (float)typeof(Ambience).GetField("hush", Hidden).GetValue(ambience.GetComponent<Ambience>());
            float Chorus() => (float)typeof(Ambience).GetField("chorus", Hidden).GetValue(ambience.GetComponent<Ambience>());
            yield return There("new-hour-long-before", spell.Start - 4, 16);
            int birds = Times("bird");
            Expect(Hush() < 0.05f, $"four hours before: hush {Hush():0.00}, {birds} songs");
            yield return There("new-hour-before-rain", spell.Start - 0.6, 16);
            Expect(Hush() > 0.8f && Times("bird") < birds, $"just before: hush {Hush():0.00}, {Times("bird")} songs");
            // The clock runs on through the 4 s of settling and the 9 s heard: these end some four minutes before the rain.
            yield return There("new-hour-first-drops", spell.Start - 0.2, 9);
            Expect(Weather.Now.Rain < 0.05f && Times("drop") >= 2, $"first drops {Times("drop")}, rain {Weather.Now.Rain:0.00}");
            yield return There("new-hour-after-rain", spell.Start + spell.Long + 0.3, 16);
            Expect(Times("drop") >= 1 && Chorus() > 0.5f && Times("bird") >= 3, $"after: drops {Times("drop")}, chorus {Chorus():0.00}, {Times("bird")} songs");
            yield return Stay("new-night-wood", wood, 23, 30);

            // --- the hot stone
            Quiet(true);
            Put(home); day.Show(18);
            var stone = player.GetComponent<HotStone>();
            var fire = FindAnyObjectByType<Campfire>();
            Put(fire.transform.position + new Vector3(-1.1f, 0, -1));
            fire.Sim.Slab = true;
            (fire.Sim.SlabHeat, fire.Sim.SlabWet) = (165, 0);
            var trout = new Platter.Piece { food = Food.Fish, kind = "무지개송어", kg = 0.22f, whole = true, slot = 0 };
            var cap = new Platter.Piece { food = Food.Mushroom, kg = 0.06f, slot = 2 };
            var beds = stone.slab.GetComponentsInChildren<AudioSource>().ToDictionary(s => s.name);
            string cooking = "";
            void Hot() { fire.Sim.SlabHeat = 165; if ((told -= Time.deltaTime) > 0) return; told = 3; cooking += $"wet {trout.Down.Wet:0.00} brown {trout.Down.Brown:0.0}: boil {beds["Water boiling off"].volume:0.00} fat {beds["Fat"].volume:0.00}; "; }
            Open();
            yield return For(1);
            stone.On.pieces.Add(trout); yield return For(2, Hot);
            stone.On.pieces.Add(cap); yield return For(40, Hot);
            Expect(beds["Fat"].volume > beds["Water boiling off"].volume, "fat has taken over from the water");
            trout.held = true; yield return For(0.8f, Hot); (trout.turned, trout.held) = (!trout.turned, false); yield return For(10, Hot);
            Expect(beds["Water boiling off"].volume > beds["Fat"].volume, "the raw side boils anew after turning");
            report.WriteLine("stone: " + cooking);
            Close("new-stone-cooking");
            stone.On.pieces.Clear();
            Open();
            fire.Sim.SlabWet = 1; yield return For(4, () => fire.Sim.SlabHeat = 150);
            Expect(Loudest("dance") > 0.1f, $"drops dance, {Loudest("dance"):0.00}");
            Close("new-stone-rain");
            report.WriteLine("SOUND CHECK DONE");
        }
    }
}
