using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// `AtCamp`, `AtLake` and `Stone` in Logs/hands/what.txt, each in a run of its own (one for all took 12 GB): each thing the hands do, one picture from the player's eye at its most telling moment, as NN.jpg with its name in names.txt.
/// Left out: what has a sheet of its own (fish in the hand, reel, fly line, match, hatchet, lantern, oars) and the rock (ClimbBuilder.Check).
public static partial class HandsCheck
{
    static int shown;

    /// `Burns`: sleeve and hand in the wood in the sun, low and high.
    static void Burns()
    {
        Directory.CreateDirectory(folder);
        Camp();
        foreach (float hour in new[] { 17.7f, 11 })
        {
            Hour(hour);
            foreach (var (food, name, at) in new[] { (Food.Worm, "나무토막", 1.5f), (Food.Mushroom, "버섯", 1.35f) })
            {
                var find = CampLifeCheck.Nearest(food);
                Stand(find + new Vector3(-0.9f, 0, -0.9f), find);
                Object.FindAnyObjectByType<Trees>().Spawn();
                Play(0.1f);
                Look($"{name}, {hour}시", () => Play(at, use: true));
                Play(3);
            }
        }
    }

    /// `Swaps`: a rod from the back, one from the rest at the camp, and the ledger rod laid on its rest, step by step.
    static void Swaps()
    {
        Directory.CreateDirectory(folder);
        void Steps(string name, float each, int n) { for (int i = 1; i <= n; i++) Look($"{name} {i * each:0.00}초", () => Gaze(each)); }
        void Gaze(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { Step(Dt); cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); } }
        Run(() =>
        {
            var walker = player.GetComponent<Walker>();
            walker.Pitch = 8; Gaze(0.5f);
            foreach (var next in new[] { Tackle.Lure, Tackle.Fly, Tackle.Float }) { angler.Change(next); Steps($"등에서 {next}", 0.15f, 10); Gaze(0.5f); }
            var rods = player.GetComponent<Rods>();
            var rest = GameObject.Find("Rod rest").transform;
            player.transform.SetPositionAndRotation(rest.position - rest.forward * 1.25f, Quaternion.LookRotation(rest.forward));
            walker.Pitch = 24; Gaze(1);
            foreach (var next in new[] { Tackle.Fly, Tackle.Lure, Tackle.Float })
            {
                Set(rods, "spare", 3 - (int)angler.Way - (int)next); Call(rods, "Lay", (int)angler.Way);
                rods.Use(rods.resting[(int)next].GetComponent<CampSpot>());
                Steps($"받침에서 {next}", 0.15f, 12);
                Gaze(0.5f);
            }
        });
        Run(() =>
        {
            player.GetComponent<Walker>().Pitch = 12;
            Set(angler, "<Ledger>k__BackingField", true); Call(angler, "NewRig");
            angler.Sim.Cast(new Vector3(-9, 7, 0));
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            Gaze(4); Call(angler, "Lay");
            Steps("받침에 내려놓기", 0.15f, 12);
        });
    }

    /// `Grill`: the fish on the stick, on the stone, turned and eaten, step by step.
    static void Grill()
    {
        Directory.CreateDirectory(folder);
        void Steps(string name, float each, int n, Action first) { for (int i = 0; i < n; i++) { int k = i; Look($"{name} {(k + 1) * each:0.0}초", () => { if (k == 0) first(); Play(each); }); } }
        Camp();
        CampLifeCheck.Burn();
        Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f);
        camper.GiveFish(0.4f); Play(0.2f);
        Steps("꼬치 굽기", 0.6f, 3, () => Play(0.001f, use: true));
        Look("꼬치 돌리기", () => Play(0.7f, hold: true));
        camper.Cooking.Tick(75, 70, 70); // done, as when the game says to turn away
        Play(8);
        var toFire = Hearth - cam.transform.position;
        for (int i = 1; i < 7; i++)
        {
            int k = i;
            Look($"불에서 돌아서기 {k * 0.2f:0.0}초", () => { CampLifeCheck.Look(cam.transform.position + Quaternion.Euler(0, Mathf.Min(k, 5) * 28, 0) * new Vector3(toFire.x, -0.3f * k / 5, toFire.z)); Play(0.2f); });
        }
        Steps("꼬치 먹기", 0.5f, 4, () => Play(0.001f, use: true));
        Camp();
        CampLifeCheck.Burn();
        var stone = player.GetComponent<HotStone>();
        Stand(stone.slab.position + (stone.slab.position - Hearth).normalized * 0.7f, stone.slab.position); Play(0.2f); Play(5, use: true);
        void OnPiece() { int slot = stone.On.pieces[0].slot; CampLifeCheck.Look(stone.slab.TransformPoint((slot % 2 * 2 - 1) * 0.118f, 0, (slot / 2 - 1) * 0.1f)); Play(0.1f); }
        camper.GiveFish(0.4f); Play(0.1f); CampLifeCheck.Look(stone.laid.position); Play(0.1f);
        Steps("돌판에 올리기", 0.4f, 4, () => Play(0.001f, use: true));
        Play(3);
        camper.fire.Sim.SlabHeat = 150; for (int i = 0; i < 400 && stone.On.pieces[0].Down.Is == Doneness.Raw; i++) stone.Pass(0.5f);
        Steps("뒤집기", 0.25f, 7, () => { OnPiece(); Play(0.001f, hold: true); });
        Play(6);
        var piece = stone.On.pieces[0];
        // As one who watches it: turned as soon as a side is done, taken off when both are.
        void Done(Platter.Piece on) { for (int i = 0; i < 900 && on.Sim.Is == Doneness.Raw; i++) { camper.fire.Sim.SlabHeat = 150; stone.Pass(0.5f); if (on.Down.Is == Doneness.Right) on.turned = !on.turned; } Debug.Log($"DONE {on.food} left {on.left.Is} {on.left.Brown:0.00} right {on.right.Is} {on.right.Brown:0.00}"); }
        Done(piece);
        Steps("집어 먹기", 0.5f, 5, () => { OnPiece(); Play(0.001f, use: true); });
        foreach (var (name, other) in new[] { ("통째 물고기", new Platter.Piece { food = Food.Fish, kg = 0.12f, kind = "", whole = true }), ("버섯 조각", new Platter.Piece { food = Food.Mushroom, kg = 0.05f }) })
        {
            Play(5); stone.On.pieces.Clear(); Play(0.1f);
            Call(stone, "Add", other); Play(5);
            Done(other);
            Steps(name + " 집어 먹기", 0.7f, 4, () => { OnPiece(); Play(0.001f, use: true); });
        }
    }

    /// `Judge`: what is laid beside photographs: each rod at rest and wound, five fish in the hand, the match. The stone is in `Grill`.
    static void Judge()
    {
        Directory.CreateDirectory(folder);
        foreach (var way in new[] { Tackle.Float, Tackle.Fly, Tackle.Lure })
            Run(() =>
            {
                Take(way); Step(2); Look($"{way} 쉬기", () => Step(1));
                angler.Reel = true;
                Look($"{way} 감기", () => Step(1.5f)); Look($"{way} 감기 (이어서)", () => Step(0.2f));
            });
        Fishes();
        Run(() => { Land("산천어", 0.3f); for (int i = 1; i <= 9; i++) Look($"산천어 손으로 {i * 0.15f:0.00}초", () => Step(0.15f)); });
        Camp();
        camper.fire.Feed(Object.Instantiate(camper.fire.logShapes[0], Hearth + Vector3.up * 0.5f, Quaternion.identity).transform);
        player.GetComponent<Pouch>().Put(Food.Twigs);
        Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f); Play(1.5f);
        Look("성냥 긋기", () => Play(0.95f, use: true)); Look("성냥에 불이 붙음", () => Play(0.32f)); Look("성냥 옮기기", () => Play(0.5f)); Look("잔가지에 대기", () => Play(0.9f));
    }

    /// `Fishes`: five of them held, small to large.
    static void Fishes()
    {
        Directory.CreateDirectory(folder);
        Run(() => { foreach (var (kind, kg) in new[] { ("피라미", 0.02f), ("붕어", 0.3f), ("산천어", 0.3f), ("무지개송어", 0.8f), ("잉어", 2.8f) }) { Land(kind, kg); Look($"{kind} {kg} kg", () => Step(3)); Step(6); } });
    }

    /// `Films`: into the hand, let go with one hand and with both, twelve pictures each, large enough for a judge.
    static void Films()
    {
        (Wide, High, Columns) = (1280, 720, 3);
        void Film(string name, float dt) { for (int i = 0; i < 12; i++) { Step(dt); Seen(Eyes); } Sheet(name); }
        foreach (var (kind, kg) in new[] { ("산천어", 0.2f), ("무지개송어", 1.2f) })
            Run(() =>
            {
                Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
                Step(1);
                Land(kind, kg);
                Step(kg < 1 ? 0.7f : 0.3f);
                if (kg < 1) Film("film-in", 0.1f);
                Step(2.5f);
                angler.Reel = true; Step(Dt); angler.Reel = false;
                Step(kg < 1 ? 0.3f : 1.2f);
                Film(kg < 1 ? "film-one" : "film-both", 0.45f);
            });
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `DoingsLake`, `DoingsCamp`: hands with no fish in them, every tenth of a second: bait, knot, crank; a log, a fish eaten off the stick, tea.
    static void Strip(string name, int frames, Action<float> step, float each = 0.1f)
    {
        for (int i = 0; i < frames; i++) { step(each); Seen(Eyes); }
        Sheet(name);
    }
    static void DoingsLake()
    {
        Run(() =>
        {
            (Wide, High, Columns) = (640, 360, 6);
            rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.transform.localRotation = Quaternion.Euler(12, 0, 0);
            Take(Tackle.Lure); Step(2);
            angler.Reel = true; Step(1); Strip("do-crank", 12, Step, 0.05f); angler.Reel = false; Step(1);
            Away();
            var baiting = player.GetComponent<Baiting>();
            baiting.Begin(Food.Worm); Strip("do-bait", 30, s => Chore(baiting, s)); Chore(baiting, 1);
            var tying = player.GetComponent<Tying>();
            tying.Begin(); Strip("do-tie", 36, s => Chore(tying, s));
        });
        (Wide, High, Columns) = (800, 600, 4);
    }
    /// `DoingsFine`: another lure tied on, a worm on the hook, a fly tied: both hands before the eyes, with their wrists (WRIST in the log).
    static void DoingsFine()
    {
        Run(() =>
        {
            (Wide, High, Columns) = (640, 360, 6);
            rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.transform.localRotation = Quaternion.Euler(12, 0, 0);
            Take(Tackle.Lure); Step(2);
            angler.Tie(true); Strip("do-lure", 18, Step); Step(1);
            Away();
            var baiting = player.GetComponent<Baiting>();
            baiting.Begin(Food.Worm); Chore(baiting, 0.5f); Strip("do-bait", 12, s => Chore(baiting, s), 0.2f); Chore(baiting, 1);
            var tying = player.GetComponent<Tying>();
            tying.Begin(); Chore(tying, 0.5f); Strip("do-tie", 12, s => Chore(tying, s), 0.25f);
        });
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void DoingsCamp()
    {
        Directory.CreateDirectory(folder);
        void Start() { Camp(); Object.FindAnyObjectByType<Day>().Show(12); Settle(cam, player); (Wide, High, Columns) = (640, 360, 6); rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); }
        void Film(string name, int frames, bool use = false, bool hold = false, bool thermos = false) => Strip(name, frames, s => { Play(s - 1e-3f, use: use, hold: hold, thermos: thermos); (use, thermos) = (false, false); });
        Start();
        var pile = GameObject.Find("Woodpile").transform.position;
        Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f); Play(0.1f); Film("do-log-taken", 12, use: true);
        Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f); Play(0.3f); Film("do-log-laid", 12, use: true);
        camper.GiveFish(0.4f);
        CampLifeCheck.Burn();
        Play(0.2f); Play(1.2f, use: true); Play(0.7f, hold: true); camper.Cooking.Tick(75, 70, 70); Play(8);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, -4, -20)); Play(0.8f); Film("do-stick-eaten", 24, use: true);
        Play(4);
        var pot = player.GetComponent<Kettle>().pot;
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Berries); pot.Sim.temperature = 95;
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f); Play(0.5f);
        player.GetComponent<Flask>().Use(Spot(CampSpot.Kind.Flask)); Play(1); Play(3.2f, thermos: true);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, -4, -20)); Play(0.1f);
        Film("do-tea-poured", 24, thermos: true); Play(1.5f); Film("do-tea-drunk", 12, hold: true);
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `BareLake`, `BareMatch`, `BareStick`, `BareLamp`, `BareLog`, `BareRest`: eight pictures of each thing hands do without a fish: bait by day and by the lantern; match and stick; lantern, log and rest by the fire.
    static void BareSize() { (Wide, High, Columns) = (960, 540, 4); rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); }
    /// The light on the hands goes by the camera's eye, four times a second in the game; without it they were flat orange by the fire, or black.
    static void Lit() => player.GetComponent<Bounce>().Refresh();
    static void BarePlay(float s) { Play(s); Lit(); }
    static void BareLake()
    {
        foreach (var (hour, food) in new[] { (12f, Food.Hopper), (21.5f, Food.Worm) })
            Run(() =>
            {
                BareSize();
                Hour(hour);
                Away();
                var baiting = player.GetComponent<Baiting>();
                baiting.Begin(food); Chore(baiting, 0.35f);
                Strip($"bare-bait-{hour:0}", 8, s => Chore(baiting, s), 0.33f);
            });
        (Wide, High, Columns) = (800, 600, 4);
    }
    /// The camp at an hour, in the size of these strips. A run of Unity holds three of them.
    static void BareStart(float hour)
    {
        Directory.CreateDirectory(folder);
        Camp();
        Object.FindAnyObjectByType<Day>().Show(hour);
        Settle(cam, player);
        BareSize();
    }
    static Vector3 Knelt => Hearth + new Vector3(-0.9f, 0, -0.9f);
    static void BareMatch()
    {
        BareStart(19.6f);
        camper.fire.Feed(Object.Instantiate(camper.fire.logShapes[0], Hearth + Vector3.up * 0.5f, Quaternion.identity).transform);
        player.GetComponent<Pouch>().Put(Food.Twigs);
        Stand(Knelt, Hearth + Vector3.up * 0.2f); Play(1.5f); Play(0.35f, use: true);
        Strip("bare-match", 8, BarePlay, 0.41f);
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void BareStick()
    {
        BareStart(21.5f);
        camper.GiveFish(0.4f);
        CampLifeCheck.Burn();
        Stand(Knelt, Hearth + Vector3.up * 0.2f); Play(0.2f); Play(0.25f, use: true);
        int frame = 0;
        Strip("bare-stick", 8, s => { Play(s, hold: frame++ > 2); Lit(); }, 0.25f);
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void BareLamp()
    {
        BareStart(21.5f);
        var lamp = GameObject.Find("camp_lantern").transform.position;
        Stand(lamp + new Vector3(-0.9f, 0, -0.6f), lamp + Vector3.up * 0.15f); Play(0.1f); Play(0.05f, use: true);
        int frame = 0;
        // Taken up, held standing, then a few steps with it. The clock stands still within a run, so the steps push the pendulum from here.
        var swings = player.GetComponent<Lantern>();
        float walked = 0;
        Strip("bare-lamp", 8, s =>
        {
            if (frame++ == 3) CampLifeCheck.Look(cam.transform.position + player.transform.forward * 9 - Vector3.up * 1.5f);
            if (frame < 6) { BarePlay(frame == 5 ? 1.2f : s); return; }
            for (float left = 0.35f; left > 1e-4f; left -= Dt, walked += Dt)
            {
                var to = player.transform.position + player.transform.forward * (1.4f * Dt);
                to.y = player.transform.position.y + camper.ground.SampleHeight(to) - camper.ground.SampleHeight(player.transform.position);
                player.transform.position = to;
                Set(swings, "swingSpeed", Of<float>(swings, "swingSpeed") + 0.35f * 110 * Mathf.Sin(walked * 11) * Dt);
                Play(Dt);
            }
            Lit();
        }, 0.2f);
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void BareLog()
    {
        BareStart(12);
        var pile = GameObject.Find("Woodpile").transform.position;
        Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f); Play(0.1f); Play(0.05f, use: true);
        Strip("bare-log", 8, BarePlay, 0.2f);
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void BareRest()
    {
        BareStart(21.5f);
        Wildlife.Hour = () => 21.5f; // Day tells it only in play
        CampLifeCheck.Burn();
        var stool = Object.FindObjectsByType<CampSpot>().Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - Hearth).sqrMagnitude).First();
        var at = stool.transform.position;
        Stand(at + (at - Hearth).normalized * 0.3f, Hearth + Vector3.up * 0.2f);
        Call(camper, "SitDown", stool); Play(2.9f);
        int frame = 0;
        Strip("bare-rest", 8, s => { if (frame == 4) Play(1.5f); if (frame++ == 5) Play(4.9f); BarePlay(s); }, 0.25f);
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `BareRow`, `BareNet`, `BareWall` by the lake and on the cliff; `BareAxe`, `BareTea`, `BareSeat` in the camp: a whole stroke, the hatchet up to where it is wrenched free, tea poured and drunk, the net with a fish, two holds taken, a log taken up from the seat.
    static void BareRow() => Run(() =>
    {
        BareSize();
        Away();
        var (boat, rower) = AtTheOars();
        Pull(boat, rower, 1.5f, 14); Seen(Eyes); panels.Clear(); // the camera's eye is known only after a picture
        Strip("bare-row", 8, s => { Pull(boat, rower, s, 14); Lit(); }, 0.2f);
        typeof(Rower).GetProperty("Under", Own).SetValue(null, null);
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void BareNet() => Netted("무지개송어", 1.2f, false);
    /// `CarpNet`: a big carp from the net into both hands; the right one bears its tail from beneath.
    static void CarpNet() => Netted("잉어", 2.8f, true);
    static void Netted(string kind, float kg, bool lifted) => Run(() =>
    {
        BareSize();
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
        Step(Dt);
        for (int i = 0; i < 80 && typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) == null; i++)
        {
            var p = player.transform.position + Vector3.left * 0.1f;
            p.y = Ground(p);
            player.transform.position = p;
            Step(Dt);
        }
        Call(angler, "NewRig");
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
        Call(angler, "Be", Species.Of(kind), kg);
        foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
        var at = player.transform.position + new Vector3(-3.6f, 0, 0);
        at.y = Of<float>(angler, "waterAt") - 0.25f;
        if (!angler.Sim.Hook(at, kg, 26)) throw new Exception("not hooked");
        var walker = player.GetComponent<Walker>();
        var tired = typeof(FishingSim).GetProperty("Stamina");
        void Go(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { tired.SetValue(angler.Sim, Of<bool>(angler, "netDown") ? 0.05f : 0.2f); Step(Dt); cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); } Lit(); }
        walker.Pitch = 24; // the eyes go down to the net by themselves
        Go(0.5f);
        Set(angler, "netDown", true);
        var waits = new[] { 0.25f, 0.35f, 0.5f, 0.25f, 0.5f, 0.35f, 0.35f, 0.5f };
        if (lifted)
        {
            Go(1);
            typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Landed);
            Set(angler, "air", 0f); Call(angler, "Brought");
            Go(1.5f);
            Strip("carp-net", 8, _ =>
            {
                Go(0.15f);
                var pose = Of<HandPose>(hands, "holding");
                var level = Quaternion.Inverse(Quaternion.Euler(0, cam.transform.eulerAngles.y, 0));
                Debug.Log($"HANDS out of net {angler.OutOfNet:0.00}: fish to its head {level * angler.Stem.rotation * Vector3.forward}, its back {level * angler.Stem.rotation * Vector3.up}, fingers {level * pose.Rotation * Vector3.forward}, back of hand {level * pose.Rotation * Vector3.up}, elbow from wrist {level * (pose.Elbow - pose.Wrist)}, shoulder from wrist {level * (pose.Shoulder - pose.Wrist)}");
            });
            (Wide, High, Columns) = (800, 600, 4);
            return;
        }
        int frame = 0;
        Strip("bare-net", 8, _ => { angler.Reel = frame is 3 or 4; Go(waits[frame++]); });
        angler.Reel = false;
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void BareWall() => Run(() =>
    {
        BareSize();
        var climber = OnCliff();
        var cliff = GameObject.Find("Practice cliff").transform;
        var way = ClimbRoute.Find(cliff, climber.Sim.Limbs[0].At, climber.Sim.Limbs[1].At, 1.2f, 4.75f);
        int frame = 0, move = 0;
        // Held out to the next hold, there, closed on it, the weight on it: twice.
        Strip("bare-wall", 8, _ =>
        {
            var (hand, hold) = way[move];
            Call(climber, "LookAlong", (hold.Point - cam.transform.position).normalized);
            bool held = frame % 4 < 2;
            Hang(climber, frame % 4 == 3 ? 0.8f : 0.2f, new ClimbInput { Left = held && hand == 0, Right = held && hand == 1, Rise = frame % 4 == 3 ? 1 : 0 });
            if (frame++ % 4 == 3) move++;
            Lit();
        });
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void BareAxe()
    {
        BareStart(12);
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        Stand(top + new Vector3(-0.85f, 0, -0.5f), top); Play(0.1f); Play(0.05f, use: true);
        // Not raised all the way: the edge sticks, and is worked loose.
        var waits = new[] { 0.5f, 0.9f, 0.65f, 0.3f, 0.25f, 0.12f, 0.95f, 0.45f };
        int frame = 0;
        Strip("bare-axe", 8, _ => { if (frame == 3) CampLifeCheck.Look(top + Vector3.up * 0.34f); BarePlayed(waits[frame], frame is 3 or 4); frame++; });
        (Wide, High, Columns) = (800, 600, 4);
    }
    /// `Stooping`: the log set on the block, every 0.12 s as the player sees it; the second row looks away at 0.36 s.
    static void Stooping()
    {
        BareStart(12);
        (Wide, High, Columns) = (640, 360, 8);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        foreach (bool away in new[] { false, true })
        {
            Stand(top + new Vector3(-0.85f, 0, -0.5f), top); Play(0.1f); Play(0.05f, use: true);
            for (int i = 0; i < 16; i++)
            {
                if (away && i == 3) CampLifeCheck.Look(top + new Vector3(9, 1.5f, -9));
                BarePlayed(0.12f, false);
                Debug.Log($"STOOP {away} {i} eye {player.transform.InverseTransformPoint(cam.transform.position):F3}");
                Seen(Eyes);
            }
            if (!away) { Play(1); Play(0.05f, use: true); Play(1); }
        }
        Sheet("stooping");
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void BarePlayed(float s, bool hold) { Play(s, hold: hold); Lit(); }
    static void BareTea()
    {
        BareStart(12);
        CampLifeCheck.Burn();
        var pot = player.GetComponent<Kettle>().pot;
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Berries); pot.Sim.temperature = 95;
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f); Play(0.5f);
        player.GetComponent<Flask>().Use(Spot(CampSpot.Kind.Flask)); Play(1); Play(3.2f, thermos: true);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, -4, -20)); Play(0.1f); Play(0.05f, thermos: true);
        var waits = new[] { 0.45f, 0.45f, 0.4f, 0.35f, 0.6f, 1, 0.55f, 0.6f };
        int frame = 0;
        Strip("bare-tea", 8, _ => { if (frame == 6) Play(0.05f, hold: true); BarePlay(waits[frame++]); });
        (Wide, High, Columns) = (800, 600, 4);
    }
    /// `BarePot`: water stirred, the pot taken down, carried, poured out and hung again; a stew ladled and eaten.
    static void BarePot()
    {
        BareStart(12);
        CampLifeCheck.Burn();
        var kettle = player.GetComponent<Kettle>();
        var pot = kettle.pot;
        Vector3 fire = Hearth + new Vector3(-0.62f, 0, -0.66f);
        void Hot(float degrees) { pot.Sim.Fill(); pot.Sim.temperature = degrees; }
        void ToFire() { Stand(fire, pot.transform.position + Vector3.up * 0.1f); Play(0.3f); }
        void Shot(float s, bool hold = false) { BarePlayed(s, hold); Seen(Eyes); }
        Hot(60); pot.Hang(); ToFire();
        Shot(0.7f, true); Shot(0.5f, true); Play(0.6f);
        kettle.Use(Spot(CampSpot.Kind.Pot)); Shot(0.45f); Shot(1);
        Play(0.05f, hold: true); Shot(0.85f); Play(1.6f);
        Hot(95); kettle.Use(Spot(CampSpot.Kind.Fire)); Shot(0.3f); Play(1.2f);
        pot.Sim.Add(Food.Fish, "산천어", 1); pot.Sim.Add(Food.Mushroom, "", 1); ToFire();
        kettle.Use(Spot(CampSpot.Kind.Pot)); Shot(0.8f); Shot(0.8f); Shot(1.4f);
        Play(0.05f, hold: true); Shot(0.4f); Shot(0.35f); Shot(0.6f);
        Sheet("bare-pot");
        (Wide, High, Columns) = (800, 600, 4);
    }
    static void BareSeat()
    {
        BareStart(12);
        var pile = GameObject.Find("Woodpile").transform.position;
        var seats = Object.FindObjectsByType<CampSpot>().Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - pile).sqrMagnitude).ToArray();
        foreach (var s in seats) Debug.Log($"HANDS seat {s.name}: {(s.transform.position - pile).magnitude:0.00} m from the pile, {(s.transform.position - Hearth).magnitude:0.00} m from the hearth");
        Stand(seats[0].transform.position + (seats[0].transform.position - Hearth).normalized * 0.3f, Hearth + Vector3.up * 0.2f);
        Call(camper, "SitDown", seats[0]); Play(2);
        CampLifeCheck.Look(pile + Vector3.up * 0.1f); Play(0.1f); Play(0.05f, use: true);
        Debug.Log($"HANDS from the seat: {(camper.HasLog ? "a log in hand" : "no log yet")}, eye {(cam.transform.position - pile).magnitude:0.00} m from the pile");
        Strip("bare-seat", 8, BarePlay, 0.42f);
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `Full` and `BareLooks`: a log held by noon, and the hands before the fire by night, as large as the player sees them.
    static void BareLooks()
    {
        Directory.CreateDirectory(folder);
        Camp();
        Object.FindAnyObjectByType<Day>().Show(12);
        var pile = GameObject.Find("Woodpile").transform.position;
        Look("장작 들기", () => { Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f); Play(0.1f); Play(1.2f, use: true); CampLifeCheck.Look(Hearth + Vector3.up * 0.3f); Play(0.3f); });
        WarmedAt(21.5f);
        Look("불 앞에서 손 비비기", () => Play(5));
    }
    /// `Full` and `Warmed`: the hands before the fire late in the evening, and at midnight with the moon behind the player.
    static void Warmed() { Directory.CreateDirectory(folder); WarmedAt(21.5f); WarmedAt(0.2f); }
    /// `Full` and `Glitter`: hands at the fire before the moon's path on the lake (Day spreads the moon's glint for them only with the moon behind the back: `Warmed`, 0.2 h).
    static void Glitter()
    {
        Directory.CreateDirectory(folder);
        Camp();
        var day = Object.FindAnyObjectByType<Day>();
        void Night() { day.Show(0.2f); Wildlife.Hour = () => 0.2f; }
        Night();
        CampLifeCheck.Burn();
        var stool = Object.FindObjectsByType<CampSpot>().Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - Hearth).sqrMagnitude).First();
        var over = Vector3.ProjectOnPlane(-day.moon.transform.forward, Vector3.up).normalized;
        var at = Hearth - over * Vector3.ProjectOnPlane(stool.transform.position - Hearth, Vector3.up).magnitude;
        at.y = ground.SampleHeight(at) + ground.transform.position.y + stool.transform.position.y - ground.SampleHeight(stool.transform.position) - ground.transform.position.y;
        stool.transform.position = at;
        Look("달빛 길, 손을 쬐는 동안", () => { Stand(at - over * 0.3f, Hearth + Vector3.up * 0.2f); Call(camper, "SitDown", stool); Play(6); player.GetComponent<Walker>().Pitch = 8; Play(0.1f); Lit(); Night(); Debug.Log($"SUN AtHearth {Bounce.AtHearth:0.00}, moon {Mathf.Asin(-day.moon.transform.forward.y) * Mathf.Rad2Deg:0} degrees up"); });
    }
    static void WarmedAt(float hour)
    {
        Camp();
        Object.FindAnyObjectByType<Day>().Show(hour);
        Wildlife.Hour = () => hour;
        CampLifeCheck.Burn();
        var stool = Object.FindObjectsByType<CampSpot>().Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - Hearth).sqrMagnitude).First();
        var at = stool.transform.position;
        Look($"불에 손 쬐기, {hour}시", () => { Stand(at + (at - Hearth).normalized * 0.3f, Hearth + Vector3.up * 0.2f); Call(camper, "SitDown", stool); Play(6); Lit(); Object.FindAnyObjectByType<Day>().Show(hour); });
    }

    /// `Against`, `AgainstDusk`, `AgainstFire`: what is laid beside photographs, from the player's eye: each rod at rest and wound, and the match. One to a run, or Unity takes 12 GB.
    static void Against() => Beside(12, "한낮");
    static void AgainstDusk() => Beside(19.4f, "해 질 녘");
    static void AgainstFire() => Beside(22.5f, "불 곁");
    /// Four of them in one run, for a verdict beside photographs.
    static void Verdict() => Run(() =>
    {
        Directory.CreateDirectory(folder);
        Object.FindAnyObjectByType<Day>().Show(12);
        Settle(cam, player);
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly })
        {
            if (way != Tackle.Float) Take(way);
            angler.Reel = false; Step(2);
            if (way == Tackle.Fly) Look($"{way} 쉬기, 한낮", () => Step(0.5f));
            angler.Reel = true; Look($"{way} 감기, 한낮", () => Step(1.5f));
        }
    });
    /// `Lights`: rods at dusk, and a trout across both hands at dusk and at noon: hand, sleeve and shore in one light.
    static void Lights() => Run(() =>
    {
        Directory.CreateDirectory(folder);
        var day = Object.FindAnyObjectByType<Day>();
        day.Show(19.4f); Settle(cam, player);
        Take(Tackle.Lure); Step(2);
        angler.Reel = true; Look("루어 감기, 해 질 녘", () => Step(1.5f));
        angler.Reel = false; Take(Tackle.Fly); Step(2); Look("플라이 쉬기, 해 질 녘", () => Step(0.5f));
        Take(Tackle.Float); Step(2);
        Look("무지개송어, 해 질 녘", () => { Land("무지개송어", 1.2f); Step(3); });
        day.Show(12); Settle(cam, player);
        Look("무지개송어, 한낮", () => Step(1));
    });
    /// `Contact`: how far palm and fingers are from the skin of each fish that is held, on the meshes as they are posed, millimetres (below 0: in it), and those in both arms from the eye and from across.
    static void Contact()
    {
        BodyBuilder.Girths();
        Directory.CreateDirectory(folder);
        Run(() =>
        {
            Step(2);
            Bounds swing = new(cam.transform.InverseTransformPoint(Wrist(1)), Vector3.zero);
            for (int i = 0; i < 80; i++) { Step(0.25f); swing.Encapsulate(cam.transform.InverseTransformPoint(Wrist(1))); }
            Debug.Log($"HANDS sways {swing.size * 1000:0.0} mm in 20 s, at rest with the rod");
            foreach (var (kind, kg) in new[] { ("빙어", 0.02f), ("피라미", 0.03f), ("피라미", 0.08f), ("붕어", 0.15f), ("산천어", 0.2f), ("곤들매기", 0.4f), ("쏘가리", 0.4f), ("무지개송어", 0.4f),
                ("붕어", 0.9f), ("곤들매기", 1), ("무지개송어", 1.2f), ("잉어", 2.8f), ("쏘가리", 1.5f), (Species.Catfish, 2), ("열목어", 4) })
            {
                Land(kind, kg); Step(3);
                Debug.Log($"HANDS contact {kind} {kg} kg, {angler.Caught.localScale.z * 100:0} cm:{Touching()}");
                if (angler.InArms) { Near(Vector3.Lerp(angler.Stem.position, angler.Cradle, 0.5f)); Near(angler.Stem.position, new Vector3(0.3f, 0.1f, 0.25f)); }
                var args = new object[] { Of<HandPose>(hands, "photo"), -1, angler.Caught.GetComponent<Fish>(), angler.InArms, 1f };
                Call(hands, "Press", args);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 100; i++) Call(hands, "Press", args);
                Debug.Log($"HANDS one reckoning {watch.Elapsed.TotalMilliseconds / 100:0.000} ms");
                Step(6);
            }
            Sheet("touch");
        });
    }

    /// `TailFin`: the hand round the tail from the eye, close and from across, and how much of the tail fin runs through hand and forearm (FIN: points of the fin inside, of how many, deepest mm). `TailFinMore`: five more kinds.
    static void TailFin() => TailFins("one", ("무지개송어", 1.2f), ("곤들매기", 1), ("붕어", 0.9f));
    static void TailFinMore() => TailFins("two", ("쏘가리", 1.5f), ("열목어", 2), ("산천어", 0.6f), (Species.Catfish, 2), ("잉어", 2.8f));
    static void TailFins(string name, params (string kind, float kg)[] fishes)
    {
        (Wide, High, Columns) = (640, 480, 3);
        Run(() =>
        {
            Step(2);
            foreach (var (kind, kg) in fishes)
            {
                Land(kind, kg); Step(3.4f);
                string all = "";
                for (int i = 0; i < 16; i++) { Step(0.4f); all += $" {Pierced()};"; }
                Debug.Log($"FIN {kind}, every 0.4 s:{all}");
                Seen(Eyes); Near(angler.Stem.position, null, 24); Near(angler.Stem.position, new Vector3(0.3f, 0.1f, 0.25f));
            }
            Sheet($"tail-fin-{name}");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }

    static string Pierced()
    {
        var fish = angler.Caught.GetComponent<Fish>();
        var root = fish.GetComponentsInChildren<Transform>().First(t => t.name == "tail_2");
        var skin = Of<Arm[]>(hands, "arms")[1].GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin");
        var hand = new Mesh(); skin.BakeMesh(hand, true);
        var (v, n) = (hand.vertices.Select(skin.transform.TransformPoint).ToArray(), hand.normals.Select(d => skin.transform.TransformDirection(d).normalized).ToArray());
        var near = fish.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).First();
        var body = new Mesh(); near.BakeMesh(body, true);
        int bone = Array.IndexOf(near.bones, root), all = 0, inside = 0; float deepest = 0;
        var (at, by) = (body.vertices, near.sharedMesh.boneWeights);
        for (int i = 0; i < at.Length; i++)
        {
            if (by[i].boneIndex0 != bone || by[i].weight0 < 0.8f) continue;
            all++;
            var p = near.transform.TransformPoint(at[i]);
            float least = 0.0016f; int k = -1; // 4 cm
            for (int j = 0; j < v.Length; j++) if ((v[j] - p).sqrMagnitude is var off && off < least) (least, k) = (off, j);
            if (k < 0 || Vector3.Dot(p - v[k], n[k]) > -0.001f) continue;
            inside++; deepest = Mathf.Max(deepest, Mathf.Sqrt(least));
        }
        Object.DestroyImmediate(hand); Object.DestroyImmediate(body);
        return $"{inside}/{all} {deepest * 1000:0.0}";
    }

    static string Touching()
    {
        var fish = angler.Caught.GetComponent<Fish>();
        var near = fish.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).First();
        var body = new Mesh();
        near.BakeMesh(body, true);
        var (all, faces) = (body.vertices.Select(near.transform.TransformPoint).ToArray(), body.GetTriangles(BodyBuilder.Flesh(body)));
        // The middle of each face of the flesh, and where it looks.
        var spots = Enumerable.Range(0, faces.Length / 3).Select(i => (a: all[faces[3 * i]], b: all[faces[3 * i + 1]], c: all[faces[3 * i + 2]])).Select(f => (at: (f.a + f.b + f.c) / 3, way: (Vector3.Cross(f.b - f.a, f.c - f.a) * 1e6f).normalized)).ToArray();
        fish.Felt();
        string text = "";
        for (int side = -1; side < (angler.InArms ? 2 : 0); side += 2)
        {
            var arm = Of<Arm[]>(hands, "arms")[side < 0 ? 0 : 1];
            var skin = arm.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin");
            var (bones, rest, palm) = (Of<Transform[,]>(arm, "bones"), Of<Quaternion[,]>(arm, "rest"), Of<Transform>(arm, "hand"));
            var posed = new Mesh(); skin.BakeMesh(posed, true);
            var (v, n, w) = (posed.vertices, posed.normals, skin.sharedMesh.boneWeights);
            var by = spots.Where(s => (s.at - palm.position).sqrMagnitude < 0.0625f).ToArray();
            text += side < 0 ? " LEFT" : " RIGHT";
            string[] names = { "thumb", "index", "middle", "ring", "little" };
            for (int f = -2; f < 5; f++) // the ball of the thumb, the palm, the fingers
            {
                (float closest, float told) = (99, 99);
                for (int i = 0; i < v.Length; i++)
                {
                    var bone = skin.bones[w[i].boneIndex0].name;
                    int j = bone[^1] - '1';
                    if (f == -2 ? bone != "thumb_1" : f < 0 ? bone != "hand" && !bone.StartsWith("palm") : !bone.StartsWith(names[f]) || f == 0 && j == 0) continue;
                    // The palm's side of the hand only, and of the fingers.
                    var pads = (f < 0 ? palm.rotation * Quaternion.Inverse(Of<Quaternion>(arm, "handRest")) : bones[f, j].rotation * Quaternion.Inverse(rest[f, j])) * Vector3.down;
                    Vector3 at = skin.transform.TransformPoint(v[i]), way = skin.transform.TransformDirection(n[i]).normalized;
                    if (Vector3.Dot(way, pads) < (f < 0 ? -0.2f : 0.3f)) continue; // and the web beside it
                    float least = 1; int k = -1;
                    for (int s = 0; s < by.Length; s++) if ((by[s].at - at).sqrMagnitude is var off && off < least) (least, k) = (off, s);
                    if (k < 0) continue;
                    float gap = Vector3.Dot(at - by[k].at, by[k].way) * 1000, off3 = Mathf.Sqrt(least) * 1000;
                    if (Mathf.Abs(gap) < 0.7f * off3 && off3 > 3) gap = off3; // past the end of it
                    if (gap < -3 && fish.Off(at) > 0.005f) continue; // the inside of the mouth, or the open end under the tail fin
                    if (gap < closest) (closest, told) = (gap, fish.Off(at) * 1000);
                }
                text += $" {(f == -2 ? "ball" : f < 0 ? "palm" : names[f])} {closest:0.0} [{told:0.0}]";
            }
            Object.DestroyImmediate(posed);
        }
        Object.DestroyImmediate(body);
        return text;
    }

    /// `IntoHand`: a crucian and a cherry salmon from the line into the hand and let go again, every tenth of a second from the player's eye.
    static void IntoHand()
    {
        (Wide, High, Columns) = (640, 400, 6);
        foreach (var (kind, kg, name) in new[] { ("붕어", 0.15f, "crucian"), ("산천어", 0.2f, "masu") })
            Run(() =>
            {
                Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
                Step(1);
                Land(kind, kg);
                for (int i = 0; i < 18; i++) { Step(0.1f); Seen(Eyes); }
                Sheet($"in-{name}");
                Step(1.5f);
                angler.Reel = true; Step(Dt); angler.Reel = false;
                Step(1.8f);
                for (int i = 0; i < 42; i++) { Step(0.1f); Seen(Eyes); }
                Sheet($"go-{name}");
            });
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `OneHand`: crucian and cherry trout as the judge saw them, how far each finger's pad is off the scales, and the trout let go, every 0.28 s.
    static void OneHand() => Run(() =>
    {
        BareSize();
        Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable"); // or it lies milky on the water
        Step(1);
        foreach (var (kind, kg) in new[] { ("붕어", 0.3f), ("산천어", 0.3f) })
        {
            Land(kind, kg); Step(3); Seen(Eyes);
            var pose = Of<HandPose>(hands, "photo");
            var fish = angler.Caught.GetComponent<Fish>();
            var flesh = (float[])typeof(Hands).GetField("flesh", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            string pads = "";
            for (int f = 0; f < 5; f++)
            {
                var (joints, turns) = (new Vector3[4], new Quaternion[3]);
                HandShape.Finger(pose, -1, f, joints, turns);
                pads += $" {(fish.Off(Vector3.Lerp(joints[2], joints[3], 0.6f)) - flesh[f]) * 1000:0.0} ({pose.Bend[f, 0]:0} {pose.Bend[f, 1]:0} {pose.Bend[f, 2]:0})";
            }
            Debug.Log($"HANDS pads {kind}, thumb to little:{pads}");
            if (kind == "붕어") Step(6);
        }
        angler.Reel = true; Step(Dt); angler.Reel = false;
        for (int i = 0; i < 18; i++) { Step(0.28f); Seen(Eyes); }
        Sheet("one-hand");
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `Fitting`: how often a second the hold on a kicking fish is fitted anew (Hands.Press), and what one fitting costs.
    static void Fitting() => Run(() =>
    {
        foreach (var (kind, kg) in new[] { ("산천어", 0.3f), ("무지개송어", 1.2f), ("잉어", 2.8f) })
        {
            Land(kind, kg); Step(2);
            foreach (var name in new[] { "bellyHold", "tailHold" })
            {
                object hold = Of<object>(hands, name);
                Vector3 At() => (Vector3)hold.GetType().GetField("wrist").GetValue(hold);
                int fits = 0, kicks = 0;
                for (float t = 0; t < 5; t += Dt)
                {
                    var was = At();
                    Step(Dt);
                    if (At() != was) fits++;
                    if (angler.Caught.GetComponent<Fish>().Kick > 0.1f) kicks++;
                }
                Debug.Log($"HANDS fitting {kind} {name}: {fits / 5f:0} a second, {kicks * Dt:0.0} of 5 s kicking");
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 200; i++) Call(hands, "Press", Of<HandPose>(hands, "photo"), -1, angler.Caught.GetComponent<Fish>(), true, 1f);
            Debug.Log($"HANDS fitting {kind}: {watch.Elapsed.TotalMilliseconds / 200:0.000} ms each, in the editor");
            Step(6);
        }
    });

    /// `BothHands`: a big carp and a catfish held, then a trout let go with both, every 0.32 s, large.
    static void BothHands() => Run(() =>
    {
        BareSize();
        Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable"); // or it lies milky on the water
        Step(1);
        foreach (var (kind, kg) in new[] { ("잉어", 2.8f), (Species.Catfish, 2f) }) { Land(kind, kg); Step(3); Seen(Eyes); Step(6); }
        Land("무지개송어", 1.2f); Step(3);
        angler.Reel = true; Step(Dt); angler.Reel = false; Step(1.2f);
        for (int i = 0; i < 16; i++) { Step(0.32f); Seen(Eyes); }
        Sheet("both-hands");
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `DeedsFloat`, `DeedsLure`: cast, winding slow and fast, strike and hook out, a picture every 0.1 s; move-*.csv holds each frame of both arms and the rod in the player's axes (Tools/hands/moves.py reads it).
    static void DeedsFloat() => Deeds(Tackle.Float);
    static void DeedsLure() => Deeds(Tackle.Lure);
    /// `AloneFloat`, `AloneLure`: the same with arms, rod and fish alone on grey, for a judge whom the lake would tell which is the game.
    static void AloneFloat() { alone = true; Deeds(Tackle.Float); alone = false; }
    static void AloneLure() { alone = true; Deeds(Tackle.Lure); alone = false; }
    static bool alone;
    static void Alone()
    {
        const int Apart = 31;
        foreach (var root in Of<Arm[]>(hands, "arms").Select(a => a.transform).Append(angler.Rod).Append(angler.Caught).Append(Of<Transform>(angler, "rigHook")))
            if (root) foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r is not LineRenderer) r.gameObject.layer = Apart;
        cam.cullingMask = 1 << Apart;
        var hd = cam.GetComponent<HDAdditionalCameraData>();
        (hd.clearColorMode, hd.backgroundColorHDR, hd.customRenderingSettings) = (HDAdditionalCameraData.ClearColorMode.Color, Color.gray, true);
        foreach (var off in new[] { FrameSettingsField.Water, FrameSettingsField.AtmosphericScattering, FrameSettingsField.Volumetrics, FrameSettingsField.VolumetricClouds, FrameSettingsField.CustomPass, FrameSettingsField.Decals })
        {
            hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)off] = true;
            hd.renderingPathCustomFrameSettings.SetEnabled(off, false);
        }
    }
    /// `Sway`: throw and strike in the world, every frame of them, to see how the picture moves; the camera's direction is at the end of each line.
    static void Sway() { sway = true; Deeds(Tackle.Lure); sway = false; }
    static bool sway;
    /// `Chase`: a short and a long throw of each rod as the eye goes after it. The log has how fast the view turns, how much of that changes in one frame,
    /// how long what flies is out of the picture and where in it (0 to 1) it comes down; the picture is of 0.3 s later, when the rings are there.
    static void Chase() => Run(() =>
    {
        BareSize(); Columns = 2;
        var walker = player.GetComponent<Walker>();
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly })
        {
            if (way != Tackle.Float) Take(way);
            foreach (float load in new[] { 0.45f, 1.6f })
            {
                Call(angler, "NewRig"); walker.Pitch = 8; Step(2);
                float turns = 0, most = 0, jerk = 0, gone = 0, longest = 0;
                Vector3 down = default;
                bool Tick(bool hold)
                {
                    float was = walker.Pitch;
                    angler.Hold = hold; Step(Dt);
                    cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); // Walker does this in play
                    float now = (walker.Pitch - was) / Dt;
                    (most, jerk, turns) = (Mathf.Max(most, Mathf.Abs(now)), Mathf.Max(jerk, Mathf.Abs(now - turns)), now);
                    down = cam.WorldToViewportPoint(angler.Sim.FloatPosition);
                    return angler.InWater;
                }
                for (float t = 0; t < load; t += Dt) Tick(true);
                float flies = 0;
                while (!Tick(false) && flies < 6) { flies += Dt; longest = Mathf.Max(longest, gone = down.z > 0 && down.x is > 0 and < 1 && down.y is > 0 and < 1 ? 0 : gone + Dt); }
                Debug.Log($"HANDS chase {way} {load:0.00} s: {Vector3.ProjectOnPlane(angler.Sim.FloatPosition - player.transform.position, Vector3.up).magnitude:0.0} m, down after {flies:0.00} s at {down.x:0.00} {down.y:0.00} of the picture; the view turns {most:0.0} degrees a second at most, {jerk:0.0} from one frame to the next, stands at {walker.Pitch:0.0}; out of the picture for {longest:0.00} s");
                for (float t = 0; t < 0.3f; t += Dt) Tick(false);
                Seen(Eyes);
                for (float t = 0; t < 2; t += Dt) Tick(false);
                Debug.Log($"HANDS chase and back: {walker.Pitch:0.0}, {most:0.0} at most, {jerk:0.0} in a frame");
            }
        }
        Sheet("chase");
        (Wide, High, Columns) = (800, 600, 4);
    });
    /// `SamePull`: does a change to how arms and rod look leave the line's pull alone? Instead of a live fish a fixed force straight away from the angler, always fresh. The log has the pull's sum and
    /// maximum over a strike (2.4 s) and 5 s of winding, and the sums of each half second. Run it with the code before and after: within 2 %.
    static void SamePull() => Run(() =>
    {
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly })
            foreach (float strength in new[] { 5f, 26f })
            {
                Take(way); Step(3);
                void Pulls(string what, int frames, Action<int> before)
                {
                    float most = 0, sum = 0, half = 0; var halves = "";
                    for (int i = 0; i < frames; i++)
                    {
                        before(i);
                        if (angler.Sim.Fish == FishState.Hooked) { foreach (string f in new[] { "heading", "wanted" }) Set(angler.Sim, f, Vector3.left); Set(angler.Sim, "running", true); Set(angler.Sim, "timer", 99f); typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 1f); }
                        Step(Dt);
                        float pull = angler.Sim.Tension; most = Mathf.Max(most, pull); sum += pull * Dt; half += pull * Dt;
                        if (i % 30 == 29) { halves += $" {half:0.000}"; half = 0; }
                    }
                    Debug.Log($"PULL {way} {strength:0} N {what}: sum {sum:0.000} Ns, max {most:0.000} N, line {angler.Sim.LineLength:0.000} m, {angler.Sim.Fish};{halves}");
                }
                Pulls("strike", 144, i => { if (i == 6) Hooked(1.2f, 9, 0, strength); angler.Hold = i == 6; });
                Pulls("wind", 300, i => angler.Reel = true);
                angler.Reel = false;
                Call(angler, "NewRig"); Step(1);
            }
    });

    static void Deeds(Tackle way) => Run(() =>
    {
        (Wide, High, Columns) = (640, 360, 7);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
        string name = way == Tackle.Lure ? "lure" : "float";
        var parts = Of<Arm[]>(hands, "arms").Select(a => new[] { "upper", "fore", "hand", "thumb_tip", "index_tip" }.Select(n => a.GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray()).ToArray();
        void Film(string what, float seconds, Action<int> before = null, int each = 6)
        {
            var lines = new System.Text.StringBuilder();
            float most = 0, pulls = 0;
            string At(Vector3 v) => $",{v.x:0.00000},{v.y:0.00000},{v.z:0.00000}";
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
            {
                before?.Invoke(i);
                Step(Dt);
                if (sway) cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); // Walker does this in play
                var (body, rod) = (player.transform, angler.Rod);
                lines.Append($"{(i + 1) * Dt:0.0000},{Of<float>(angler, "winding"):0.000}" + At(body.InverseTransformPoint(cam.transform.position)) + At(body.InverseTransformPoint(rod.position)) + At(body.InverseTransformDirection(rod.forward)) + At(body.InverseTransformPoint(angler.Tip)));
                foreach (var p in parts) lines.Append(At(body.InverseTransformPoint(p[0].position)) + At(body.InverseTransformPoint(p[1].position)) + At(body.InverseTransformPoint(p[2].position)) + At(body.InverseTransformDirection(p[2].up)) + At(rod.InverseTransformPoint(p[2].position)));
                lines.Append(At(rod.InverseTransformVector((parts[0][3].position + parts[0][4].position) / 2 - angler.Knob.position)) + At(body.InverseTransformDirection(cam.transform.forward))).Append('\n');
                pulls += angler.Sim.Tension * Dt; most = Mathf.Max(most, angler.Sim.Tension);
                if (i % each == each - 1) { if (alone) Alone(); Seen(Eyes); }
            }
            Debug.Log($"DEED {name} {what}: pull {most:0.00} N at most, {pulls:0.00} Ns; {angler.Sim.Fish}, line {angler.Sim.LineLength:0.00} m, float {Vector3.ProjectOnPlane(angler.Sim.FloatPosition - player.transform.position, Vector3.up).magnitude:0.00} m away"); // what only looks may not change
            File.WriteAllText($"{folder}/move-{what}-{name}.csv", lines.ToString());
            Sheet($"move-{what}-{name}");
        }
        Take(way); Step(2);
        if (sway)
        {
            Columns = 8;
            player.GetComponent<Walker>().Pitch = 8;
            angler.Hold = true; Step(0.8f);
            Film("sway-cast", 0.8f, i => angler.Hold = i < 3, 1);
            Step(5);
            Film("sway-strike", 0.8f, i => { if (i == 3) Hooked(1.2f, 9); angler.Hold = i == 3; }, 1);
            (Wide, High, Columns) = (800, 600, 4);
            return;
        }
        Film("cast", 3.5f, i => { angler.Hold = i < 54; angler.Reel = i > 170; });
        if (way == Tackle.Lure) { angler.Reel = true; Step(1); Film("wind", 3.8f); angler.Reel = false; }
        Hooked(1.2f, 9); Step(1.5f);
        if (way == Tackle.Float) { angler.Reel = true; Step(1); Film("wind", 1.7f); angler.Reel = false; }
        Call(angler, "NewRig"); Step(1);
        angler.Hold = true; Step(0.8f); angler.Hold = false; Step(4);
        Film("strike", 2.4f, i => { if (i == 18) Hooked(1.2f, 9); angler.Hold = i == 18; });
        if (way == Tackle.Float) Land("붕어", 0.3f); else Land("무지개송어", 1.2f);
        Step(3);
        Film("hook", 4.2f, i => angler.Reel = i == 0);
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `Arms`: rest, walk, cast, winding, strike and fight, a fish lifted, with the lure rod: every 0.1 s from the eye. `ArmsOut`: the arms alone on grey, from before the player, a little to the right.
    /// arms-*.csv: the shoulder, elbow and wrist of the left and the right arm each frame, in the eye's own axes (Tools/hands/arms.py).
    static void Arms() => ArmsFilm(false);
    static void ArmsOut() { alone = true; ArmsFilm(true); alone = false; }
    static void ArmsFilm(bool outside) => Run(() =>
    {
        (Wide, High, Columns) = (480, 270, 8);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
        var parts = Of<Arm[]>(hands, "arms").Select(a => new[] { "upper", "fore", "hand" }.Select(n => a.GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray()).ToArray();
        void Film(string what, float seconds, Action<int> before = null)
        {
            var lines = new System.Text.StringBuilder();
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
            {
                before?.Invoke(i);
                Step(Dt);
                lines.Append($"{(i + 1) * Dt:0.0000}");
                foreach (var p in parts) foreach (var bone in p) { var v = cam.transform.InverseTransformPoint(bone.position); lines.Append($",{v.x:0.0000},{v.y:0.0000},{v.z:0.0000}"); }
                lines.Append('\n');
                if (i % 6 != 5) continue;
                if (alone) Alone();
                if (outside) Shot(cam.transform.TransformPoint(0.75f, 0.1f, 1.45f), cam.transform.TransformPoint(0, -0.3f, 0.1f), 45); else Seen(Eyes);
            }
            File.WriteAllText($"{folder}/arms-{what}.csv", lines.ToString());
            Sheet($"arms-{what}{(outside ? "-out" : "")}");
        }
        Take(Tackle.Lure); Step(2);
        Film("rest", 0.8f);
        var feet = player.GetComponent<Footsteps>();
        float gone = 0;
        var stood = player.transform.position;
        void Walks(float pace)
        {
            gone += pace * Dt / 1.2f;
            player.transform.position += player.transform.right * (pace * Dt);
            Set(feet, "walked", gone % 1); Set(feet, "foot", (int)gone % 2 == 0 ? 1 : -1);
            typeof(Footsteps).GetProperty("Pace").SetValue(feet, pace);
        }
        Film("walk", 1.6f, _ => Walks(2.4f));
        Walks(0); player.transform.position = stood; Step(1.5f);
        Film("cast", 3.2f, i => { angler.Hold = i < 54; angler.Reel = i > 150; });
        angler.Reel = true; Step(1); Film("wind", 0.8f); angler.Reel = false;
        Call(angler, "NewRig"); Step(1); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(4);
        Film("strike", 2.4f, i => { if (i == 18) Hooked(1.2f, 9); angler.Hold = i == 18; angler.Reel = i > 100; });
        angler.Reel = false; Land("무지개송어", 1.2f);
        Film("lift", 3.2f);
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `Longest`: what the player looks at longest, from the eye, a picture every 0.1 s: rest, one turn of the crank, cast, strike and hold. The same fish each run.
    static void Longest() => Run(() =>
    {
        FilmSize(); (Wide, High) = (800, 450); rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        UnityEngine.Random.InitState(1);
        void Strip(string what, int shown, Action<int> before = null) { for (int i = 0; i < shown; i++) {
                before?.Invoke(i); Step(0.1f); Seen(Eyes);
                var t = Of<Arm[]>(hands, "arms")[1].GetComponentsInChildren<Transform>(true); Vector3 At(string n) => cam.transform.InverseTransformPoint(t.First(x => x.name == n).position);
                Vector3 fore = At("fore") - At("hand"), palm = -(cam.transform.InverseTransformDirection(Of<HandPose>(hands, "holding").Rotation * Vector3.forward)), r = cam.transform.InverseTransformDirection(angler.Rod.forward);
                Vector2 a = cam.WorldToViewportPoint(cam.transform.TransformPoint(At("hand"))), b = cam.WorldToViewportPoint(cam.transform.TransformPoint(At("hand") + fore * 0.4f));
                Debug.Log($"LONG {what} {i}: wrist {At("hand")}, forearm {fore.normalized}, hand's back {palm}, between {Vector3.Angle(fore, palm):0}, asked {Of<float>(hands, "asked"):0}, rod {r}, under {Of<float>(hands, "under"):0}, in the picture {Mathf.Atan2(a.y - b.y, (b.x - a.x) * 16 / 9) * Mathf.Rad2Deg:0} degrees under level");
            } Sheet($"longest-{what}"); }
        Take(Tackle.Lure); Step(2);
        Strip("rest", 1);
        Strip("cast", 25, i => angler.Hold = i < 13);
        Step(2); angler.Reel = true; Step(1.5f); Strip("wind", 10); angler.Reel = false; Step(1);
        Strip("strike", 20, i => { if (i == 1) Hooked(1.2f, 9); angler.Hold = i == 1; angler.Reel = i > 14; });
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `Short`: a small crucian wound right up to the float rod, off to the right and to the left, and kept untired there, 7.5 s from 2 m of line on, every 0.25 s. SHORT: how far tip and fish travel in them and how often the rod changes its side.
    static void Short() => Short(Tackle.Float, "붕어", 0.18f, "");
    /// `ShortLure`, `ShortFly`: the same with the other rods and the fish they catch.
    static void ShortLure() { Short(Tackle.Lure, "쏘가리", 0.3f, "-lure-300"); Short(Tackle.Lure, "무지개송어", 1, "-lure-1000"); }
    static void ShortFly() { Short(Tackle.Fly, "산천어", 0.2f, "-fly-200"); Short(Tackle.Fly, "무지개송어", 1, "-fly-1000"); }
    static void Short(Tackle way, string kind, float kg, string name)
    {
        foreach (float side in new[] { 3f, -3f }) Run(() =>
        {
            FilmSize(); Columns = 10;
            UnityEngine.Random.InitState(3); Call(angler, "NewRig"); Step(1); Thrown(way);
            float fold = 0; int folded = 0;
            Hooked(kg, 6, side, way == Tackle.Float ? 2 : 10 * kg, kind); angler.Hold = true; Step(Dt); angler.Hold = false; Set(angler.Sim, "timer", 1f);
            var tired = typeof(FishingSim).GetProperty("Stamina"); angler.Reel = true;
            for (int i = 0; i < 60 * 20 && angler.Sim.LineLength > 2.1f; i++) { tired.SetValue(angler.Sim, 0.5f); Step(Dt); }
            float tips = 0, fishes = 0, was = Of<float>(angler, "leanSide"), swung = 0; int turned = 0, slack = 0; var tip = angler.Sim.Line[0]; var at = angler.Sim.HookPosition;
            for (int f = 0; f < 30; f++)
            {
                for (int i = 0; i < 15; i++)
                {
                    tired.SetValue(angler.Sim, 0.5f); Step(Dt);
                    tips += Vector3.Distance(tip, tip = angler.Sim.Line[0]); fishes += Vector3.Distance(at, at = angler.Sim.HookPosition);
                    float lean = Of<float>(angler, "leanSide"); if (lean * was < 0) turned++; was = lean;
                    var off = at - tip; off.y = 0; if (f > 3) swung = Mathf.Max(swung, off.magnitude); if (angler.Sim.Tension < 0.05f) slack++;
                    var bent = ((RodBeam)typeof(Angler).GetMethod("Beam", Own).Invoke(angler, null)).Points; float by = Vector3.Angle(bent[1] - bent[0], bent[^1] - bent[^2]); fold = Mathf.Max(fold, by); if (by > 100) folded++;
                }
                Seen(Eyes);
            }
            Debug.Log($"SHORT {way} {kg} kg {side}: {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m, tip {tips:0.0} m, fish {fishes:0.0} m, sides changed {turned}, furthest from under the tip after 1 s {swung:0.0} m, slack {slack * Dt:0.0} s, tip bent by {fold:0} degrees at most, over 100 for {folded * Dt:0.0} s");
            for (int i = 0; i < 180 && angler.Sim.Fish == FishState.Hooked; i++) { tired.SetValue(angler.Sim, 0.05f); Step(Dt); }
            angler.Reel = false; Debug.Log($"SHORT {way} {kg} kg {side}: tired, {angler.Sim.Fish}");
            Sheet((side > 0 ? "short-right" : "short-left") + name); Columns = 5;
        });
    }

    /// `Flung`: a crucian on the float rod wound in to half a metre and held there 6 s, at 60, 30 and 17 frames a second. FLUNG lines: whether it is thrown about; pictures of the slowest, every 0.24 s.
    static void Flung()
    {
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 0.06f }) foreach (float kg in new[] { 0.15f, 0.28f, 0.4f }) Run(() =>
        {
            bool seen = dt > 0.05f; if (seen) { FilmSize(); Columns = 10; }
            void Pace() { angler.Tick(dt); hands.Draw(dt); }
            UnityEngine.Random.InitState(3); Call(angler, "NewRig"); Step(1); Thrown(Tackle.Float);
            var s = Species.Of("붕어"); Hooked(kg, 6, -1, s.might + s.pull * kg, "붕어"); angler.Hold = true; Step(Dt); angler.Hold = false; Set(angler.Sim, "timer", 1f);
            var tired = typeof(FishingSim).GetProperty("Stamina"); angler.Reel = true;
            for (float t = 0; t < 20 && angler.Sim.LineLength > 0.55f; t += dt) { tired.SetValue(angler.Sim, 0.5f); Pace(); }
            float high = -9, out_ = -9, most = 0, fast = 0, tips = 0, mean = 0, turn = 0; int slack = 0, n = 0; var at = angler.Sim.HookPosition; var tip = angler.Sim.Line[0];
            for (float t = 0; t < 6; t += dt, n++)
            {
                tired.SetValue(angler.Sim, 0.5f); Pace(); if (seen && n % 4 == 0 && n < 80) Seen(Eyes);
                float pull = angler.Sim.Tension; mean += pull; most = Mathf.Max(most, pull); if (pull < 0.05f) slack++;
                fast = Mathf.Max(fast, Vector3.Distance(at, at = angler.Sim.HookPosition) / dt); tips = Mathf.Max(tips, Vector3.Distance(tip, tip = angler.Sim.Line[0]) / dt);
                high = Mathf.Max(high, at.y - tip.y); out_ = Mathf.Max(out_, at.y - Of<float>(angler, "waterAt"));
                var b = ((RodBeam)typeof(Angler).GetMethod("Beam", Own).Invoke(angler, null)).Points; turn += Vector3.Angle(b[1] - b[0], b[^1] - b[^2]);
            }
            angler.Reel = false; if (seen) Sheet($"flung-{kg * 1000:0}"); Columns = 5;
            Debug.Log($"FLUNG {dt * 1000:0} ms {kg} kg: {angler.Sim.Fish}, fish over the tip {high:0.00} m, over the water {out_:0.0} m, fish {fast:0.0} m/s, tip {tips:0.0} m/s, pull {mean / n:0.0} N, most {most:0.0}, slack {100f * slack / n:0} %, rod bent {turn / n:0} deg");
        });
    }

    /// `Tires`: no pictures: from 2 m of line and half its strength on, how many seconds until a fish is landed by itself. TIRES lines, to set two versions of the rod against each other.
    static void Tires()
    {
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly }) foreach (float kg in new[] { 0.18f, 0.5f, 1.2f }) for (int seed = 1; seed <= 3; seed++)
        {
            int k = seed;
            Run(() =>
            {
                UnityEngine.Random.InitState(k); Call(angler, "NewRig"); Step(1); Thrown(way);
                Hooked(kg, 6, k * 3 - 6, 10 * kg, "붕어"); angler.Hold = true; Step(Dt); angler.Hold = false; Set(angler.Sim, "timer", 1f);
                var tired = typeof(FishingSim).GetProperty("Stamina"); angler.Reel = true;
                for (int i = 0; i < 60 * 20 && angler.Sim.LineLength > 2; i++) { tired.SetValue(angler.Sim, 0.5f); Step(Dt); }
                int n = 0; float sum = 0; for (; n < 60 * 40 && angler.Sim.Fish == FishState.Hooked; n++) { angler.Reel = angler.Sim.Tension < 7; Step(Dt); sum += angler.Sim.Tension; }
                angler.Reel = false; Debug.Log($"TIRES {way} {kg} kg {k}: {n * Dt:0.0} s, mean pull {sum / Mathf.Max(1, n):0.0} N, {angler.Sim.Fish}");
            });
        }
    }

    /// `Receives`: a small crucian and a trout up on the line of the float rod into the hand, every 0.1 s, then the hook out, every 0.25 s. RECEIVE: when the hand closed, and how far palm and fish were apart on the way.
    static void Receives() => Receives(Tackle.Float, "", ("붕어", 0.082f), ("산천어", 0.3f), ("무지개송어", 1.2f));
    static void ReceivesLure() => Receives(Tackle.Lure, "-lure", ("쏘가리", 0.3f), ("무지개송어", 1));
    static void ReceivesFly() => Receives(Tackle.Fly, "-fly", ("산천어", 0.2f), ("무지개송어", 1), ("무지개송어", 0.6f));
    static void ReceivesEel() => Receives(Tackle.Float, "-eel", (Species.Eel, 0.3f));
    /// `ReceivesBoat`, `ReceivesRock`: the fly rod again, seated in the boat on the open lake and standing 1 m over the water. APART: from the palm and the nearest fingertip to the fish's skin, mm.
    static void ReceivesBoat() => Receives(Tackle.Fly, "-boat", ("산천어", 0.2f), ("무지개송어", 1));
    static void ReceivesBoatFloat() => Receives(Tackle.Float, "-boat", ("무지개송어", 1.6f));
    /// `ReceivesKinds`: on the float rod those for both arms that still come up on the line: does the thumb lie on the flank?
    static void ReceivesKinds() => Receives(Tackle.Float, "-kinds", ("산천어", 0.55f), ("무지개송어", 1.2f), ("잉어", 1.4f));
    static void ReceivesRock() => Receives(Tackle.Fly, "-rock", ("산천어", 0.2f), ("무지개송어", 1));
    static void Aboard()
    {
        var boat = Object.FindAnyObjectByType<Boat>(); Call(boat, "Awake");
        boat.Lay(new Pose(new Vector3(800, 0, 40), Quaternion.Euler(0, -90, 0)));
        typeof(Rower).GetProperty("Under", Own | BindingFlags.Static).SetValue(null, boat);
        player.GetComponent<Walker>().Seated = true; cam.transform.localPosition = Vector3.up;
        player.transform.SetPositionAndRotation(boat.transform.TransformPoint((Vector3)typeof(Rower).GetField("Seat", Own | BindingFlags.Static).GetValue(null)) + Vector3.down, Quaternion.Euler(0, -90, 0));
    }
    static void Receives(Tackle way, string name, params (string, float)[] what)
    {
        foreach (var (kind, kg) in what) Run(() =>
        {
            FilmSize(); Columns = 10; if (name == "-boat") Aboard(); if (name == "-rock") player.transform.position += Vector3.up * (Of<float>(angler, "waterAt") + 1 - player.transform.position.y);
            UnityEngine.Random.InitState(2); Call(angler, "NewRig"); Step(1); Thrown(way); var apart = new System.Text.StringBuilder();
            var tips = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true).Where(t => t.name.EndsWith("_3")).ToArray();
            Call(angler, "Be", Species.Of(kind), kg); foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            var at = player.transform.position + new Vector3(-6, 0, 0.5f); at.y = Of<float>(angler, "waterAt") - 0.5f; angler.Sim.Hook(at, kg, 10 * kg);
            var tired = typeof(FishingSim).GetProperty("Stamina");
            for (int i = 0; i < 60 * 40 && angler.Sim.Fish == FishState.Hooked; i++) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(Dt); }
            angler.Reel = false; float longest = 0, shoulder = 0; float closed = -1; var line = new System.Text.StringBuilder();
            var palm = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true).First(t => t.name == "middle_1");
            for (int f = 0; f < 30; f++)
            {
                for (int i = 0; i < 6; i++) { Step(Dt); if (closed < 0 && angler.InHand) { closed = f * 0.1f + (i + 1) * Dt; Debug.Log($"TOUCH {way}{name} {kg} as it closes:{Touching()}"); }
                    foreach (var arm in Of<Arm[]>(hands, "arms")) if (arm.gameObject.activeInHierarchy) { var b = arm.GetComponentsInChildren<Transform>(true); Vector3 At(string n) => b.First(t => t.name == n).position; longest = Mathf.Max(longest, Vector3.Distance(At("upper"), At("fore")) + Vector3.Distance(At("fore"), At("hand"))); shoulder = Mathf.Max(shoulder, Vector3.Distance(At("upper"), cam.transform.position)); } }
                Seen(Eyes); var q = cam.transform.InverseTransformPoint(angler.Cradle); var body = angler.Caught.GetComponent<Fish>(); apart.Append($" {body.Off(palm.position) * 1000:0}/{tips.Min(t => body.Off(t.position)) * 1000:0}"); line.Append($" {q.x * 100:0}/{q.y * 100:0}/{q.z * 100:0} {Vector3.Distance(palm.position, angler.Cradle) * 100:0}");
            }
            Debug.Log($"RECEIVE {way} {kind} {kg}: {angler.Sim.Fish}, in the hand at {closed:0.00} s; belly in the view and from the palm, cm:{line}");
            Debug.Log($"TOUCH {way}{name} {kg}:{Touching()}");
            Debug.Log($"ARM {way}{name} {kg}: shoulder to wrist {longest * 100:0.0} cm at most, shoulder from the eye {shoulder * 100:0} cm at most");
            Debug.Log($"APART {way}{name} {kg}:{apart}");
            Step(0.5f); angler.Reel = true; Step(Dt); angler.Reel = false;
            for (int f = 0; f < 20; f++) { Step(0.2f); cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); Seen(Eyes); }
            Sheet($"receive{name}-{kg * 1000:0}"); Columns = 5;
        });
    }

    /// `StruckSides`: strike and hold with the fish to the left, ahead and to the right, a row each, every 0.2 s from the moment before; then the same wound. NEAREST: the winding hand from the eye.
    static void StruckSides() { StruckSides(Tackle.Float); StruckSides(Tackle.Lure); }
    static void StruckSides(Tackle way) => Run(() =>
    {
        FilmSize(); Columns = 10;
        foreach (float side in new[] { -5f, 0, 5 })
        {
            UnityEngine.Random.InitState(1); Call(angler, "NewRig"); Step(1); Thrown(way); Step(0.5f);
            float near = 9; Transform knuckle = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true).First(t => t.name == "middle_1");
            for (int i = 0; i < 20; i++)
            {
                if (i == 1) { Hooked(1.2f, 9, side); angler.Hold = true; Step(Dt); angler.Hold = false; }
                angler.Reel = i > 9;
                for (int k = 0; k < 12; k++) { Step(Dt); near = Mathf.Min(near, Vector3.Distance(cam.transform.position, knuckle.position)); }
                if (i < 10 || i % 2 == 1 && i > 9) Seen(Eyes);
            }
            while (panels.Count % Columns != 0) Seen(Eyes);
            angler.Reel = false; Debug.Log($"NEAREST {way} {side}: {near * 100:0} cm");
        }
        Sheet($"struck-{way}".ToLower()); Columns = 5;
    });

    /// `Strikes`: float and spinning rod, five seeds, no pictures: the line's pull every 0.1 s for 2 s after a strike with a fish on. STRIKE lines, to set two versions of the pose against each other.
    static void Strikes()
    {
        foreach (var way in new[] { Tackle.Float, Tackle.Lure }) for (int seed = 1; seed <= 5; seed++)
        {
            int k = seed;
            Run(() =>
            {
                UnityEngine.Random.InitState(k); Call(angler, "NewRig"); Step(1); Thrown(way);
                Hooked(0.4f * k, 9); angler.Hold = true; Step(Dt); angler.Hold = false;
                var line = new System.Text.StringBuilder($"STRIKE {way} {k}:"); float most = 0, sum = 0;
                for (int i = 0; i < 120; i++) { Step(Dt); float pull = angler.Sim.Tension; most = Mathf.Max(most, pull); sum += pull; if (i % 6 == 5) line.Append($" {pull:0.0}"); }
                Debug.Log(line.Append($" N, most {most:0.0}, mean {sum / 120:0.00}, {angler.Sim.Fish}"));
            });
        }
    }

    /// `ArmsBig`: the sleeves large, from the eye: at rest, winding, with a fish on, a trout in both arms; then the same looking 30 degrees down.
    static void ArmsBig() => Run(() =>
    {
        (Wide, High, Columns) = (1280, 720, 2);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        void Both() { Seen(Eyes); var was = cam.transform.localRotation; cam.transform.localRotation = Quaternion.Euler(30, 0, 0); Step(0.8f); Seen(Eyes); cam.transform.localRotation = was; Step(0.8f); }
        Take(Tackle.Lure); Step(2); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(3);
        angler.Reel = true; Step(1.2f); Both(); angler.Reel = false;
        Hooked(1.2f, 9); angler.Reel = true; Step(2); Both(); angler.Reel = false;
        Land("무지개송어", 1.2f); Step(3); Both();
        Sheet("arms-big");
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `Lift`: a trout comes up on the line and into the hands, every 0.2 s: where the arm under it comes from.
    static void Lift() => Run(() =>
    {
        (Wide, High, Columns) = (640, 360, 4);
        Take(Tackle.Lure); Step(2); Land("무지개송어", 1.2f);
        var arm = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true); Transform At(string n) => arm.First(t => t.name == n);
        for (int i = 0; i < 16; i++)
        {
            Step(0.2f); Seen(Eyes);
            Vector3 lower = At("fore").position - At("hand").position;
            Debug.Log($"LIFT {i} {Of<object>(hands, "job")} crossed {Of<float>(hands, "crossed"):0.00}, elbow {-100 * lower.y:0} cm under, {100 * cam.transform.InverseTransformVector(lower).x:0} cm to the side, wrist {Vector3.Angle(-At("hand").up, lower):0}");
        }
        Sheet("lift");
    });

    /// `Freed`: a trout let go with both hands, every 0.15 s.
    static void Freed() => Freed("무지개송어", 1.2f, 0, 54, 0.15f, "go-rainbow");
    /// `FreedOne`, `FreedTiny`: a small one from one hand and one that lies on the palm, from the hand at the hook until it is gone.
    static void FreedOne() => Freed("산천어", 0.3f, 0.9f, 36, 0.1f, "go-one");
    static void FreedTiny() => Freed("피라미", 0.06f, 2.7f, 24, 0.1f, "go-tiny");
    /// `FreedOff`: one from both hands and a carp, from the last moment in them until the angler stands: does the eye go along, do the empty hands wait.
    static void FreedOff() { Freed("무지개송어", 0.7f, -0.2f, 24, 0.2f, "go-off"); Freed("잉어", 3.5f, -0.2f, 24, 0.2f, "go-carp"); }
    /// `FreedStop`: a second after a trout is free the player looks, steps or presses: the eye is theirs at once, or comes back.
    static void FreedStop()
    {
        foreach (string by in new[] { "nothing", "mouse", "step", "button" }) Run(() =>
        {
            Step(1); Land("무지개송어", 0.7f); Step(3.3f);
            angler.Reel = true; Step(Dt); angler.Reel = false;
            while (Of<float>(angler, "letting") < (float)typeof(Angler).GetProperty("Swims", Own).GetValue(angler) + 1) Step(Dt);
            void Still(string field, object to) => typeof(Controls).GetField(field, Own | BindingFlags.Static).SetValue(null, to);
            float led = Of<float>(angler, "led"); var keys = InputSystem.AddDevice<Keyboard>();
            if (by == "mouse") { Still("lookFrame", Time.frameCount); Still("look", new Vector2(3, 0)); }
            if (by == "step") { keys.MakeCurrent(); InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W)); InputSystem.Update(); }
            if (by == "button") angler.Hold = true;
            Step(Dt); Debug.Log($"FREED {by}: led {led:0.0}, then {Of<float>(angler, "led"):0.0}, lingers {angler.Lingers}");
            Step(1); Debug.Log($"FREED {by}: a second later {Of<float>(angler, "led"):0.0}, rod hand {angler.Carried:0.00}");
            angler.Hold = false; Still("look", Vector2.zero); InputSystem.RemoveDevice(keys);
        });
    }
    static void Freed(string kind, float kg, float from, int frames, float each, string name)
    {
        (Wide, High, Columns) = (640, 400, 6);
        Run(() =>
        {
            Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
            Step(1);
            Land(kind, kg); Step(3.3f);
            angler.Reel = true; Step(Dt); angler.Reel = false;
            if (from > 0) Step(from);
            else while (Of<float>(angler, "letting") < (float)typeof(Angler).GetProperty("Swims", Own).GetValue(angler) + from) Step(Dt);
            for (int i = 0; i < frames; i++)
            {
                Step(each);
                Seen(Eyes);
                var hand = Of<HandPose>(hands, "now").Bend;
                Debug.Log($"FREED {i:00} borne {angler.Borne:0.00} open {angler.Opened:0.00}, eye led {Of<float>(angler, "led"):0.0}, rod hand {angler.Carried:0.00}, bends {string.Join("  ", Enumerable.Range(1, 4).Select(f => $"{hand[f, 0]:0}/{hand[f, 1]:0}/{hand[f, 2]:0}"))}");
            }
            Sheet(name);
        });
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `Upstream`: a masu held in the water with its head every way a brook may come from, degrees to the right of straight ahead.
    static void Upstream()
    {
        (Wide, High, Columns) = (640, 400, 6);
        Run(() =>
        {
            Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
            Step(1);
            foreach (int way in new[] { 0, 45, 90, 105, 135, 180, -150, -120, -90, -60, -40, -20 })
            {
                Land("산천어", 0.2f); Step(3.3f);
                angler.Reel = true; Step(Dt); angler.Reel = false;
                var ahead = Vector3.ProjectOnPlane(Of<Vector3>(angler, "bank") - player.transform.position, Vector3.up).normalized;
                foreach (string s in new[] { "going", "headed" }) Set(angler, s, Quaternion.Euler(0, way, 0) * ahead);
                Set(angler, "fits", way is > -35 and < 110);
                Step(3.3f); Seen(Eyes); Step(6);
            }
            Sheet("upstream");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `Soaked`: the arms as a masu is let go, with the scum that the wind lays along the shore and without it. The log has how high elbow and wrist are over the water and over the ground.
    static void Soaked() => Run(() =>
    {
        Step(1); Land("산천어", 0.2f); Step(3.3f);
        angler.Reel = true; Step(Dt); angler.Reel = false;
        Step(1.5f);
        var lane = Object.FindAnyObjectByType<FoamLane>().gameObject;
        Seen(Eyes);
        lane.SetActive(false); Seen(Eyes);
        lane.SetActive(true);
        Sheet("soaked");
        var ground = Terrain.activeTerrain;
        foreach (var arm in Of<Arm[]>(hands, "arms"))
            foreach (string part in new[] { "upper", "fore", "hand" })
            {
                var at = Of<Transform>(arm, part).position;
                Debug.Log($"HANDS {arm.name} {part}: {(at.y - Of<float>(angler, "waterAt")) * 100:0.0} cm over the water, {(at.y - ground.SampleHeight(at) - ground.transform.position.y) * 100:0.0} over the ground, in the view {cam.transform.InverseTransformPoint(at):0.00}");
            }
    });

    /// `SleeveLate`: sleeves in the lake with a trout let go, at noon, at dusk and by the lantern, a sheet each, larger.
    static void SleeveLate()
    {
        foreach (float hour in new[] { 12, 19.5f, 23.5f }) Run(() =>
        {
            FilmSize(); (Wide, High, Columns) = (1280, 720, 2); rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Hour(hour); Step(1); Land("무지개송어", 1); Step(3.3f);
            angler.Reel = true; Step(Dt); angler.Reel = false; Step(0.5f);
            for (int i = 0; i < 4; i++) { Step(i == 0 ? 0.6f : 0.9f); cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); Seen(Eyes); }
            Sheet($"sleeve-{hour * 10:0}"); Columns = 5;
        });
    }

    /// `TraderNoon`, `TraderGrey`: the trader from the bow as the player stands there, then nearer on the left cuff and on the boots from both sides. `TraderNod`: the bargain's nod, every 0.1 s, near.
    static void TraderNoon() => TraderSeen("noon", d => d.Cloud < 0.1f);
    static void TraderGrey() => TraderSeen("grey", d => d.Cloud > 0.8f);
    static void TraderNod() => TraderSeen("nod", d => d.Cloud < 0.1f);
    static void TraderDusk() => TraderSeen("dusk", d => d.Cloud < 0.1f, 19.5);
    static void TraderLamp() => TraderSeen("lamp", d => d.Cloud < 0.1f, 23.5);
    /// `TraderLevels`: where the levels change (LEVEL lines), the nearer and the farther one from there, as seen and larger.
    static void TraderLevels() => TraderSeen("levels", d => d.Cloud < 0.1f);
    static void TraderSeen(string name, Func<Weather.Sky, bool> sky, double hour = 12) => Run(() =>
    {
        bool nods = name == "nod";
        (Wide, High, Columns) = nods ? (640, 480, 6) : name == "levels" ? (960, 720, 4) : (1280, 960, 3);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (!player.TryGetComponent(out Trader trader)) { TraderBuilder.Add(player, ground); trader = player.GetComponent<Trader>(); } // the saved scene may be from before the trader
        camper.Begin();
        trader.Begin(camper);
        trader.boat.gameObject.SetActive(true);
        Object.FindAnyObjectByType<Day>().Show(Enumerable.Range(2, 400).Select(d => d * 24 + hour).First(c => Weather.At(c) is var w && sky(w) && w.Wet == 0));
        var boat = trader.boat;
        Vector3 In(float x, float y, float z) => boat.TransformPoint(new Vector3(x, y, z));
        var eye = In(0.3f, 1.6f, 2.4f); // on the stones at the bow
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(In(0, 0.6f, -1.3f) - eye));
        player.GetComponent<Hands>().enabled = false;
        foreach (Transform t in cam.transform) t.gameObject.SetActive(false); // nothing in the hands before the lens
        for (int i = 0; i < 90; i++) Call(trader, "Look", i / 30f, 1 / 30f);
        Vector3 cuff = In(-0.28f, 0.5f, -1.2f), boots = In(0, 0.24f, -1.06f);
        if (name == "lamp")
        {
            var lantern = player.GetComponent<Lantern>();
            lantern.Begin(camper);
            Call(lantern, "Drop", new Pose(In(-0.25f, 0.5f, 1.3f), boat.rotation)); // on the crates at the bow
            Call(lantern, "Light", true);
        }
        if (name == "dusk" || name == "lamp") { cam.targetTexture = rt; Settle(cam, player); }
        if (name == "levels")
        {
            var group = trader.head.GetComponentInParent<LODGroup>(true);
            var levels = group.GetLODs();
            var middle = group.transform.TransformPoint(group.localReferencePoint);
            // A skinned level just switched on, or forced, is not drawn here without a frame of play: still copies stand in.
            var copies = levels.Select(l =>
            {
                var from = (SkinnedMeshRenderer)l.renderers[0];
                var copy = new GameObject(from.name, typeof(MeshFilter), typeof(MeshRenderer));
                copy.transform.SetPositionAndRotation(from.transform.position, from.transform.rotation);
                var mesh = new Mesh();
                from.BakeMesh(mesh, true);
                copy.GetComponent<MeshFilter>().sharedMesh = mesh;
                copy.transform.localScale = from.transform.lossyScale;
                copy.GetComponent<MeshRenderer>().sharedMaterial = from.sharedMaterial;
                return copy;
            }).ToArray();
            group.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++)
            {
                float away = group.size * group.transform.lossyScale.y * QualitySettings.lodBias / (2 * Mathf.Tan(30 * Mathf.Deg2Rad) * levels[i].screenRelativeTransitionHeight);
                var from = middle + Vector3.ProjectOnPlane(boat.forward, Vector3.up).normalized * away;
                from.y = Mathf.Max(Ground(from), 0) + 1.6f;
                Debug.Log($"LEVEL {i} to {i + 1} at {away:0.0} m, bias {QualitySettings.lodBias}, size {group.size:0.00}");
                foreach (float lens in new[] { 60, Mathf.Min(40, 75 / away) }) for (int k = i; k < i + 2; k++) { for (int l = 0; l < 3; l++) copies[l].SetActive(l == k); Shot(from, middle, lens); }
            }
            Sheet("trader-levels");
            return;
        }
        if (nods) Set(trader, "nod", 0f);
        for (int i = 0; nods && i < 12; i++)
        {
            Shot(eye, In(0, 0.62f, -1.3f), 17);
            for (int k = 0; k < 3; k++) Call(trader, "Look", 3 + i * 0.1f + k / 30f, 1 / 30f);
        }
        if (!nods) foreach (var (from, at, lens) in new[] { (eye, In(0, 0.5f, -1.3f), 60f), (eye, cuff, 12f), (eye, boots, 16f), (In(-0.9f, 0.9f, -0.5f), cuff, 24f), (In(0.5f, 0.9f, -0.2f), boots, 30f), (In(-0.5f, 0.9f, -0.2f), boots, 30f) }) Shot(from, at, lens);
        if (name == "dusk")
        {
            var tent = GameObject.Find("camp_tarp").GetComponentInChildren<Renderer>().bounds.center;
            foreach (var way in new[] { new Vector3(5, 1.2f, 0), new Vector3(0, 1.2f, 5), new Vector3(-5, 1.2f, 0) }) { var from = tent + way; from.y = Ground(from) + 1.6f; Shot(from, tent, 50); }
        }
        Sheet("trader-" + name);
    });

    /// `LetGoBoat`, `LetGoBoatHeavy`, `LetGoBoatLamp`: a trout let go over the side of the boat, to port and to starboard, the first 1.8 s every 0.1 s. OVER: where hands and snout are in the view (0 to 1, left to right and from below).
    static void LetGoBoat() { LetGoBoat("", 12, 1, -15); LetGoBoat("", 12, 1, 15); }
    static void LetGoBoatHeavy() { LetGoBoat("-heavy", 12, 4, -15); LetGoBoat("-small", 12, 0.3f, 15); }
    static void LetGoBoatLamp() => LetGoBoat("-lamp", 23.5f, 1, -15); // a side a run: with both Unity stood still
    static void LetGoBoatLampRight() => LetGoBoat("-lamp", 23.5f, 1, 15);
    static void LetGoBoat(string name, float hour, float kg, float looks) => Run(() =>
    {
        FilmSize(); Columns = 6; Aboard(); player.transform.Rotate(0, looks, 0); Hour(hour);
        if (hour > 20) { Call(player.GetComponent<Lantern>(), "Board", Rower.Under); Settle(cam, player); }
        Step(1); Land("무지개송어", kg); Step(3.3f); Seen(Eyes); panels.Clear(); SkyWait.Off = true; // or Unity stands still now and then
        try
        {
            angler.Reel = true; Step(Dt); angler.Reel = false; var line = new System.Text.StringBuilder();
            // CLEAR: how far the arms' skin and cloth go past the horns of the oarlocks, and the fish past them too.
            var boat = Rower.Under.transform; var horns = new List<Vector3>();
            foreach (var f in boat.GetComponentsInChildren<MeshFilter>()) foreach (var v in f.sharedMesh.vertices)
            {
                var q = boat.InverseTransformPoint(f.transform.TransformPoint(v));
                if (Mathf.Abs(Mathf.Abs(q.x) - 0.661f) < 0.07f && Mathf.Abs(q.z - 0.4f) < 0.07f && q.y > 0.3f) horns.Add(f.transform.TransformPoint(v));
            }
            float top = horns.Max(h => h.y); horns = horns.Where(h => h.y > top - 0.05f).Distinct().ToList(); Debug.Log($"HORNS {horns.Count}, top {boat.InverseTransformPoint(new Vector3(boat.position.x, top, boat.position.z)).y:0.000}, water {Of<float>(angler, "waterAt") - boat.position.y:0.000}");
            string Clear()
            {
                string said = "";
                foreach (var s in Of<Arm[]>(hands, "arms").SelectMany(a => a.GetComponentsInChildren<SkinnedMeshRenderer>()).Concat(angler.Caught.GetComponentsInChildren<SkinnedMeshRenderer>().Take(1)))
                {
                    var mesh = new Mesh(); s.BakeMesh(mesh, true); float near = 1e9f, over = 1e9f;
                    foreach (var v in mesh.vertices.Select(s.transform.TransformPoint)) foreach (var h in horns)
                    {
                        float d = (v - h).sqrMagnitude; if (d < near) near = d;
                        if (new Vector2(v.x - h.x, v.z - h.z).sqrMagnitude < 2.5e-5f) over = Mathf.Min(over, v.y - h.y); // straight above it, or below: then it goes through
                    }
                    Object.DestroyImmediate(mesh); if (near < 0.04f) said += $" {s.transform.root.name}/{s.name} {Mathf.Sqrt(near) * 1000:0} mm{(over < 1 ? $" (over it {over * 1000:0})" : "")}";
                }
                return said;
            }
            for (int i = 0; i < 18; i++)
            {
                for (int k = 1; kg >= 0.5f && k < 3; k++) { Step(Dt * 2); string near = Clear(); if (near != "") Debug.Log($"CLEAR{name} {looks} {i * 0.1f + k * Dt * 2:0.00}:{near}"); }
                Step(kg < 0.5f ? 0.25f : Dt * 2); { string near = Clear(); if (near != "") Debug.Log($"CLEAR{name} {looks} {(i + 1) * 0.1f:0.00}:{near}"); }
                cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); Seen(Eyes);
                if (panels[^1].GetPixels32().All(c => c.r + c.g + c.b == 0)) { Debug.Log($"DARK picture {i}"); panels.RemoveAt(panels.Count - 1); Seen(Eyes); }
                string At(Vector3 p) { var v = cam.WorldToViewportPoint(p); return $"{v.x:0.00},{v.y:0.00}"; }
                line.Append($"\n{(i + 1) * 0.1f:0.0}: left {At(Wrist(0))} right {At(Wrist(1))} belly {At(angler.Cradle)} snout {At(angler.Mouth)}");
            }
            Debug.Log($"OVER{name} {looks}:{line}");
        }
        finally { SkyWait.Off = false; }
        Sheet($"over{name}{(looks < 0 ? "-port" : "-starboard")}"); Columns = 5;
    });

    /// `PullFloat`, `PullLure`: the fight with 1 kg ahead, to the left and to the right while the line is wound in: a row each of the eye, the side and the hands close by, at two moments.
    /// `PullLoads`: the lure rod at 0.3, 1 and 3 kg. The log has over all frames how far the winding fingers go from the knob (steady: they hold it), elbow and wrist of each arm in degrees.
    static void PullFloat() => Pull(Tackle.Float, (1, 0), (1, 5), (1, -5));
    static void PullLure() => Pull(Tackle.Lure, (1, 0), (1, 5), (1, -5));
    static void PullLoads() => Pull(Tackle.Lure, (0.3f, 0), (1, 0), (3, 0));
    static float asked0, asked1;
    static void Pull(Tackle way, params (float kg, float side)[] fish) => Run(() =>
    {
        LongSize(640, 8);
        Take(way); Step(1.5f);
        var arms = Of<Arm[]>(hands, "arms").Select(a => new[] { "upper", "fore", "hand", "thumb_tip", "index_tip", "middle_1" }.Select(n => a.GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray()).ToArray();
        foreach (var (kg, side) in fish)
        {
            Call(angler, "NewRig"); Step(1);
            angler.Hold = true; Step(0.8f); angler.Hold = false; Step(3);
            Hooked(kg, 9, side, 10 * kg); Set(angler.Sim, "running", true); // as strong as its weight
            var least = new float[8]; var most = new float[8]; int seen = 0; float pull = 0; string trail = "";
            for (int k = 0; k < 8; k++) (least[k], most[k]) = (1e3f, -1e3f);
            for (int i = 0; i < 240; i++)
            {
                angler.Reel = i > 20 && angler.Sim.Tension < 7;
                Step(Dt);
                if (i % 10 == 0) trail += $" {Vector3.Distance(arms[0][3].position, angler.Knob.position) * 1000:0}{(Of<object>(hands, "job").ToString() == "Crank" ? "" : "-")}";
                if (i < 120) continue;
                float Bend(Transform[] a) => Vector3.Angle(a[0].position - a[1].position, a[2].position - a[1].position);
                float Wrist(Transform[] a) => Vector3.Angle(a[2].position - a[1].position, a[5].position - a[2].position);
                var now = new[] { Vector3.Distance(arms[0][3].position, angler.Knob.position) * 1000, Vector3.Distance(arms[0][4].position, angler.Knob.position) * 1000, Bend(arms[0]), Bend(arms[1]), Wrist(arms[0]), Wrist(arms[1]), angler.Sim.Tension, arms[1][1].position.y - arms[1][2].position.y };
                for (int k = 0; k < 8; k++) (least[k], most[k]) = (Mathf.Min(least[k], now[k]), Mathf.Max(most[k], now[k]));
                seen++; pull += now[6]; float asks = Of<float>(hands, "asked"); (asked0, asked1) = seen == 1 ? (asks, asks) : (Mathf.Min(asked0, asks), Mathf.Max(asked1, asks));
                if (i is 150 or 210) { Seen(60); var mid = (arms[1][1].position + arms[0][1].position) / 2; Near(mid, new Vector3(1.1f, 0.1f, 0.25f), 50); Debug.Log("KNOB skin " + KnobGap()); Near(angler.Knob.position, Left, 45); Near(arms[1][5].position, new Vector3(-0.3f, 0.12f, -0.1f), 26); }
            }
            Debug.Log($"KNOB thumb every sixth of a second, - not going to the crank:{trail}");
            string At(int k, string form = "0") => $"{least[k].ToString(form)} to {most[k].ToString(form)}";
            Debug.Log($"KNOB pull {way} {kg} kg side {side}: {seen} frames, thumb {At(0, "0.0")} index {At(1, "0.0")} mm from the knob's middle; elbow left {At(2)} right {At(3)}, wrist left {At(4)} right {At(5)}, asked right {asked0:0} to {asked1:0}; {At(6, "0.0")} N, mean {pull / seen:0.0}; right elbow {At(7, "0.00")} m over the hand; shoulder to eye {cam.transform.InverseTransformPoint(arms[1][0].position):0.00} {cam.transform.InverseTransformPoint(arms[1][1].position):0.00} {cam.transform.InverseTransformPoint(arms[1][2].position):0.00}, left {cam.transform.InverseTransformPoint(arms[0][0].position):0.00} {cam.transform.InverseTransformPoint(arms[0][1].position):0.00} {cam.transform.InverseTransformPoint(arms[0][2].position):0.00}, knob {cam.transform.InverseTransformPoint(angler.Knob.position):0.00}");
            angler.Reel = false; Step(1);
        }
        Sheet("pull-" + way.ToString().ToLower());
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `FlyCasts`: the fly rod's false casts and the laying down, `FlyPulls`: line drawn in by hand, `FlyFights`: 1 kg ahead, right and left, the last half of each winding. Every 0.1 s, a sheet from the eye,
    /// one from the right side and, but for the casts, one of the line hand. The log has for each moment: left thumb and forefinger bone to the line in mm, wrists left / right, right elbow under the hand in cm,
    /// and how fast the right forearm turns in the view, degrees a second.
    static void FlyCasts() => FlyFilm("cast", false, film =>
    {
        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; film(stroke % 2 == 0 ? "back" : "forward", 8); }
        angler.Hold = false; film("down", 10);
    });
    /// `FlySeen`: the fly line as large as on the screen (2560 x 1440), in the back cast and on the water at 19:30; a third picture goes over the 12 GB. In the strips it is as wide again as in play.
    static void FlySeen() => Run(() =>
    {
        LongSize(2560, 1);
        Take(Tackle.Fly); Step(1.5f);
        for (int stroke = 0; stroke < 2; stroke++) { angler.Hold = stroke == 0; Step(0.8f); }
        angler.Hold = true; Step(0.5f); Seen(Eyes); Step(0.3f);
        angler.Hold = false; Step(3.5f);
        foreach (float hour in new[] { 19.5f }) { Object.FindAnyObjectByType<Day>().Show(hour); Step(0.5f); Seen(Eyes); var m = Of<Material>(angler, "flyLineStill"); Debug.Log($"FLYLIT {hour}: lit {Of<float>(angler, "flyLit"):0.00}, own light {m.GetColor("_EmissiveColor")}, colour {m.GetColor("_BaseColor")}"); }
        Sheet("fly-seen");
        (Wide, High, Columns) = (800, 600, 4);
    });
    /// `FlyStrikes`: the strike with the fly rod, line on the water, the fish hooked as the key goes down.
    static void FlyStrikes() => FlyFilm("strike", true, film =>
    {
        angler.Hold = true; for (float t = 0; t < 3.5f && !Of<FlyLine>(angler, "cast").Ripe; t += Dt) Step(Dt);
        angler.Hold = false; Step(5);
        film("rest", 3); Hooked(0.4f, 7, 0, 5); angler.Hold = true; Step(Dt); angler.Hold = false; film("struck", 21);
    });
    static void FlyPulls() => FlyFilm("pull", true, film =>
    {
        angler.Hold = true; for (float t = 0; t < 3.5f && !Of<FlyLine>(angler, "cast").Ripe; t += Dt) Step(Dt);
        angler.Hold = false; Step(5);
        film("rest", 3); angler.Reel = true; film("strip", 21); angler.Reel = false;
    });
    static void FlyFights() => FlyFilm("fight", true, film =>
    {
        foreach (float side in new[] { 0f, 5, -5 })
        {
            Hooked(1, 9, side, 10); Set(angler.Sim, "running", true);
            Step(2); film($"held, side {side}", 6); angler.Reel = true; Step(0.6f); film($"wound, side {side}", 6); angler.Reel = false;
            Call(angler, "NewRig"); Step(2);
        }
    });
    /// Four hands enlarged from the player's own eye, to lie beside photographs: the spinning grip, the hand at the crank, the fly grip, the hand on the line.
    static void OwnGrey() { alone = true; OwnEye(); alone = false; } // the same on plain grey, with the fly line
    static void OwnEye()
    {
        (Wide, High, Columns) = (760, 428, 4);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        void Hand(int side) { var at = Of<Arm[]>(hands, "arms")[side].GetComponentsInChildren<Transform>(true).First(t => t.name == "middle_1").position; if (alone) { Alone(); foreach (var line in new[] { "loose", "looseOn" }) Of<LineRenderer>(angler, line).gameObject.layer = 31; } Shot(cam.transform.position, at, 24); }
        Run(() =>
        {
            Take(Tackle.Lure); Step(1.5f); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(3);
            Hooked(1, 9, 0, 10); angler.Reel = true; Step(2);
            for (int i = 0; i < 2; i++) { Debug.Log("KNOB skin lure " + KnobGap()); Hand(1); Hand(0); Step(0.35f); }
            Sheet("own-eye-spin");
        });
        Run(() =>
        {
            Take(Tackle.Float); Step(1.5f); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(3);
            Hooked(1, 9, 0, 10); angler.Reel = true; Step(2);
            for (int i = 0; i < 2; i++) { Debug.Log("KNOB skin float " + KnobGap()); Hand(1); Hand(0); Step(0.35f); }
            Sheet("own-eye-float");
        });
        Run(() =>
        {
            Take(Tackle.Fly); Step(1.5f); Hooked(1, 9, 0, 10); Set(angler.Sim, "running", true); Step(2);
            for (int i = 0; i < 2; i++) { Hand(1); Hand(0); Step(0.7f); }
            Sheet("own-eye-fly");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }
    /// `Round`: the winding hand at 8 places of a turn, lure in the water and then a fish on, from the eye and close from the left. The log has the wrist's bend (hand against forearm), the forearm against the knob's pin,
    /// and how far the pads are from the knob, mm.
    static void Round() => Run(() =>
    {
        (Wide, High, Columns) = (640, 480, 8);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Take(Tackle.Lure); Step(1.5f); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(3);
        foreach (bool fish in new[] { false, true })
        {
            if (fish) Hooked(1.2f, 9);
            angler.Reel = true; Step(1.5f);
            var hub = angler.Knob.parent; var fore = Of<Transform>(Of<Arm[]>(hands, "arms")[0], "fore"); var hand = Of<Transform>(Of<Arm[]>(hands, "arms")[0], "hand");
            var close = new List<Action>();
            for (int place = 0; place < 8; place++)
            {
                for (int i = 0; i < 240; i++)
                {
                    var round = angler.Rod.InverseTransformVector(angler.Knob.position - hub.position);
                    if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(round.z, round.y) * Mathf.Rad2Deg, place * 45)) < 10) break;
                    if (fish) Set(angler.Sim, "running", false); Step(Dt);
                }
                Vector3 way = hand.position - fore.position, ahead = cam.transform.rotation * Of<HandPose>(hands, "now").Rotation * Vector3.forward;
                Debug.Log($"ROUND {(fish ? "fish" : "lure")} {place * 45}: wrist {Vector3.Angle(way, ahead):0}, forearm to pin {Vector3.Angle(way, angler.Rod.right):0}, hand to pin {Vector3.Angle(ahead, angler.Rod.right):0}, pads {KnobGap()}");
                Seen(Eyes);
            }
            for (int i = 0; i < 8; i++) { Near(Vector3.Lerp(hand.position, angler.Knob.position, 0.4f), i < 4 ? null : Above, 40); Step(0.1f); }
        }
        Sheet("round");
    });
    /// `RodsFloat`, `RodsLure`, `RodsFly`: waiting, winding (stripping) with nothing on, winding a fish, the eye every 0.1 s, two lines each.
    /// `FightsFloat`, `FightsFly`: a fish to the left, ahead and to the right, held and wound.
    /// LOW: how high in the view knob and knuckles are at their lowest (0 the lower edge). LEFT: the left hand's distance from the eye (nearest, mean), its share of the picture (mean, most),
    /// its forearm's slope in the picture, the share of the sleeve; of how many frames the float (or lure, fly) and the reel lie behind an arm.
    static void RodsFloat() => RodsFilm(Tackle.Float);
    static void RodsLure() => RodsFilm(Tackle.Lure);
    static void RodsFly() => RodsFilm(Tackle.Fly);
    static void FightsFloat() => FightsFilm(Tackle.Float);
    static void FightsFly() => FightsFilm(Tackle.Fly);
    static void FilmSize()
    {
        (Wide, High, Columns) = (640, 360, 5);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
    }
    static void Thrown(Tackle way)
    {
        Take(way); Step(2);
        if (way == Tackle.Fly) { angler.Hold = true; for (float t = 0; t < 3.5f && !Of<FlyLine>(angler, "cast").Ripe; t += Dt) Step(Dt); angler.Hold = false; Step(5); }
        else { angler.Hold = true; Step(0.8f); angler.Hold = false; Step(4); }
    }
    static void FightsFilm(Tackle way) => Run(() =>
    {
        FilmSize();
        for (int seed = 1; seed <= 2; seed++) // the same fish each time, or two runs cannot be set against each other
        foreach (float side in new[] { -5f, 0, 5 })
        {
            UnityEngine.Random.InitState(seed); Call(angler, "NewRig"); Step(1); Thrown(way);
            Hooked(1.2f, 9, side); Step(1.5f); if (seed == 1) Film(way, $"side {side} held", 5);
            angler.Reel = true; Step(0.6f); Film(way, $"side {side} wound", seed == 1 ? 10 : 0, 10); Film(way, $"side {side} later", 0, 60); angler.Reel = false;
        }
        Sheet($"fights-{way}".ToLower());
    });
    /// `RunsFloat`: the fish runs off against the drag, the crank still. `AnglesFloat/Lure/Fly`: waiting and fighting at a field of view of 50 and of 85.
    static void RunsFloat() => Run(() =>
    {
        FilmSize(); Thrown(Tackle.Float);
        foreach (float side in new[] { -5f, 0, 5 })
        {
            Hooked(1.2f, 9, side, 12); Step(1.5f); Set(angler.Sim, "running", true); Film(Tackle.Float, $"side {side} runs", 10); Film(Tackle.Float, $"side {side} runs on", 5, 30);
            Call(angler, "NewRig"); Step(1); Thrown(Tackle.Float);
        }
        Sheet("runs-float");
    });
    /// `NetFloat`: a spent fish on the float rod brought over the sunk net, one from each side and one from ahead; counts the pictures with neither float nor fish in sight.
    static void NetFloat() => Run(() =>
    {
        FilmSize();
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0); Step(Dt);
        for (int i = 0; i < 80 && typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) == null; i++)
        {
            var p = player.transform.position + Vector3.left * 0.1f; p.y = Ground(p); player.transform.position = p; Step(Dt);
        }
        for (int seed = 1; seed <= 2; seed++)
            foreach (float side in new[] { -0.8f, 0, 0.8f })
            {
                UnityEngine.Random.InitState(seed); Call(angler, "NewRig"); cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
                Set(angler, "netLead", 0f); Hooked(2.4f, 3.6f, side); Step(0.5f); lost = 0; string when = "";
                var tired = typeof(FishingSim).GetProperty("Stamina"); int n = 0;
                Set(angler, "netDown", true);
                for (; n < 60 && angler.Sim.Fish == FishState.Hooked; n++) { angler.Reel = n is > 8 and < 16 or > 27; int was = lost; tired.SetValue(angler.Sim, 0.05f); Film(Tackle.Float, "net", n % 6 == 3 && n < 30 ? 1 : 0, 1); when += lost > was ? "x" : "."; }
                Debug.Log($"UNDER seed {seed} side {side}: {angler.Sim.Fish} after {n}, neither float nor fish in sight {lost} {when}");
                angler.Reel = false; Set(angler, "netDown", false);
            }
        Sheet("net-float");
    });
    /// `SidesFloat/Lure/Fly`: the fight counted at 50, 65 and 85 degrees from the same frames: fish left, ahead, right, running, then swimming across and back;
    /// seen bend as in RodEyeBends (125 or less reads as a bow, 180 is folded on itself, a stick). SIDES lines; pictures at 65, the crossing every 0.3 s.
    static void SidesFloat() => Sides(Tackle.Float);
    static void SidesLure() => Sides(Tackle.Lure);
    static void SidesFly() => Sides(Tackle.Fly);
    static void CrossFloat() => Sides(Tackle.Float, true);
    static void CrossLure() => Sides(Tackle.Lure, true);
    static void CrossFly() => Sides(Tackle.Fly, true);
    static void EdgeFloat() => Sides(Tackle.Float, true, true);
    static void EdgeLure() => Sides(Tackle.Lure, true, true);
    /// `Edge*`: the rod hand at the right edge, the fish ahead and changing sides, in narrow and wide views, with and without Angler.RightOut.
    /// `Sides*`: everything; `Cross*`: only the change of side.
    static void Sides(Tackle way, bool crossing = false, bool edge = false) => Run(() =>
    {
        FilmSize();
        const int W = 96, H = 54; var views = new[] { 50f, 65, 85 }; float asked = Settings.Now.fieldOfView, wasOut = Angler.RightOut;
        var arms = Of<Arm[]>(hands, "arms"); Transform At(int i, string n) => arms[i].GetComponentsInChildren<Transform>(true).First(t => t.name == n);
        var skins = arms.Select(a => a.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "skin")).ToArray();
        var coats = arms.Select(a => a.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "sleeve")).ToArray();
        // The sleeve's cut end: its open edge furthest from the hand.
        var cut = coats.Select((r, i) =>
        {
            var mesh = r.sharedMesh; var v = mesh.vertices; var tri = mesh.triangles; var ids = new Dictionary<Vector3Int, int>();
            var weld = v.Select(q => { var k = Vector3Int.RoundToInt(q * (1e5f / Mathf.Max(1, mesh.bounds.size.magnitude))); if (!ids.TryGetValue(k, out int id)) ids[k] = id = ids.Count; return id; }).ToArray();
            var edges = new Dictionary<(int, int), (int, int)>(); // welded edge: times used, a vertex
            for (int t = 0; t < tri.Length; t += 3) for (int e = 0; e < 3; e++) { int a = tri[t + e], b = tri[t + (e + 1) % 3]; var k = (Mathf.Min(weld[a], weld[b]), Mathf.Max(weld[a], weld[b])); edges[k] = (edges.TryGetValue(k, out var was) ? was.Item1 + 1 : 1, a); }
            var baked = new Mesh(); r.BakeMesh(baked, true); var now = baked.vertices; var hand = At(i, "hand").position; Object.DestroyImmediate(baked);
            var open = edges.Values.Where(e => e.Item1 == 1).Select(e => e.Item2).Distinct().ToArray();
            float Far(int q) => Vector3.Distance(r.transform.TransformPoint(now[q]), hand);
            float most = open.Length > 0 ? open.Max(Far) : 0; Debug.Log($"SIDES cut end of arm {i}: {open.Length} open edge points, furthest {most:0.00} m");
            return open.Where(q => Far(q) > most - 0.12f).ToArray();
        }).ToArray();
        var mesh2 = new Mesh();
        Vector3[] Points(SkinnedMeshRenderer r) { r.BakeMesh(mesh2, true); var v = mesh2.vertices; for (int i = 0; i < v.Length; i++) v[i] = r.transform.TransformPoint(v[i]); return v; }
        float Wrist(int i) => Vector3.Angle(At(i, "hand").position - At(i, "fore").position, At(i, "middle_1").position - At(i, "hand").position);
        float Elbow(int i) => Vector3.Angle(At(i, "upper").position - At(i, "fore").position, At(i, "hand").position - At(i, "fore").position);
        float Bend()
        {
            var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2; Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new(c.x * 16, c.y * 9); }
            return Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid]));
        }
        float? held = null; float leads = 0; // where the fish is kept, degrees right of the view, and where that goes, 15 degrees a second
        void Lead()
        {
            if (held == null) return;
            held = Mathf.MoveTowards(held.Value, leads, 15 * Dt);
            var way2 = angler.Sim.HookPosition - cam.transform.position; way2.y = 0; var ahead = cam.transform.forward; ahead.y = 0;
            player.transform.Rotate(0, Mathf.Clamp(Vector3.SignedAngle(ahead, way2, Vector3.up) - held.Value, -25 * Dt, 25 * Dt), 0);
        }
        void Count(string what, int frames, int every, float gap = 0.1f)
        {
            float near = 9, wl = 0, wr = 0, el = 180, er = 180, bend = 0, bent = 0; var tail = ""; var share = new float[views.Length]; var most = new float[views.Length]; var bait = new int[views.Length]; var gone = new int[views.Length]; var reel = new int[views.Length]; var ends = new int[views.Length]; var tips = new int[views.Length];
            float fast = 0, elbows = 0; int over45 = 0, byLeft = 0; var edges = new float[views.Length]; float pull = 0; var turned = new float[2]; var whip = "";
            Quaternion Seen0(Quaternion q) => Quaternion.Inverse(cam.transform.rotation) * q;
            for (int f = 0; f < frames; f++)
            {
                for (float t = 0; t < gap - 1e-4f; t += Dt)
                {
                    var was = arms.Select((_, i) => (cam.transform.InverseTransformPoint(At(i, "hand").position), Quaternion.Inverse(At(i, "fore").rotation) * At(i, "hand").rotation, cam.transform.InverseTransformPoint(At(i, "fore").position), Seen0(At(i, "hand").rotation), Seen0(At(i, "fore").rotation))).ToArray();
                    Lead(); Step(Dt);
                    for (int i = 0; i < 2; i++)
                    {
                        if (i == 1) fast = Mathf.Max(fast, (cam.transform.InverseTransformPoint(At(i, "hand").position) - was[i].Item1).magnitude / Dt); // the left goes round with the crank
                        elbows = Mathf.Max(elbows, (cam.transform.InverseTransformPoint(At(i, "fore").position) - was[i].Item3).magnitude / Dt);
                        float turn = Quaternion.Angle(was[i].Item2, Quaternion.Inverse(At(i, "fore").rotation) * At(i, "hand").rotation) / Dt;
                        if (turn > turned[i]) { turned[i] = turn; if (i == 0) whip = $"hand {Quaternion.Angle(was[i].Item4, Seen0(At(i, "hand").rotation)) / Dt:0}, forearm {Quaternion.Angle(was[i].Item5, Seen0(At(i, "fore").rotation)) / Dt:0} at {f * gap + t:0.00} s"; }
                    }
                }
                near = Mathf.Min(near, Vector3.Distance(cam.transform.position, At(0, "middle_1").position)); wl = Mathf.Max(wl, Wrist(0)); wr = Mathf.Max(wr, Wrist(1)); el = Mathf.Min(el, Elbow(0)); er = Mathf.Min(er, Elbow(1)); if (Wrist(0) > 45) over45++;
                var pts = new[] { Points(skins[0]), Points(coats[0]), Points(skins[1]), Points(coats[1]) };
                var sought = way == Tackle.Float ? angler.FloatLook.position : way == Tackle.Fly ? angler.FlyLook.position : angler.Sim.HookPosition;
                pull += angler.Sim.Tension / frames; Vector3 wrist = At(1, "hand").position, along = At(1, "middle_1").position - wrist;
                for (int k = 0; k < views.Length; k++)
                {
                    cam.fieldOfView = views[k]; cam.aspect = 16 / 9f;
                    bool In(Vector3 v, out int cell) { var q = cam.WorldToViewportPoint(v); cell = (int)(q.y * H) * W + (int)(q.x * W); return q.z > 0.02f && q.x is >= 0 and < 1 && q.y is >= 0 and < 1; }
                    var left = new HashSet<int>(); var all = new HashSet<int>(); foreach (var v in pts[0]) if (In(v, out int c)) left.Add(c);
                    all.UnionWith(left); for (int a = 1; a < 4; a++) foreach (var v in pts[a]) if (In(v, out int c)) all.Add(c);
                    foreach (var v in pts[2]) if (Vector3.Dot(v - wrist, along) > 0) edges[k] = Mathf.Max(edges[k], cam.WorldToViewportPoint(v).x);
                    share[k] += left.Count / (float)(W * H) / frames; most[k] = Mathf.Max(most[k], left.Count / (float)(W * H));
                    if (!In(sought, out int s0)) gone[k]++; else if (all.Contains(s0)) { bait[k]++; if (k == 1 && (left.Contains(s0) || pts[1].Any(v => In(v, out int c) && c == s0))) byLeft++; }
                    if (In(angler.Knob.parent.position, out int r0) && left.Contains(r0)) reel[k]++;
                    if (In(angler.Tip, out _)) tips[k]++;
                    if (cut[0].Any(q => In(pts[1][q], out _)) || cut[1].Any(q => In(pts[3][q], out _))) ends[k]++;
                    if (k == 1) { float b = Bend(); bend += b / frames; bent = Mathf.Max(bent, b); }
                }
                if (every > 0 && f % every == 0) Seen(65);
            }
            string All(int[] of) => string.Join("/", of); var fish = cam.transform.InverseTransformPoint(angler.Sim.HookPosition);
            Debug.Log($"SIDES {way} {what}: {angler.Sim.Fish} at {Mathf.Atan2(fish.x, fish.z) * Mathf.Rad2Deg:0} deg; left hand {near * 100:0} cm nearest, mean {string.Join("/", share.Select(x => $"{x * 100:0.0}"))} most {string.Join("/", most.Select(x => $"{x * 100:0.0}"))} %; of {frames}: bait hidden {All(bait)} (by the left arm {byLeft}), outside {All(gone)}, reel hidden {All(reel)}, cut end {All(ends)}, tip in {All(tips)}; wrists at most {wl:0} ({over45} over 45) {wr:0}, elbows least {el:0} {er:0}; seen bend {bend:0} most {bent:0}; rod hand {fast * 100:0} cm/s, elbow {elbows * 100:0} cm/s, wrists turn {turned[0]:0} {turned[1]:0} deg/s (left: {whip}); views {string.Join("/", views)}: rod hand's outer edge at most {string.Join("/", edges.Select(x => $"{x:0.000}"))}; pull {pull:0.00} N");
        }
        void New(int seed, float side) { (angler.Reel, held) = (false, null); UnityEngine.Random.InitState(seed); Call(angler, "NewRig"); Step(1); Thrown(way); Hooked(1.2f, 9, side); }
        if (!crossing) foreach (float side in new[] { -5f, 0, 2, 7 })
            for (int seed = 1; seed <= 2; seed++)
            {
                New(seed, side); Count($"side {side} seed {seed} struck", 9, seed == 1 && side is 0 or 7 ? 2 : 0); Step(0.6f);
                angler.Reel = true; Step(0.6f); Count($"side {side} seed {seed} wound", 25, seed == 1 ? 12 : 0, 0.2f); angler.Reel = false;
                if (seed == 1) { Set(angler.Sim, "running", true); Step(0.6f); Count($"side {side} runs", 12, 11); }
            }
        // The view turned under the fish (led about itself, it came off the hook): ahead, 16 degrees right, back to 2, out to 40.
        var faced = player.transform.rotation;
        try
        {
            foreach (var (name, view, rightOut, seen) in edge ? new[] { ("none", 65f, 0f, new[] { 50f, 58, 65, 85 }), ("fixed", 65, wasOut, new[] { 50f, 58, 65, 85 }), ("at 50", 50, wasOut, new[] { 50f }), ("at 58", 58, wasOut, new[] { 58f }) } : new[] { ("", asked, wasOut, views) })
            {
                (Settings.Now.fieldOfView, Angler.RightOut, views) = (view, rightOut, seen);
                player.transform.rotation = faced; New(1, 0); Step(1.5f);
                if (edge) { angler.Reel = true; Step(0.6f); Count(name + " ahead", 25, 0); angler.Reel = false; foreach (float v in seen) Seen(v); }
                held = 0; for (int i = 0; i < 90; i++) { Lead(); Step(Dt); }
                foreach (var (to, turn) in new[] { (16f, "over at 16"), (2, "back at 2"), (40, "far at 40") })
                {
                    if (edge && to == 40) continue;
                    (leads, angler.Reel) = (to, true); Count($"{name} {turn}", 24, edge ? name == "fixed" ? 3 : 0 : to == 2 ? 1 : 2); angler.Reel = false; Count($"{name} {turn} stays", 16, !edge && to == 2 ? 5 : 0);
                }
            }
        }
        finally { (Settings.Now.fieldOfView, Angler.RightOut) = (asked, wasOut); }
        player.transform.rotation = faced;
        if (way == Tackle.Fly && !crossing) { New(1, 7); Step(1.5f); angler.Reel = true; for (int i = 0; i < 5; i++) { Near(angler.Knob.position, null, 16); Step(0.15f); } } // the pads on the knob where the wrist is bent most
        Sheet($"{(edge ? "edge" : "sides")}-{way}".ToLower());
    });
    /// `LiftsLure`: a trout swung in on the line to the left hand, 0.4 to 2.1 s, a row a lift; where elbow and wrist are, how the fish hangs and the thumb of the hold.
    static void LiftsLure() => Run(() =>
    {
        FilmSize(); Columns = 6;
        // `turned`: how far the fish hangs turned from the hold's own roll, degrees; it decides how the hand takes it (run 616), and by itself it is chance.
        foreach (var (what, kg, turned) in new (string, float, float?)[] { ("turned-1", 1.2f, 1), ("turned-16", 1.2f, 16), ("kept", 1.2f, null), ("turned-back-16", 1.2f, -16), ("small", 0.3f, null) })
        {
            if (what == "kept") { angler.Hold = true; Step(0.1f); angler.Hold = false; Step(4); }
            UnityEngine.Random.InitState(2); Call(angler, "NewRig"); Step(1); Thrown(Tackle.Lure);
            Call(angler, "Be", Species.Of("무지개송어"), kg); foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            var fish = Of<Fish>(angler, "fish");
            var at = player.transform.position + new Vector3(-6, 0, 0.5f); at.y = Of<float>(angler, "waterAt") - 0.5f; angler.Sim.Hook(at, kg, 10 * kg);
            var tired = typeof(FishingSim).GetProperty("Stamina");
            for (int i = 0; i < 60 * 40 && angler.Sim.Fish == FishState.Hooked; i++) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(Dt); }
            angler.Reel = false; Debug.Log($"LIFT {what} {kg} kg: {angler.Sim.Fish}");
            float closed = -1; float Off() => Vector3.SignedAngle(angler.FishGrip * Vector3.up, fish.transform.up, fish.transform.forward);
            for (int f = 0; f < 21; f++)
            {
                for (int k = 0; k < 6; k++)
                {
                    if (turned is { } want && f >= 4 && !angler.InHand) { Set(fish, "twist", Of<float>(fish, "twist") + Mathf.Clamp(want - Off(), -8, 8)); Set(fish, "twistSpeed", 0f); }
                    Step(Dt); if (closed < 0 && angler.InHand) closed = f * 0.1f + (k + 1) * Dt;
                }
                cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); cam.fieldOfView = 65; cam.aspect = 16 / 9f;
                if (f < 3) continue;
                Vector3 elbow = Of<Vector3[]>(hands, "elbows")[0], wrist = Of<Vector3[]>(hands, "wrists")[0], head = Quaternion.Inverse(cam.transform.rotation) * fish.transform.forward;
                Debug.Log($"LIFT {what} {(f + 1) * 0.1f:0.0} s: elbow {elbow:F2} wrist {wrist:F2} head {head:F2} roll off the grip {Off():0} thumb {Of<HandPose>(hands, "photo").Thumb:F2} bends {string.Join(" ", Enumerable.Range(0, 3).Select(n => Of<HandPose>(hands, "photo").Bend[0, n].ToString("0")))} in hand {angler.InHand} carried {angler.Carried:F2}");
                Seen(65);
            }
            Debug.Log($"LIFT {what} {kg} kg: in hand at {closed:0.00} s");
            Sheet($"lifts-lure-{what}"); // each at once: an error in a later lift cost all of run 616
        }
    });
    /// `Ashore`: a carp too heavy for the line, from the landing until both hands have it, every 0.1 s.
    static void Ashore() => Run(() =>
    {
        FilmSize(); Columns = 8;
        UnityEngine.Random.InitState(2); Call(angler, "NewRig"); Step(1); Thrown(Tackle.Float); Step(1);
        Land("잉어", 3.6f);
        for (int f = 0; f < 32; f++)
        {
            Step(0.1f);
            Debug.Log($"ASHORE {(f + 1) * 0.1f:0.0} s: {angler.Sim.Fish} job {Of<object>(hands, "job")} parted {Of<float>(hands, "parted"):0.00} crossed {Of<float>(hands, "crossed"):0.00} wrist {Of<Vector3[]>(hands, "wrists")[0]:F2} right {Of<Vector3[]>(hands, "wrists")[1]:F2} bowed {angler.Bowed:0.00} in hand {angler.InHand} carried {angler.Carried:0.00}");
            Seen(65);
        }
        Sheet("ashore");
    });
    /// `Stoops`: wound in until it is landed, the hand still on the knob: a carp drawn to the feet, the same while the player turns the mouse, with the head's movement turned off, and one in the net. Every 0.1 s.
    static void Stoops() => Stoop("carp", "mouse", "still", "net");
    /// `StoopRods`: the same on each rod, a trout on the spinning and the fly rod.
    static void StoopRods() => Stoop("carp", "lure", "fly", "still");
    static void Stoop(params string[] stoops) => Run(() =>
    {
        var walker = player.GetComponent<Walker>(); var tired = typeof(FishingSim).GetProperty("Stamina"); var faced = player.transform.rotation;
        foreach (string what in stoops)
        {
            FilmSize(); Columns = 7; Settings.Now.headMovement = what == "still" ? 0 : 1;
            UnityEngine.Random.InitState(2); Call(angler, "NewRig"); angler.Reel = false; Step(3); player.transform.rotation = faced; walker.Pitch = what == "net" ? 24 : 8; cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); Step(Dt);
            if (what == "net")
                for (int i = 0; i < 80 && typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) == null; i++) { var p = player.transform.position + Vector3.left * 0.1f; p.y = Ground(p); player.transform.position = p; Step(Dt); }
            Thrown(what switch { "lure" => Tackle.Lure, "fly" => Tackle.Fly, _ => Tackle.Float });
            if (what == "net") { Hooked(2.4f, 3.6f); Step(0.5f); Set(angler, "netDown", true); Step(1); } else Hooked(what is "lure" or "fly" ? 2.4f : 3.6f, 9, 0, 12, what is "lure" or "fly" ? "무지개송어" : "잉어");
            for (int i = 0; i < 60 * 40 && angler.Sim.Fish == FishState.Hooked; i++) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7 || angler.Sim.LineLength < 3; Step(Dt); }
            Debug.Log($"STOOP {what}: {angler.Sim.Fish}, ashore {Of<bool>(angler, "ashore")}, job {Of<object>(hands, "job")} crossed {Of<float>(hands, "crossed"):0.00}, reel {angler.Reel}");
            angler.Reel = false; float own = walker.Pitch + Of<float>(angler, "eyeLifted"), last = walker.Pitch, fast = 0; Seen(65);
            for (int f = 0; f < 34; f++)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (what == "mouse" && f is >= 6 and < 16) { player.transform.Rotate(0, 30 * Dt, 0); walker.Pitch -= 12 * Dt; cam.transform.localRotation *= Quaternion.Euler(-12 * Dt, 0, 0); own -= 12 * Dt; last -= 12 * Dt; }
                    Step(Dt); fast = Mathf.Max(fast, Mathf.Abs(walker.Pitch - last) / Dt); last = walker.Pitch;
                }
                string End(int arm) { var end = cam.WorldToViewportPoint(Of<Transform>(Of<Arm[]>(hands, "arms")[arm], "ball").position); return $"{end.x:0.00} {end.y:0.00} {end.z:0.00}"; } // the round end of a sleeve: in the picture from about -0.1 up
                var at = cam.WorldToViewportPoint(angler.Stem.position); var left = cam.WorldToViewportPoint(Wrist(0));
                Debug.Log($"STOOP {what} {(f + 1) * 0.1f:0.0} s: pitch {walker.Pitch:0} eye {cam.transform.localPosition.y:0.00} bowed {angler.Bowed:0.00} lifted {Of<float>(angler, "eyeLifted"):0} job {Of<object>(hands, "job")} crossed {Of<float>(hands, "crossed"):0.00} parted {Of<float>(hands, "parted"):0.00} fish {at.x:0.00} {at.y:0.00} left {left.x:0.00} {left.y:0.00} {left.z:0.00} ends {End(0)} {End(1)} right arm {Vector3.Distance(Of<Transform>(Of<Arm[]>(hands, "arms")[1], "upper").position, Of<Transform>(Of<Arm[]>(hands, "arms")[1], "hand").position):0.00} tip {angler.Sim.Line[0].y - Ground(angler.Sim.Line[0]):0.00}");
                Seen(65);
            }
            Debug.Log($"STOOP {what}: the look is left {walker.Pitch + Of<float>(angler, "eyeLifted") - own:0.00} degrees off, still {Of<float>(angler, "eyeLifted"):0.0}, at most {fast:0} degrees/s");
            Sheet($"stoop-{what}");
        }
        Settings.Now.headMovement = 1;
    });
    /// `Tips`: 1.2 kg as it tips over into both arms, the eye turned to the hand, every 0.05 s from 1.1 s on.
    static void Tips() => Run(() =>
    {
        FilmSize(); Columns = 7;
        UnityEngine.Random.InitState(2); Call(angler, "NewRig"); Step(1); Thrown(Tackle.Lure);
        Call(angler, "Be", Species.Of("무지개송어"), 1.2f); foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
        var at = player.transform.position + new Vector3(-6, 0, 0.5f); at.y = Of<float>(angler, "waterAt") - 0.5f; angler.Sim.Hook(at, 1.2f, 12);
        var tired = typeof(FishingSim).GetProperty("Stamina");
        for (int i = 0; i < 60 * 40 && angler.Sim.Fish == FishState.Hooked; i++) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(Dt); }
        angler.Reel = false; Step(1.05f);
        for (int f = 0; f < 21; f++) { Step(0.05f); Near(angler.Cradle, null, 24); }
        Sheet("tips");
    });
    /// `Crossing`: the float and the spinning rod led from one side to the other and back with a fish on, winding: how near the winding hand comes to the eye.
    static void Crossing() => Run(() =>
    {
        var faced = player.transform.rotation; var knuckle = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true).First(t => t.name == "middle_1");
        foreach (var way in new[] { Tackle.Float, Tackle.Lure })
        {
            FilmSize(); Columns = 14;
            float worst = 9, fast = 0, pull = 0; string all = "";
            for (int phase = 0; phase < 5; phase++) // where the crank stands as the rod goes over
            {
                player.transform.rotation = faced; angler.Reel = false; UnityEngine.Random.InitState(1); Call(angler, "NewRig"); Step(1); Thrown(way); Hooked(1.2f, 9, 0); Step(1.5f);
                float held = 0; angler.Reel = true;
                foreach (float to in new[] { 16f, 2 })
                {
                    float near = 9, lean = 0; Vector3 where = default; int n = to == 2 ? 140 : 150 + 6 * phase;
                    for (int i = 0; i < n; i++)
                    {
                        held = Mathf.MoveTowards(held, to, 15 * Dt); var line = angler.Sim.HookPosition - cam.transform.position; line.y = 0; var ahead = cam.transform.forward; ahead.y = 0;
                        player.transform.Rotate(0, Mathf.Clamp(Vector3.SignedAngle(ahead, line, Vector3.up) - held, -25 * Dt, 25 * Dt), 0);
                        var was = Of<Vector3[]>(hands, "wrists")[1]; Step(Dt); if (to == 2) (fast, pull) = (Mathf.Max(fast, (Of<Vector3[]>(hands, "wrists")[1] - was).magnitude / Dt), pull + angler.Sim.Tension / n / 5);
                        var at = cam.transform.InverseTransformPoint(knuckle.position); if (at.magnitude < near) (near, where, lean) = (at.magnitude, at, Of<float>(angler, "leanSide"));
                        if (to == 2 && phase == 3 && i % 10 == 9 && i / 10 < 14) Seen(65);
                    }
                    worst = Mathf.Min(worst, near); all += $" {near * 100:0}{(to == 2 ? $" at {where:F2} lean {lean:F1};" : "/")}";
                }
            }
            Debug.Log($"CROSS {way}: worst {worst * 100:0} cm, rod hand {fast * 100:0} cm/s, pull {pull:0.00} N; over/back{all}");
            Sheet($"crossing-{way}".ToLower());
        }
    });
    static void AnglesFloat() => Angles(Tackle.Float);
    static void AnglesLure() => Angles(Tackle.Lure);
    static void AnglesFly() => Angles(Tackle.Fly);
    static void Angles(Tackle way)
    {
        float was = Settings.Now.fieldOfView;
        try
        {
            Run(() =>
            {
                FilmSize();
                foreach (float wide in new[] { 50f, 85 })
                {
                    Settings.Now.fieldOfView = wide; UnityEngine.Random.InitState(1); Call(angler, "NewRig"); Step(1); Thrown(way); Film(way, $"at {wide} waiting", 1, 15);
                    angler.Reel = true; Step(1); Film(way, $"at {wide} winding", 1, 15); angler.Reel = false; Step(1);
                    foreach (float side in new[] { -5f, 0, 5 })
                    {
                        Hooked(1.2f, 9, side); Step(1.5f); angler.Reel = true; Step(0.6f); Film(way, $"at {wide} side {side}", 1, 40); angler.Reel = false;
                        if (side == 0) { Set(angler.Sim, "running", true); Step(1.5f); Film(way, $"at {wide} runs", 1, 10); }
                        Call(angler, "NewRig"); Step(1); Thrown(way);
                    }
                }
                Sheet($"angles-{way}".ToLower());
            });
        }
        finally { Settings.Now.fieldOfView = was; }
    }
    static void RodsFilm(Tackle way) => Run(() =>
    {
        FilmSize(); Thrown(way);
        Film(way, "waiting", 5);
        angler.Reel = true; Film(way, "begins"); Film(way, "winding"); angler.Reel = false; Step(1);
        Hooked(1.2f, 9); Step(1); Film(way, "held", 5);
        angler.Reel = true; Step(0.6f); Film(way, "fish"); angler.Reel = false;
        Sheet($"rods-{way}".ToLower());
    });
    static int lost; // pictures of `Film` with neither the bait nor the fish in sight, added up
    static void Film(Tackle way, string what, int shown = 10, int frames = 0)
    {
        const int W = 96, H = 54;
        frames = Mathf.Max(frames, shown);
        var arms = Of<Arm[]>(hands, "arms"); Transform At(string n) => arms[0].GetComponentsInChildren<Transform>(true).First(t => t.name == n);
        var bait = way == Tackle.Float ? angler.FloatLook : way == Tackle.Fly ? angler.FlyLook : null;
        HashSet<int> Cells(params SkinnedMeshRenderer[] of)
        {
            var on = new HashSet<int>(); var mesh = new Mesh();
            foreach (var r in of)
            {
                r.BakeMesh(mesh, true);
                foreach (var v in mesh.vertices) { var q = cam.WorldToViewportPoint(r.transform.TransformPoint(v)); if (q.z > 0 && q.x is >= 0 and < 1 && q.y is >= 0 and < 1) on.Add((int)(q.y * H) * W + (int)(q.x * W)); }
            }
            Object.DestroyImmediate(mesh);
            return on;
        }
        SkinnedMeshRenderer Part(int side, bool skin) => arms[side].GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "skin" == skin);
        bool Behind(HashSet<int> cells, Vector3 at) { var q = cam.WorldToViewportPoint(at); return cells.Contains((int)(q.y * H) * W + (int)(q.x * W)); }
        float knob = 9, back = 9, wrist = 0, near = 9, far = 0, share = 0, most = 0, slope = 0, sleeve = 0; int hid = 0, reel = 0, tips = 0, baits = 0; float highest = 0, across = 0.5f;
        for (int i = 0; i < frames; i++)
        {
            for (int k = 0; k < 3; k++) Step(0.1f / 3);
            cam.fieldOfView = Eyes; cam.aspect = 16 / 9f;
            knob = Mathf.Min(knob, cam.WorldToViewportPoint(angler.Knob.position).y); back = Mathf.Min(back, cam.WorldToViewportPoint(At("index_1").position).y);
            wrist = Mathf.Max(wrist, Vector3.Angle(At("hand").position - At("fore").position, cam.transform.rotation * Of<HandPose>(hands, "now").Rotation * Vector3.forward));
            float d = Vector3.Distance(cam.transform.position, At("middle_1").position); near = Mathf.Min(near, d); far += d / frames;
            var hand = Cells(Part(0, true)); var cloth = Cells(Part(0, false)); var all = Cells(Part(1, true), Part(1, false)); all.UnionWith(hand); all.UnionWith(cloth);
            share += hand.Count / (float)(W * H) / frames; most = Mathf.Max(most, hand.Count / (float)(W * H)); sleeve += cloth.Count / (float)(W * H) / frames;
            var way2 = cam.transform.InverseTransformVector(At("hand").position - At("fore").position); slope += Mathf.Atan2(way2.y, Mathf.Abs(way2.x)) * Mathf.Rad2Deg / frames;
            bool In(Vector3 at) { var q = cam.WorldToViewportPoint(at); return q.z > 0 && q.x is >= 0 and <= 1 && q.y is >= 0 and <= 1; }
            if (In(angler.Tip)) tips++; if (bait && In(bait.position)) baits++;
            var tip = cam.WorldToViewportPoint(angler.Tip); highest = Mathf.Max(highest, tip.y); if (Mathf.Abs(tip.x - 0.5f) > Mathf.Abs(across - 0.5f)) across = tip.x;
            if (bait && Behind(all, bait.position)) hid++;
            bool Seen2(Vector3 at) => In(at) && !Behind(all, at);
            if (bait && !Seen2(bait.position) && !Seen2(angler.Sim.FishPosition)) lost++;
            if (Behind(hand, angler.Knob.parent.position)) reel++;
            if (i < shown) Seen(Eyes);
        }
        Debug.Log($"TIP {way} {what}: of {frames} in view: rod tip {tips} (highest {highest:0.00}, furthest across {across:0.00}), bait {baits}");
        Debug.Log($"LOW {way} {what}: knob {knob:0.00}, knuckle {back:0.00}, wrist at most {wrist:0}");
        Debug.Log($"LEFT {way} {what}: {near * 100:0} cm nearest, {far * 100:0} mean; hand {share * 100:0.0} % of the picture, most {most * 100:0.0}; forearm {slope:0} degrees, sleeve {sleeve * 100:0.0} %; of {frames}: bait behind an arm {hid}, reel behind the hand {reel}");
    }
    /// `Cuffs`: the sleeve large, winding the float rod and with a trout in the hands: view, both cuffs, both elbows from the side.
    static void Cuffs() => Run(() =>
    {
        (Wide, High, Columns) = (640, 480, 5);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var arms = Of<Arm[]>(hands, "arms");
        Transform At(int side, string n) => arms[side].GetComponentsInChildren<Transform>(true).First(t => t.name == n);
        void Look()
        {
            Seen(Eyes);
            for (int i = 0; i < 2; i++) Near(Vector3.Lerp(At(i, "hand").position, At(i, "fore").position, 0.25f), null, 22);
            for (int i = 0; i < 2; i++) Near(At(i, "fore").position, new Vector3(i == 0 ? -0.45f : 0.45f, 0.15f, 0.25f));
            // The cuff's drop, mm, and how much of it is straight down.
            for (int i = 0; i < 2; i++)
            {
                var coat = arms[i].GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "sleeve"); var (with, bare) = (new Mesh(), new Mesh());
                int x = coat.sharedMesh.GetBlendShapeIndex(Enumerable.Range(0, coat.sharedMesh.blendShapeCount).Select(coat.sharedMesh.GetBlendShapeName).First(n => n.EndsWith("hang_x")));
                var was = (coat.GetBlendShapeWeight(x), coat.GetBlendShapeWeight(x + 1)); coat.BakeMesh(with, true); coat.SetBlendShapeWeight(x, 0); coat.SetBlendShapeWeight(x + 1, 0); coat.BakeMesh(bare, true);
                coat.SetBlendShapeWeight(x, was.Item1); coat.SetBlendShapeWeight(x + 1, was.Item2);
                var most = with.vertices.Zip(bare.vertices, (p, q) => coat.transform.TransformVector(p - q)).OrderByDescending(d => d.sqrMagnitude).First();
                Debug.Log($"HANG {i}: {most.magnitude * 1000:0.0} mm, down {-most.y * 1000:0.0}, forearm slope {(At(i, "fore").position - At(i, "hand").position).normalized.y:0.00}");
            }
            Debug.Log($"ELBOWS {Vector3.Angle(At(0, "fore").position - At(0, "hand").position, At(0, "upper").position - At(0, "fore").position):0} {Vector3.Angle(At(1, "fore").position - At(1, "hand").position, At(1, "upper").position - At(1, "fore").position):0}");
        }
        Take(Tackle.Float); Step(2); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(4);
        angler.Reel = true; Step(2); Look(); Step(0.35f); Look(); angler.Reel = false;
        Land("무지개송어", 1.2f); Step(3); Look();
        Sheet("cuffs");
        (Wide, High, Columns) = (800, 600, 4);
    });
    /// `Eases`: a fish on the lure rod, wound, only held, the rod raised, wound again; the left hand every 0.2 s from the eye.
    static void Eases() => Run(() =>
    {
        (Wide, High, Columns) = (640, 360, 6);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Take(Tackle.Lure); Step(1.5f); angler.Hold = true; Step(0.8f); angler.Hold = false; Step(3);
        Hooked(1, 9, 0, 10); angler.Reel = true; Step(2);
        var held = cam.transform.localRotation;
        for (int i = 0; i < 30; i++)
        {
            angler.Reel = i is < 3 or > 23;
            for (int k = 0; k < 6; k++) { if (i is >= 15 and < 20) cam.transform.localRotation = held *= Quaternion.Euler(-0.6f, 0, 0); Step(1 / 30f); }
            Seen(Eyes);
            Debug.Log($"EASES {i} {Of<object>(hands, "job")} reel {angler.Reel} parted {Of<float>(hands, "parted"):0.00} rises {Of<float>(hands, "rises"):0.00}, {KnobGap()}");
        }
        Sheet("eases");
    });
    /// `Unhooked`: the hook taken out on the float rod, close, a trout and one of 20 cm.
    static void Unhooked()
    {
        (Wide, High, Columns) = (640, 480, 6);
        Run(() =>
        {
            rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Step(1);
            foreach (var (kind, kg) in new[] { ("무지개송어", 1.2f), ("산천어", 0.1f) })
            {
                Land(kind, kg); Step(3.3f); Seen(Eyes);
                angler.Reel = true; Step(Dt); angler.Reel = false;
                for (int i = 0; i < 200 && angler.Unhooking < 0.6f; i++) Step(Dt);
                for (int i = 0; i < 11; i++) { Near(Of<Transform>(angler, "rigHook").position, null, 16); Step(0.15f); }
            }
            Sheet("unhooked");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }
    /// `ShadeNoon`, `ShadeGrey`, `ShadeFire`: the four holds from the eye, each with and without the shade of the hold, the same moment.
    static void ShadeNoon() => Shades("noon", 11);
    static void ShadeGrey() => Shades("grey", Enumerable.Range(2, 400).Select(d => d * 24 + 12.0).First(c => Weather.At(c) is var w && w.Cloud > 0.8f && w.Wet == 0));
    static void ShadeFire() => Shades("fire", 21.5);
    static void Shades(string name, double hour) => Run(() =>
    {
        (Wide, High, Columns) = (760, 428, 4);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (name == "fire") Kindled();
        Object.FindAnyObjectByType<Day>().Show(hour);
        Settle(cam, player);
        foreach (var way in new[] { Tackle.Lure, Tackle.Fly, Tackle.Float })
        {
            Take(way); Step(1.5f);
            angler.Reel = way != Tackle.Fly; Step(2);
            foreach (int side in new[] { 1, 0 })
            {
                var arm = Of<Arm[]>(hands, "arms")[side];
                var skin = arm.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin").sharedMaterial;
                var shells = arm.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("shade_") && r.enabled).ToArray();
                var much = skin.GetVector("_Held");
                Debug.Log($"SHADE {name} {way} {side}: {much}, shells {string.Join(" ", shells.Select(r => r.GetComponent<MeshFilter>().sharedMesh is var m ? $"{r.name} {m.vertexCount} vertices of {m.GetVertexBufferStride(0)} bytes" : ""))}, colours {arm.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin").sharedMesh.colors32.Length}");
                var at = arm.GetComponentsInChildren<Transform>(true).First(t => t.name == "middle_1").position;
                foreach (bool on in new[] { true, false })
                {
                    HDCamera.GetOrCreate(cam).Reset();
                    skin.SetVector("_Held", on ? much : Vector4.zero);
                    foreach (var r in shells) r.enabled = on;
                    Shot(cam.transform.position, at, 24);
                }
            }
        }
        Sheet("shade-" + name);
    });
    static void FlyFilm(string name, bool close, System.Action<System.Action<string, int>> play) => Run(() =>
    {
        LongSize(640, 6);
        Take(Tackle.Fly); Step(1.5f);
        var arms = Of<Arm[]>(hands, "arms").Select(a => new[] { "upper", "fore", "hand", "thumb_tip", "index_tip", "middle_1" }.Select(n => a.GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray()).ToArray();
        System.Collections.Generic.List<Texture2D> side = new(), line = new();
        Vector3 before = default; int at = 0;
        Vector3 eyeUp() => Vector3.ProjectOnPlane(Vector3.up, angler.Rod.forward);
        void Move(System.Collections.Generic.List<Texture2D> to) { to.Add(panels[^1]); panels.RemoveAt(panels.Count - 1); }
        play((what, times) =>
        {
            for (int i = 0; i < times; i++)
            {
                float fast = 0;
                for (int k = 0; k < 6; k++) { Step(Dt); var fore = cam.transform.InverseTransformDirection(arms[1][2].position - arms[1][1].position); if (before != default) fast = Mathf.Max(fast, Vector3.Angle(before, fore) / Dt); before = fore; }
                var strand = Of<Vector3[]>(angler, "strand");
                float Off(Vector3 p) => Enumerable.Range(1, strand.Length - 1).Min(k => { Vector3 a = strand[k - 1], b = strand[k] - a; return Vector3.Distance(p, a + b * Mathf.Clamp01(Vector3.Dot(p - a, b) / Mathf.Max(b.sqrMagnitude, 1e-8f))); }) * 1000;
                float Wrist(Transform[] a) => Vector3.Angle(a[2].position - a[1].position, a[5].position - a[2].position);
                if (i == times - 1 && angler.Reel && angler.Sim.Fish == FishState.Hooked) Debug.Log("KNOB skin fly " + KnobGap());
                Debug.Log($"FLY {name} {at++} {what}: {Of<object>(hands, "job")} skin to line {Pads(p => Off(p) / 1000 - 0.00065f)} mm, wrists {Wrist(arms[0]):0} / {Wrist(arms[1]):0}, thumb {Vector3.SignedAngle(eyeUp(), Vector3.ProjectOnPlane(arms[1][3].position - angler.Rod.position, angler.Rod.forward), angler.Rod.forward):0} off the top, elbow {100 * (arms[1][2].position.y - arms[1][1].position.y):0} cm under, {fast:0} deg/s, hand in view {cam.WorldToViewportPoint(arms[0][2].position):0.00}");
                if (i == 1) { var h = arms[0][2]; string At(Vector3 p) => (h.InverseTransformPoint(p) * 1000).ToString("0"); Debug.Log("FLYJOINTS " + string.Join(" ", h.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("thumb") || t.name.StartsWith("index")).Select(t => t.name + At(t.position))) + " strand " + string.Join(" ", Enumerable.Range(3, 12).Select(k => At(strand[k]))) + " " + OnSkin()); }
                Seen(Eyes);
                Shot(cam.transform.TransformPoint(1.7f, -0.05f, 0.35f), cam.transform.TransformPoint(0, -0.1f, 0.35f), 40); Move(side);
                if (close) { Near(arms[0][4].position, Left, 45); Move(line); }
            }
        });
        Sheet($"fly-{name}-eye");
        panels.AddRange(side); Sheet($"fly-{name}-side");
        if (close) { panels.AddRange(line); Sheet($"fly-{name}-hand"); }
        (Wide, High, Columns) = (800, 600, 4);
    });

    /// `Casts`: the end of the loading and the throw on each rod, every tenth of a second.
    static void Casts()
    {
        (Wide, High, Columns) = (640, 400, 6);
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly })
            Run(() =>
            {
                Take(way); Step(1.5f);
                if (way == Tackle.Fly) for (int stroke = 0; stroke < 2; stroke++) { angler.Hold = stroke == 0; Step(0.72f); }
                angler.Hold = true; Step(way == Tackle.Fly ? 0.1f : 0.8f);
                for (int i = 0; i < 6; i++) { Step(0.1f); Seen(Eyes); }
                angler.Hold = false;
                for (int i = 0; i < 12; i++) { Step(0.1f); Seen(Eyes); }
                Sheet("cast-" + way.ToString().ToLower());
            });
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `Long`, `LongFire`: the hands one looks at longest: waiting (a row, every 0.2 s) and winding (two rows, every 0.1 s) with the float, the lure and the fly; by the fire at night the stick, the cup, a bite off the stick, a second of each in ten pictures.
    static void LongSize(int wide = 480, int columns = 10) { (Wide, High, Columns) = (wide, wide * 9 / 16, columns); rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); }
    static void Long() { foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly }) LongOf(way); }
    static void LongFly() => LongOf(Tackle.Fly);
    /// The rods put together anew after Tools/make_rods.py, before an item that shows them.
    static void NewRods() => RodBuilder.Make();
    static void LongSpin() { LongOf(Tackle.Float); LongOf(Tackle.Lure); }
    static void LongOf(Tackle way) => Run(() =>
    {
        LongSize(960, 5);
        Take(way); Step(1.5f);
        if (way == Tackle.Fly) { angler.Hold = true; for (float t = 0; t < 3.5f && !Of<FlyLine>(angler, "cast").Ripe; t += Dt) Step(Dt); angler.Hold = false; } // as the game teaches it: held until the line lies straight behind
        else { angler.Hold = true; Step(1.3f); angler.Hold = false; }
        Step(5);
        Debug.Log($"LONG {way} thrown {Of<bool>(angler, "thrown")}, fly line {(way == Tackle.Fly ? Of<FlyLine>(angler, "cast").Length : 0):0.0} m");
        for (int i = 0; i < 5; i++) { Step(0.2f); Seen(Eyes); }
        angler.Reel = true; Step(0.6f);
        for (int i = 0; i < 10; i++) { Step(0.1f); Seen(Eyes); }
        angler.Reel = false;
        Sheet("long-" + way.ToString().ToLower());
        (Wide, High, Columns) = (800, 600, 4);
    });
    static void LongFire()
    {
        BareStart(21.5f);
        LongSize();
        void Row(bool hold = false) { for (int i = 0; i < 10; i++) { BarePlayed(0.1f, hold); Seen(Eyes); } }
        // Beside the fire, which stays at the right hand.
        void Aside() { var at = Hearth + new Vector3(-0.9f, 0, -0.9f); Stand(at, at + new Vector3(-3, -0.9f, 3)); }
        camper.GiveFish(0.4f);
        CampLifeCheck.Burn();
        Stand(Knelt, Hearth + Vector3.up * 0.2f); Play(0.2f); Play(1.2f, use: true); Play(2); Row();
        Play(0.7f, hold: true); camper.Cooking.Tick(75, 70, 70); Play(8);
        Aside(); Play(0.8f); Play(0.05f, use: true); Play(0.7f); Row();
        Play(6);
        var pot = player.GetComponent<Kettle>().pot;
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Berries); pot.Sim.temperature = 95;
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f); Play(0.5f);
        player.GetComponent<Flask>().Use(Spot(CampSpot.Kind.Flask)); Play(1); Play(3.2f, thermos: true);
        Aside(); Play(0.1f); Play(0.05f, thermos: true); Play(3.8f);
        // The cup: at rest beside the fire, before it, and a sip.
        for (int i = 0; i < 3; i++) { BarePlayed(0.2f, false); Seen(Eyes); }
        Stand(Hearth + new Vector3(-0.8f, 0, -1.3f), Hearth + Vector3.up * 0.3f); Play(0.5f);
        for (int i = 0; i < 3; i++) { BarePlayed(0.2f, false); Seen(Eyes); }
        Play(0.05f, hold: true); for (int i = 0; i < 4; i++) { BarePlayed(0.3f, false); Seen(Eyes); }
        Sheet("long-fire");
        (Wide, High, Columns) = (800, 600, 4);
    }

    /// `Ladle`: the bowl held beside the fire, not over it, while it is filled, from two sides of the hearth, and the first spoonful.
    static void Ladle()
    {
        Directory.CreateDirectory(folder);
        Camp();
        CampLifeCheck.Burn();
        var pot = player.GetComponent<Kettle>().pot;
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Mushroom); Play(150);
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f);
        Look("국 뜨기", () => Play(1.3f, use: true));
        Play(1.5f);
        Look("국 떠먹기", () => { Play(0.1f, hold: true); Play(0.65f); });
        Play(1);
        for (int i = 0; i < 6; i++) { Play(0.1f, hold: true); Play(1.7f); }
        if (!pot.Sim.Edible) { pot.Sim.Fill(); pot.Sim.Add(Food.Mushroom); Play(150); }
        Stand(Hearth + new Vector3(0.7f, 0, -0.7f), pot.transform.position + Vector3.up * 0.1f);
        Look("국 뜨기, 오른쪽에서", () => Play(1.3f, use: true));
    }
    /// The fire burns well and the player stands an arm's length and a half beside it.
    static void Kindled()
    {
        var fire = camper.fire;
        fire.glow.GetComponent<HDAdditionalLightData>().normalBias = 2; // as CampBuilder has it, for a world saved before
        fire.Begin(); fire.Light();
        for (int i = 0; i < 3; i++) fire.Feed(Object.Instantiate(fire.logShapes[i % fire.logShapes.Length], fire.Coals + Vector3.up * 0.4f, Quaternion.identity).transform);
        for (float t = 0; t < 40; t += 1 / 30f) fire.Tick(1 / 30f);
        var at = fire.transform.position + new Vector3(1.3f, 0, 0.4f); at.y = Ground(at);
        player.transform.position = at;
    }

    /// `ByLamp`: winding, and a crucian in the hand, with the lantern on the stones before the left hand.
    static void ByLamp() => Run(() =>
    {
        Directory.CreateDirectory(folder);
        Hour(23.5f);
        angler.Reel = true; Look("감기, 등불 곁", () => Step(2)); angler.Reel = false;
        Look("붕어, 등불 곁", () => { Land("붕어", 0.3f); Step(3); });
    });

    /// `LampWall`: a crucian in the hand before the log wall behind the fire: by the lantern alone, then with the fire lit.
    static void LampWall() => Run(() =>
    {
        Directory.CreateDirectory(folder);
        var behind = player.GetComponent<ReflectorWall>(); if (!behind) { behind = player.AddComponent<ReflectorWall>(); behind.Begin(camper); }
        if (!Of<GameObject>(behind, "wall")) Call(behind, "PutUp");
        var wall = Of<GameObject>(behind, "wall").transform; wall.gameObject.SetActive(true);
        void Before() { var at = wall.position + wall.forward * 2.1f + wall.right * 0.5f; at.y = Ground(at); player.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(wall.position - at, Vector3.up))); cam.transform.localRotation = Quaternion.Euler(18, 0, 0); }
        Before(); Hour(23.5f);
        Look("통나무 벽, 등불", () => { Land("붕어", 0.3f); Step(3); });
        Look("통나무 벽, 불도", () => { Kindled(); Before(); Step(1); });
    });

    /// `ByFire`: rod and fish in the hands with the fire beside them, and before them.
    static void ByFire() => Fireside(false);
    /// Runs of their own: at a third picture of 2560 by the fire Unity has twice stood still.
    static void CarpByFire() => Fireside(false, "잉어", 2.8f);
    static void BeforeFire() => Fireside(true);
    static void Fireside(bool facing, string kind = "무지개송어", float kg = 1.2f) => Run(() =>
    {
        Directory.CreateDirectory(folder);
        Kindled();
        Object.FindAnyObjectByType<Day>().Show(21.5f);
        Settle(cam, player);
        if (!facing)
        {
            Look("찌 낚싯대, 불이 옆", () => Step(2));
            player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(camper.fire.transform.position - player.transform.position, Vector3.up)) * Quaternion.Euler(0, 105, 0); // it lights the side one sees, and no stake stands behind the head
            Look(kind + ", 불이 옆", () => { Land(kind, kg); Step(3); });
            return;
        }
        player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(camper.fire.transform.position - player.transform.position, Vector3.up));
        // Whether light leaks in under logs and pot.
        foreach (float bias in new[] { 0.75f, 2 })
            Look($"불을 내려다봄, normalBias {bias}", () =>
            {
                camper.fire.glow.GetComponent<HDAdditionalLightData>().normalBias = bias;
                cam.transform.localRotation = Quaternion.Euler(48, 0, 0);
                Step(2);
            });
        cam.transform.localRotation = Quaternion.identity;
        Look("무지개송어, 불이 앞", () => { Land("무지개송어", 1.2f); Step(3); });
    });

    /// Only the fish in the hands is painted darker beside the fire; the log tells it for each fish of the shoal, held and let go.
    static void Bearing() => Run(() =>
    {
        Directory.CreateDirectory(folder);
        Kindled();
        Object.FindAnyObjectByType<Day>().Show(21.5f);
        Settle(cam, player);
        void Say(string when) => Debug.Log($"SUN {when}: " + string.Join(", ", Of<Fish[]>(angler, "shoal").Select(f => $"{f.name} {Of<float>(f, "bears"):0.00}")));
        Step(2); // the first steps lay out the rig anew
        Look("무지개송어, 불이 옆", () => { Land("무지개송어", 1.2f); Step(3); });
        Say("held");
        Call(angler, "NewRig");
        player.GetComponent<Bounce>().Refresh();
        Say("let go");
    });

    static void Beside(float hour, string when)
    {
        Directory.CreateDirectory(folder);
        Run(() =>
        {
            if (hour > 20)
            {
                Kindled();
            }
            Object.FindAnyObjectByType<Day>().Show(hour);
            Settle(cam, player);
            foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly })
            {
                if (way != Tackle.Float) Take(way);
                angler.Reel = false; Step(2); Look($"{way} 쉬기, {when}", () => Step(0.5f));
                angler.Reel = true; Look($"{way} 감기, {when}", () => Step(1.5f));
            }
        });
        Camp();
        Object.FindAnyObjectByType<Day>().Show(hour);
        camper.fire.Feed(Object.Instantiate(camper.fire.logShapes[0], Hearth + Vector3.up * 0.5f, Quaternion.identity).transform);
        player.GetComponent<Pouch>().Put(Food.Twigs);
        Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f); Play(1.5f);
        Play(0.95f, use: true); Look($"성냥에 불이 붙음, {when}", () => Play(0.32f));
    }

    /// `OnLine`: a fish on the fly rod: the left hand takes the line, goes to the crank and back.
    static void OnLine()
    {
        Directory.CreateDirectory(folder);
        Run(() =>
        {
            Take(Tackle.Fly); Step(2);
            Hooked(1.6f, 9);
            for (int i = 1; i <= 8; i++) Look($"플라이에 걸림 {i * 0.2f:0.0}초", () => Step(0.2f));
            Step(1); Look("줄을 잡고 버팀", () => Step(0.2f));
            // The hand itself: holding on, a second of the fish taking line, and holding on again.
            void Hand() { Step(0.2f); Near(Wrist(0), null, 20); Debug.Log($"ONLINE {panels.Count}: LetRun {angler.LetRun:0.0}, Gripping {angler.Gripping:0.0}, taking {angler.Giving:0.00} m/s; {OnSkin()}"); }
            Hand();
            Set(angler.Sim, "running", true); for (int i = 0; i < 5; i++) Hand();
            Set(angler.Sim, "running", false); for (int i = 0; i < 2; i++) Hand();
            Sheet("line-hand");
            angler.Reel = true; for (int i = 1; i <= 4; i++) Look($"크랭크로 {i * 0.2f:0.0}초", () => Step(0.2f));
            angler.Reel = false; for (int i = 1; i <= 4; i++) Look($"다시 줄로 {i * 0.2f:0.0}초", () => Step(0.2f));
        });
    }

    /// The least distance in millimetres from the skin of the left thumb and index finger to `at`, which gives how far a point is from the thing held.
    static string Pads(System.Func<Vector3, float> at)
    {
        var body = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin");
        var skin = new Mesh(); body.BakeMesh(skin, true);
        var (v, w) = (skin.vertices, body.sharedMesh.boneWeights);
        float Least(string finger) => Enumerable.Range(0, v.Length).Where(i => body.bones[w[i].boneIndex0].name.StartsWith(finger)).Min(i => at(body.transform.TransformPoint(v[i]))) * 1000;
        string text = $"{Least("thumb"):0.0} {Least("index"):0.0}";
        if (knobFaces != null && angler.Knob) // where the deepest one lies in the knob, in its own axes, and by how many skin points it is as deep as 2 mm
            foreach (string finger in new[] { "thumb", "index" })
            {
                var deep = Enumerable.Range(0, v.Length).Where(i => body.bones[w[i].boneIndex0].name.StartsWith(finger)).Select(i => body.transform.TransformPoint(v[i])).Where(q => (q - angler.Knob.position).magnitude < 0.03f).Select(q => (q, d: ToKnob(q) * 1000)).Where(q => q.d < -2).OrderBy(q => q.d).ToArray();
                if (deep.Length > 0) Debug.Log($"KNOB deep {finger}: {deep.Length} points, " + string.Join(" ", deep.Take(4).Select(q => $"{q.d:0.0} at {angler.Knob.InverseTransformPoint(q.q) * 1000:0.0}")));
            }
        Object.DestroyImmediate(skin);
        return text;
    }

    /// From a point to the faces of the crank's knob, below 0 inside it.
    static float ToKnob(Vector3 p)
    {
        float best = 1; var round = new int[3];
        var rays = new[] { new Vector3(0.317f, 0.881f, 0.351f).normalized, new Vector3(-0.713f, 0.214f, 0.668f).normalized, new Vector3(0.139f, -0.557f, -0.819f).normalized }; // one alone that grazes an edge calls a point outside inside
        foreach (var f in knobFaces)
        {
            var n = (Vector3.Cross(f.b - f.a, f.c - f.a) * 1e8f).normalized; // `normalized` gives zero for faces of a millimetre
            if (n == Vector3.zero) continue;
            bool Within(Vector3 q) => Vector3.Dot(Vector3.Cross(f.b - f.a, q - f.a), n) >= 0 && Vector3.Dot(Vector3.Cross(f.c - f.b, q - f.b), n) >= 0 && Vector3.Dot(Vector3.Cross(f.a - f.c, q - f.c), n) >= 0;
            var at = p - n * Vector3.Dot(p - f.a, n);
            Vector3 Edge(Vector3 u, Vector3 w) => u + (w - u) * Mathf.Clamp01(Vector3.Dot(p - u, w - u) / Mathf.Max((w - u).sqrMagnitude, 1e-12f));
            if (!Within(at)) at = new[] { Edge(f.a, f.b), Edge(f.b, f.c), Edge(f.c, f.a) }.OrderBy(c => (c - p).sqrMagnitude).First();
            best = Mathf.Min(best, (at - p).magnitude);
            // Inside, a line outwards leaves the shells once more often than it enters them.
            for (int r = 0; r < 3; r++)
            {
                float slope = Vector3.Dot(rays[r], n), t = Vector3.Dot(f.a - p, n) / slope;
                if (t > 0 && Within(p + rays[r] * t)) round[r] += slope > 0 ? 1 : -1;
            }
        }
        return round.Count(r => r != 0) > 1 ? -best : best;
    }
    static (Vector3 a, Vector3 b, Vector3 c)[] knobFaces;
    /// From the skin of thumb and index finger to the knob, with the knob's size.
    static string KnobGap()
    {
        var parts = angler.Knob.GetComponentsInChildren<MeshFilter>();
        knobFaces = parts.SelectMany(m => { var (v, t) = (m.sharedMesh.vertices.Select(m.transform.TransformPoint).ToArray(), m.sharedMesh.triangles); return Enumerable.Range(0, t.Length / 3).Select(i => (v[t[3 * i]], v[t[3 * i + 1]], v[t[3 * i + 2]])); }).ToArray();
        float reach = knobFaces.Max(f => (f.a - angler.Knob.position).magnitude) + 0.01f;
        return $"{Pads(p => (p - angler.Knob.position).magnitude is var far && far > reach ? far : ToKnob(p))} mm; {parts.Length} parts, {knobFaces.Length} faces, out to {(reach - 0.01f) * 1000:0} mm";
    }

    /// How far the fly line runs from the skin of the left hand, in millimetres, below 0 in it: where it turns round the index finger, and the deepest of all the rest.
    static string OnSkin()
    {
        var p = Of<Vector3[]>(angler, "strand");
        var body = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "skin");
        var skin = new Mesh(); body.BakeMesh(skin, true);
        var (v, n, w) = (skin.vertices.Select(body.transform.TransformPoint).ToArray(), skin.normals.Select(body.transform.TransformDirection).ToArray(), body.sharedMesh.boneWeights);
        (float off, string bone) Off(Vector3 q)
        {
            int k = 0; for (int i = 1; i < v.Length; i++) if ((v[i] - q).sqrMagnitude < (v[k] - q).sqrMagnitude) k = i;
            return ((v[k] - q).magnitude > 0.012f ? 99 : Vector3.Dot(q - v[k], n[k]) * 1000, body.bones[w[k].boneIndex0].name);
        }
        var round = Enumerable.Range(5, 9).Select(i => Off(p[i]).off);
        var rest = Enumerable.Range(0, 200).Select(i => { float t = 3 + i * 0.1f; return t is > 5 and < 13 ? (99, "") : Off(Vector3.Lerp(p[(int)t], p[(int)t + 1], t % 1)); }).OrderBy(o => o.Item1).First();
        return $"round the finger {string.Join(" ", round.Select(d => $"{d:0.0}"))}; the rest {rest.Item1:0.0} at {rest.Item2}";
    }

    /// `Gives`: fish and finds into the pot, twigs under the wood and berries into the mouth, step by step.
    static void Gives()
    {
        Directory.CreateDirectory(folder);
        void Steps(string name, float each, int n, Action first) { for (int i = 0; i < n; i++) { int k = i; Look($"{name} {(k + 1) * each:0.0}초", () => { if (k == 0) first(); Play(each); }); } }
        Camp();
        CampLifeCheck.Burn();
        var pouch = player.GetComponent<Pouch>();
        var pot = player.GetComponent<Kettle>().pot;
        foreach (var f in new[] { Food.Berries, Food.Twigs, Food.Mushroom }) pouch.Put(f);
        pot.Sim.Fill(); pot.Hang();
        Stand(Hearth + new Vector3(-0.8f, 0, -0.9f), pot.transform.position + Vector3.up * 0.09f);
        camper.GiveFish(0.6f); Play(0.3f);
        Steps("생선 넣기", 0.2f, 5, () => Play(0.001f, use: true));
        Play(1); Play(1, tab: true); CampLifeCheck.Look(pot.transform.position + Vector3.up * 0.09f); Play(0.2f);
        Set(pouch, "chosen", 2); Play(0.3f);
        Steps("버섯 넣기", 0.2f, 6, () => Play(0.001f, use: true));
        CampLifeCheck.Look(Hearth + new Vector3(3, 0.6f, 3)); Set(pouch, "chosen", 0); Play(0.5f);
        Steps("열매 먹기", 0.2f, 6, () => Play(0.001f, use: true));
    }

    /// Fish on the slab by the fire, and fish that are kept.
    static void Stone()
    {
        Directory.CreateDirectory(folder);
        Camp();
        CampLifeCheck.Burn();
        var stone = player.GetComponent<HotStone>();
        Look("돌판 들어 걸치기", () => { Stand(stone.slab.position + (stone.slab.position - Hearth).normalized * 0.7f, stone.slab.position); Play(0.2f); Play(2, use: true); });
        Play(3);
        void OnPiece() { int slot = stone.On.pieces[0].slot; CampLifeCheck.Look(stone.slab.TransformPoint((slot % 2 * 2 - 1) * 0.118f, 0, (slot / 2 - 1) * 0.1f)); Play(0.1f); }
        Look("돌판에 생선 올리기", () => { camper.GiveFish(0.4f); Play(0.1f); CampLifeCheck.Look(stone.laid.position); Play(0.1f); Play(0.5f, use: true); });
        Play(3); Play(30);
        Look("돌판 생선 뒤집기", () => { OnPiece(); Play(0.45f, hold: true); });
        Play(3); Play(60);
        Look("돌판에서 집어 먹기", () => { OnPiece(); Play(0.7f, use: true); });
        Run(() =>
        {
            void Keep(string kind, float kg, string name) { Land(kind, kg); Step(3); angler.Hold = true; Step(Dt); angler.Hold = false; Look(name, () => Step(0.2f)); Step(4); }
            Keep("붕어", 0.3f, "작은 물고기 챙기기");
            Keep("잉어", 2.8f, "큰 물고기 챙기기");
        });
    }

    /// `Worst`: the three that were mended last, step by step. In a run of its own.
    static void Worst()
    {
        Directory.CreateDirectory(folder);
        void Steps(string name, float each, int n, Action first) { for (int i = 0; i < n; i++) { int k = i; Look($"{name} {(k + 1) * each:0.0}초", () => { if (k == 0) first(); Play(each); }); } }
        Run(Papers);
        Camp();
        var fire = Hearth + new Vector3(-0.9f, 0, -0.9f);
        var pile = GameObject.Find("Woodpile").transform.position;
        Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f); Play(0.1f); Play(1, use: true);
        Stand(fire, Hearth + Vector3.up * 0.2f); Play(0.2f);
        Steps("장작 넣기", 0.12f, 4, () => Play(0.001f, use: true));
        Play(1);
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        Stand(top + new Vector3(-0.85f, 0, -0.5f), top); Play(0.1f);
        Steps("통나무 올리기", 0.25f, 4, () => Play(0.001f, use: true));
        CampLifeCheck.Look(top + Vector3.up * 0.34f); Play(1.5f); Play(0.9f, hold: true); Play(2.5f); CampLifeCheck.Look(top);
        Play(0.1f);
        Steps("장작 쌓기", 0.25f, 8, () => Play(0.001f, use: true));
        Camp();
        var pot = player.GetComponent<Kettle>().pot;
        Stand(pot.transform.position + new Vector3(0.3f, 0, 1.1f), pot.transform.position + Vector3.up * 0.06f); Play(0.1f);
        Steps("냄비 들기", 0.3f, 3, () => Play(0.001f, use: true));
        Look("냄비 들고 앞을 보기", () => { CampLifeCheck.Look(cam.transform.position + cam.transform.forward * 3 + Vector3.up * 1.6f); Play(0.5f); });
        var shore = Hearth;
        while (Ground(shore) > 0) shore.x -= 0.25f;
        Stand(shore, new Vector3(shore.x - 1.8f, 0, shore.z)); Play(0.5f);
        Steps("물 뜨기", 0.6f, 3, () => Play(0.001f, use: true));
        Play(1);
        Steps("냄비 쏟기", 0.5f, 3, () => Play(0.001f, hold: true));
        Play(1.5f); Play(0.1f, use: true); Play(2);
        Stand(Hearth + new Vector3(-0.95f, 0, -1), Hearth + Vector3.up * 0.3f); Play(0.6f);
        Steps("냄비 걸기", 0.25f, 4, () => Play(0.001f, use: true));
        Camp();
        Weather.Now.Rain = 0.5f;
        Object.FindAnyObjectByType<Campfire>().Sim.Rain = 0.5f;
        Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f); Play(0.1f); Play(1, use: true);
        Stand(fire, Hearth + Vector3.up * 0.2f); Play(0.2f); Play(1, use: true);
        CampLifeCheck.Look(Hearth + Vector3.up * 0.1f); Play(0.1f);
        Look("빗속 성냥", () => Play(2.45f, use: true));
        Weather.Now.Rain = 0;
        Camp();
        Look("나무토막 들추기", () => { var find = CampLifeCheck.Nearest(Food.Worm); Stand(find + new Vector3(-0.9f, 0, -0.9f), find); Object.FindAnyObjectByType<Trees>().Spawn(); Play(0.1f); Play(1.55f, use: true); });
    }

    static void Papers()
    {
        Away();
        var journal = player.GetComponent<Journal>();
        Call(journal, "Start");
        void Read() { (camper.Held[0], camper.Held[1]) = (camper.Reading[0], camper.Reading[1]); hands.Draw(Dt); }
        void Paper(string name, int page, float lift = 1)
        {
            Look(name, () => { Of<Queue<int>>(journal, "next").Enqueue(page); Call(journal, "Turn"); Set(journal, "lift", lift); Call(journal, "LateUpdate"); Read(); });
            Call(journal, "Turn");
        }
        Paper("지도 (M), 올리는 중", 8 + Notebook.MapAt, 0.45f);
        Paper("지도 (M)", 8 + Notebook.MapAt);
        Paper("공책 (N)", 8);
        Paper("일지 한 장 (J)", 0);
        var prints = player.GetComponent<Prints>();
        for (int i = 0; i < 2; i++) Photos.All.Add(new Photo { file = "none.jpg" });
        void Print(string name, float lift, int way, float slide) => Look(name, () => { Set(prints, "lift", lift); Set(prints, "way", way); Set(prints, "slide", slide); Call(prints, "LateUpdate"); var on = prints.GetComponentInChildren<Camera>().transform.Find("Prints"); on.Find("Grasp").SetLocalPositionAndRotation(on.GetChild(0).localPosition, on.GetChild(0).localRotation); Read(); });
        prints.Take();
        Print("사진 보기 (P)", 1, 0, 0);
        Print("사진 넘기기", 1, 0, 0.45f);
        Photos.All.Clear();
        prints.PutAway();
    }

    /// `Full` before other items in what.txt: their large pictures at the size the player sees.
    static void Full() => large = (2560, 1440);
    static (int wide, int high) large = (1280, 720);

    /// What the player sees now.
    static void Look(string name, Action first)
    {
        shown++;
        string file = $"{shown:00}.jpg";
        try { first(); }
        catch (Exception e) { Debug.Log($"REVIEW {file} {name}: {(e.InnerException ?? e).Message} {(e.InnerException ?? e).StackTrace?.Split('\n')[0]}"); }
        var target = new RenderTexture(large.wide, large.high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        (cam.targetTexture, cam.nearClipPlane, cam.fieldOfView) = (target, 0.02f, Settings.Now.fieldOfView * Settings.Steady);
        var feet = player.transform.position;
        Shader.SetGlobalVector("_Walker", new Vector4(feet.x, feet.y, feet.z, 55));
        BodyCheck.Render(cam, 4);
        // The sky's light of this hour is there only after a picture; the game asks for it four times a second.
        typeof(Bounce).GetField("fresh", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        player.GetComponent<Bounce>().Refresh();
        hands.Draw(0.001f); // Arm.Open
        BodyCheck.Render(cam, 12);
        player.GetComponent<Bounce>().Refresh(); // the camera's eye has settled
        Debug.Log($"SUN {file} {name}: arms keep {Of<float>(player.GetComponent<Bounce>(), "burnt"):0.00}");
        BodyCheck.Render(cam, 4);
        RenderTexture.active = target;
        var image = new Texture2D(large.wide, large.high, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, large.wide, large.high), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{file}", image.EncodeToJPG(88));
        File.AppendAllText($"{folder}/names.txt", $"{file}\t{name}\n");
        cam.targetTexture = null;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(target);
    }

    static void Camp()
    {
        CampLifeCheck.Open();
        if (!made) { BodyBuilder.ArmPrefab("arm_L", -1); BodyBuilder.ArmPrefab("arm_R", 1); made = true; }
        (cam, player) = (Camera.main, GameObject.Find("Player"));
        (hands, camper, ground) = (player.GetComponent<Hands>(), player.GetComponent<Camper>(), GameObject.Find("Ground").GetComponent<Terrain>());
        if (player.TryGetComponent(out Bather bather)) Set(bather, "life", null); // no wildlife wakes in the editor
        FoodBuilder.Add(player.GetComponent<HotStone>(), player.GetComponent<Kettle>().pot); // the saved world may be older than the fillets
    }

    static void Play(float seconds, bool use = false, bool hold = false, bool tab = false, bool thermos = false, bool leave = false) => CampLifeCheck.Play(seconds, use, hold, 0, leave, tab, thermos);
    static void Stand(Vector3 at, Vector3 look) => CampLifeCheck.Stand(at, look);
    static Vector3 Hearth => CampLifeCheck.Hearth;
    static CampSpot Spot(CampSpot.Kind kind) => Object.FindObjectsByType<CampSpot>(FindObjectsInactive.Include).First(s => s.kind == kind);

    /// On firm ground an arm's length and a half from a thing, with nothing between it and the eye.
    static void Beside(Vector3 thing, float away)
    {
        for (int i = 0; i < 16; i++)
        {
            var at = thing + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.back * away;
            if (!Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var floor, 3.2f, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) || floor.normal.y < 0.75f) continue;
            var eye = floor.point + Vector3.up * Camper.Standing;
            if (Physics.Raycast(eye, thing - eye, (thing - eye).magnitude - 0.25f, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore)) continue;
            player.transform.position = floor.point;
            CampLifeCheck.Look(thing);
            return;
        }
        throw new Exception("nowhere to stand");
    }

    /// `InWood`: a hand in the sun among trees, by a low sun and at noon: skin a stop or two over the floor, not white. The log (SUN) says how much of the sun the arms keep.
    static void InWood()
    {
        Directory.CreateDirectory(folder);
        Camp();
        foreach (float hour in new[] { 7.5f, 12 })
            foreach (var (food, name) in new[] { (Food.Mushroom, "버섯"), (Food.Garlic, "산마늘"), (Food.Twigs, "마른 가지") })
            {
                Object.FindAnyObjectByType<Day>().Show(24 + hour);
                Look($"{name}, {hour}시", () =>
                {
                    var find = CampLifeCheck.Nearest(food);
                    Stand(find + new Vector3(-0.9f, 0, -0.9f), find);
                    Object.FindAnyObjectByType<Trees>().Spawn();
                    Play(0.1f); Play(1.9f, use: true);
                });
                Play(1.5f);
            }
    }

    static void AtCamp()
    {
        Camp();
        foreach (var (food, name, at) in new[] { (Food.Mushroom, "버섯 따기", 1.35f), (Food.Berries, "빌베리 따기", 1.35f), (Food.Garlic, "산마늘 뜯기", 1.35f), (Food.Twigs, "마른 가지 줍기", 1.35f), (Food.Caddis, "돌 들추기", 1.55f), (Food.Worm, "나무토막 들추기", 1.55f), (Food.Hopper, "메뚜기 잡기", 1.35f) })
        {
            Look(name, () =>
            {
                var find = CampLifeCheck.Nearest(food);
                Stand(find + new Vector3(-0.9f, 0, -0.9f), find);
                Object.FindAnyObjectByType<Trees>().Spawn();
                Play(0.1f); Play(at, use: true);
            });
            if (food is Food.Garlic or Food.Caddis) Look(name + " (들고 보기)", () => Play(0.75f));
            Play(3);
        }

        Camp();
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Berries, Food.Garlic, Food.Berries }) pouch.Put(f);
        CampLifeCheck.Look(cam.transform.position + new Vector3(1, -0.45f, 1));
        Look("주머니 펴기", () => { Play(0.2f); Play(1.4f, tab: true); });
        Look("밑밥 던지기", () =>
        {
            foreach (var (name, to) in new (string, object)[] { ("tossed", Food.Worm), ("tossTo", cam.transform.position + cam.transform.forward * 5), ("tossFrom", cam.transform.position), ("pinchFrom", cam.transform.TransformPoint(0, -0.2f, 0.4f)), ("tossing", 0f) }) Set(pouch, name, to);
            Play(0.33f);
        });
        Play(1); Play(0.8f, tab: true);

        camper.GiveFish(0.6f);
        CampLifeCheck.Burn();
        var fire = Hearth + new Vector3(-0.9f, 0, -0.9f);
        Stand(fire, Hearth + Vector3.up * 0.2f);
        Look("꼬치 굽기", () => { Play(0.2f); Play(1.2f, use: true); Play(3, hold: true); });
        Look("꼬치 먹기", () => { Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, -4, -20)); Play(0.8f); Play(1.15f, use: true); });
        Play(6);

        Camp();
        pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Garlic, Food.Mushroom }) pouch.Put(f);
        CampLifeCheck.Burn();
        var pot = player.GetComponent<Kettle>().pot;
        Look("냄비 들기", () => { Stand(pot.transform.position + new Vector3(0.3f, 0, 1.1f), pot.transform.position + Vector3.up * 0.06f); Play(0.1f); Play(0.8f, use: true); });
        Look("냄비로 물 뜨기", () =>
        {
            var shore = Hearth;
            while (Ground(shore) > 0) shore.x -= 0.25f;
            Stand(shore, new Vector3(shore.x - 1.8f, 0, shore.z)); Play(0.5f); Play(0.8f, use: true);
        });
        Play(2);
        Look("냄비 쏟기", () => { Play(0.1f, hold: true); Play(0.9f); });
        Play(2); Play(0.8f, use: true); Play(2);
        Look("냄비 불에 걸기 (0.1초 뒤)", () => { Stand(Hearth + new Vector3(-0.95f, 0, -1), Hearth + Vector3.up * 0.3f); Play(0.6f); Play(0.1f, use: true); });
        Look("냄비에 재료 넣기 (0.1초 뒤)", () => { CampLifeCheck.Look(pot.transform.position + Vector3.up * 0.1f); Play(0.9f, tab: true); CampLifeCheck.Look(pot.transform.position + Vector3.up * 0.08f); Play(0.1f, use: true); });
        Play(1.3f); Play(0.8f, tab: true);
        if (!pot.Hung) { pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Mushroom); }
        Play(150);
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f);
        Look("국 젓기", () => Play(1.2f, hold: true));
        Play(1.2f);
        Look("국 뜨기", () => Play(1.3f, use: true));
        Play(1.5f);
        CampLifeCheck.Look(Hearth + new Vector3(2, 0.4f, 1));
        Look("국 떠먹기", () => { Play(0.5f); Play(0.1f, hold: true); Play(0.65f); });
        Play(1);
        for (int i = 0; i < 6; i++) { Play(0.1f, hold: true); Play(1.7f); }
        // Soup does not go into the flask: berry tea for it.
        var tea = pot.Sim;
        tea.pieces.Clear(); Array.Clear(tea.flavour, 0, tea.flavour.Length);
        tea.Fill(); tea.Add(Food.Berries); tea.temperature = 95;
        CampLifeCheck.Look(pot.transform.position + Vector3.up * 0.1f); Play(0.5f);
        player.GetComponent<Flask>().Use(Spot(CampSpot.Kind.Flask));
        Look("보온병에 담기", () => Play(1.2f, thermos: true));
        Play(2);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, -4, -20));
        Look("차 따르기", () => { Play(0.1f); Play(1.6f, thermos: true); });
        Play(2.2f);
        Look("차 마시기", () => { Play(0.1f, hold: true); Play(0.7f); });

        Camp();
        var pile = GameObject.Find("Woodpile").transform.position;
        Look("장작 불에 넣기 (0.2초 뒤)", () =>
        {
            Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f); Play(0.1f); Play(1, use: true);
            Stand(fire, Hearth + Vector3.up * 0.2f); Play(0.2f); Play(0.2f, use: true);
        });
        Play(1);
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        Look("통나무를 모탕에 올리기 (0.2초 뒤)", () => { Stand(top + new Vector3(-0.85f, 0, -0.5f), top); Play(0.1f); Play(0.2f, use: true); });
        Look("쪼갠 장작 쌓기 (0.6초 뒤)", () => { CampLifeCheck.Look(top + Vector3.up * 0.34f); Play(1.5f); Play(0.9f, hold: true); Play(2.5f); CampLifeCheck.Look(top); Play(0.1f); Play(0.6f, use: true); });
        Look("침낭에 눕기", () => { var bag = player.GetComponent<Sleeper>().bag.position; Stand(bag + (Hearth - bag).normalized * 1.5f, bag + (Hearth - bag).normalized * 0.4f); Play(0.1f); Play(1.3f, use: true); });

        Camp();
        Look("폭포 컵에 물 받기", () => { var cup = Spot(CampSpot.Kind.Cup); Beside(cup.transform.position, 0.7f); player.GetComponent<Dipper>().Use(cup); Play(1.9f); });
        Look("폭포 물 마시기", () => Play(3));
        Camp();
        Look("온천: 장화 놓기", () => { var bath = Spot(CampSpot.Kind.Bath); Beside(new Vector3(Basins.Step.x, Basins.Main.Level + 0.3f, Basins.Step.y), 1.2f); player.GetComponent<Bather>().Use(bath); Play(2.6f); });
        Look("온천: 물 젓기", () => { Play(7); player.GetComponent<Walker>().Pitch = 25; Play(2, hold: true); });
        Camp();
        Look("걸린 찌 만지기", () => { var hung = Spot(CampSpot.Kind.Hung); Beside(hung.transform.position + Vector3.down * 0.3f, 0.9f); player.GetComponent<Keepsake>().Use(hung); Play(1.3f); });
    }

    static void AtLake()
    {
        Run(Papers);
        Run(() =>
        {
            angler.Change(Tackle.Lure);
            Look("낚싯대 바꿔 들기", () => Step(1.1f));
            Step(1.5f);
            angler.Tie(true);
            Look("루어 바꿔 달기", () => Step(0.85f)); // at 0.6 the hand is below the picture with it
            Step(2);
            angler.TakeUp(Tackle.Float, true); Step(1);
            Set(angler, "<Ledger>k__BackingField", true); Call(angler, "NewRig");
            angler.Sim.Cast(new Vector3(-9, 7, 0));
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            Step(4); cam.transform.localRotation = Quaternion.Euler(28, 0, 0); Step(0.5f); Call(angler, "Lay");
            Look("낚싯대 받침에 내려놓기", () => Step(0.3f));
        });
        Run(() =>
        {
            Away();
            var baiting = player.GetComponent<Baiting>();
            baiting.Begin(Food.Worm);
            Look("바늘에 미끼 꿰기", () => Chore(baiting, 1.6f));
            Chore(baiting, 3);
            var tying = player.GetComponent<Tying>();
            tying.Begin();
            Look("플라이 매기", () => Chore(tying, 1.85f));
            Call(tying, "End", false); Chore(tying, 0.5f);
            Settings.Steady = 1;
        });
        Loads(false);
    }

    /// `Heavy`: a dry branch taken up, the boat pushed off, the anchor let down and hauled in, the stone laid on the cairn, step by step.
    static void Heavy()
    {
        Directory.CreateDirectory(folder);
        Camp();
        var find = CampLifeCheck.Nearest(Food.Twigs);
        Stand(find + new Vector3(-0.9f, 0, -0.9f), find);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Play(0.1f);
        for (int i = 0; i < 7; i++) { int k = i; Look($"마른 가지 줍기 {(k + 1) * 0.35f:0.00}초", () => Play(0.35f, use: k == 0)); }
        Loads(true);
    }

    static void Loads(bool steps)
    {
        Run(() =>
        {
            Away();
            var boat = Object.FindAnyObjectByType<Boat>();
            Call(boat, "Awake");
            boat.Lay(boat.home);
            var rower = player.AddComponent<Rower>();
            rower.boat = boat;
            rower.Begin(camper);
            foreach (string part in new[] { "body", "ground" }) if (typeof(Rower).GetField(part, Own) is { } f && f.GetValue(rower) == null) f.SetValue(rower, player.GetComponent(f.FieldType));
            var act = typeof(Rower).GetNestedType("Act", Own);
            float t = 0;
            void Row(float seconds) { for (float s = 0; s < seconds; s += Dt) { Set(rower, "t", t += Dt); boat.Tick(Dt); Call(rower, Of<object>(rower, "act").ToString() switch { "Walk" => "Haul", "Push" => "Push", _ => "Climb" }, Dt); cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); Chore(rower, Dt); } }
            Look("배 밀기", () =>
            {
                player.transform.position = boat.home.position + (player.transform.position - boat.home.position).normalized * 2; Call(rower, "Approach"); Row(1);
                Set(rower, "act", Enum.Parse(act, "Push")); t = 0; Row(0.8f);
            });
            if (steps) for (int i = 0; i < 2; i++) Look("배 밀기 (이어서)", () => Row(0.8f));
            Look("배에 오르기", () => { Call(rower, "Board"); t = 0; Row(1); });
        });
        Run(() =>
        {
            var (boat, rower) = AtTheOars();
            boat.Stowed = 1; Set(rower, "act", Enum.Parse(typeof(Rower).GetNestedType("Act", Own), "Idle")); Set(rower, "t", 9f); // aboard, the oars in
            var anchor = player.GetComponent<Anchoring>();
            Set(anchor, "rower", rower);
            for (int i = 0; i < 60; i++) { boat.Tick(Dt); Call(rower, "Sit", Dt); hands.Draw(Dt); }
            cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
            anchor.Begin(camper);
            void Hold(float seconds) { for (float s = 0; s < seconds - 1e-4f; s += Dt) { boat.Tick(Dt); Call(rower, "Sit", Dt); cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); Chore(anchor, Dt); } }
            player.GetComponent<Walker>().Pitch = 20;
            if (!steps) { Look("닻 내리기", () => { anchor.Use(null); Hold(1); }); }
            else
            {
                for (int i = 0; i < 8; i++) { int k = i; Look($"닻 내리기 {(k + 1) * 0.25f:0.00}초", () => { if (k == 0) anchor.Use(null); Hold(0.25f); }); }
                Hold(6);
                for (int i = 0; i < 12; i++) { int k = i; Look($"닻 올리기 {(k + 1) * 0.3f:0.0}초", () => { if (k == 0) anchor.Use(null); Hold(0.3f); }); }
            }
            typeof(Rower).GetProperty("Under", Own).SetValue(null, null);
        });
        Cairn(steps);
    }

    /// `Peak`: only the stone on the summit.
    static void Peak() { Directory.CreateDirectory(folder); Cairn(true); }

    static void Cairn(bool steps) =>
        Run(() =>
        {
            Away();
            // As the builder puts it now; the saved world may still have it elsewhere.
            Object.DestroyImmediate(Object.FindAnyObjectByType<SummitStone>());
            WallBuilder.ground = GameObject.Find("Ground").GetComponent<Terrain>();
            typeof(WallBuilder).GetMethod("Summit", Own).Invoke(null, new object[] { GameObject.Find("Ground").transform, player });
            var stone = Object.FindAnyObjectByType<SummitStone>();
            var side = Holds.Flat(stone.place.position - new Vector3(Sites.Summit.x, stone.place.position.y, Sites.Summit.y), Vector3.right);
            var at = stone.place.position + side * 0.75f; at.y = Ground(at) + 0.05f;
            player.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-side));
            cam.transform.localPosition = Vector3.up * 1.65f;
            cam.transform.localRotation = Quaternion.Euler(28, 0, 0);
            Call(player.GetComponent<Walker>(), "Awake"); Call(stone, "Start");
            stone.Begin();
            if (steps) for (int i = 0; i < 8; i++) Look($"정상에 돌 얹기 {(i + 1) * 0.4f:0.0}초", () => { for (int k = 0; k < 12; k++) stone.Lay(1 / 30f); });
            else Look("정상에 돌 얹기", () => { for (int i = 0; i < 50; i++) stone.Lay(1 / 30f); });
        });

    /// On the practice cliff, each hand in turn held out to where one looks, and the body raised: how near the sleeves come to the picture's own
    /// plane, which cuts them open. The four nearest are shown, with the near plane of the game.
    static void Sleeves() { for (int hand = 0; hand < 2; hand++) Sleeved(hand); }
    static Climber OnCliff()
    {
        var climber = player.GetComponent<Climber>();
        climber.bot = true;
        ClimbBuilder.Dress(player.GetComponent<StandInLegs>()); // as it is now, not as the saved world has it
        foreach (var part in new MonoBehaviour[] { player.GetComponent<Falls>(), climber, player.GetComponent<StandInLegs>() })
            foreach (var call in new[] { "Awake", "OnEnable", "Start" }) part.GetType().GetMethod(call, Own)?.Invoke(part, null);
        var cliff = GameObject.Find("Practice cliff").transform;
        bool on = false;
        for (float right = -1.5f; right < 1.6f && !on; right += 0.5f)
            for (float near = 6; near > -6; near -= 0.05f)
            {
                var chest = cliff.TransformPoint(new Vector3(-right, 1.5f, near));
                if (!Physics.Raycast(chest, -cliff.forward, out var wall, 0.75f)) continue;
                if (!Physics.Raycast(chest, Vector3.down, out var floor, 3)) break;
                player.transform.position = floor.point;
                var to = wall.point + Vector3.up * 0.15f - (floor.point + Vector3.up * Camper.Standing);
                player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0);
                cam.transform.localPosition = Vector3.up * Camper.Standing;
                cam.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, 0, 0);
                Physics.SyncTransforms();
                on = climber.Take();
                break;
            }
        if (!on) throw new Exception("not on the wall");
        cam.fieldOfView = Settings.Now.fieldOfView;
        cam.nearClipPlane = 0.1f;
        Hang(climber, 3, default);
        return climber;
    }
    static void Hang(Climber climber, float seconds, ClimbInput input) { for (float t = 0; t < seconds; t += Dt) { climber.Tick(Dt, input); hands.Draw(Dt); } player.GetComponent<StandInLegs>().Draw(); }

    /// `Down`: on the practice cliff, looking down past one's own shoulders with each hand held out: jacket, sleeve and trousers one body.
    static void Down() => Run(() =>
    {
        (Wide, High, Columns) = (1280, 720, 3);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var climber = OnCliff();
        foreach (float down in new[] { 50f, 70 })
            foreach (float to in new[] { -30f, 0, 30 })
            {
                typeof(Climber).GetField("yaw", Own).SetValue(climber, to); typeof(Climber).GetField("pitch", Own).SetValue(climber, down);
                foreach (var limb in climber.Sim.Limbs) limb.Strength = 1;
                Hang(climber, 0.8f, new ClimbInput { Left = true });
                cam.targetTexture = rt;
                BodyCheck.Render(cam, 4); // the sky's light and the camera's eye are there only after a picture
                for (int i = 0; i < 6; i++) player.GetComponent<Bounce>().Refresh();
                Seen(Eyes);
            }
        Sheet("down");
        (Wide, High, Columns) = (800, 600, 4);
    });

    static void Sleeved(int hand) => Run(() =>
    {
        var climber = OnCliff();
        int all = 0, cut = 0;
        var worst = new List<(float gap, string what, byte[] picture)>();
        var pitch = typeof(Climber).GetField("pitch", Own);
        var yaw = typeof(Climber).GetField("yaw", Own);
        for (int turn = 0; turn < 7 * 5 && climber.Climbing; turn++)
        {
            foreach (var limb in climber.Sim.Limbs) limb.Strength = 1; // or he tires and falls after some 35 looks
            (float to, float down) = (turn % 7 * 25 - 75, turn / 7 * 28 - 50);
            yaw.SetValue(climber, to); pitch.SetValue(climber, down);
            Hang(climber, 0.8f, new ClimbInput { Left = hand == 0, Right = hand == 1 });
            all++;
            float gap = Mathf.Min(Climber.Gap(climber.Hands[0], cam.transform), Climber.Gap(climber.Hands[1], cam.transform));
            if (gap < 0.075f) cut++;
            if (hand == 0 && to == -25 && down == -50) // the wrist close over the eye
            {
                for (int i = 0; i < 6; i++) player.GetComponent<Bounce>().Refresh();
                Seen(Eyes);
                Sheet("skin");
            }
            if (worst.Count < 3 || gap < worst[2].gap)
            {
                cam.targetTexture = rt;
                BodyCheck.Render(cam, 4);
                RenderTexture.active = rt;
                var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
                worst.Add((gap, $"{(hand == 0 ? "left out" : "right out")}, turned {to:0}, down {down:0}", image.EncodeToJPG(90)));
                Object.DestroyImmediate(image);
                worst = worst.OrderBy(w => w.gap).Take(3).ToList();
            }
        }
        for (int i = 0; i < worst.Count; i++) { File.WriteAllBytes($"{folder}/sleeve-{hand}-{i}.jpg", worst[i].picture); Debug.Log($"SLEEVE {i}: {worst[i].gap * 100:0.0} cm, {worst[i].what}"); }
        Debug.Log($"SLEEVES {(cut == 0 ? "right" : "WRONG")}: cut open in {cut} of {all} looks");
    });
}
