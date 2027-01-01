using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

/// The first five minutes in the boat and on the practice cliff, by one who does what the words say a little late and waits when nothing is said: BoatDay and WallDay with the guide, BoatEve and WallEve at 19:30 without it. Tools/unity.sh WalkCheck.BoatDay "WALKED".
public static partial class WalkCheck
{
    static Rower rower;
    static float drive, steer; // the oars: W and S, D and A

    public static void BoatDay() => InBoat(11, 2, "b");
    public static void BoatEve() => InBoat(19.5f, 0, "c");
    public static void WallDay() => OnWall(11, 2, "w");
    public static void WallEve() => OnWall(19.5f, 0, "x");

    /// One who has fished lake and brook and eaten; neither boat nor rock has been touched.
    static void Ready(float hour, int guided)
    {
        (W, H) = (2560, 1440);
        Begin(hour);
        Settings.Now.guide = guided; // in memory only
        Known();
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.2f, where = "개울", hours = 18, by = "lure" });
        Keep("rod");
    }

    static void Tell(string what)
    {
        var sim = rower.boat.Sim;
        float deep = sim.At.y - sim.Ground(sim.At);
        Debug.Log($"WALK step {clock,6:0.0} s: {what}; boat {(sim.At - rower.boat.home.position).magnitude:0} m from home, {deep:0.0} m deep, {sim.Velocity.magnitude:0.0} m/s, anchor {sim.Anchor != null}, line {angler.Sim.LineLength:0.0} m {angler.Sim.Fish}{(angler.Sim.Stuck ? " STUCK" : "")} [{Goal} / {((Goals.Goal)Of(guide, "goal")).keys}]");
    }

    /// The lantern hangs plumb from the hand however far down one looks: carried by night, and wiped. Tools/unity.sh WalkCheck.Plumb "WALKED"
    public static void Plumb()
    {
        Begin(22); Known(); Keep("rod", "slept", "bait");
        var (lamp, pouch) = (player.GetComponent<Lantern>(), player.GetComponent<Pouch>()); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position; Stand(fire + new Vector3(2, 0, 0), fire); Play(0.5f);
        lamp.Use(lamp.lantern.GetComponentInChildren<CampSpot>()); Play(3);
        foreach (int pitch in new[] { 0, 30, 60 }) { walker.Pitch = pitch; Play(1.5f); if (pitch != 30) Shot("carried-" + pitch); Debug.Log($"WALK lantern at pitch {pitch}: {Vector3.Angle(lamp.lantern.up, Vector3.up):0.0} degrees off plumb"); }
        typeof(Lantern).GetMethod("Drop", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { new Pose(fire + new Vector3(0, 0, 1.4f), Quaternion.identity) });
        foreach (int pitch in new[] { 20, 50 }) { making.Begin(Gear.Next(Gear.Thing.Lantern).Value); walker.Pitch = pitch; Play(3.8f); Shot("wiped-" + pitch); Call(making, "End"); }
        Close();
    }

    /// The feather wherever it is seen: at the reel, at the cloth, in the pouch and wound into a fly. Tools/unity.sh WalkCheck.Plumage "WALKED"
    public static void Plumage()
    {
        Ready(10, 2);
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        var tying = player.GetComponent<Tying>(); Call(tying, "Awake"); tying.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        foreach (var t in new[] { Gear.Thing.Reel, Gear.Thing.Cloth }) { making.Begin(Gear.Next(t).Value); Play(3.8f); Shot(t.ToString()); Call(making, "End"); while (pouch.Spend(Food.Scrap) || pouch.Spend(Food.Hair) || pouch.Spend(Food.Feather)) { } }
        foreach (var f in new[] { Food.Feather, Food.Hair, Food.Feather, Food.Twigs, Food.Feather, Food.Mushroom }) pouch.Put(f);
        camper.Tick(Dt, false, false, 0, false, true); Play(1.2f); Shot("spread"); camper.Tick(Dt, false, false, 0, false, true); Play(1);
        foreach (var r in pouch.shapes[(int)Food.Feather].GetComponentsInChildren<MeshFilter>()) Debug.Log($"WALK feather {r.name}: {(r.sharedMesh ? r.sharedMesh.vertexCount : -1)} points");
        tying.Begin(); Play(1.85f); Shot("fly");
        Close();
    }

    /// A fly tied after the day's fish (FlyBook), two evenings running, and what bench, pouch and notebook say of them. Tools/unity.sh WalkCheck.FlyOfDay "WALKED"
    public static void FlyOfDay()
    {
        Ready(19.6f, 2);
        (W, H) = (1920, 1080);
        var (pouch, _, tying) = Workbench();
        Keep("rod", "slept"); Gear.Restore(null); Stuff.Restore(null); FlyBook.Restore(null); Angler.Catches.Clear(); Diary.Restore(null);
        var day = Object.FindAnyObjectByType<Day>();
        var fire = camper.fire.transform.position;
        var (paper, book) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>());
        bool Flies(int d, Insect on) => Hatches.Now(d * 24 + 18.5, Weather.At(d * 24 + 18.5).Rain) == on;
        int first = 14; while (!(Flies(first, Insect.Midge) && Flies(first + 1, Insect.Mayfly))) first++;
        void To(double clock) { day.Show(clock); Save.Clock = () => clock; UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset(); Play(1); Debug.Log($"WALK clock {Save.Clock():0.0} for {clock:0.0}"); }
        void Fish(string kind, float kg, double at, string reach, string by) => Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = at, reach = reach, where = reach, by = by });
        void Page(int at, string name) => NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(book, new object[] { root, at }), $"{folder}/{name}.jpg");
        void Tie(string name) { tying.Begin(); Play(2); Shot(name + "-vice"); Debug.Log($"WALK {tying.Offer(null)}"); Play(1.6f); Shot(name + "-tied"); tying.Use(null); Play(0.5f); Debug.Log($"WALK on the line: {angler.FlyName}, {angler.Tied.Count} tied"); }
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f); Kindle();
        To(first * 24 + 19.6);
        Fish("산천어", 0.3f, first * 24 + 18.4, Beats.Bend, "fly:1");
        pouch.Put(Food.Feather); pouch.Put(Food.Hair);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        var top = GameObject.Find("Bench").transform;
        Stand(top.position + (top.position - fire).normalized * 1.1f, fire); bench.Use(top.GetComponent<CampSpot>());
        for (int g = 0; g < 6 && bench.Board.Picked.key != "Fly"; g++) { for (int k = 0; k < bench.Board.rows.Count && bench.Board.Picked.key != "Fly"; k++) bench.Read(-1, false, false, false); if (bench.Board.Picked.key != "Fly") bench.Read(0, true, false, false); }
        NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, bench.Board, pouch.Count), $"{folder}/bench-page.jpg"); bench.Shut();
        Page(0, "days-before");
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        Tie("midge");
        Page(0, "days-tied");
        To((first + 1) * 24 + 19.6);
        string by = "tied:0:0.7" + FlyBook.By(0);
        Fish("산천어", 0.42f, (first + 1) * 24 + 5.8, Beats.Bend, by); Fish("무지개송어", 0.9f, (first + 1) * 24 + 6.2, Beats.Shore, by); Fish("산천어", 0.35f, (first + 1) * 24 + 18.6, Beats.Bend, "fly:2");
        Tie("mayfly");
        Page(Notebook.FliesAt, "flies-page"); Page(0, "days-after");
        camper.Tick(Dt, false, false, 0, false, true); Play(1.2f); Shot("pouch"); camper.Tick(Dt, false, false, 0, false, true); Play(1);
        FlyBook.Restore(null); Angler.Catches.Clear(); Diary.Restore(null); Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// The pale colours of the mayfly side by side before the fire, as large and as far off as in the vice, and the page of the flies at its fullest. Tools/unity.sh WalkCheck.FlyTintsFire "WALKED"
    public static void FlyTintsFire()
    {
        Ready(19.6f, 2);
        (W, H) = (1920, 1080);
        Workbench(); Gear.Restore(null); FlyBook.Restore(null); Angler.Catches.Clear();
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f); Kindle(); Play(4);
        var board = new GameObject("Flies").transform;
        board.SetPositionAndRotation(cam.transform.position + cam.transform.forward * 0.36f, cam.transform.rotation);
        var fly = System.Array.Find(FlyBox.All, f => f.key == Openings.Mayfly);
        var seen = new System.Collections.Generic.HashSet<Color>();
        for (int d = 0; d < 60; d++)
        {
            var n = new FlyBook.Note { key = fly.key, kind = "산천어", hours = d * 24 + 1 };
            if (!seen.Add(FlyBook.Paint(n))) continue;
            var one = angler.FlyCopy(fly.dress, board, FlyBook.Paint(n));
            one.localScale *= 3.2f; one.localPosition = new Vector3(-0.2f + 0.075f * seen.Count, -0.02f, 0); one.localRotation = Quaternion.Euler(0, 90, 0);
            Debug.Log($"WALK {seen.Count} {FlyBook.Name(n)}");
        }
        Play(0.1f); Shot("fire");
        Object.DestroyImmediate(board.gameObject);
        // Every insect known, each with a latest fly and a better older one.
        void Fish(string kind, double at, string by) => Angler.Catches.Add(new Catch { kind = kind, kg = 0.9f, hours = at, reach = Beats.Run, where = "개울", by = by });
        for (int d = 5; d < 40; d++) foreach (var h in new[] { 6.0, 18.5, 22 }) Fish("산천어", d * 24 + h, "fly:0");
        foreach (var f in FlyBox.All) for (int k = 0; k < 2; k++) { FlyBook.All.Add(new() { key = f.key, kind = "무지개송어", hours = (20 + k) * 24 + 18 }); if (k == 0) for (int i = 0; i < 4; i++) Fish(i % 2 == 0 ? "무지개송어" : "은곤들매기", 21 * 24 + 5 + i, "tied:0:0.7:" + (FlyBook.All.Count - 1)); else Fish("무지개송어", 22 * 24 + 5, "tied:0:0.7:" + (FlyBook.All.Count - 1)); }
        NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, Notebook.FliesAt }), $"{folder}/flies-full.jpg");
        FlyBook.Restore(null); Angler.Catches.Clear(); Close();
    }

    /// Every colour a day can give a fly, in the vice by day (FlyBook.Paint): one insect a row. Tools/unity.sh WalkCheck.FlyTints "WALKED"
    public static void FlyTints()
    {
        Ready(10, 2);
        var (_, _, tying) = Workbench();
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        var board = new GameObject("Flies").transform;
        board.SetPositionAndRotation(cam.transform.position + cam.transform.forward * 0.3f, cam.transform.rotation);
        int row = 0;
        foreach (var f in FlyBox.All)
        {
            var seen = new System.Collections.Generic.HashSet<Color>();
            for (int d = 0; d < 60 && seen.Count < 4; d++)
            {
                var n = new FlyBook.Note { key = f.key, kind = "산천어", hours = d * 24 + 1 };
                if (!seen.Add(FlyBook.Paint(n))) continue;
                var one = angler.FlyCopy(f.dress, board, FlyBook.Paint(n));
                one.localScale *= 2.2f; one.localPosition = new Vector3(-0.12f + 0.075f * seen.Count, 0.075f - 0.037f * row, 0); one.localRotation = Quaternion.Euler(0, 90, 0);
                Debug.Log($"WALK {row} {seen.Count} {FlyBook.Name(n)}: {string.Join(", ", one.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().Select(m => m.name + " " + m.GetColor("_BaseColor")))}");
            }
            row++;
        }
        Play(0.1f); Shot("tints"); Close();
    }

    /// The moth and the larva tied by the fire, by a journey that knows both. Tools/unity.sh WalkCheck.FlyBoxed "WALKED"
    public static void FlyBoxed()
    {
        Ready(10, 2);
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = 22, reach = Beats.Run, by = "fly:0" });
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = 45.5, reach = Beats.Run, by = "fly:0" });
        var tying = player.GetComponent<Tying>(); Call(tying, "Awake"); tying.Begin(camper); Call(player.GetComponent<Pouch>(), "Awake");
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        var known = FlyBox.Known(Angler.Catches);
        foreach (float shade in new[] { Hatches.Caddis, Hatches.Moth, Hatches.Larva, 0.35f })
        {
            tying.Begin();
            typeof(Tying).GetField("choice", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(tying, known.FindIndex(d => d.shade == shade));
            float t = 0;
            foreach (float at in shade == Hatches.Caddis ? new[] { 2.88f, 3.7f } : new[] { 3.7f }) { Play(at - t); t = at; Shot($"{shade}-{at:0.0}"); }
            Debug.Log($"WALK offer {tying.Offer(null)}");
            tying.Use(null); Play(0.5f); Debug.Log($"WALK tied {player.GetComponent<Angler>().FlyName}");
        }
        Close();
    }

    /// A lure whittled by the fire from the pouch on, each step at its middle; then at the rod tip, and drawn past two metres off at noon, bitten by six fish. Tools/unity.sh WalkCheck.Whittled "WALKED"
    public static void Whittled() => Whittled(false);
    /// Only the hands: the same steps at seven in the evening and at noon, there a stroke every tenth of a second (more pictures than some 25 are too much memory). Tools/unity.sh WalkCheck.WhittledHands "WALKED"
    public static void WhittledHands() => Whittled(true);
    /// The pouch, the knife and the fly awake in the editor.
    static (Pouch, Whittling, Tying) Workbench()
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var whittling = player.GetComponent<Whittling>(); Call(whittling, "Awake"); whittling.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        var tying = player.GetComponent<Tying>(); Call(tying, "Awake"); tying.Begin(camper);
        typeof(Camper).GetField("chores", Any).SetValue(camper, player.GetComponents<Chore>());
        return (pouch, whittling, tying);
    }
    static void Kindle()
    {
        if (camper.fire.Sim.Logs.Count == 0) for (int i = 0; i < 3; i++) camper.fire.Sim.Add();
        foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.3f, 1);
        camper.fire.Sim.Light(); Play(3);
    }

    /// Hands by the fire: whittling on the stool at seven, what lies by the feet after it, held out to the glow (it is not cold enough for that before eight), and with the roast, at dusk and by night. Tools/unity.sh WalkCheck.FiresideHands "WALKED"
    static readonly bool late = false; // the light of these is not that of dusk; with them it is more than one run holds
    public static void FiresideHands()
    {
        Ready(19, 0);
        (W, H) = (1600, 900);
        var (pouch, whittling, _) = Workbench();
        Carving.All.Clear(); Keep("rod", "slept");
        angler.TakeUp(Tackle.Lure, true); angler.Spares = 2;
        pouch.Put(Food.Twigs); pouch.Put(Food.Feather);
        var fire = camper.fire.transform.position;
        var day = Object.FindAnyObjectByType<Day>();
        Wildlife.Hour = () => Day.Hour;
        var stool = Object.FindObjectsByType<CampSpot>().Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - fire).sqrMagnitude).First();
        Stand(stool.transform.position + (stool.transform.position - fire).normalized * 0.3f, fire); Kindle();
        typeof(Camper).GetMethod("SitDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(camper, new object[] { stool }); Play(3);
        void Turn() { wheel = 1; Play(Dt * 1.5f); }
        string mark = "dusk-";
    again:
        camper.Tick(Dt, false, false, 0, false, true); Play(1);
        for (int i = 0; i < 6 && !pouch.Offer(null).Contains("루어 깎기"); i++) Turn();
        Play(0.2f, true); Debug.Log($"WALK whittling {whittling.Busy} on the seat {camper.Seated}, pouch: {pouch.Offer(null)}");
        Play(2); Turn(); Play(0.5f); Play(Dt * 1.5f, true);
        Play(3.5f);
        Shot(mark + "carve");
        for (int i = 0; i < 5; i++) { Play(0.1f); Shot($"{mark}stroke{i}"); }
        Until(() => whittling.Now.Choosing, 9); Turn(); Play(Dt * 1.5f, true);
        Play(1); Until(() => whittling.Now.Choosing, 9); Turn(); Play(Dt * 1.5f, true);
        Until(() => whittling.Now.Made, 20); Play(1.2f); Shot(mark + "lure"); Until(() => !whittling.Busy, 20); Play(2);
        var lying = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Where(r => r.transform.parent && r.transform.parent.name is "Curl of wood" or "Flake of bark" || r.name is "Curl of wood" or "Flake of bark").ToArray();
        foreach (var r in lying) Debug.Log($"WALK lying {r.transform.parent?.name} on {r.gameObject.activeInHierarchy}, {r.bounds.center - player.transform.position} from the feet");
        float pitch = walker.Pitch; walker.Pitch = 68; Play(0.1f); Shot(mark + "feet");
        walker.Pitch = pitch;
        if (mark == "dusk-")
        {
            mark = "noon-"; day.Show(12); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset();
            angler.Spares = 2; pouch.Put(Food.Twigs); pouch.Put(Food.Feather); camper.fire.Sim.Add(); Play(1);
            goto again;
        }
        camper.fire.Sim.Add();
        day.Show(20.4f); Play(6); if (late) Shot("warm-dusk"); Debug.Log($"WALK cold {Warmth.ColdAt(cam.transform.position.y):0.00}, sun {Day.ToSun(Day.Clock).y:0.000}, at hearth {Bounce.AtHearth:0.00}, beside {Bounce.FireBeside:0.00}");
        day.Show(21.5f); Play(0.4f); if (late) Shot("warm-night"); Debug.Log($"WALK at hearth {Bounce.AtHearth:0.00}, beside {Bounce.FireBeside:0.00}");
        day.Show(19); camper.Tick(Dt, false, false, 0, true); Play(3);
        Stand(fire + new Vector3(-0.9f, 0, -0.9f), fire + Vector3.up * 0.2f);
        camper.GiveFish(0.4f); Play(0.2f); Play(Dt * 0.5f, true); Play(3);
        Debug.Log($"WALK seated {camper.Seated}, roasting {camper.Cooking != null}");
        Shot("roast-dusk");
        day.Show(21.5f); Play(0.5f); if (late) Shot("roast-night");
        Close();
    }
    /// What else the hands do at the fire at seven in the evening: a log laid on, the roast begun (before, with it, and after), a fish laid on the slab, the pot stirred. Tools/unity.sh WalkCheck.EveningCook "WALKED"
    public static void EveningCook()
    {
        Ready(19, 0);
        (W, H) = (1600, 900);
        var (pouch, _, _) = Workbench(); Keep("rod", "slept");
        var fire = camper.fire.transform.position;
        Kindle();
        Debug.Log($"WALK logs {camper.fire.Sim.Logs.Count} of {FireSim.Most}"); // full, no log can be laid on, and nothing after it begins
        var stone = player.GetComponent<HotStone>(); var kettle = player.GetComponent<Kettle>();
        void Go(float seconds, bool use = false, bool turn = false) { for (float t = 0; t < seconds; t += Dt) { Play(Dt * 0.5f, use, turn); stone.Step(Dt); kettle.pot.Tick(Dt); use = false; } }
        // Kneeling at the stone the eye is lower than Look takes it to be, and all that was looked at lay above the view.
        void Aim(Vector3 at) { for (int i = 0; i < 5; i++) { var d = at - cam.transform.position; player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; Go(Dt * 0.5f); } }
        var pile = camper.woodpile.position;
        Stand(pile + (fire - pile).normalized * 1.1f, pile + Vector3.up * 0.2f); Go(0.5f); Go(Dt * 0.5f, true); Go(2.5f);
        Debug.Log($"WALK log in hand {Of(camper, "log")}");
        Stand(fire + new Vector3(-0.9f, 0, -0.9f), fire + Vector3.up * 0.2f); Go(1); Shot("log-0");
        Go(Dt * 0.5f, true); Go(0.15f); Shot("log-1"); Go(0.6f); Shot("log-2"); Go(2);
        camper.GiveFish(0.4f); Go(0.3f); Shot("roast-before");
        Go(Dt * 0.5f, true); Go(3); Shot("roast");
        Debug.Log($"WALK roasting {camper.Cooking != null}");
        typeof(Camper).GetMethod("PutUp", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(camper, null); Go(3); Shot("roast-after");
        var slab = stone.slab;
        Stand(slab.position + Vector3.ProjectOnPlane(slab.position - fire, Vector3.up).normalized * 0.7f, slab.position); Go(0.3f); Go(Dt * 0.5f, true); Go(5);
        Stand(fire + new Vector3(-0.62f, 0, -0.66f), slab.position); Go(0.3f); Aim(slab.position); Debug.Log($"WALK at the slab: {stone.Offer(null)}"); Go(Dt * 0.5f, true);
        Go(0.6f); Shot("slab-0"); Go(0.6f); Shot("slab-1"); Go(4); Shot("slab-2");
        Debug.Log($"WALK on the slab {stone.On.pieces.Count}, laid {stone.Laid}");
        kettle.pot.Sim.Fill(); kettle.pot.Sim.temperature = 95; kettle.pot.Hang(); Go(2);
        Stand(fire + new Vector3(-0.62f, 0, -0.66f), kettle.pot.transform.position + Vector3.up * 0.1f); Go(0.5f); Aim(kettle.pot.transform.position + Vector3.up * 0.1f); Debug.Log($"WALK pot hung {kettle.pot.Hung}, {kettle.pot.transform.position - fire} from the fire");
        Go(1.2f, false, true); Shot("pot-0"); Go(0.5f, false, true); Shot("pot-1");
        // Last a stroke of the knife from the seat, as in FiresideHands.
        Carving.All.Clear(); angler.TakeUp(Tackle.Lure, true); pouch.Put(Food.Twigs); pouch.Put(Food.Feather);
        var stool = Object.FindObjectsByType<CampSpot>().Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - fire).sqrMagnitude).First();
        Stand(stool.transform.position + (stool.transform.position - fire).normalized * 0.3f, fire); Go(2);
        typeof(Camper).GetMethod("SitDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(camper, new object[] { stool }); Play(3);
        camper.Tick(Dt, false, false, 0, false, true); Play(1);
        for (int i = 0; i < 6 && !pouch.Offer(null).Contains("루어 깎기"); i++) { wheel = 1; Play(Dt * 1.5f); }
        Play(0.2f, true); Debug.Log($"WALK whittling {player.GetComponent<Whittling>().Busy} on the seat {camper.Seated}");
        Play(2); wheel = 1; Play(Dt * 1.5f); Play(0.5f); Play(Dt * 1.5f, true); Play(3.5f); Shot("carve"); Play(0.5f); Shot("carve-stroke");
        Close();
    }
    static void Whittled(bool hands)
    {
        Ready(19, 2);
        if (hands) (W, H) = (1920, 1080);
        var (pouch, whittling, tying) = Workbench();
        Carving.All.Clear(); Keep("rod", "slept");
        angler.TakeUp(Tackle.Lure, true);
        pouch.Put(Food.Twigs); pouch.Put(Food.Feather);
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        Kindle();
        Debug.Log($"WALK can whittle {pouch.CanWhittle}, by the fire {tying.Here}, flame {camper.fire.Sim.Flame:0.00}");
        string mark = "";
    again:
        camper.Tick(Dt, false, false, 0, false, true); Play(1);
        Debug.Log($"WALK pouch: {pouch.Offer(null)}");
        for (int i = 0; i < 4 && !pouch.Offer(null).Contains("루어 깎기"); i++) Turn();
        Play(0.2f, true);
        Debug.Log($"WALK whittling {whittling.Busy}, left in the pouch {pouch.Count(Food.Twigs) + pouch.Count(Food.Feather)}");
        Debug.Log($"WALK sun {Day.ToSun(Day.Clock).y:0.000}, raise {Day.Raise:0.00}, twilight {Day.Twilight:0.00}");
        void At(float seconds, string name) { Play(seconds); Debug.Log($"WALK {name}: {whittling.Offer(null)}"); if (!hands || name is "1-shape" or "3-carve" || name == "6-hooks" && mark == "" || name is "4-pebble" or "7-seen" && mark != "") Shot(mark + name); }
        void Turn() { wheel = 1; Play(Dt * 1.5f); }
        At(2, "1-shape"); Turn();
        At(0.5f, "2-stout"); Play(Dt * 1.5f, true);
        At(3.4f, "3-carve");
        for (int i = 0; i < (hands ? mark == "" ? 5 : 9 : 4); i++) { Play(hands ? 0.1f : 0.2f); Shot($"{mark}3-stroke{i:00}"); }
        Until(() => whittling.Now.Choosing, 9); Turn(); Play(Dt * 1.5f, true);
        At(1.05f, "4-pebble"); Until(() => whittling.Now.Choosing, 9); Turn(); Play(Dt * 1.5f, true);
        At(1.9f, "5-soot"); Until(() => whittling.Now.Step == Carving.Step.Dress, 9);
        bool off = hands && mark == "";
        if (off) { At(0.35f, "5-off0"); At(0.25f, "5-off1"); }
        At(off ? 0.7f : 1.3f, "6-hooks"); Until(() => whittling.Now.Made, 9);
        At(1.2f, "7-seen"); Play(2);
        if (hands)
        {
            if (mark != "")
            {
                Look(cam.transform.position + new Vector3(-0.45f, -1.6f, 0)); Play(0.1f); Shot("noon-floor");
                Close(); return;
            }
            mark = "noon-";
            Object.FindAnyObjectByType<Day>().Show(12); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset();
            angler.Spares = 2; pouch.Put(Food.Twigs); pouch.Put(Food.Feather); camper.fire.Sim.Add(); Play(1);
            goto again;
        }
        Debug.Log($"WALK made {string.Join(",", Carving.Kept())}, on the line {angler.Carved}, floats {angler.Wooden}, spares {angler.Spares}");
        // The slim pale one for the water, with six fish's marks.
        angler.Keep(Carving.Cut.Slim);
        for (int i = 0; i < 6; i++) Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.4f, hours = 24 + i, by = Carving.By(1) });
        Call(angler, "LookCarved");
        Object.FindAnyObjectByType<Day>().Show(12); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset();
        Shore(); Play(6); Shot("8-tip"); float wide = cam.fieldOfView; Look(angler.Sim.FloatPosition); Play(0.1f); Look(angler.Sim.FloatPosition); cam.fieldOfView = 7; Shot("8-near"); cam.fieldOfView = wide;
        Cast(); angler.Reel = true; Until(() => Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition) < 4.2f || angler.Sim.LineLength < 1.6f, 60);
        var sim = angler.Sim;
        Look(sim.FloatPosition); Play(0.25f); Shot("9-swims"); Debug.Log($"WALK swims {-(sim.FloatPosition.y):0.00} m down, {Vector3.Distance(cam.transform.position, sim.FloatPosition):0.0} m from the eye");
        for (int i = 0; i < 4; i++) { Look(sim.FloatPosition); cam.fieldOfView = 6; Shot($"9-near{i}"); cam.fieldOfView = wide; Play(0.06f); }
        angler.Reel = false;
        Close();
    }

    /// The float's own story (FloatBook): a band rubbed on by the fire, the page with nothing, a little and everything. Tools/unity.sh WalkCheck.Banded "WALKED"
    public static void Banded()
    {
        Ready(12, 2);
        (W, H) = (1920, 1080);
        var (pouch, _, _) = Workbench();
        Keep("rod", "slept"); Gear.Restore(null); Stuff.Restore(null); FloatBook.Restore(null); Angler.Catches.Clear();
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var paper = player.GetComponent<LastPage>();
        void Page(string name) => NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, Notebook.FloatAt }), $"{folder}/{name}.jpg");
        void Fish(string kind, int day, string by = "bait:6") => Angler.Catches.Add(new Catch { kind = kind, kg = 0.4f, hours = day * 24 + 9, reach = Beats.Shore, where = "동쪽 물가", by = by });
        void Band(string kind, int day) => FloatBook.All.Add(new() { kind = kind, hours = day * 24 + 9, made = day * 24 + 20 });
        Page("page-none");
        Fish("피라미", 0); Fish("붕어", 1); Page("page-no-quill");
        Gear.Made(Gear.Thing.Float); Band("피라미", 0); Call(angler, "ShowGear");
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        making.Paint(new() { kind = "붕어", hours = 33 }, new[] { Food.Resin }); Play(3); Shot("hands"); Until(() => FloatBook.All.Count > 1, 15); Play(0.6f); Shot("hands-done"); Play(4);
        Page("page-two");
        foreach (var k in new[] { "무지개송어", "잉어", "빙어", Species.Catfish, "쏘가리", "산천어", "열목어", "곤들매기" }) Fish(k, 5);
        foreach (var (k, d) in new[] { ("잉어", 5), ("붕어", 7), ("무지개송어", 8) }) Band(k, d);
        Page("page-five");
        for (int d = 0; d < 9; d++) Band(new[] { "빙어", "쏘가리", Species.Catfish, "붕어", "산천어" }[d % 5], 10 + d);
        Page("page-laid");
        FloatBook.Restore(null); Gear.Restore(null); Stuff.Restore(null); Angler.Catches.Clear(); Close();
    }

    /// The notebook held up with its tabs, 1280 by 720, the keys at the foot and once the pad's; then the evening. Tools/unity.sh WalkCheck.Leaves "WALKED"
    public static void Leaves()
    {
        Ready(12, 2);
        (W, H) = (1280, 720);
        const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
        var (paper, book, map, journal) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>(), player.GetComponent<SketchMap>(), player.GetComponent<Journal>());
        if (Object.FindAnyObjectByType<global::Stream>() is { } stream) (Brook.Rocks, Brook.Pools) = (stream.rocks, stream.pools);
        map.Begin(); map.Chart.See(1000, 0, 400, new());
        Angler.Catches.Clear();
        var bend = Brook.Down[Brook.Bend];
        for (int i = 0; i < 14; i++) { var p = bend.at + bend.along * (i % 7 * 0.9f - 3) + new Vector2(bend.along.y, -bend.along.x) * ((i % 5 - 2) * 0.55f); Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f + i * 0.1f, hours = i * 12 + 6, where = "개울", reach = Beats.Bend, by = "fly:1", x = p.x, z = p.y, lie = (int)Lie.Stone }); }
        Call(journal, "Start"); Shore();
        void At(int spread, string name, bool pad = false)
        {
            typeof(Journal).GetMethod("Leaf", inside).Invoke(journal, new object[] { spread });
            NotebookCheck.Picture(paper, root => { if (spread == Notebook.MapAt) map.Fill(root, paper); else typeof(Notebook).GetMethod("Draw", inside).Invoke(book, new object[] { root, spread }); }, $"{folder}/{name}-page.jpg", book.Spread);
            NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("DrawTabs", inside).Invoke(book, new object[] { root }), $"{folder}/tabs.jpg", (RenderTexture)typeof(Notebook).GetField("names", inside).GetValue(book));
            typeof(Journal).GetField("lift", inside).SetValue(journal, 1f);
            ByPad(pad);
            for (int i = 0; i < 12; i++) { Hint.Offer(Journal.Foot(spread == Notebook.MapAt)); Call(journal, "LateUpdate"); Play(0.1f); }
            Shot(name); ByPad(false);
        }
        At(Notebook.PlacesAt + 2, "water"); At(Notebook.MapAt, "map"); At(Notebook.GearAt, "gear-pad", true);
        Object.FindAnyObjectByType<Day>().Show(20.2f);
        At(Notebook.FloatAt + 1, "fish-dusk");
        Angler.Catches.Clear(); Close();
    }

    /// What the trader asks for (Favours): their page before the boat, the notebook's page of the days with the request open and with it found, a story on its water's page. Tools/unity.sh WalkCheck.Favour "WALKED"
    public static void Favour()
    {
        Ready(12, 2);
        (W, H) = (1920, 1080);
        const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
        var (paper, book, map, trader, day) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>(), player.GetComponent<SketchMap>(), player.GetComponent<Trader>(), Object.FindAnyObjectByType<Day>());
        if (Object.FindAnyObjectByType<global::Stream>() is { } stream) (Brook.Rocks, Brook.Pools) = (stream.rocks, stream.pools);
        map.Begin(); map.Chart.See(1000, 0, 400, new());
        Favours.Restore(null); Trade.Restore(null); Angler.Catches.Clear(); Diary.Seen.Clear();
        void Caught(string kind, float kg, double hours, string reach) => Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = hours, reach = reach, where = reach, by = "float" });
        Caught("무지개송어", 0.6f, 30, Beats.Shore); Caught("산천어", 0.3f, 55, Beats.Bend);
        double clock = 3 * 24 + 9;
        var was = Save.Clock; Save.Clock = () => clock; // it stands still out of play
        day.Show(clock);
        if (!trader) { TraderBuilder.Add(player, ground); trader = player.GetComponent<Trader>(); } // the saved scene may be from before the trader
        trader.Begin(camper);
        trader.boat.gameObject.SetActive(true);
        var at = trader.boat.position + trader.boat.forward * 2.9f + Vector3.up * 1.6f;
        cam.transform.SetPositionAndRotation(at, Quaternion.Euler(0, -30, 0) * Quaternion.LookRotation(trader.boat.position + Vector3.up * 0.4f - at));
        cam.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
        Shot("boat");
        var behind = new Texture2D(2, 2); behind.LoadImage(File.ReadAllBytes($"{folder}/boat.jpg"));
        var hand = paper.panel;
        void Page(string name, System.Action<UnityEngine.UIElements.VisualElement> draw)
        {
            paper.panel = FrameBuilder.Panel();
            NotebookCheck.Picture(paper, root => { var all = LastPage.Box(root, 0, 0, 1920, 1080); all.style.backgroundImage = behind; draw(global::Page.Add(all, "all")); }, $"{folder}/{name}.jpg", LastPage.Blank(1920));
            paper.panel = hand;
        }
        void Days(string name, int spread = 0) => NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", inside).Invoke(book, new object[] { root, spread }), $"{folder}/{name}.jpg");
        Page("list", root => trader.Draw(root, true));
        Favours.Ask(Save.Clock(), false, Angler.Catches);
        Page("asked", root => trader.Talk(root, Favours.Open.asks + "\n급할 것 없다고 합니다. 수첩(N)에 적어 두었습니다"));
        Days("days-asked");
        day.Show(clock = 3 * 24 + 18.5); Caught("붕어", 0.35f, 3 * 24 + 18.4, Beats.Wood); camper.GiveFish(0.35f, "붕어");
        Days("days-found");
        day.Show(clock = 6 * 24 + 9);
        Page("list-found", root => trader.Draw(root, true));
        Favours.Thank(Save.Clock(), Angler.Catches);
        Page("thanks", root => trader.Talk(root, Favours.All[0].thanks + "\n들은 이야기는 수첩(N)의 물가 쪽에 적었습니다"));
        Days("story", Notebook.PlacesAt);
        // The threads on the rod, the third and the fourth, and the ochre on the float.
        Favours.Restore(new() { given = Favours.All.Select(f => new Favours.Given { key = f.key, hours = 100 }).ToList() });
        Keep("rod", "slept"); Gear.Restore(null);
        Deeds.Restore(new() { "water 폭포 밑", "old 무지개송어", "gift lenok", "gift risen", "rain" }); while (Gear.Next(Gear.Thing.Rings) != null) Gear.Made(Gear.Thing.Rings);
        Call(angler, "ShowGear"); angler.ShowBands();
        angler.TakeUp(Tackle.Float, true);
        var hearth = camper.fire.transform.position; var sun = Vector3.ProjectOnPlane(Day.ToSun(Day.Clock), Vector3.up).normalized;
        Stand(hearth - sun * 4, hearth - sun * 12); Play(3); Shot("rings");
        var bobber = (Transform)typeof(Angler).GetField("bobber", inside).GetValue(angler);
        cam.transform.position = bobber.position + Vector3.up * 0.05f + sun * 0.4f; cam.transform.LookAt(bobber.position); Shot("float");
        Gear.Restore(null); Deeds.Restore(null);
        Favours.Restore(null); Angler.Catches.Clear(); Diary.Seen.Clear(); Save.Clock = was; Close();
    }

    /// The polarised glasses: the trader's page before, with enough and after; the word on the key with keys and pad; the shore without and with them; bought and worn through a save file of its own. Tools/unity.sh WalkCheck.GlassesSold "WALKED"
    public static void GlassesSold()
    {
        Ready(12, 2);
        (W, H) = (1920, 1080);
        var (paper, day) = (player.GetComponent<LastPage>(), Object.FindAnyObjectByType<Day>());
        double clock = Enumerable.Range(2, 400).Select(d => d * 24 + 12.0).First(c => Visits.Here(c) && Weather.At(c, 0) is var s && s.Rain <= 0 && s.Wet <= 0 && s.Cloud < 0.1f);
        var was = Save.Clock; Save.Clock = () => clock; day.Show(clock);
        if (!player.GetComponent<Trader>()) TraderBuilder.Add(player, ground); // the saved scene may be from before the trader
        var trader = player.GetComponent<Trader>(); trader.Begin(camper); trader.boat.gameObject.SetActive(true);
        var at = trader.boat.position + trader.boat.forward * 2.9f + Vector3.up * 1.6f;
        var head = cam.transform.localPosition;
        cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, -30, 0) * (trader.boat.position + Vector3.up * 0.4f - at)); cam.transform.position = at;
        Shot("boat");
        var behind = new Texture2D(2, 2); behind.LoadImage(File.ReadAllBytes($"{folder}/boat.jpg"));
        var hand = paper.panel;
        void Page(string name, string news = null)
        {
            paper.panel = FrameBuilder.Panel();
            NotebookCheck.Picture(paper, root => { var all = LastPage.Box(root, 0, 0, 1920, 1080); all.style.backgroundImage = behind; trader.Draw(global::Page.Add(all, "all"), false, news); }, $"{folder}/{name}.jpg", LastPage.Blank(1920));
            paper.panel = hand;
        }
        void Tally(int much) { var book = Trade.Kept(); book.tally = much; Trade.Restore(book); }
        string home = Save.Folder; Save.Folder = Path.Combine(Path.GetTempPath(), "wildcamping-glasses-" + System.Guid.NewGuid());
        Save.Close(); Trade.Restore(null);
        typeof(Trader).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(trader, null);
        Save.Restart();
        Trade.Moor((int)(clock / 24)); Tally(11); Page("short");
        Tally(40); Page("enough");
        var news = (string)typeof(Trader).GetMethod("Take", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(trader, new object[] { Trade.Goods.First(g => g.ware == Ware.Glasses) });
        Page("bought", news);
        Glasses.Worn = Trade.Worn = true;
        bool wrote = Save.Write(); Save.Close(); Trade.Restore(null); Glasses.Worn = false;
        bool read = Save.Continue();
        Debug.Log($"WALK {(wrote && read && Trade.Have(Ware.Glasses) == 1 && Trade.Worn && Glasses.Worn ? "ok" : "WRONG")} bought and worn come back from the file");
        Save.Restart(); Debug.Log($"WALK {(Trade.Have(Ware.Glasses) == 0 && !Glasses.Worn ? "ok" : "WRONG")} a new journey has none");
        Save.Close(); Save.Folder = home; Save.Clock = () => clock; day.Show(clock);
        var low = cam.transform.localPosition; cam.transform.localPosition = head;
        angler.TakeUp(Tackle.Float, true); Shore(); Play(2); walker.Pitch = 20; Play(0.5f);
        foreach (float on in new[] { 0f, 1f }) { Glasses.On = on; day.Show(clock); Shot(on == 0 ? "off" : "on"); }
        // The eye low over the water, as the trader's page leaves it: the backs of far waves went black (Polar.hlsl).
        cam.transform.localPosition = low; Shot("on-low"); cam.transform.localPosition = head;
        Glasses.On = 0;
        foreach (bool pad in new[] { false, true })
        {
            ByPad(pad); Hint.Forgo(); Hint.Explain("G  편광 안경 쓰고 벗기.  낮에 가까운 물속이 더 또렷합니다"); for (int k = 0; k < 20; k++) Words.Tick(0.1f);
            Shot(pad ? "hint-pad" : "hint-keys");
        }
        ByPad(false); Hint.Over(); Glasses.Worn = false; Trade.Restore(null); Save.Clock = was; Close();
    }

    /// The sounding lead (Sounding): before the feet, let down and hauled up every 0.3 s, its foot before the eyes over silt, grit, weed and a rock; the notebook's drawing after a grid of soundings (LeadPage).
    public static void LeadHands() => Lead(false);
    public static void LeadPage() => Lead(true);
    /// Only the lead stopped on its way, without pictures.
    public static void LeadStop() => Lead(false, true);
    static void Lead(bool page, bool stop = false)
    {
        Ready(12, 2); (W, H) = (1280, 720);
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Instance;
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour;
        var weeds = Object.FindAnyObjectByType<Shallows>(); weeds.Sow();
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += (_, c) => { if (c == cam && weeds) weeds.Draw(c); };
        life = Object.FindAnyObjectByType<Wildlife>(); hours = 34; life.Begin();
        rower = player.GetComponent<Rower>();
        var (boat, pouch, sounding) = (rower.boat, player.GetComponent<Pouch>(), player.GetComponent<Sounding>());
        Call(boat, "Bind"); Call(pouch, "Awake"); pouch.Begin(camper);
        typeof(Camper).GetField("chores", any).SetValue(camper, player.GetComponents<Chore>());
        void Is(bool ok, string what) => Debug.Log($"WALK {(ok ? "ok" : "WRONG")} {what}");
        Gear.Made(Gear.Thing.Plumb);
        float Deep(Vector2 p) => -(ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y);
        if (page)
        {
            // As one would from a boat: a zigzag over the water before the camp, and a few off the island.
            int n = 0;
            foreach (var mid in new[] { new Vector2(990, 40), new Vector2(985, 170) })
                for (int i = 0; i < 24; i++)
                {
                    var p = mid + new Vector2(i % 4 * 15 - 24 + i / 4 % 2 * 6, i / 4 * 15 - 36);
                    if (Deep(p) < 0.8f) continue;
                    string foot = (string)typeof(Sounding).GetMethod("At", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { new Vector3(p.x, 0, p.y), Deep(p) });
                    Beds.Sound(p.x, p.y, Deep(p), Deep(p) > 10 ? "" : foot, 10, 30 + n++);
                }
            Debug.Log($"WALK eight sounded {Beds.Sounded}: {string.Join(" ", Beds.All.Select(b => $"{b.x:0},{b.z:0} {Beds.Figure(b)} {b.foot}"))}");
            var map = Object.FindAnyObjectByType<SketchMap>();
            for (int x = 800; x < 1200; x += 20) for (int z = -100; z < 320; z += 20) map.Chart.See(x, z, 30, new());
            var book = player.GetComponent<Notebook>();
            foreach (int k in new[] { 0, 2, 3 }) NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.PlacesAt + k }), $"{folder}/page-{k}.jpg");
            return;
        }
        var at = boat.transform.position;
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16); Play(1);
        void To(Vector2 p) { for (int i = 0; i < 2; i++) { boat.Sim.Put(new Vector3(p.x, 0, p.y) + boat.transform.right * 0.84f, boat.Sim.Yaw); Play(0.2f); } }
        Vector2 Haunt(Shallows.Holds kind) { var h = weeds.haunts.First(h => h.kind == kind && Deep((h.from + h.to) / 2) > 1.5f); return (h.from + h.to) / 2; }
        var w = weeds.stands.Where(s => weeds.plants[s.plant].kind >= Shallows.Kind.Pondweed && s.at.y < -1.5f).Select(s => new Vector2(s.at.x, s.at.z)).ToArray();
        To(new(963, 107)); Play(1); if (rower.Busy) rower.Use(null); Play(4);
        int shot = 0;
        if (!stop) foreach (var (name, p) in new (string, Vector2)[] { ("silt", new(963, 107)), ("weed", w[w.Length / 2]), ("rock", Haunt(Shallows.Holds.Stones)), ("grit", new(1002, 25)) })
        {
            To(p); angler.Reel = true; Play(3); Until(() => rower.Loose, 20); angler.Reel = false;
            Look(boat.transform.TransformPoint(0.05f, 0.02f, 0.34f)); Is(Until(() => sounding.Over(), 15), $"offered over {name}, {Deep(p):0.0} m");
            if (shot++ == 0) Shot("lies");
            sounding.Use(null);
            int showed = 0;
            for (int i = 0; sounding.Busy && i < 130; i++)
            {
                Play(0.3f);
                bool show = typeof(Sounding).GetField("act", any).GetValue(sounding).ToString() == "Show" && (float)typeof(Sounding).GetField("t", any).GetValue(sounding) > 1.9f && showed++ == 0;
                if (shot == 1 && (i % 3 == 0 || typeof(Sounding).GetField("act", any).GetValue(sounding).ToString() == "Feel") || show) Shot($"{name}-{i:00}");
            }
            Debug.Log($"WALK eight {name}: {Beds.Sounded} noted, {Beds.All.LastOrDefault()?.foot} {Beds.All.LastOrDefault()?.deep:0.0} over {Beds.All.LastOrDefault()?.over}; {told}");
        }
        if (!stop) return;
        // Stopped with E over water deeper than the line: nothing was found, and nothing may be noted.
        int had = Beds.Sounded;
        To(new(930, 60)); angler.Reel = true; Play(3); Until(() => rower.Loose, 20); angler.Reel = false;
        Look(boat.transform.TransformPoint(0.05f, 0.02f, 0.34f)); Is(Until(() => sounding.Over(), 15), "offered over the deep");
        sounding.Use(null); Play(4); sounding.Use(null); Until(() => !sounding.Busy, 20);
        Is(Beds.Sounded == had, $"stopped on its way over {Deep(new(930, 60)):0.0} m: {Beds.Sounded - had} noted");
    }

    /// The box with the glass bottom (Peering): made by both hands, in the boat, on its way over the side every 0.3 s, then the bed through it over weed, wood, a great rock, a lip and the deep, before and after it is blacked; the page. In two runs, for the memory: Tools/unity.sh WalkCheck.GlassBox "WALKED", and WalkCheck.GlassBeds
    public static void GlassBox() => Box(false);
    public static void GlassBeds() => Box(true);
    /// Beds of 3, 4, 5, 6 and 8 m through both boxes, and the foot of a drowned fir.
    public static void GlassDepths() => Box(true, true);
    /// The box taken up from the boards, over the side and back again, every 0.1 s, with where wrists, elbows and eye are in the boat's space: Tools/unity.sh WalkCheck.GlassLift "WALKED", and the way back WalkCheck.GlassLay
    public static void GlassLift() => Lift(false);
    public static void GlassLay() => Lift(true);
    static void Lift(bool back)
    {
        Ready(12, 0); (W, H) = (960, 540);
        rower = player.GetComponent<Rower>();
        var (boat, peering) = (rower.boat, player.GetComponent<Peering>());
        Call(boat, "Bind"); typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Gear.Made(Gear.Thing.Window);
        var at = boat.transform.position;
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16); Play(1);
        boat.Sim.Put(new Vector3(964.4f, 0, 108.6f), boat.Sim.Yaw); Play(1); if (rower.Busy) rower.Use(null); Play(2);
        angler.Reel = true; Play(3); angler.Reel = false; Look(boat.transform.TransformPoint(1.6f, 0, 0.1f)); Play(0.3f); Hint.Over();
        if (!peering.Over()) { Debug.LogError("WALK the box is not offered"); Close(); return; }
        var box = boat.transform.Find("Glass-bottomed box");
        void Strip(string name, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Play(0.1f); if (Peering.Below || name != (back ? "up" : "down")) continue; Shot($"{name}-{i:00}"); // one way a run, for the memory
                string Of(Vector3 p) => boat.transform.InverseTransformPoint(p).ToString("0.00");
                string Bone(Arm h, string bone) => Of(h.GetComponentsInChildren<Transform>(true).First(t => t.name == bone).position);
                Debug.Log($"LIFT {name} {i}: eye {Of(cam.transform.position)} pitch {walker.Pitch:0} box {Of(box.position)}" + string.Concat(hands.GetComponentsInChildren<Arm>().Select(h => $"; {(h.side < 0 ? "L" : "R")} wrist {Bone(h, "hand")} elbow {Bone(h, "fore")} shoulder {Bone(h, "upper")}")));
                if (name != "down" || i is not (4 or 9)) continue;
                // The hands in the loops, from before and above and from outside.
                var (from, turn, wide) = (cam.transform.position, cam.transform.rotation, cam.fieldOfView); cam.fieldOfView = 30;
                foreach (int side in new[] { -1, 1 }) foreach (var (view, off) in new[] { ("fore", new Vector3(side * 0.25f, 0.3f, 0.5f)), ("out", new Vector3(side * 0.6f, 0.05f, 0.15f)) })
                {
                    var loop = box.TransformPoint(side * 0.18f, Peering.High * 0.72f, 0); cam.transform.position = box.TransformPoint(new Vector3(side * 0.18f, Peering.High * 0.72f, 0) + off); cam.transform.LookAt(loop); Shot($"loop-{i}-{(side < 0 ? "L" : "R")}-{view}");
                }
                cam.transform.SetPositionAndRotation(from, turn); cam.fieldOfView = wide;
            }
        }
        peering.Use(null); Strip("down", 26); Play(1); peering.Use(null); Strip("up", 24);
        Gear.Restore(null); Beds.Restore(null); Close();
    }

    static void Box(bool beds, bool depths = false)
    {
        Ready(12, 2); (W, H) = (1280, 720);
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Instance;
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour;
        var weeds = Object.FindAnyObjectByType<Shallows>(); weeds.Sow();
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += (_, c) => { if (c == cam && weeds) weeds.Draw(c); };
        life = Object.FindAnyObjectByType<Wildlife>(); hours = 34; life.Begin();
        rower = player.GetComponent<Rower>();
        var (boat, pouch, peering) = (rower.boat, player.GetComponent<Pouch>(), player.GetComponent<Peering>());
        Call(boat, "Bind"); Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper);
        typeof(Camper).GetField("chores", any).SetValue(camper, player.GetComponents<Chore>());
        void Is(bool ok, string what) => Debug.Log($"WALK {(ok ? "ok" : "WRONG")} {what}");
        var fire = camper.fire.transform.position; Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        if (beds) Gear.Made(Gear.Thing.Window);
        else { making.Begin(Gear.Next(Gear.Thing.Window).Value); Play(3.8f); Shot("made"); Play(9); Is(Gear.Level(Gear.Thing.Window) == 1, "made at the fire"); }
        var at = boat.transform.position;
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16); Play(1);
        float Deep(Vector2 p) => -(ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y);
        void To(Vector2 p) { boat.Sim.Put(new Vector3(p.x, 0, p.y) - boat.transform.right * 0.97f, boat.Sim.Yaw); Play(0.3f); boat.Sim.Put(new Vector3(p.x, 0, p.y) - boat.transform.right * 0.97f, boat.Sim.Yaw); Play(0.1f); }
        var weed = weeds.stands.Where(s => weeds.plants[s.plant].kind >= Shallows.Kind.Pondweed && s.at.y < -1.5f).ToArray(); var w = weed[weed.Length / 2].at;
        Vector2 Of(Shallows.Holds kind, int n) { var h = weeds.haunts.Where(h => h.kind == kind && Deep((h.from + h.to) / 2) > 1.5f).ElementAt(n); return (h.from + h.to) / 2; }
        var places = new (string name, Vector2 at)[] { ("weed", new(w.x, w.z)), ("lip", Of(Shallows.Holds.Edge, 0)), ("rock", Of(Shallows.Holds.Stones, 0) + new Vector2(1.5f, 1)), ("wood", Of(Shallows.Holds.Timber, 1) + new Vector2(1, 1)), ("five", new(964.4f, 108.6f)) };
        void Aside() => Look(boat.transform.TransformPoint(1.6f, 0, 0.1f));
        To(places[0].at); Play(1); if (rower.Busy) rower.Use(null); Play(2); To(places[0].at);
        Look(boat.transform.TransformPoint(0.2f, 0, 0.7f)); Play(0.1f); if (!beds) Shot("aboard"); Is(rower.Aboard && !rower.Busy, "the oars are in");
        var holding = life.Get<Holding>();
        var g = holding.Put(Species.Of("붕어"), Waters.Lake, new Vector3(w.x, 0, w.z) + boat.transform.right * 2.1f, 0, Vector3.left); foreach (float kg in new[] { 0.5f, 0.35f, 0.3f }) holding.Join(g, kg, 4);
        angler.Reel = true; Play(3); angler.Reel = false; Aside(); Play(0.3f); if (!beds) Shot("offer"); Is(peering.Over(), $"offered: aboard {rower.Aboard}, busy {rower.Busy}, loose {rower.Loose}, hands full {walker.HandsFull}, pitch {walker.Pitch:0}, line {angler.Sim.LineLength:0.0} {angler.Sim.Fish}, off {Mathf.DeltaAngle(boat.transform.eulerAngles.y, player.transform.eulerAngles.y):0}"); Hint.Over();
        peering.Use(null);
        for (int i = 0; i < 11; i++) { Play(0.3f); if (!beds && i > 0) Shot("down-" + i); }
        void Fishes(string when) => Debug.Log($"WALK fish {when}: " + string.Join("; ", holding.groups.SelectMany(q => q.fish.Select(f => $"{q.who.name} {f.doing} {f.alarm:0.00} at {f.at} seen {f.Seen}, {(f.at - cam.transform.position).magnitude:0.0} m, {Vector3.Angle(f.at - cam.transform.position, cam.transform.forward):0} deg"))));
        Fishes("down"); Play(2.6f); Fishes("looked"); if (beds) Shot("weed"); Is(Beds.All.Count == 1, $"noted {Beds.All.Count}: {Beds.All.FirstOrDefault()?.bed} {Beds.All.FirstOrDefault()?.deep:0.0} {Beds.All.FirstOrDefault()?.kind} {Beds.All.FirstOrDefault()?.many}");
        if (beds) { walker.Pitch = 40; Play(4); for (int i = 0; i < 12; i++) { Look(g.fish[1].at); Play(0.3f); } Shot("fish"); Fishes("raised"); Debug.Log($"WALK fish noted: {Beds.All.Last().kind} {Beds.All.Last().many}"); walker.Pitch = 75; }
        if (beds) foreach (var (name, p) in places.Skip(1)) { To(p); Play(2.8f); Shot(name); Debug.Log($"WALK {name}: {Deep(p):0.0} m, noted {Beds.All.Count} {Beds.All.LastOrDefault()?.bed} {Beds.All.LastOrDefault()?.deep:0.0}; says {told}"); }
        void Again() { peering.Use(null); Play(2.7f); Gear.Made(Gear.Thing.Window); Aside(); Play(0.3f); peering.Use(null); Play(3.5f); } // the water changes with the box as one puts the face in
        if (depths)
        {
            foreach (int step in new[] { 1, 2 })
            {
                if (step == 2) { Again(); Beds.Restore(null); }
                foreach (float d in new[] { 3f, 4, 5, 6, 8 })
                {
                    To(Enumerable.Range(0, 60 * 90).Select(i => new Vector2(900 + i % 60 * 3, 20 + i / 60 * 3)).Where(q => Mathf.Abs(Deep(q) - d) < 0.25f).OrderBy(q => Mathf.Abs(Deep(q + Vector2.right * 3) - d) + Mathf.Abs(Deep(q + Vector2.up * 3) - d) + Mathf.Abs(Deep(q - Vector2.right * 3) - d)).First());
                    walker.Pitch = 82; int had = Beds.All.Count; Play(3.6f); Shot($"see-{d:0}-{step}"); Debug.Log($"WALK eight, step {step}, {d} m: {Beds.All.Count - had} noted, {Beds.All.LastOrDefault()?.deep:0.0} m");
                }
            }
            To(places[3].at); Play(3); Shot("trunk");
            return;
        }
        var far = places[4].at; while (Deep(far) < 5.8f) far = Vector2.MoveTowards(far, new(1007, 251), 1);
        if (beds) { To(far); Play(3.5f); Shot("deep-1"); Debug.Log($"WALK eight metres (now six), first box: {told}");
        Again(); To(places[4].at); Play(1); Shot("five-2"); To(far); Play(3); Shot("deep-2"); Debug.Log($"WALK eight metres, second: {told}"); }
        peering.Use(null); Play(2.4f); Shot("up"); Is(!Peering.Below && !peering.Busy && !boat.water.underWater, "up again");
        rower.boat.Sim.Still(); drive = 1; Play(2.5f); drive = 0; Is(rower.Busy, "and the oars are taken with W");
        if (beds)
        {
            var (map, book) = (player.GetComponent<SketchMap>(), player.GetComponent<Notebook>()); map.Begin(); map.Chart.See(1000, 100, 400, new());
            Angler.Catches.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 9, reach = Beats.Wood, where = "잠긴 나무", by = "bait:6", x = w.x - 9, z = w.z + 12, lie = (int)Lie.Weed });
            NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.PlacesAt }), $"{folder}/page.jpg");
            Gear.Restore(null); int Have(Food f) => f is Food.Nails or Food.Resin ? 2 : 0;
            for (int i = 0; i < 10; i++) Angler.Catches.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 30 + i, where = "호수 한가운데" });
            var board = new Recipes.Board(new Recipes.Now { have = Have, all = Angler.Catches }) { group = Recipes.Group.Boat };
            board.rows = Recipes.Of(board.group, new Recipes.Now { have = Have, all = Angler.Catches }); board.at = Mathf.Max(0, board.rows.FindIndex(r => r.key == "Window"));
            NotebookCheck.Picture(player.GetComponent<LastPage>(), root => WorkbenchPage.Draw(player.GetComponent<LastPage>(), root, board, Have), $"{folder}/bench.jpg");
        }
        Angler.Catches.Clear(); Gear.Restore(null); Beds.Restore(null); Close();
    }

    /// The first hour's words as they stand at 1280 x 720, with keys and pad, one under the other; when the trader, the fall and the drowned wood are asked for; the bench's page. Tools/unity.sh WalkCheck.FirstHour "WALKED"
    public static void FirstHour()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        Begin(12); Known(); Keep("rod", "slept", "bait", "ate"); (W, H) = (1280, 720);
        void Is(bool ok, string what) => Debug.Log($"WALK {(ok ? "ok" : "WRONG")} {what}");
        Goals.Now Look() => (Goals.Now)typeof(Guide).GetMethod("Look", any).Invoke(guide, null);
        Part("places", () =>
        {
            var map = player.GetComponent<SketchMap>(); map.Begin();
            Is(Look().falls && !Look().wood, "at noon the fall is asked for, the wood not yet");
            Object.FindAnyObjectByType<Day>().Show(17.5f); Is(Look().wood, "at half past five the wood");
            map.Chart.Note("폭포", true); map.Chart.Note("잠긴 나무", true); Is(Look().falls && !Look().wood, "the map's word is enough for the wood, not for the fall");
            var was = player.transform.position;
            void At(Vector2 p) => player.transform.position = new Vector3(p.x, 5, p.y);
            At(Brook.Down[Brook.Bend].at); Is(Look().falls, "at the bend the fall is still asked for");
            At(Brook.Place(18, 17)); Is(!Look().falls, "at the end of its path no more"); player.transform.position = was; Is(!Look().falls, "nor after");
        });
        Part("trader", () =>
        {
            Save.Clock = () => 33;
            if (!player.GetComponent<Trader>()) TraderBuilder.Add(player, ground); // the saved scene may be from before the trader
            var trader = player.GetComponent<Trader>(); trader.Begin(camper); trader.boat.gameObject.SetActive(true); Trade.Restore(null);
            typeof(Guide).GetField("things", any).SetValue(guide, Object.FindObjectsByType<CampSpot>(FindObjectsInactive.Include)); // it came after the guide had looked round
            Is(Look().trader, "the trader lies there and is asked for");
            trader.Draw(new UnityEngine.UIElements.VisualElement(), true); Is(!Look().trader && !Hint.Told("trader"), "seen with empty hands: quiet on this visit");
            Save.Clock = () => 81; Is(Look().trader, "and asked for again on the next");
            camper.GiveFish(0.5f, "붕어"); trader.Draw(new UnityEngine.UIElements.VisualElement(), true); Is(Look().trader, "looked at with a fish and nothing bartered: it stands");
            camper.TakeFish();
            // The ledger of one who brings nothing, on the first visit and, the longest, on the second.
            var at = trader.boat.position + trader.boat.forward * 2.9f + Vector3.up * 1.6f;
            cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, -30, 0) * (trader.boat.position + Vector3.up * 0.4f - at)); cam.transform.position = at;
            (W, H) = (1920, 1080); Shot("boat"); (W, H) = (1280, 720);
            var behind = new Texture2D(2, 2); behind.LoadImage(File.ReadAllBytes($"{folder}/boat.jpg"));
            var paper = player.GetComponent<LastPage>(); var hand = paper.panel;
            Trade.Restore(null); Trade.Moor(1);
            foreach (int day in new[] { 1, 3 })
            {
                Save.Clock = () => day * 24 + 9; if (day == 3) Trade.Moor(3);
                foreach (bool pad in new[] { false, true })
                {
                    ByPad(pad); paper.panel = FrameBuilder.Panel();
                    NotebookCheck.Picture(paper, root => { var all = LastPage.Box(root, 0, 0, 1920, 1080); all.style.backgroundImage = behind; trader.Draw(global::Page.Add(all, "all"), true); }, $"{folder}/ledger-{day}-{(pad ? "pad" : "keys")}.jpg", LastPage.Blank(1920));
                    paper.panel = hand;
                }
            }
            ByPad(false); Trade.Restore(null); Save.Clock = () => Day.Hour;
        });
        Part("corner", () =>
        {
            Object.FindAnyObjectByType<Day>().Show(12);
            Shore(); var goal = typeof(Guide).GetField("goal", any); typeof(Guide).GetField("tickAge", any).SetValue(guide, 99f);
            var says = new (string, Goals.Now)[]
            {
                ("held", new() { held = true, ate = true }), ("trader", new() { fish = 1, ate = true, trader = true, bag = true }), ("trader, nothing", new() { fish = 1, ate = true, trader = true }),
                ("bench", new() { fish = 1, cast = true, ate = true, camp = true, bench = true }), ("rod", new() { fish = 1, cast = true, ate = true, bait = true }), ("stream", new() { fish = 1, cast = true, ate = true, bait = true, rod = true }),
                ("falls", new() { fish = 1, cast = true, ate = true, bait = true, rod = true, stream = 1, falls = true }), ("wood", new() { fish = 1, cast = true, ate = true, bait = true, rod = true, stream = 1, wood = true }),
            };
            string[] lines = { Notebook.Told, Goals.Beside(new Goals.Now { brook = true, way = 2, floats = true }, "stream", false).words, "M  지도에 내 자리와 갈 곳이 보입니다. 갈림길에는 푯말이 있습니다", "잔가지로 루어를 깎을 수 있습니다. 불가의 작업대를 보고 E를 누르세요", "물고기를 챙겼습니다. 아침에 구워 먹거나, 상인이 오면 물건과 바꿀 수 있습니다" };
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; BodyCheck.Render(cam, 10, null);
            var bare = new RenderTexture(rt); Graphics.Blit(rt, bare); const int High = 100;
            var sheet = new Texture2D(W, High * says.Length * 2, TextureFormat.RGB24, false); var foot = new Texture2D(W, High * lines.Length * 2, TextureFormat.RGB24, false);
            for (int pad = 0; pad < 2; pad++)
            {
                ByPad(pad == 1);
                void Strip(Texture2D on, int row, float top, System.Action draw)
                {
                    Graphics.Blit(bare, rt); RenderTexture.active = rt; Ink.Begin(W, H); draw(); Ink.End();
                    on.ReadPixels(new Rect(0, H - top - High, W, High), 0, on.height - High * (row + 1));
                }
                for (int i = 0; i < says.Length; i++)
                {
                    var next = Goals.Next(says[i].Item2); goal.SetValue(guide, next); guide.Settle(false);
                    Debug.Log($"WALK corner {says[i].Item1}, pad {pad}: ends at {H * 0.045f + H / 40f + Ink.LineWide(Controls.Signs(next.keys), H / 40f * 0.86f):0} of {W}: {next.words} / {Controls.Words(next.keys)}");
                    Strip(sheet, i * 2 + pad, 0, () => guide.Draw(W, H));
                }
                for (int i = 0; i < lines.Length; i++)
                {
                    Hint.Forgo(); Hint.Explain(lines[i]); for (int k = 0; k < 20; k++) Words.Tick(0.1f);
                    Debug.Log($"WALK line {i}, pad {pad}: {Ink.LineWide(Controls.Signs(lines[i]), H / 38f):0} of {W}: {Controls.Words(lines[i])}");
                    Strip(foot, i * 2 + pad, H * Hint.Line - High / 2, () => Words.Draw(W, H));
                }
            }
            RenderTexture.active = null; cam.targetTexture = null; ByPad(false); Hint.Over();
            File.WriteAllBytes($"{folder}/corner.png", sheet.EncodeToPNG()); File.WriteAllBytes($"{folder}/lines.png", foot.EncodeToPNG());
        });
        Part("bench", () =>
        {
            Gear.Restore(null); Stuff.Restore(null);
            var paper = player.GetComponent<LastPage>(); int Have(Food f) => f == Food.Twigs ? 2 : 0;
            var board = new Recipes.Board(new Recipes.Now { have = Have, all = Angler.Catches }) { note = "작업대 곁에 마른 잔가지 둘이 놓여 있었다." };
            foreach (bool pad in new[] { false, true }) { ByPad(pad); NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, board, Have), $"{folder}/bench-{(pad ? "pad" : "keys")}.jpg"); }
            ByPad(false);
        });
        Angler.Catches.Clear(); Close();
    }

    /// The pages of the places (WaterPage): not one fish, three, twenty at each, some from before there were spots. Tools/unity.sh WalkCheck.WaterPages "WALKED"
    public static void WaterPages()
    {
        Ready(12, 2);
        const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
        var (paper, book, map) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>(), player.GetComponent<SketchMap>());
        if (Object.FindAnyObjectByType<global::Stream>() is { } stream) (Brook.Rocks, Brook.Pools) = (stream.rocks, stream.pools);
        map.Begin();
        map.Chart.See(1000, 0, 400, new());
        Angler.Catches.Clear();
        void Page(string name) { for (int i = 0; i < 4; i++) NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", inside).Invoke(book, new object[] { root, Notebook.PlacesAt + i }), $"{folder}/{name}-{i}.jpg"); }
        Page("none");
        var dice = new System.Random(5);
        var read = typeof(Angler).GetMethod("Read", inside);
        var ground = map.ground;
        void Fish(int many)
        {
            foreach (var reach in Beats.All)
            {
                var (centre, metres) = ((Vector2, float))typeof(WaterPage).GetMethod("Lies", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { reach.name });
                var kinds = Species.All.Where(s => Enumerable.Range(0, 24).Any(h => Beats.Lives(s, reach, h + 0.5f))).ToArray();
                for (int n = 0, tries = 0; n < many && tries < 9000; tries++)
                {
                    var p = centre + new Vector2((float)dice.NextDouble() - 0.5f, ((float)dice.NextDouble() - 0.5f) * 0.8f) * metres;
                    var at = new Vector3(p.x, 0, p.y); at.y = ground.SampleHeight(at) + ground.transform.position.y;
                    float level = Brook.Level(at), deep = (float.IsNaN(level) ? 0 : level) - at.y;
                    at.y += deep;
                    var lie = deep < 0.35f ? Lie.None : ((Reading)read.Invoke(angler, new object[] { at })).Best.lie;
                    if (deep < 0.35f || lie == Lie.None && tries % 9 > 0) continue;
                    var kind = kinds[dice.Next(kinds.Length)];
                    Angler.Catches.Add(new Catch { kind = kind.name, kg = 0.1f + (float)dice.NextDouble(), hours = dice.Next(9) * 24 + (dice.Next(3) > 0 ? 18.5 : 6.5), reach = reach.name, where = "개울", by = "bait:6", x = p.x, z = p.y, lie = (int)lie });
                    n++;
                }
            }
        }
        Angler.Catches.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 9, reach = Beats.Shore, where = "동쪽 물가", by = "bait:6" });
        Fish(3); Page("three");
        Fish(17); Page("twenty");
        foreach (var c in Angler.Catches.GroupBy(c => c.reach)) Debug.Log($"WALK {c.Key}: {string.Join(", ", c.GroupBy(k => (Lie)k.lie).Select(g => g.Key + " " + g.Count()))}");
        Angler.Catches.Clear(); Close();
    }

    /// The float on the water 14 m off without and with five bands, at rest and raised by a crucian, by day and at dusk; apart from the hands, or one run takes 12 GB. Tools/unity.sh WalkCheck.BandedWater "WALKED"
    public static void BandedWater()
    {
        Ready(12, 2);
        Keep("rod", "slept"); Gear.Restore(null); Gear.Made(Gear.Thing.Float); Call(angler, "ShowGear");
        var five = new[] { "피라미", "붕어", "잉어", "붕어", "무지개송어" }.Select((k, i) => new FloatBook.Band { kind = k, hours = i * 24 + 9, made = i * 24 + 20 }).ToList();
        const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
        foreach (var (name, hour) in new[] { ("day", 12f), ("dusk", 19.9f) })
        {
            Object.FindAnyObjectByType<Day>().Show(hour); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset();
            angler.TakeUp(Tackle.Float, true); Shore(); Play(1);
            angler.Hold = true; Play(1.35f); angler.Hold = false; Play(6);
            var sim = angler.Sim;
            void Both(string state)
            {
                Look(sim.FloatPosition); Play(0.05f);
                foreach (bool on in new[] { false, true }) { FloatBook.Restore(on ? five : null); angler.ShowBands(); Shot($"{name}-{state}-{(on ? "with" : "bare")}"); }
                Debug.Log($"WALK {name} {state}: {Vector3.Distance(cam.transform.position, sim.FloatPosition):0.0} m, raised {sim.Raised:0.00}, at {cam.WorldToViewportPoint(sim.FloatPosition)}");
            }
            Both("rest");
            Must(sim.SendFish(sim.HookPosition + new Vector3(0.3f, -0.3f, 0.3f), 0.4f, 4.4f, Species.Of("붕어").nature), "a crucian is there"); typeof(Angler).GetMethod("Be", inside).Invoke(angler, new object[] { Species.Of("붕어"), 0.4f });
            Until(() => sim.Fish == FishState.Taking, 40); Play(1.6f); Both("lifted");
            sim.Break(); Play(1);
        }
        FloatBook.Restore(null); Gear.Restore(null); Angler.Catches.Clear(); Close();
    }

    /// The rings as they are seen while walking, 1280 x 720: six on each rod with the sun behind, then with the sun ahead, where they are in their own shade. Tools/unity.sh WalkCheck.RingsSeen "WALKED"
    public static void RingsSeen()
    {
        Ready(10, 2);
        (W, H) = (1280, 720);
        Keep("rod", "slept"); Gear.Restore(null);
        Deeds.Restore(new() { "water 폭포 밑", "old 무지개송어", "rain", "water 개울 굽이", "old 산천어", "spate" }); while (Gear.Next(Gear.Thing.Rings) != null) Gear.Made(Gear.Thing.Rings);
        Call(angler, "ShowGear");
        var fire = camper.fire.transform.position; var sun = Vector3.ProjectOnPlane(Day.ToSun(Day.Clock), Vector3.up).normalized;
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly })
            foreach (var (name, to) in new[] { ("sun", -sun), ("shade", sun) }) { angler.TakeUp(way, true); var at = fire + to * 4; Stand(at, at + to * 8); Play(3); Shot($"{way}-{name}"); }
        Deeds.Restore(null); Gear.Restore(null); Close();
    }

    /// The rings of thread (Deeds): the third being wound, six on each rod in the hand at noon, one bent by a fish's weight, by lamplight, and the gear page. Tools/unity.sh WalkCheck.Ringed "WALKED"
    public static void Ringed()
    {
        Ready(12, 2);
        (W, H) = (1920, 1080);
        var (pouch, _, _) = Workbench();
        Keep("rod", "slept"); Gear.Restore(null); Stuff.Restore(null);
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        Angler.Catches.Clear();
        foreach (int hour in new[] { 5, 18, 22 }) { Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = 5 * 24 + hour, reach = Beats.Bend }); DayCloth.Print(DayCloth.Next(Angler.Catches).Value); }
        Deeds.Restore(new() { "water 폭포 밑", "old 무지개송어" }); Gear.Made(Gear.Thing.Rings); Gear.Made(Gear.Thing.Rings);
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        making.Begin(Gear.Next(Gear.Thing.Rings).Value); Play(3); Shot("hands"); Until(() => Gear.Level(Gear.Thing.Rings) > 2, 15); Play(0.6f); Shot("hands-done"); Play(4);
        Deeds.Restore(new() { "water 폭포 밑", "old 무지개송어", "water 개울 굽이", "rain", "old 산천어", "spate" }); while (Gear.Next(Gear.Thing.Rings) != null) Gear.Made(Gear.Thing.Rings);
        Call(angler, "ShowGear");
        foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly }) { angler.TakeUp(way, true); Shore(); Play(4); Shot("on-" + way); }
        var paper = player.GetComponent<LastPage>();
        void Page(string name) => NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, Notebook.GearAt }), $"{folder}/{name}.jpg");
        Page("gear-page");
        foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) while (Gear.Next(t) != null) Gear.Made(t);
        Page("gear-page-full");
        Gear.Restore(null); Deeds.Restore(new() { "water 폭포 밑" }); Gear.Made(Gear.Thing.Rings); Stuff.Put(Food.Thread);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        var top = GameObject.Find("Bench").transform; // the thread is there, the resin is not
        Stand(top.position + (top.position - fire).normalized * 1.1f, fire); bench.Use(top.GetComponent<CampSpot>());
        for (int g = 0; g < 6 && bench.Board.Picked.key != "Rings"; g++) { for (int k = 0; k < bench.Board.rows.Count && bench.Board.Picked.key != "Rings"; k++) bench.Read(-1, false, false, false); if (bench.Board.Picked.key != "Rings") bench.Read(0, true, false, false); }
        NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, bench.Board, pouch.Count), $"{folder}/bench-page.jpg"); bench.Shut();
        while (Gear.Next(Gear.Thing.Rings) != null) Gear.Made(Gear.Thing.Rings);
        Deeds.Restore(new() { "water 폭포 밑", "old 무지개송어", "water 개울 굽이", "rain", "old 산천어", "spate" }); Call(angler, "ShowGear");
        angler.TakeUp(Tackle.Float, true); Object.FindAnyObjectByType<Day>().Show(20.5f); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset(); Stand(fire + new Vector3(2, 0, 0), fire); Kindle(); Play(4); Shot("by-the-fire");
        Deeds.Restore(null); DayCloth.Read(null); Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// What is made only to be looked at, at noon: marks on a pale lure, the fish cut into the cork and on the rod, the new spoon, the wooden fish made and on the bench, there by the evening fire too. Ten pictures. Tools/unity.sh WalkCheck.Marked "WALKED"
    public static void Marked()
    {
        Ready(19, 2);
        (W, H) = (1600, 900);
        var (pouch, whittling, _) = Workbench();
        Carving.All.Clear(); Keep("rod", "slept"); Gear.Restore(null); Stuff.Restore(null);
        angler.TakeUp(Tackle.Lure, true);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        void At(float hour) { Object.FindAnyObjectByType<Day>().Show(hour); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset(); Play(1); }
        void Make(Gear.Thing thing, string name, float until, bool shown)
        {
            making.Begin(Gear.Next(thing).Value); Play(until); Shot(name + "-rub"); Until(() => Gear.Level(thing) > 0, 15); Call(bench, "Whittled"); Play(0.6f); if (shown) Shot(name + "-done"); Play(4);
        }
        void Bench(string name)
        {
            var top = (Transform)Of(bench, "bench"); var out_ = Vector3.ProjectOnPlane(top.position - fire, Vector3.up).normalized;
            Stand(top.position + out_ * 0.55f, top.position + Vector3.up * 0.4f); Play(0.5f); Look(top.position + Vector3.up * 0.38f); Shot(name);
        }
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f); Kindle(); At(12);
        Part("pale", () =>
        {
            angler.Spares = 3; angler.Keep(Carving.Cut.Slim);
            whittling.Mark(Food.Coal); Play(2.2f); Play(Dt * 1.5f, true);
            Until(() => whittling.Now is not { Made: false }, 12); Play(0.8f); Shot("pale-seen"); Play(2.5f);
        });
        Part("sign", () => Make(Gear.Thing.Sign, "sign", 5.9f, false));
        Part("spoon", () => Make(Gear.Thing.Spoon, "spoon", 3, true));
        Part("fish", () => { Make(Gear.Thing.Woodfish, "fish", 3, true); Bench("bench-noon"); });
        Part("rod", () =>
        {
            Gear.Made(Gear.Thing.Grip); Gear.Made(Gear.Thing.Grip); angler.TakeUp(Tackle.Float, true); Call(angler, "ShowGear");
            Shore(); Play(6); Shot("rod-held");
            Cast(); Play(2); angler.Reel = true; Play(1.6f); Shot("rod-reel"); Until(() => angler.Sim.LineLength < 1.2f, 40); angler.Reel = false; Play(1);
        });
        Part("evening", () => { At(19.5f); Bench("bench-fire"); });
        Gear.Restore(null); Stuff.Restore(null); Carving.All.Clear(); Close();
    }

    /// A print made at noon of a kept fish, moment by moment, and one of a fish let go by the evening fire; the wooden fish on the shelf. Twelve pictures. Tools/unity.sh WalkCheck.Printed "WALKED"
    public static void Printed()
    {
        Ready(19, 2);
        (W, H) = (1600, 900);
        var (pouch, _, _) = Workbench();
        Ink.Paint = Shader.Find("Hidden/WildCamping/Ink") ?? Ink.Paint;
        Gear.Restore(null); Stuff.Restore(null); FishPrint.Read(null); Angler.Catches.Clear();
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        if (!player.GetComponent<PrintLine>()) player.AddComponent<PrintLine>(); Call(player.GetComponent<PrintLine>(), "Start");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        void At(float hour) { Object.FindAnyObjectByType<Day>().Show(hour); UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(cam).Reset(); Play(1); }
        void Print(string name, Catch fish, params float[] when)
        {
            Angler.Catches.Add(fish); Stuff.Put(Food.Coal);
            Stand(fire + new Vector3(2.4f, 0, 0.6f), fire); Play(0.5f);
            pouch.Craft(new Recipes.Recipe { way = Recipes.Way.Print, needs = new[] { Food.Coal } });
            float now = 0;
            foreach (float t in when) { Play(t - now); now = t; Shot($"{name}-{t:0.0}"); }
            Play(3);
            Debug.Log($"WALK {name}: hung {FishPrint.Hung.Count}, charcoal {Stuff.Have(Food.Coal)}, seated {player.GetComponent<Walker>().Seated}");
        }
        Kindle(); At(12);
        Part("kept", () => { camper.GiveFish(0.9f, "산천어"); Print("kept", new Catch { kind = "산천어", kg = 0.9f, hours = 30 }, 0.7f, 1f, 1.3f, 1.9f, 2.7f, 3.8f, 4.5f, 4.8f); });
        Part("shelf", () =>
        {
            foreach (var t in new[] { Gear.Thing.Rest, Gear.Thing.Seat, Gear.Thing.Woodfish }) Gear.Made(t);
            var stand = player.GetComponent<Shelf>(); if (!stand) { stand = player.AddComponent<Shelf>(); stand.Begin(camper); }
            Call(stand, "Update"); Physics.SyncTransforms();
            var fish = ((GameObject)Of(stand, "fish")).transform.position;
            Stand(fish + Vector3.ProjectOnPlane(fire - fish, Vector3.up).normalized * 1.1f, fish); Play(0.5f); Look(fish); Shot("shelf");
        });
        Part("let go", () => { At(19.5f); Print("letgo", new Catch { kind = "잉어", kg = 5, hours = 31 }, 1.2f, 2.4f, 4.6f); });
        Gear.Restore(null); Stuff.Restore(null); FishPrint.Read(null); Angler.Catches.Clear(); Close();
    }

    /// Going down to a print and getting up from it, and up from the cup: whether a sleeve's end is ever in view, and how far a hand is off what it holds. Tools/unity.sh WalkCheck.Sleeves "WALKED"
    public static void Sleeves()
    {
        Ready(12, 0);
        (W, H) = (1280, 720);
        var (pouch, _, _) = Workbench();
        Ink.Paint = Shader.Find("Hidden/WildCamping/Ink") ?? Ink.Paint;
        Gear.Restore(null); Stuff.Restore(null); FishPrint.Read(null); Angler.Catches.Clear();
        if (!player.GetComponent<PrintLine>()) player.AddComponent<PrintLine>(); Call(player.GetComponent<PrintLine>(), "Start");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        Kindle();
        var arms = (Arm[])Of(hands, "arms"); var wanted = new HandPose();
        void Watch(string name, float[] going, float[] leaving)
        {
            int n = 0, m = 0, seen = 0; float t = 0, up = 0, worst = 0, begun = -1; string where = "", when = "";
            while (t < 20 && ((bool)making.Busy || walker.Seated))
            {
                Play(Dt * 0.5f); t += Dt;
                var work = Of(making, "work"); if (work == null) break; // its things are gone
                bool busy = making.Busy;
                if (begun < 0 && (work is not Printing || (bool)Of(work, "found"))) begun = t;
                if (!busy) up += Dt;
                string at = busy ? $"{(begun < 0 ? 0 : t - begun):0.00}" : $"up {up:0.00}";
                for (int h = 0; h < 2; h++)
                {
                    if (!arms[h].gameObject.activeInHierarchy) continue;
                    var ball = ((Transform)Of(arms[h], "ball")).position; var v = cam.WorldToViewportPoint(ball); float r = 0.059f / Mathf.Max(0.05f, v.z) / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2));
                    if (v.z > 0 && v.y > -r && v.y < 1 + r && v.x > -r * H / W && v.x < 1 + r * H / W) { seen++; if (when.Length < 200) when += $" {(h == 0 ? "left" : "right")} {at}"; }
                    if (busy && camper.Held[h] is { Closed: >= 1 } hold && ((float[])Of(hands, "passing"))[h] <= Dt)
                    {
                        hold.Place(h * 2 - 1, wanted);
                        float gap = Vector3.Distance(wanted.Wrist, ((Transform)Of(arms[h], "hand")).position);
                        if (gap > worst) (worst, where) = (gap, $"{(h == 0 ? "left" : "right")} at {at}");
                    }
                }
                if (busy && begun >= 0 && n < going.Length && t - begun >= going[n]) Shot($"{name}-{n++}-{at}");
                if (!busy && m < leaving.Length && up >= leaving[m]) Shot($"{name}-up{m++}-{up:0.00}");
            }
            Debug.Log($"WALK sleeve {name}: took {t:0.0} s, a sleeve's end in view in {seen} frames:{when}; a hand at most {worst * 100:0.0} cm off, {where}");
        }
        var fish = new Catch { kind = "무지개송어", kg = 2.5f, hours = 30 };
        camper.GiveFish(fish.kg, fish.kind); Angler.Catches.Add(fish); Stuff.Put(Food.Coal);
        Stand(fire + new Vector3(2.4f, 0, 0.6f), fire); Play(0.5f);
        pouch.Craft(new Recipes.Recipe { way = Recipes.Way.Print, needs = new[] { Food.Coal } });
        Watch("print", new[] { 0.15f, 0.3f, 0.45f, 0.6f }, new[] { 0.15f, 0.35f });
        Play(1);
        Stand(fire + new Vector3(1.6f, 0, 0.6f), fire); Play(0.5f);
        making.Begin(Gear.Stuffs.First(g => g.gives == Food.Oil));
        Watch("oil", new float[0], new[] { 0.1f, 0.3f });
        Gear.Restore(null); Stuff.Restore(null); FishPrint.Read(null); Angler.Catches.Clear(); Close();
    }

    /// The seat of one's own lifted, carried and set down, looking down on it ever steeper: whether a sleeve's end is in view, and how far the hands are off the wood. Tools/unity.sh WalkCheck.StoolSleeves "WALKED"
    public static void StoolSleeves()
    {
        Ready(12, 0);
        (W, H) = (1600, 900);
        Call(player.GetComponent<Pouch>(), "Awake");
        var stool = player.GetComponent<Stool>();
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var arms = (Arm[])Of(hands, "arms"); var wanted = new HandPose();
        var pile = player.GetComponent<Chopper>().rounds;
        // How deep the middle of the sleeve, 4.5 cm thick, is in one of the rounds that lie there; under 0 clear of them.
        float Within(Vector3 p) => pile.Cast<Transform>().Where(r => r.gameObject.activeSelf).Select(r => { var q = Quaternion.Inverse(r.rotation) * (p - r.position); return Mathf.Min(Stool.Wide + 0.045f - new Vector2(q.x, q.y).magnitude, Stool.Tall / 2 + 0.045f - Mathf.Abs(q.z)); }).DefaultIfEmpty(-1).Max();
        void Watch(string name, float seconds, float down, params float[] when)
        {
            int n = 0, seen = 0, off = 0, frames = 0, held = 0; float worst = 0, deep = -1, bump = -1, bumped = 0; string where = "", ends = "", each = "", sleeve = "";
            for (float t = 0; t < seconds;)
            {
                Play(Dt * 0.5f); t += Dt; frames++;
                if (down > 0) walker.Pitch = Mathf.MoveTowards(walker.Pitch, down, 90 * Dt); // the player looks down on top of what the stooping does
                for (int h = 0; h < 2; h++)
                {
                    if (!arms[h].gameObject.activeInHierarchy) continue;
                    var ball = ((Transform)Of(arms[h], "ball")).position; var v = cam.WorldToViewportPoint(ball); float r = 0.059f / Mathf.Max(0.05f, v.z) / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2));
                    if (v.z > 0 && v.y > -r && v.y < 1 + r && v.x > -r * H / W && v.x < 1 + r * H / W) { seen++; if (ends.Length < 200) ends += $" {(h == 0 ? "left" : "right")} {t:0.00} rod {angler.enabled} {(float)Of(hands, "raised"):0.00}"; }
                    if (stool.Busy && camper.Held[h] is { Arrived: >= 0.75f } hold && ((float[])Of(hands, "passing"))[h] <= Dt)
                    {
                        held++;
                        hold.Place(h * 2 - 1, wanted);
                        float gap = Vector3.Distance(wanted.Wrist, ((Transform)Of(arms[h], "hand")).position);
                        if (gap > 0.01f) { off++; if (off % 6 == 1) each += $" {(h == 0 ? 'l' : 'r')}{t:0.00}:{gap * 100:0.0}"; }
                        if (gap > worst) (worst, where) = (gap, $"{(h == 0 ? "left" : "right")} at {t:0.00}, pitch {walker.Pitch:0}");
                    }
                    Vector3 elbow = ((Transform)Of(arms[h], "fore")).position, wrist = ((Transform)Of(arms[h], "hand")).position;
                    for (int k = 0; k <= 16; k++) if (Within(k < 8 ? Vector3.Lerp(ball, elbow, k / 8f) : Vector3.Lerp(elbow, wrist, (k - 8) / 8f)) is var d && d > deep) (deep, sleeve) = (d, $"{(h == 0 ? "left" : "right")} at {t:0.00}, {k}/16 of the way to the hand");
                }
                if (Of(stool, "seat") is Transform foot && foot) for (int k = 0; k < 8; k++) if (Within(foot.TransformPoint(Quaternion.Euler(0, k * 45, 0) * Vector3.forward * Stool.Wide)) - 0.045f is var d && d > bump) (bump, bumped) = (d, t);
                if (n < when.Length && t >= when[n]) Shot($"{name}-{n++}-{t:0.00}");
            }
            Debug.Log($"WALK stool {name}: of {frames} frames an end in view in {seen}:{ends}; of {held} holds over 1 cm off in {off}, at most {worst * 100:0.0} cm, {where}; pitch {walker.Pitch:0}; in the pile {deep * 100:0.0} cm, {sleeve}, the log's foot {bump * 100:0.0} cm at {bumped:0.00}; off{each}");
        }
        var fire = camper.fire.transform.position;
        var heap = pile.position;
        void Clear() { Stand(fire + new Vector3(3.2f, 0, -1.5f), fire + new Vector3(5, 0, -3)); }
        foreach (float down in new[] { 0, 78f })
        {
            string how = down > 0 ? "steep" : "plain";
            if (!stool.There) { Stand(heap + (fire - heap).normalized * 1.3f, heap); Look(heap + Vector3.up * 0.1f); }
            else { Look(stool.At); }
            Play(1);
            Call(stool, "Take");
            Watch("lift-" + how, 2.6f, down, down > 0 ? new[] { 1.2f, 1.5f } : new[] { 0.6f, 0.8f, 1f, 1.2f, 1.3f, 1.4f, 1.7f, 2f });
            if (down == 0) { Clear(); Play(1); }
            Watch("carry-" + how, 1.5f, down > 0 ? 80 : 25);
            if (down > 0) { walker.Pitch = 40; Play(0.6f); }
            Look(player.transform.position + player.transform.forward * 1.1f); Play(0.3f);
            stool.Use(null); Debug.Log($"WALK stool setting down: {stool.Busy}, {line}");
            Watch("set-" + how, 2.2f, down);
            Debug.Log($"WALK stool there {stool.There}, busy {stool.Busy}, seated {walker.Seated}");
        }
        Close();
    }

    /// Holds that close only part of the way, as they were (the hand never quite there) and as they are: the round set on the block; and, the small map having no spring, the hand at its hung float and the hands in its bath held out as there, over the camp's ground. Tools/unity.sh WalkCheck.PartHolds "WALKED"
    public static void PartHolds()
    {
        Ready(12, 0);
        (W, H) = (1600, 900);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var (chopper, wanted, arms) = (player.GetComponent<Chopper>(), new HandPose(), (Arm[])Of(hands, "arms"));
        string Off(float full) => string.Join(", ", Enumerable.Range(0, 2).Select(h =>
        {
            if (camper.Held[h] is not { } hold) return "-";
            float was = hold.Full;
            hold.Full = full; hold.Place(h * 2 - 1, wanted); hold.Full = was;
            return $"{Vector3.Distance(wanted.Wrist, ((Transform)Of(arms[h], "hand")).position) * 100:0.0} cm";
        }));
        var block = Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(s => s.kind == CampSpot.Kind.Block);
        var way = Vector3.ProjectOnPlane(block.transform.position - camper.fire.transform.position, Vector3.up).normalized;
        foreach (bool now in new[] { false, true })
        {
            string how = now ? "new" : "old";
            // On clear ground: from the pile's side the step to the block goes up on what lies there.
            var top = (Vector3)Of(chopper, "top");
            player.transform.position = Vector3.up * 500; Physics.SyncTransforms();
            var clear = Enumerable.Range(0, 24).Select(i => top + Quaternion.Euler(0, i * 15, 0) * way * 0.85f).Select(p => { p.y = ground.SampleHeight(p) + ground.transform.position.y; return p; })
                .First(p => !Physics.OverlapCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.6f, 0.28f, ~0, QueryTriggerInteraction.Ignore).Any(c => c is not TerrainCollider));
            Stand(clear, top + Vector3.up * 0.17f); Play(0.5f);
            chopper.Use(block);
            if (!now) foreach (var h in (HandHold[])Of(chopper, "onRound")) h.Full = 1;
            for (int i = 1; i <= 9; i++)
            {
                for (int k = 0; k < 6; k++) { Play(Dt * 0.5f); var p = player.transform.position; p.y = ground.SampleHeight(p) + ground.transform.position.y; player.transform.position = p; } // here nothing draws the feet down
                Debug.Log($"WALK part round {how} at {i * 0.1f:0.0}: {Off(0.66f)}; the eye {cam.transform.localPosition}, from it to the hold {Quaternion.Inverse(player.transform.rotation) * (camper.Held[1].Middle - cam.transform.position)}, {Vector3.ProjectOnPlane(block.transform.position - player.transform.position, Vector3.up).magnitude:0.00} m from the block, the feet {player.transform.position.y - ground.SampleHeight(player.transform.position) - ground.transform.position.y:0.00} over the ground, block's top {((Vector3)Of(chopper, "top")).y - player.transform.position.y:0.00}, angle {Vector3.Angle(cam.transform.forward, camper.Held[1].on.position + Vector3.up * 0.17f - cam.transform.position):0}");
                if (i is 6 or 9) Shot($"round-{i}-{how}");
            }
            Play(1); Call(chopper, "Quit"); Play(1);
            Look(player.transform.position + way + Vector3.up); // nothing there to take up
            void Out(string name, float closed, params (Vector3 at, Quaternion turn)[] where)
            {
                for (int i = 0; i < 40; i++)
                {
                    for (int h = 0; h < 2; h++)
                    {
                        if (where.Length == 1 && h == 0) { camper.Held[0] = null; continue; }
                        var (at, turn) = where[where.Length == 1 ? 0 : h];
                        var on = GameObject.Find("Held out " + h) is { } old ? old.transform : new GameObject("Held out " + h).transform;
                        on.SetPositionAndRotation(cam.transform.position + player.transform.rotation * at, player.transform.rotation * turn);
                        if (i == 0) camper.Held[h] = new HandHold(on, Vector3.zero, Vector3.forward) { Closed = closed, Full = now ? closed : 1 };
                    }
                    hands.Draw(Dt);
                }
                Debug.Log($"WALK part {name} {how}: {Off(closed)}");
                Shot($"{name}-{how}");
            }
            angler.enabled = false;
            walker.Pitch = 0; cam.transform.localRotation = Quaternion.identity;
            Out("float", 0.7f, (new Vector3(0.045f, -0.02f, 0.51f), Quaternion.Euler(-8, 0, 160)));
            walker.Pitch = 25; cam.transform.localRotation = Quaternion.Euler(25, 0, 0);
            Out("bath", 0.62f, (new Vector3(-0.235f, -0.46f, 0.43f), Quaternion.Euler(-4, 12, 170)), (new Vector3(0.235f, -0.46f, 0.43f), Quaternion.Euler(-4, -12, 190)));
            camper.Held[0] = camper.Held[1] = null;
            Play(1);
        }
        Close();
    }

    /// Why the cloth of a print was black in places while it moved: dark points on it at five heights, lying still and moving as fast as in the game, as it is or with a plain white picture (motion, shadows, depth test, normals and light through it made no difference: run 513); and what every step of the preparation costs. Tools/unity.sh WalkCheck.Cloth "WALKED"
    public static void Cloth()
    {
        Ready(12, 0);
        (W, H) = (1600, 900);
        var (pouch, _, _) = Workbench();
        Ink.Paint = Shader.Find("Hidden/WildCamping/Ink") ?? Ink.Paint;
        Gear.Restore(null); Stuff.Restore(null); FishPrint.Read(null); Angler.Catches.Clear();
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(2.4f, 0, 0.6f), fire); Play(0.5f);
        camper.GiveFish(1.2f, "산천어");
        if (!player.GetComponent<PrintLine>()) player.AddComponent<PrintLine>(); Call(player.GetComponent<PrintLine>(), "Start");
        Stuff.Put(Food.Coal);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        double Took() { double ms = watch.Elapsed.TotalMilliseconds; watch.Restart(); return ms; }
        making.Print(new Catch { kind = "산천어", kg = 1.2f, hours = 30 }, new[] { Food.Coal }); Debug.Log($"WALK cost begun {Took():0.0} ms"); Call(making, "End"); Took();
        Printing.Can(making, camper); Debug.Log($"WALK cost can {Took():0.0} ms");
        var work = new Printing(making, camper, new Catch { kind = "산천어", kg = 1.2f, hours = 30 }, false); Debug.Log($"WALK cost made {Took():0.0} ms");
        var ready = (System.Collections.IEnumerator)Of(work, "ready");
        Took();
        for (int i = 0; ready.MoveNext(); i++) { double ms = Took(); if (ms > 1) Debug.Log($"WALK cost step {i}: {ms:0.0} ms"); Took(); }
        Debug.Log($"WALK cost last {Took():0.0} ms");
        for (int i = 0; i < 90 && !work.Comes(1 / 30f); i++) { cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); Pass(); }
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true; // no hands before it
        var lay = typeof(Printing).GetMethod("Lay", BindingFlags.NonPublic | BindingFlags.Instance);
        void Lay(float up) => lay.Invoke(work, new object[] { up });
        var cloth = GameObject.Find("Cloth on the ground").transform.Find("Cloth").GetComponent<Renderer>();
        var own = cloth.sharedMaterial;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(W, H, TextureFormat.RGB24, false);
        Color32[] Take(string name, float up, float speed)
        {
            cam.targetTexture = rt;
            int left = 8;
            BodyCheck.Render(cam, 8, () => { left--; Lay(Mathf.Max(0, up + speed * left)); });
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            if (name != null) File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            return image.GetPixels32();
        }
        Material With(System.Action<Material> how) { var m = new Material(own); how(m); return m; }
        var white = With(m => m.SetTexture("_BaseColorMap", Texture2D.whiteTexture));
        // As it was: its smaller sizes left to come of themselves.
        var before = new RenderTexture(1024, 360, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = true, anisoLevel = 8 };
        RenderTexture.active = before; GL.Clear(false, true, Color.white); RenderTexture.active = null;
        var old = With(m => m.SetTexture("_BaseColorMap", before));
        foreach (float up in new[] { 0.02f, 0.05f, 0.15f, 0.4f, 1, 1.001f })
        {
            if (up > 1) cam.transform.position += Vector3.up * 0.55f; // still standing
            cloth.sharedMaterial = white;
            var clean = Take(null, up, 0);
            void Try(string name, System.Action set, System.Action back)
            {
                cloth.sharedMaterial = own; set?.Invoke();
                string told = "";
                foreach (float speed in new[] { 0, 0.025f })
                {
                    var seen = Take(name != "white picture" ? $"{up:0.000}-{name}-{(speed > 0 ? "moving" : "still")}" : null, up, speed);
                    int dark = 0; for (int i = 0; i < seen.Length; i++) if (clean[i].r > 150 && seen[i].r < 90) dark++;
                    told += $"{(speed > 0 ? " moving" : " still")} {dark}";
                }
                cloth.sharedMaterial = own; back?.Invoke();
                Debug.Log($"WALK cloth {up:0.000} {name}: dark points{told}");
            }
            Try("as it is", null, null);
            Try("as it was", () => cloth.sharedMaterial = old, null);
            Try("white picture", () => cloth.sharedMaterial = white, null);
        }
        Object.DestroyImmediate(image); rt.Release(); before.Release();
        Close();
    }

    /// Caddis over the brook at half past nine, from its first two places, and once with a lantern lit. Tools/unity.sh WalkCheck.CaddisNight "WALKED"
    public static void CaddisNight()
    {
        (W, H) = (2560, 1440);
        const float hour = 21.5f;
        Begin(hour); Known(); Keep("rod", "slept", "bait");
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 24 + hour; while (Weather.At(hours).Rain > 0) hours += 24;
        TakeRod(1); Play(8);
        int n = 0;
        foreach (var (stand, lands) in guide.Posts.Take(2))
        {
            Stand(stand, lands); Play(6);
            var midges = life.Get<Midges>(); var middle = (Vector3[])Of(midges, "middle"); var shown = (float[])Of(midges, "shown");
            Debug.Log($"WALK caddis {Of(midges, "caddis")} at {Day.Hour:0.0}: " + string.Join("; ", middle.Select((m, i) => $"{shown[i]:0.0} {Vector3.ProjectOnPlane(m - cam.transform.position, Vector3.up).magnitude:0.0} m off, {m.y - 1 - Brook.Level(m):0.00} over the water, at {cam.WorldToViewportPoint(m)}")));
            Shot($"{n}-caddis"); n++;
            if (shown[0] > 0 && n == 1) { Look(middle[0] + Vector3.down * 0.5f); Settings.Now.guide = 0; Shot("near"); Settings.Now.guide = 2; }
        }
        Close();
    }

    /// What a world built before 2026-12-29 has not.
    static void Fit()
    {
        var (boat, pouch) = (Object.FindAnyObjectByType<Boat>(), player.GetComponent<Pouch>());
        // Made anew only while it is the old one: a prefab whose mesh is replaced in the same run loses it.
        string plume = UnityEditor.AssetDatabase.GetAssetPath(pouch.shapes[(int)Food.Feather]);
        if (UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(plume).GetComponentsInChildren<MeshFilter>() is not { Length: 1 } made || !made[0].sharedMesh) { TackleBuilder.Feather(); UnityEditor.AssetDatabase.SaveAssets(); UnityEditor.AssetDatabase.ImportAsset(plume, UnityEditor.ImportAssetOptions.ForceUpdate); }
        pouch.shapes = pouch.shapes.Select((shape, i) => i == (int)Food.Feather ? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(plume) : shape).ToArray();
        if (!player.GetComponent<Rests>()) CampLifeBuilder.Forks(player.gameObject);
        if (!player.GetComponent<Drying>())
        {
            (CampBuilder.camp, CampBuilder.land) = (GameObject.Find("Camp").transform, camper.ground); CampBuilder.hearth = CampBuilder.camp.position;
            // As in a new world: first the rack, then the rods where there is room.
            var rest = CampBuilder.camp.Find("Rod rest"); rest.gameObject.SetActive(false); RackBuilder.Add(player.gameObject, camper.ground); TackleBuilder.PlaceRest(rest, CampBuilder.camp, camper.ground); rest.gameObject.SetActive(true);
            Debug.Log($"WALK rods {rest.position - CampBuilder.camp.position} from the fire"); pouch.shapes = pouch.shapes.Take((int)Food.Dried).Append(RackBuilder.Dried(angler)).ToArray();
        }
        if (pouch.wide) return;
        Transform Of(string name) { var t = ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(CampBuilder.Model(name, false))).transform; t.gameObject.SetActive(false); return t; }
        (pouch.wide, pouch.folded, pouch.strap) = (Of("cloth_wide"), Of("cloth_folded"), BoatBuilder.Strap(null));
        boat.wraps = boat.oars.Select(o => BoatBuilder.Wrap(o)).ToArray();
    }

    /// The strap greased and the pouch's strip sewn by the fire, sixteen things on the wider cloth, and the wound oars in the hands. Tools/unity.sh WalkCheck.Wound "WALKED"
    public static void Wound()
    {
        Ready(10, 2);
        rower = player.GetComponent<Rower>();
        var (boat, pouch) = (rower.boat, player.GetComponent<Pouch>());
        Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        foreach (var t in new[] { Gear.Thing.Oar, Gear.Thing.Cloth })
        {
            making.Begin(Gear.Next(t).Value); Play(3.8f); Shot(t.ToString()); Play(9); Debug.Log($"WALK made {t}: level {Gear.Level(t)}, busy {making.Busy}");
        }
        for (int i = 0; i < 18; i++) pouch.Put(new[] { Food.Feather, Food.Hair, Food.Twigs, Food.Mushroom, Food.Berries, Food.Scrap, Food.Garlic }[i % 7]);
        camper.Tick(Dt, false, false, 0, false, true); Play(1.2f); Shot("spread"); Debug.Log($"WALK full {pouch.Full}, twigs {pouch.Count(Food.Twigs)}"); camper.Tick(Dt, false, false, 0, false, true); Play(1);
        Call(boat, "Bind"); boat.Crewed = true;
        float[] far = new[] { 1, Gear.Row }.Select(firm => { var s = new HullSim { Crew = true, Firm = firm }; s.Put(Vector3.zero, 0); s.Row(1, 1); for (int i = 0; i < 1200; i++) s.Tick(1 / 60f); return s.At.z; }).ToArray();
        Debug.Log($"WALK rowed 20 s: {far[0]:0.0} m, wound {far[1]:0.0} m, {far[1] / far[0]:0.000}");
        var at = boat.transform.position;
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16);
        drive = 1; Play(6.4f); foreach (int i in new[] { 0, 1 }) { Look(boat.wraps[i].transform.TransformPoint(0, 0, -0.5f)); Play(0.9f); Look(boat.wraps[i].transform.TransformPoint(0, 0, -0.5f)); Play(0.05f); Shot("oar-" + i); } drive = 0;
        Gear.Restore(null); Close();
    }

    /// Getting in and rowing off: ten seconds from standing still, seen from the thwart every second; then at the bare boat's cruise and at the best one's, ahead, down the side and astern. Tools/unity.sh WalkCheck.Cruise "WALKED"
    public static void Cruise()
    {
        Ready(10, 2);
        // The rings, the white water and the wake all go through Wildlife: without it none of them was in these pictures (2026-12-30).
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); hours = 34;
        Object.DestroyImmediate(life.transform.Find("Spray").gameObject); WildlifeBuilder.Spray(life.transform); life.Begin(); // as a new world has it: in an older one the lace stands upright and sinks
        rower = player.GetComponent<Rower>();
        var boat = rower.boat; var at = boat.transform.position;
        Call(boat, "Bind"); typeof(Boat).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(boat, life);
        boat.wake.material = BoatBuilder.Wake(); boat.wake.regionSize = new Vector2(10, 20); // as a new world has it
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16); Play(2);
        (W, H) = (1280, 720);
        var out_ = boat.transform.forward; float high = -9, low = 9;
        void Ahead() => Look(boat.transform.position + boat.transform.forward * 30 + Vector3.down * 5);
        void Round(string name)
        {
            Ahead(); Play(0.1f); Shot(name + "-ahead");
            Look(boat.transform.position + boat.transform.right * 5 + boat.transform.forward * 1.5f); Until(() => boat.Sim.Now == HullSim.Beat.Return, 3); Shot(name + "-side");
            Look(boat.transform.position - boat.transform.forward * 14); Play(0.1f); Shot(name + "-astern");
            var (stood, turned) = (cam.transform.position, cam.transform.rotation); int guided = Settings.Now.guide; Settings.Now.guide = 0;
            cam.transform.position = boat.transform.TransformPoint(-5, 5, -15); cam.transform.LookAt(boat.transform.TransformPoint(0, 0, -3)); Shot(name + "-behind");
            (cam.transform.position, cam.transform.rotation) = (stood, turned); Settings.Now.guide = guided;
            Debug.Log($"WALK {name}: {boat.Sim.Speed:0.00} m/s, {(boat.Sim.At - at).magnitude:0.0} m off, wake {boat.wake.amplitude:0.000} m, foam {life.transform.Find("Spray/Foam").GetComponent<ParticleSystem>().particleCount}, drops {life.transform.Find("Spray").GetComponent<ParticleSystem>().particleCount}");
        }
        Ahead();
        drive = 1;
        for (int i = 0; i <= 10; i++)
        {
            Shot($"cruise-{i:00}"); Debug.Log($"WALK {i} s: {boat.Sim.Speed:0.00} m/s, {(boat.Sim.At - at).magnitude:0.0} m, {boat.Sim.Now}");
            for (int k = 0; k < 10; k++) { Play(0.1f); float nose = Mathf.Asin(boat.transform.forward.y) * Mathf.Rad2Deg; high = Mathf.Max(high, nose); low = Mathf.Min(low, nose); }
        }
        Play(12); Round("bare");
        foreach (var t in new[] { Gear.Thing.Oar, Gear.Thing.Oar, Gear.Thing.Hull }) Gear.Made(t);
        Play(12); Round("best");
        Debug.Log($"WALK pitch {low:0.0} to {high:0.0}");
        drive = -1; Play(3); drive = 0; Debug.Log($"WALK after 3 s of S {boat.Sim.Speed:0.00} m/s");
        (W, H) = (2560, 1440); Gear.Restore(null); Close();
    }

    /// What is made for the boat (Boat.Dress): bare and with all of it from the shore, from the thwart with the rod in its cradle, rowing with it there, and by the lantern at the bow. Tools/unity.sh WalkCheck.BoatKit "WALKED"
    public static void BoatKit()
    {
        Ready(10, 2);
        rower = player.GetComponent<Rower>();
        var (boat, lamp) = (rower.boat, player.GetComponent<Lantern>()); var at = boat.transform.position; var rod = (Transform)Of(angler, "rod");
        (W, H) = (1920, 1080);
        // From where nobody's eye is; the rod in the hand stays out of it.
        void Aside(string name, Vector3 from, Vector3 to)
        {
            var (stood, turned, lies) = (cam.transform.position, cam.transform.rotation, new Pose(rod.position, rod.rotation));
            int guided = Settings.Now.guide; Settings.Now.guide = 0;
            cam.transform.position = boat.transform.TransformPoint(from); cam.transform.LookAt(boat.transform.TransformPoint(to)); rod.SetPositionAndRotation(lies.position, lies.rotation); Shot(name);
            (cam.transform.position, cam.transform.rotation) = (stood, turned); rod.SetPositionAndRotation(lies.position, lies.rotation); Settings.Now.guide = guided;
        }
        Aside("shore-bare", new(2.6f, 1.5f, -1.6f), new(0, 0.1f, 0.2f));
        foreach (var t in new[] { Gear.Thing.Oar, Gear.Thing.Oar, Gear.Thing.Hull, Gear.Thing.Cradle, Gear.Thing.Bowlamp }) Gear.Made(t);
        Call(boat, "Bind");
        Aside("shore-kit", new(2.6f, 1.5f, -1.6f), new(0, 0.1f, 0.2f));
        Debug.Log($"WALK kit: pull {Gear.Row}, drag {Gear.Drag}; " + string.Join(", ", new[] { boat.Cradle, (Transform)Of(boat, "pole") }.Select(s => $"{s.name} {s.GetComponentsInChildren<MeshFilter>().Where(f => !f.name.Contains("LOD1") && !f.name.Contains("LOD2")).Sum(f => f.sharedMesh.triangles.Length / 3)} triangles")));
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16); Play(2.5f);
        var out_ = boat.transform.forward; Look(boat.transform.position + out_ * 30 + Vector3.down * 6);
        drive = 1; Play(6); Shot("row"); Debug.Log($"WALK rowing: laid {angler.Laid}, rod {boat.transform.InverseTransformPoint(rod.position)}, {boat.Sim.Speed:0.0} m/s");
        Look(boat.oars[1].position); Play(0.5f); Shot("lock"); Look(boat.transform.TransformPoint(0.15f, 0.1f, 1.1f)); Play(0.3f); Shot("butt");
        Look(boat.transform.position + out_ * 30 + Vector3.down * 6); Play(9); drive = -1; Play(3); drive = 0; Play(3);
        rower.Use(null); Play(3); Debug.Log($"WALK oars in: laid {angler.Laid}, aboard {rower.Aboard}, idle {!rower.Busy}: {line}"); Shot("rod-up");
        Cast(); Play(3); Debug.Log($"WALK cast: thrown {angler.Thrown}, line {angler.Sim.LineLength:0.0} m: {line}"); Call(angler, "Lay"); Play(2.5f); Shot("laid"); Debug.Log($"WALK laid {angler.Laid}: {line}");
        Aside("side", new(2.3f, 1.1f, 2.6f), new(0, 0.35f, 1.1f)); Aside("high", new(0.1f, 2.6f, -0.4f), new(0, 0.1f, 1.2f));
        Object.FindAnyObjectByType<Day>().Show(22); Hint.Over();
        typeof(Lamplight).GetField("checkedAt", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -9f);
        typeof(Lantern).GetMethod("Board", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { boat }); typeof(Lantern).GetMethod("Light", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { true });
        Play(1.5f); Shot("night-laid"); Aside("night-side", new(2.3f, 1.1f, 2.6f), new(0, 0.35f, 1.1f));
        Debug.Log($"WALK lantern {boat.transform.InverseTransformPoint(lamp.lantern.position)}, {lamp.beam.intensity:0} cd, plumb to {Vector3.Angle(lamp.lantern.up, Vector3.up):0.0}");
        Look(boat.transform.TransformPoint(-0.4f, 0.9f, 1.7f)); Play(0.3f); Shot("night-lamp");
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.3f); angler.Reel = false; Play(1); drive = 1; Play(5); Look(boat.transform.position + boat.transform.forward * 30 + Vector3.down * 6); Play(0.2f); Shot("night-row"); drive = 0;
        Debug.Log($"WALK rowing by night: laid {angler.Laid}, {boat.Sim.Speed:0.0} m/s");
        boat.Crewed = false; Play(0.2f); Debug.Log($"WALK left: lantern {boat.transform.InverseTransformPoint(lamp.lantern.position)}");
        (W, H) = (2560, 1440); Gear.Restore(null); Close();
    }

    /// What is left to see of the boat's things: the tarred hull in the sun, the line while rowing hard, a bite and a strike out of the cradle, and a journey saved with all of it and read into a new world. Tools/unity.sh WalkCheck.BoatEnds "WALKED"
    public static void BoatEnds()
    {
        Gear.Restore(null); Ready(10, 2);
        rower = player.GetComponent<Rower>();
        var (boat, lamp) = (rower.boat, player.GetComponent<Lantern>()); var rod = (Transform)Of(angler, "rod");
        (W, H) = (1280, 720);
        void Aside(string name, Vector3 from, Vector3 to)
        {
            var (stood, turned, lies) = (cam.transform.position, cam.transform.rotation, new Pose(rod.position, rod.rotation));
            int guided = Settings.Now.guide; Settings.Now.guide = 0;
            cam.transform.position = boat.transform.TransformPoint(from); cam.transform.LookAt(boat.transform.TransformPoint(to)); rod.SetPositionAndRotation(lies.position, lies.rotation); Shot(name);
            (cam.transform.position, cam.transform.rotation) = (stood, turned); rod.SetPositionAndRotation(lies.position, lies.rotation); Settings.Now.guide = guided;
        }
        void With(object on, string what, object value) => on.GetType().GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, new[] { value });
        void Board()
        {
            var at = boat.transform.position;
            Walk(at, 2.4f); Look(at + Vector3.up * 0.2f); Until(() => line.Contains("타기"), 10); Play(0.1f, true); Until(() => rower.Aboard, 16);
        }
        void Ahead() => Look(boat.transform.position + boat.transform.forward * 30 + Vector3.down * 5);
        foreach (var t in new[] { Gear.Thing.Oar, Gear.Thing.Oar, Gear.Thing.Hull, Gear.Thing.Cradle, Gear.Thing.Bowlamp }) Gear.Made(t);
        Call(boat, "Bind"); Aside("shore", new(2.6f, 1.5f, -1.6f), new(0, 0.1f, 0.2f));
        Board(); Play(2); Ahead(); drive = 1;
        for (int i = 0; i < 4; i++)
        {
            Play(4); Shot($"row-{i}");
            Vector3 low = Vector3.one * 99, high = -low;
            for (int k = 0; k < 45; k++) { Play(Dt * 0.5f); var p = boat.transform.InverseTransformPoint(angler.Sim.FloatPosition); (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p)); }
            Debug.Log($"WALK rowing {boat.Sim.Speed:0.0} m/s: laid {angler.Laid}, line {angler.Sim.LineLength:0.00} m, pull {angler.Sim.Tension:0.0} N, broken {angler.Sim.LineBroken}, the float in the boat's space from {low} to {high}, tip {boat.transform.InverseTransformPoint(angler.Sim.Line[0])}");
        }
        drive = -1; Play(3); drive = 0; Play(3);
        rower.Use(null); Play(3); Aside("sun", new(2.3f, 1.1f, 2.6f), new(0, 0.35f, 1.1f));
        // Without the anchor the boat drags the float faster than a fish follows it.
        Call(player.GetComponent<Anchoring>(), "Awake"); Ahead(); bool held = Until(() => line.Contains("닻 내리기"), 15); Play(0.1f, true); Play(6);
        angler.PutOn(Food.Worm); Ahead(); Cast(); Play(3); Call(angler, "Lay"); Play(3); Ahead(); Shot("lies");
        Debug.Log($"WALK anchored {held} {boat.Sim.Anchor != null}, {boat.Sim.Velocity.magnitude:0.00} m/s, laid {angler.Laid}");
        angler.Meet(Species.Of("무지개송어"), 1, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish is FishState.Nibbling or FishState.Taking, 60))
        {
            Play(0.3f); Shot("knocks"); Debug.Log($"WALK knocks: {angler.Sim.Fish}, \"{line}\"");
            Until(() => angler.Sim.Fish == FishState.Taking, 30); Play(0.35f); Shot("takes"); Debug.Log($"WALK takes: {angler.Sim.Fish}, \"{line}\"");
            Press(); for (int i = 0; i < 5; i++) { Shot($"struck-{i}"); Play(0.2f); }
            Play(1); Shot("fight"); Debug.Log($"WALK struck: {angler.Sim.Fish}, laid {angler.Laid}, line {angler.Sim.LineLength:0.0} m, \"{line}\"");
            if (angler.Sim.Fish == FishState.Hooked) { angler.Sim.Break(); Play(4); Call(angler, "NewRig"); Play(1); }
        }
        // The journey: written with the rod in the cradle and the lantern on the pole, read in a world just opened.
        void Parts() { foreach (var part in new Component[] { boat, lamp, player.GetComponent<Pouch>() }) Call(part, "Start"); }
        string kept = Path.GetFullPath(folder) + "/save";
        Save.Folder = kept; Directory.CreateDirectory(kept); Parts();
        With(lamp, "Board", boat); With(lamp, "Light", true); Ahead(); drive = 1; Play(5); drive = 0; Play(1);
        var lay = boat.transform.position; Save.Restart(); bool wrote = Save.Write();
        Debug.Log($"WALK written {wrote}: laid {angler.Laid}, {string.Join(" ", Gear.Kept())}, lantern {boat.transform.InverseTransformPoint(lamp.lantern.position)}");
        Gear.Restore(null); Ready(10, 2); rower = player.GetComponent<Rower>(); (boat, lamp, rod) = (rower.boat, player.GetComponent<Lantern>(), (Transform)Of(angler, "rod")); (W, H) = (1280, 720);
        Call(player.GetComponent<Pouch>(), "Awake"); Save.Folder = kept; Parts(); bool read = Save.Continue(); Save.Close(); Play(3); Ahead(); Play(0.2f); Shot("read");
        Debug.Log($"WALK read {read}: {(boat.transform.position - lay).magnitude:0.00} m off, aboard {rower.Aboard}, laid {angler.Laid}, {string.Join(" ", Gear.Kept())}, cradle {(bool)boat.Cradle}, lantern {boat.transform.InverseTransformPoint(lamp.lantern.position)}, corner and line: \"{line}\"");
        drive = 1; Play(5); Shot("read-row"); drive = 0; Debug.Log($"WALK rowing again: laid {angler.Laid}, {boat.Sim.Speed:0.0} m/s");
        (W, H) = (2560, 1440); Gear.Restore(null); Close();
    }

    /// The float rod in a rest: in the stick that others left, in one's own from the eye and from the side, saved and taken up again, a take as a strip every 0.1 s, and what becomes of a bite with the angler 5, 15 and 30 m off, who runs back. Tools/unity.sh WalkCheck.Rest "WALKED"
    public static void Rest()
    {
        Ready(10, 2);
        var (pouch, rests) = (player.GetComponent<Pouch>(), player.GetComponent<Rests>());
        Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Gear.Made(Gear.Thing.Rest);
        var made = angler.GetComponentInChildren<RodModel>();
        // The rod and the hands hang on the eye: the rod is put back where it lies.
        void Aside(string name, Vector3 from, Vector3 at, int w, int h)
        {
            var (stood, turned, lies) = (cam.transform.position, cam.transform.rotation, new Pose(made.transform.position, made.transform.rotation));
            int guided = Settings.Now.guide;
            (W, H) = (w, h); Settings.Now.guide = 0;
            cam.transform.position = from; cam.transform.LookAt(at); made.transform.SetPositionAndRotation(lies.position, lies.rotation); Shot(name);
            (cam.transform.position, cam.transform.rotation) = (stood, turned); made.transform.SetPositionAndRotation(lies.position, lies.rotation);
            (W, H) = (2560, 1440); Settings.Now.guide = guided;
        }
        Shore(); var bank = player.transform.position; var ahead = player.transform.forward;
        // The stick that stands there.
        var left = GameObject.Find("Forked stick").transform;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "Forked stick" && (t.position - bank).sqrMagnitude < (left.position - bank).sqrMagnitude) left = t;
        Stand(left.position - Quaternion.Euler(0, -25, 0) * ahead * 0.95f, left.position - Quaternion.Euler(0, -25, 0) * ahead * 0.95f + ahead * 20); Play(1);
        Cast(); Play(3); Debug.Log($"WALK by the stick left there: {line}");
        Call(angler, "Lay"); Play(2.5f); Look(left.position); Play(0.4f); Shot("lent");
        Debug.Log($"WALK lent {rests.Used == left}, laid {angler.Laid}, own still carried {rests.Carried}, looked at: {line}");
        typeof(Angler).GetField("laid", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, false); Play(1.5f);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.3f); angler.Reel = false; Play(1);
        // One's own, ten steps along the shore.
        for (int k = 0; k < 24 && rests.Used == null; k++)
        {
            var p = bank + Quaternion.Euler(0, 90, 0) * ahead * (k % 2 == 0 ? 6 + k / 2 : -6 - k / 2);
            if (Physics.CheckSphere(new Vector3(p.x, ground.SampleHeight(p) + ground.transform.position.y + 1.2f, p.z), 0.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
            Stand(p, p + ahead * 20); Play(0.5f); Cast(); Play(3);
            if (line.Contains("꽂고")) { bank = p; Call(angler, "Lay"); Play(2.5f); } else { Debug.Log($"WALK not here: {line}"); angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.3f); angler.Reel = false; Play(1); }
        }
        var fork = rests.Used; var way = Vector3.ProjectOnPlane(made.transform.forward, Vector3.up).normalized; var side = Quaternion.Euler(0, 90, 0) * way;
        Look(fork.position); Play(0.4f); Shot("eye");
        Aside("side", fork.position - way * 0.3f + side * 1.9f + Vector3.up * 0.15f, fork.position - way * 0.25f + Vector3.down * 0.12f, 2560, 1440);
        // Saved, pulled out, and taken up again. In a folder of its own.
        Save.Folder = Path.GetFullPath(folder) + "/save"; Directory.CreateDirectory(Save.Folder);
        Vector3 at = fork.position; float yaw = fork.eulerAngles.y;
        Call(rests, "Start"); Save.Restart(); bool wrote = Save.Write();
        rests.Use(rests.Near(player.transform.position, way, out _).GetComponent<CampSpot>()); int pulled = rests.Carried; bool read = Save.Continue(); Save.Close();
        var again = fork = rests.Near(player.transform.position, way, out _);
        Debug.Log($"WALK saved {wrote}, pulled out {pulled}, read {read}: carried {rests.Carried}, {(again ? Vector3.Distance(again.position, at) * 1000 : -1):0.0} mm and {(again ? Mathf.DeltaAngle(again.eulerAngles.y, yaw) : 999):0.0} degrees off");
        typeof(Angler).GetField("laid", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, false); Play(1.5f); Call(angler, "Lay"); Play(2.5f);
        void Fish() => angler.Meet(Species.Of("무지개송어"), 1, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        foreach (float far in new[] { 5f, 15f, 30f })
        {
            Until(() => angler.Sim.Fish == FishState.None, 30);
            Stand(bank, bank + ahead * 20); Play(1); if (!angler.Laid) { if (angler.Sim.LineLength < 3) { Cast(); Play(3); } Call(angler, "Lay"); Play(2.5f); }
            var off = bank - ahead * far; Stand(off, off - ahead); Play(2); Fish();
            if (!Until(() => angler.Sim.Fish is FishState.Nibbling or FishState.Taking, 60)) { Debug.Log($"WALK {far} m: no bite"); continue; }
            float t0 = clock, took = -1, gone = -1; Play(0.5f); string told = line;
            for (float t = 0; t < 30 && angler.Sim.Fish is FishState.Nibbling or FishState.Taking; t += Dt * 0.5f)
            {
                var to = Vector3.ProjectOnPlane(bank - player.transform.position, Vector3.up);
                if (t > 0.5f && to.magnitude > 0.9f) Stand(player.transform.position + to.normalized * 6.2f * Dt, bank + ahead * 20);
                if (angler.Sim.Fish == FishState.Taking) { if (took < 0) { took = clock; gone = to.magnitude; } if (clock - took > 0.35f) { Press(); break; } }
                Play(Dt * 0.5f);
            }
            Play(0.6f); Debug.Log($"WALK {far} m off: \"{told}\"; {took - t0:0.0} s of knocks, then {gone:0.0} m short of the rod; struck 0.35 s later: {angler.Sim.Fish}, \"{line}\"");
            if (angler.Sim.Fish == FishState.Hooked) { angler.Sim.Break(); Play(4); Call(angler, "NewRig"); Play(1); }
        }
        Gear.Restore(null); Close();
    }

    /// The tip of the float rod in the stick left at the shore, from the angler's eye: before a bite, at the knocks and every 0.1 s of the take. Tools/unity.sh WalkCheck.RestTip "WALKED"
    public static void RestTip()
    {
        Ready(10, 0);
        Shore(); var bank = player.transform.position; var ahead = player.transform.forward;
        var left = GameObject.Find("Forked stick").transform;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "Forked stick" && (t.position - bank).sqrMagnitude < (left.position - bank).sqrMagnitude) left = t;
        var by = left.position - Quaternion.Euler(0, -25, 0) * ahead * 0.95f; Stand(by, by + ahead * 20); Play(1);
        Cast(); Play(3); Call(angler, "Lay"); Play(3);
        var tip = angler.Sim.Line[0]; Look(tip + Vector3.down * 0.25f); Play(1); tip = angler.Sim.Line[0]; (W, H) = (1280, 960); Shot("still");
        angler.Meet(Species.Of("무지개송어"), 1, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Nibbling, 60)) { float low = 0; for (int i = 0; i < 60 && angler.Sim.Fish == FishState.Nibbling; i++) { Play(Dt * 0.5f); low = Mathf.Min(low, angler.Sim.Line[0].y - tip.y); } Debug.Log($"WALK knocks draw the tip {low * 100:0.0} cm"); }
        Until(() => angler.Sim.Fish != FishState.Nibbling, 60);
        for (int i = 0; i < 9; i++) { Debug.Log($"WALK take {i / 10f:0.0} s: tip {(angler.Sim.Line[0].y - tip.y) * 100:0.0} cm, {angler.Sim.Fish}"); Shot($"take-{i}"); Play(0.1f); }
        Close();
    }

    /// Small fish tied to the pole by the fire: the hands at it as a strip, fresh and a day old from close by, seen from the seat, saved and taken up again, taken down and eaten in the boat's place by the lake. Tools/unity.sh WalkCheck.Dry "WALKED"
    public static void Dry()
    {
        Ready(10, 2);
        var (pouch, dry) = (player.GetComponent<Pouch>(), player.GetComponent<Drying>());
        Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake"); dry.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        double now = 48 + 10; Save.Clock = () => now; Flavour.Tasted.Add("무지개송어"); // the third day
        string Offers() => camper.GetType().GetMethod("Looked", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(camper, null) is CampSpot at ? $"[{at.kind}] {dry.Offer(at)}" : "looks at nothing";
        var (rack, fire) = (dry.rack, camper.fire.transform.position);
        Debug.Log($"WALK rack {rack.position - fire} from the fire; near it: {string.Join(", ", Physics.OverlapBox(rack.position + Vector3.up, new Vector3(1.1f, 0.75f, 0.6f), rack.rotation).Select(c => c.name).Distinct())}");
        var kinds = new[] { ("무지개송어", 0.35f), ("붕어", 0.5f), ("산천어", 0.2f) };
        void Before(float x) { var at = rack.TransformPoint(x, 0, 0.75f); Stand(at, rack.position); Look(rack.TransformPoint(x, 1.2f, 0)); Play(0.6f); }
        Before(0); Debug.Log($"WALK empty: {Offers()}");
        camper.GiveFish(3, "무지개송어"); Play(0.3f); Debug.Log($"WALK only a big one: {Offers()}"); camper.TakeFish();
        foreach (var (kind, kg) in kinds) camper.GiveFish(kg, kind);
        (W, H) = (1280, 960);
        for (int i = 0; i < 3; i++)
        {
            Before((i == 0 ? 0 : i == 1 ? -1 : 1) * Drying.Apart * 0.6f); Debug.Log($"WALK offers: {Offers()}; {camper.FishInBag} in the bag");
            dry.Use(rack.GetComponent<CampSpot>());
            for (float t = 0; t < 6.4f; t += 0.1f) { Play(0.1f); if (i == 0 && Mathf.RoundToInt(t * 10) is 27 or 50) Shot($"hang-{Mathf.RoundToInt(t * 10):00}"); }
            Debug.Log($"WALK hung {dry.Hanging.Count()}: {line}");
        }
        (W, H) = (2560, 1440);
        Before(0); Shot("fresh");
        var rain = Weather.Now; Weather.Now.Rain = 0.8f; Play(0.2f); Debug.Log($"WALK in rain: {Offers()}"); Weather.Now = rain;
        now += 12; Play(0.6f); Debug.Log($"WALK after 12 h: {Offers()}");
        // Saved with three on it, and taken up again half a day later.
        Save.Folder = Path.GetFullPath(folder) + "/save"; Directory.CreateDirectory(Save.Folder);
        string Told() => string.Join(", ", dry.Hanging.OrderBy(h => h.slot).Select(h => $"{h.kind} {h.kg} at {h.slot} {h.back} {h.from:0.00}"));
        Call(dry, "Start"); Save.Restart(); dry.Restore(new() { new() { kind = "무지개송어", kg = 0.35f, slot = 1, from = 58 }, new() { kind = "붕어", kg = 0.5f, slot = 0, from = 58 }, new() { kind = "산천어", kg = 0.2f, slot = 2, from = 58 } });
        string was = Told(); bool wrote = Save.Write(); dry.Restore(null); bool none = !dry.Hanging.Any(), read = Save.Continue(); Save.Close();
        Debug.Log($"WALK saved {wrote}, emptied {none}, read {read}: {(was == Told() ? "the same" : "NOT THE SAME " + was + " / " + Told())}");
        now = 48 + 10 + 40; Play(1.5f); Debug.Log($"WALK two days on: {Offers()} / {line}");
        Before(0); var stood = cam.transform.localPosition;
        var by = rack.TransformPoint(0, 0, 0.62f); cam.transform.position += (rack.TransformPoint(0, 1.15f, 0) - cam.transform.position) * 0.35f; int guided = Settings.Now.guide; Settings.Now.guide = 0; Shot("close"); cam.transform.position = rack.TransformPoint(-0.75f, 1.3f, 0.55f); cam.transform.LookAt(rack.TransformPoint(-0.05f, 1.22f, 0)); Shot("side"); Settings.Now.guide = guided;
        var seat = GameObject.Find("camp_seat").transform; Stand(seat.position + (fire - seat.position).normalized * 0.4f, rack.position); Look((rack.position + fire) / 2 + Vector3.up * 1.3f); Play(0.5f); cam.transform.position += Vector3.down * 0.75f; Shot("seat"); Look(rack.position + Vector3.up * 1.3f); Play(0.5f); Shot("turned"); var rods = GameObject.Find("Rod rest").transform; Look(rods.position + Vector3.up); Play(0.4f); Shot("rods"); cam.transform.localPosition = stood;
        Before(0); dry.Use(rack.GetComponent<CampSpot>()); Play(2.6f); Debug.Log($"WALK taken: {line}; {pouch.Count(Food.Dried)} in the pouch, {dry.Hanging.Count()} hang");
        Shore(); typeof(Pouch).GetField("open", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(pouch, false);
        pouch.Tick(0.02f, new Chore.Press { pouch = true }); Play(1.2f); Shot("pouch"); Debug.Log($"WALK in the pouch: {line}");
        pouch.Use(null); Play(2.5f); Debug.Log($"WALK eaten: {line}; {pouch.Count(Food.Dried)} left");
        Close();
    }

    /// What one can make, told at its moment: three bites missed, a fish too many, what a step takes in the pouch, mushrooms; and at the brook the slack below a big stone. Each with its mark. Tools/unity.sh WalkCheck.Crafting "WALKED"
    public static void Crafting()
    {
        Ready(10, 2);
        var (pouch, dry) = (player.GetComponent<Pouch>(), player.GetComponent<Drying>());
        Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake"); dry.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        void Put(object on, string name, object to) => on.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(on, to);
        var fire = camper.fire.transform.position;
        // Nothing else has anything to say.
        foreach (var k in new[] { "fed", "woke", "notebook", "look round", "run", "map", "morning bait", "bait out", "hook bare", "at 개울", "night", "rain", "to water", "brook rods", "way to 개울", "cast", "bed", "lamp in hand", "boat here", "cook here", "wood here", "light here", "tying stuff" }) Hint.Done(k);
        void Told(string key, string shot, Vector3? look = null)
        {
            ((System.Collections.Generic.List<string>)typeof(Hint).GetField("told", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).RemoveAll(k => k.StartsWith("new day") || k.StartsWith("ready day")); // all in one part of a day (Crafts.Marks)
            guide.Begin(); Hint.Over(); Play(7); Put(guide, "crafted", 200f);
            bool said = Until(() => Hint.Told(key) && line != "", 12); Play(0.8f);
            if (look is { } at) { Look(at); Play(1); }
            Shot(shot); Debug.Log($"WALK {key}: said {said}: {line}"); Hint.Done(key); // cut short it would come again
        }
        Angler.Catches.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12, where = "호숫가", by = "float" });
        Shore(); Put(angler, "late", 3); Put(angler, "lateOf", Angler.Catches.Count);
        Told("bell", "bell", guide.Where(Goals.Fork));
        Debug.Log($"WALK fork {(guide.Where(Goals.Fork) is { } f ? (f - player.transform.position).magnitude : -1):0.0} m off");
        {
            Put(guide.GetType().GetField("kept", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guide), "ate", true);
            Put(guide.GetType().GetField("kept", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guide), "slept", true); Hint.Done("nap"); Hint.Done("vigil"); // the first evening says nothing of it
            var by = fire + (player.transform.position - fire).normalized * 8;
            Stand(by, fire); camper.GiveFish(0.3f, "무지개송어"); camper.GiveFish(0.3f, "붕어"); Told("drying", "drying", dry.rack.position + Vector3.up);
            camper.TakeFish(); camper.TakeFish(); Told("gear", "gear", fire);
            // N now: the page it opens at, printed as NotebookCheck does.
            var book = player.GetComponent<Notebook>(); int from = book.From;
            Debug.Log($"WALK notebook opens at {from}, the page of gear is {Notebook.GearAt}, asked again {book.From}");
            NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(book, new object[] { root, from }), $"{folder}/notebook.jpg");
            pouch.Put(Food.Scrap); Told("ready Line", "ready", fire); pouch.Spend(Food.Scrap);
            Angler.Catches.Add(new Catch { kind = "쏘가리", kg = 0.7f, hours = 12.5, where = "호숫가", by = "float" }); Told("craft Grip", "grip", fire);
            pouch.Put(Food.Mushroom); Told("soup", "soup", guide.Where(Goals.Pot)); pouch.Spend(Food.Mushroom);
            Shore(); for (int i = 0; i < 3; i++) pouch.Put(Food.Worm); Told("chum how", "chum"); while (pouch.Spend(Food.Worm)) { }
        }
        // The slack below a stone, with the stones in the current as in the game (Stream.Awake) and the fall drawn (TreeCheck.Eyes).
        var stream = Object.FindAnyObjectByType<Stream>();
        Call(stream, "Awake"); Call(stream, "Start"); Shader.SetGlobalVector("_Brook", new Vector4(0.85f, 100, 85, 0)); typeof(Stream).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(stream, new object[] { 50f });
        var slacks = (System.Collections.Generic.List<Vector3>)typeof(Guide).GetMethod("Slacks", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, null);
        var posts = guide.Posts;
        Debug.Log($"WALK {slacks.Count} slacks below {stream.rocks.Count(r => r.y >= 0.45f)} big stones");
        foreach (var s in slacks)
        {
            var k = Brook.Down.OrderBy(n => (n.at - new Vector2(s.x, s.z)).sqrMagnitude).First(); var side = new Vector3(-k.along.y, 0, k.along.x);
            Debug.Log($"WALK slack at {s}: {BrookRises.Speed(s):0.00} m/s, beside it {BrookRises.Speed(s + side):0.00} and {BrookRises.Speed(s - side):0.00} at 1 m, {BrookRises.Speed(s + side * 1.5f):0.00} and {BrookRises.Speed(s - side * 1.5f):0.00} at 1.5 m");
        }
        float Off(Vector3 stand, Vector3 lands, Vector3 s) => (s - stand).magnitude is > 6 and < 16 ? Vector3.Angle(lands - stand, s - stand) : 999;
        if (slacks.Count > 0 && posts.Count > 0)
        {
            Debug.Log($"WALK {posts.Count(p => slacks.Any(s => Off(p.stand, p.lands, s) < 40))} of {posts.Count} places to stand have one before the eyes");
            var (stand, lands) = posts.OrderBy(p => slacks.Min(s => Off(p.stand, p.lands, s))).First();
            var near = slacks.OrderBy(s => Off(stand, lands, s)).First();
            if (Off(stand, lands, near) > 900) { near = slacks[0]; stand = near + (lands - stand).normalized * -8; }
            void Seen(string shot, Vector3 at) { Look(at); Put(guide, "slackAge", 0f); Play(1.5f); Shot(shot); }
            Stand(stand, lands); Play(2); Seen("slack", lands); Seen("slack-at", near);
            Debug.Log($"WALK slack {(near - stand).magnitude:0.0} m from the stand, {(near - lands).magnitude:0.0} m from the ring to throw at");
            // By night, without a lantern.
            Object.FindAnyObjectByType<Day>().Show(22); Play(3); Seen("slack-night", near);
        }
        Object.FindAnyObjectByType<Day>().Show(22); Angler.Catches.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 22, where = "호숫가", by = "float" });
        Stand(fire + (player.transform.position - fire).normalized * 6, fire); Told("craft Lantern", "lantern", fire);
        Gear.Restore(null); Close();
    }

    /// A carp hooked at the drowned wood in the evening and wound in till the line parts, the line about it, the notebook next morning, the goal at its hour, another landed there; then the fullest page. Tools/unity.sh WalkCheck.Returning "WALKED"
    public static void Returning() => Returning(false);
    /// The same till the second carp lies in the hands, small pictures of its landing: before, then strip-000 to strip-320, named by hundredths of a second, and met when the words are said. Tools/unity.sh WalkCheck.Landed "WALKED"
    public static void Landed() => Returning(true);
    static void Returning(bool strip)
    {
        Ready(18, 2);
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        int day = 2; Save.Clock = () => day * 24 + Day.Hour;
        Save.Folder = Path.GetFullPath(folder) + "/save"; var open = typeof(Save).GetProperty("Open"); open.SetValue(null, true); // only a journey under way is written down
        foreach (var k in new[] { "fed", "woke", "notebook", "look round", "run", "map", "morning bait", "bait out", "hook bare", "at 개울", "night", "rain", "to water", "brook rods", "way to 개울", "cast", "bed", "lamp in hand", "boat here", "cook here", "wood here", "light here", "tying stuff", "bell", "drying", "gear", "soup", "chum how", "hooked" }) Hint.Done(k);
        Diary.Restore(null); Keep("rod", "slept", "bait");
        Angler.Catches.Add(new Catch { kind = "잉어", kg = 1.6f, hours = 24 + 15, where = "잠긴 나무", reach = Beats.Wood, by = "bait:6" });
        // Knee-deep where one can cast into the drowned wood.
        var fishable = typeof(Guide).GetMethod("Fishable", Any);
        float Bed(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        var bay = new Vector3(Sites.Bay.x, 0, Sites.Bay.y);
        var (stand, over) = (from r in Enumerable.Range(4, 34) from a in Enumerable.Range(0, 36) let p = bay + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * (r * 2) where Bed(p) is < -0.2f and > -0.4f
            from t in Enumerable.Range(0, 16) let w = Quaternion.Euler(0, t * 22.5f, 0) * Vector3.forward where (p + w * 27 - bay).magnitude < 80 && (bool)fishable.Invoke(guide, new object[] { p, w }) select (p, w)).First();
        Debug.Log($"WALK stands at {stand}, {(stand - bay).magnitude:0} m from the middle of the bay");
        angler.only = "잉어"; // the wood has other fish too, and one of them came first
        // One target and one picture for all of them, each written at once: Unity is stopped at 12 GB, after some forty of Shot's.
        RenderTexture small = null; Texture2D page = null; bool words = false;
        void Bend(string at)
        {
            var beam = (RodBeam)typeof(Angler).GetMethod("Beam", Any).Invoke(angler, null); var rod = (Transform)Of(angler, "rod"); float l = beam.Arc[^1]; Vector3 On(float t) => beam.Local(t * l, rod.position, rod.rotation);
            Debug.Log($"WALK bend {at} at {clock:0.00}: last fifth {Vector3.Angle(On(1) - On(0.8f), On(0.2f) - On(0.02f)):0} degrees to the grip, the four below it {Vector3.Angle(On(0.8f) - On(0.6f), On(0.2f) - On(0)):0}; {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m, pull {angler.Sim.Tension:0.0} N, lifted {angler.Lifted:0.00}, says '{line}'");
        }
        void Small(string name)
        {
            if (!small) { UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(); small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); page = new Texture2D(960, 540, TextureFormat.RGB24, false); }
            (W, H) = (960, 540); guide.Settle(false); guide.Think();
            cam.targetTexture = small; guide.Aim(); MirrorBuilder.Take(cam); BodyCheck.Render(cam, 10);
            RenderTexture.active = small; Ink.Begin(W, H); guide.Draw(W, H); if (Words && Words.enabled) Words.Draw(W, H); Ink.End();
            page.ReadPixels(new Rect(0, 0, W, H), 0, 0); File.WriteAllBytes($"{folder}/{name}.jpg", page.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null; Glow.Clear(); (W, H) = (2560, 1440); Bend(name);
        }
        void Strip()
        {
            // The bend is told every 0.05 s, a picture stands for every fourth.
            for (int i = 0; i <= 64; i++)
            {
                if (i % 4 == 0) Small($"strip-{i * 5:000}"); else Bend("-");
                if (!words && line.Contains("놓친 놈")) { words = true; Shot("met"); }
                Play(0.05f);
            }
            Debug.Log($"WALK day: {Diary.Days(Angler.Catches, Save.Clock(), 1)[0]}"); open.SetValue(null, false); Close();
        }
        bool Hook(float kg)
        {
            for (int go = 0; go < 4; go++)
            {
                angler.PutOn(Food.Worm); Cast(); Play(3);
                angler.Meet(Species.Of("잉어"), kg, 8 + 5 * kg, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
                if (Until(() => angler.Sim.Fish == FishState.Taking, 60)) { Play(0.35f); Press(); Play(1); if (angler.Sim.Fish == FishState.Hooked) return true; }
                Debug.Log($"WALK not hooked: {angler.Sim.Fish}, reach {angler.Reach()}, '{line}'"); angler.Reel = true; Until(() => !angler.LineOut, 40); angler.Reel = false; Play(3);
            }
            return false;
        }
        Stand(stand, stand + over * 30); Play(3);
        Debug.Log($"WALK hooked {Hook(3)} at {angler.Reach()}, bait {angler.Bait}");
        angler.Reel = true; Until(() => angler.Sim.LineBroken || angler.Sim.Fish != FishState.Hooked, 90); angler.Reel = false; Play(0.5f);
        Debug.Log($"WALK parted {angler.Sim.LineBroken}; says '{line}'; written: {string.Join(" / ", Diary.Seen.Select(s => s.what))}");
        bool said = Until(() => Hint.Told("got away") && line.Contains("다시 노릴"), 60); Play(0.8f); if (!strip) Shot("lost"); Debug.Log($"WALK got away: said {said}: {line}"); Hint.Done("got away");
        var book = player.GetComponent<Notebook>();
        void Page(string file) => NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", Any).Invoke(book, new object[] { root, 0 }), $"{folder}/{file}.jpg");
        day = 3; Object.FindAnyObjectByType<Day>().Show(6.5f); Hint.Over(); Play(3); guide.Think(); if (!strip) Page("morning-page");
        Object.FindAnyObjectByType<Day>().Show(18); Hint.Over(); Shore(); Play(8);
        if (guide.Where(Beats.Wood) is { } wood) Look(wood + Vector3.up);
        Play(1.5f); if (!strip) { Shot("dusk"); angler.PutOn(Food.Worm); Play(1); Shot("dusk-worm"); }
        Stand(stand, stand + over * 30); Play(3);
        Debug.Log($"WALK hooked again {Hook(3.6f)}");
        // Let go when it pulls; after a minute it is tired, for the fight is not what is looked at here.
        float fought = clock; Until(() => { if (strip && !small && angler.Sim.LineLength < 2.8f) Small("before"); angler.Reel = angler.Sim.Tension < 7; if (clock - fought > 60) typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.05f); return angler.Sim.Fish != FishState.Hooked; }, 200); angler.Reel = false;
        if (strip) { Strip(); return; }
        said = Until(() => line.Contains("놓친 놈"), 15); Play(0.5f); Shot("met"); Debug.Log($"WALK met: {angler.Sim.Fish}, said {said}: {line}; still open {Returns.Open(Angler.Catches, Save.Clock()).Count}; {string.Join(" / ", Wishes.Of(day, Angler.Catches).Select(w => w.wish.Words + " " + w.done))}");
        Play(6); Debug.Log($"WALK day: {Diary.Days(Angler.Catches, Save.Clock(), 1)[0]}");
        // The fullest right page: two that got away, three wishes, the evening with the most signs, both old fish with all their clues.
        OldTrout.All.Clear(); OldTrout.All.AddRange(Object.FindObjectsByType<OldTrout>(FindObjectsInactive.Include)); OldTrout.Seen.Clear();
        foreach (var o in OldTrout.All) { OldTrout.Seen.Add(o.kind); o.GetType().GetField("clues", Any).SetValue(o, 7); }
        int most = -1, worst = 0;
        void Fill(int d)
        {
            Diary.Restore(null);
            foreach (var o in OldTrout.All) for (int k = 5; k > 1; k--) Diary.Saw("old " + o.kind, (d - k) * 24 + 18.5);
            Returns.Lost("잉어", Beats.Wood, "float", "지렁이", 5, Returns.How.Broke, Angler.Catches, (d - 1) * 24 + 18.5); Returns.Lost("쏘가리", Beats.Shore, "float", "생선 조각", 2, Returns.How.Rocks, Angler.Catches, (d - 1) * 24 + 19);
            Wishes.Choose(Angler.Catches, d * 24 + 6); foreach (var sign in new[] { "omen rain", "omen mist", "omen spawn" }) Diary.Saw(sign, d * 24 + 20);
        }
        for (int d = 10; d < 60; d++) { Fill(d); int n = Wishes.Of(d, Angler.Catches).Count * 10 + Diary.Ahead(Angler.Catches, d * 24 + 21, Hint.Told).Sum(l => l.Length); if (n > most) (most, worst) = (n, d); }
        Fill(worst); Save.Clock = () => worst * 24 + 21;
        Debug.Log($"WALK fullest day {worst}: {Wishes.Of(worst, Angler.Catches).Count} wishes, {Returns.Open(Angler.Catches, worst * 24 + 21).Count} away, {OldTrout.Trails(Angler.Catches).Count()} of old ones, signs {string.Join(" / ", Diary.Ahead(Angler.Catches, worst * 24 + 21, Hint.Told))}");
        Page("full-page");
        open.SetValue(null, false); Close();
    }

    /// Turns the bow to a place and rows there, until something is so.
    static bool Row(Vector3 to, Func<bool> so, float longest)
    {
        for (float t = 0; t < longest; t += Dt)
        {
            if (so()) break;
            var way = to - rower.boat.Sim.At;
            float off = Mathf.DeltaAngle(rower.boat.Sim.Yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            steer = Mathf.Abs(off) > 6 ? Mathf.Sign(off) : 0;
            drive = Mathf.Abs(off) > 45 ? 0 : 1;
            Play(Dt * 0.5f);
        }
        (drive, steer) = (0, 0);
        return so();
    }

    static void InBoat(float hour, int guided, string shot)
    {
        Ready(hour, guided);
        rower = player.GetComponent<Rower>();
        Call(player.GetComponent<Anchoring>(), "Awake");
        var boat = rower.boat;
        var sim = boat.Sim;
        var fire = camper.fire.transform.position;
        var at = boat.transform.position;
        float Deep() => sim.At.y - sim.Ground(sim.At);
        Stand(fire + (at - fire).normalized * 2, at); Play(1); Tell($"by the fire, {(at - fire).magnitude:0} m from the boat"); Shot(shot + "1-camp"); Play(8);
        Walk(at, 2.4f); Look(at + Vector3.up * 0.2f);
        Until(() => line.Contains("타기"), 10); Play(1); Tell("at the boat");
        Play(0.1f, true); Until(() => rower.Aboard, 16); Tell("at the oars"); Play(1.5f); Shot(shot + "2-oars"); Play(9);
        var out_ = sim.At + boat.transform.forward * 200;
        Row(out_, () => Deep() > 3, 120); Tell("3 m of water"); Play(0.5f); Row(out_, () => false, 25); Tell("oars let go"); Play(1);
        if (!Until(() => line.Contains("노 거두고"), 25)) { Tell("nobody says how to stop: backs water"); drive = -1; Play(2); drive = 0; Until(() => line.Contains("노 거두고"), 20); }
        Play(1.2f); Play(0.1f, true); Tell("oars in"); Play(9);
        walker.Pitch = 5; Play(12); Tell("sits there"); Shot(shot + "3-idle");
        if (Until(() => line.Contains("닻 내리기"), 15)) { Play(0.1f, true); Play(3); Tell("anchor down"); } Play(12);
        walker.Pitch = 0; Cast(); Tell("cast"); Play(20);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.2f); angler.Reel = false; Tell("line in, wants to go home"); Play(20);
        Look(fire); Play(0.5f); Shot(shot + "4-back");
        drive = 1; Play(0.2f); drive = 0; Play(1);
        if (line.Contains("줄이 나가")) { Tell("the line is still out: winds on"); angler.Reel = true; Until(() => angler.Sim.LineLength < 0.6f, 20); angler.Reel = false; drive = 1; Play(0.2f); drive = 0; }
        Until(() => boat.Stowed == 0, 12); Tell("at the oars again");
        Row(fire, () => line.Contains("내리기") || sim.Aground > 0.05f, 240); Tell("at the shore"); Play(1); Shot(shot + "5-shore");
        if (Until(() => line.Contains("내리기"), 15)) { Play(0.1f, true); Until(() => !Rower.Under && !rower.Busy, 12); } Tell("ashore"); Play(20);
        (rower, Settings.Now.guide) = (null, 2);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Whether one can walk from up there to the foot, half a metre at a time and never down more than a knee, and which way.
    static void WayDown(Transform cliff, string what, Vector3 from)
    {
        const float Cell = 0.5f;
        var foot = cliff.position + cliff.forward * 6;
        bool Ground(Vector2Int c, float near, out Vector3 at)
        {
            var over = from + new Vector3(c.x * Cell, 0, c.y * Cell);
            over.y = near + 1.2f;
            bool hit = Physics.Raycast(over, Vector3.down, out var h, 2.2f, ~0, QueryTriggerInteraction.Ignore) && h.normal.y > 0.66f;
            at = h.point;
            return hit && at.y - near is > -0.6f and < 0.4f;
        }
        if (Physics.Raycast(from + Vector3.up * 3, Vector3.down, out var under, 6)) from = under.point;
        if (!Ground(default, from.y, out var start)) { Debug.Log($"WALK way down from {what}: nothing to stand on at {from}"); return; }
        var seen = new System.Collections.Generic.Dictionary<Vector2Int, (Vector3 at, Vector2Int before)> { [default] = (start, default) };
        var open = new System.Collections.Generic.Queue<Vector2Int>(new[] { default(Vector2Int) });
        while (open.Count > 0)
        {
            var c = open.Dequeue();
            var at = seen[c].at;
            if (new Vector2(at.x - foot.x, at.z - foot.z).magnitude < 2 && at.y < foot.y + 1.5f)
            {
                float far = 0, side = 0;
                for (var b = c; b != default; b = seen[b].before) { far += Vector3.Distance(seen[b].at, seen[seen[b].before].at); float r = Vector3.Dot(seen[b].at - cliff.position, -cliff.right); if (Mathf.Abs(r) > Mathf.Abs(side)) side = r; }
                Debug.Log($"WALK way down from {what}: {far:0} m, round by {side:0} m to the {(side > 0 ? "right" : "left")} as the climber sees it");
                return;
            }
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if ((c + d).magnitude < 90 && !seen.ContainsKey(c + d) && Ground(c + d, at.y, out var next)) { seen[c + d] = (next, c); open.Enqueue(c + d); }
        }
        Debug.Log($"WALK way down from {what}: NONE, {seen.Count} places reached, the lowest {seen.Values.Min(v => v.at.y) - cliff.position.y:0.0} m up");
    }

    static Climber climber;
    static void Hang(float seconds, ClimbInput input = default)
    {
        for (float t = 0; t < seconds; t += Dt, clock += Dt)
        {
            climber.Tick(Dt, input);
            falls.Tick(Dt);
            hands.Draw(Dt);
            guide.Step(Dt);
            if (Words && Words.enabled) Words.Tick(Dt);
            Follow();
        }
    }
    static Falls falls;

    /// Looks at a hold, the button held, and lets go.
    static void Reach(int hand, Vector3 at, float rise = 0)
    {
        for (float t = 0; t < 0.9f && climber.Climbing; t += Dt)
        {
            var want = Quaternion.LookRotation(at - cam.transform.position).eulerAngles;
            var now = cam.transform.eulerAngles;
            climber.Turn(new Vector2(Mathf.DeltaAngle(now.y, want.y), -Mathf.DeltaAngle(now.x, want.x)) * 0.2f);
            Hang(Dt * 0.5f, new ClimbInput { Left = hand == 0, Right = hand == 1, Rise = rise });
        }
        Hang(0.7f, new ClimbInput { Rise = rise * 0.4f });
    }

    /// Onto the rock where the chalk begins, and the holds it shows from there.
    static System.Collections.Generic.List<(int hand, Hold hold)> Up(Transform cliff, bool ledge = false)
    {
        for (float right = ledge ? -1.5f : -0.6f; right < 2.2f; right += 0.15f)
        {
            if (!ClimbRoute.Start(cliff, right, ledge ? 5 : 0, out var first) || !Foot(cliff, right, ledge ? 5 : 0)) continue;
            var way = ClimbRoute.Find(cliff, first[0].Point, first[1].Point, ledge ? 6 : 1.2f, ledge ? 10.3f : 4.75f);
            if (way.Count > 0 && climber.Take()) return way;
        }
        return new();
    }

    /// The eyes on something, at once.
    static void Glance(Vector3 at)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 want = Quaternion.LookRotation(at - cam.transform.position).eulerAngles, now = cam.transform.eulerAngles;
            climber.Turn(new Vector2(Mathf.DeltaAngle(now.y, want.y), -Mathf.DeltaAngle(now.x, want.x)));
            Hang(0.2f);
        }
    }

    static void Hangs(string what)
    {
        var l = climber.Sim.Limbs;
        Debug.Log($"WALK step {clock,6:0.0} s: {what}; {climber.Sim.State}, feet {player.transform.position.y - GameObject.Find("Practice cliff").transform.position.y:0.0} m up, arms {l[0].Strength:0.00} {l[1].Strength:0.00}, strain {l[0].Strain:0.0} {l[1].Strain:0.0}");
    }

    /// Before the rock at its foot, an arm's length off; false where there is none.
    static bool Foot(Transform cliff, float right, float up = 0)
    {
        for (float near = 6; near > -6; near -= 0.05f)
        {
            var chest = cliff.TransformPoint(new Vector3(-right, up + 1.5f, near));
            if (!Physics.Raycast(chest, -cliff.forward, out var wall, 0.75f)) continue;
            if (!Physics.Raycast(chest, Vector3.down, out var floor, 3)) return false;
            player.transform.position = floor.point;
            Look(wall.point + Vector3.up * 0.15f);
            return true;
        }
        return false;
    }

    /// The climber awake at the practice cliff.
    static Transform AtCliff(float hour, int guided)
    {
        Ready(hour, guided);
        (climber, falls) = (player.GetComponent<Climber>(), player.GetComponent<Falls>());
        climber.bot = true;
        foreach (var part in new MonoBehaviour[] { falls, climber, player.GetComponent<StandInLegs>() })
            foreach (var call in new[] { "Awake", "OnEnable", "Start" }) part.GetType().GetMethod(call, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(part, null);
        climber.Sim.Happened += (e, at, s) => { if (e is ClimbEvent.Slip or ClimbEvent.Bump) Debug.Log($"WALK {clock:0.0} s {e} {s:0.0}"); };
        var cliff = GameObject.Find("Practice cliff").transform;
        if (!cliff.Find("Chalk")) ChalkBuilder.Add(cliff.gameObject);
        return cliff;
    }

    /// The chalk from 8 m and from an arm's length and a half, at noon and in the evening, laid anew on the rock. Tools/unity.sh WalkCheck.Chalk "WALKED".
    public static void Chalk()
    {
        var cliff = AtCliff(12, 0);
        ChalkBuilder.Add(cliff.gameObject);
        angler.enabled = false;
        Hold hold = default; // some way up, as ChalkBuilder finds them
        for (float right = -0.6f; right < 2.2f; right += 0.15f)
            if (ClimbRoute.Start(cliff, right, 0, out var first) && ClimbRoute.Find(cliff, first[0].Point, first[1].Point, 1.2f, 4.75f) is { Count: > 0 } way) { hold = way[Mathf.Min(2, way.Count - 1)].hold; break; }
        foreach (float hour in new[] { 12, 19.5f })
        {
            Object.FindAnyObjectByType<Day>().Show(hour);
            Stand(cliff.position + cliff.forward * 8, cliff.position + Vector3.up * 3); Play(1); Shot($"y{hour:00}-8m");
            var (at, turn) = (cam.transform.position, cam.transform.rotation);
            cam.transform.position = hold.Point + (hold.Out + Vector3.up * 0.25f).normalized * 1.1f; cam.transform.LookAt(hold.Point);
            Shot($"y{hour:00}-near"); cam.transform.SetPositionAndRotation(at, turn);
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Up over the ledge to the top as the chalk shows, then the two falls that nobody asks for: what is said. Tools/unity.sh WalkCheck.WallTop "WALKED".
    public static void WallTop()
    {
        var cliff = AtCliff(11, 2);
        var l = climber.Sim.Limbs;
        void Climb(System.Collections.Generic.List<(int hand, Hold hold)> way, int most = 99)
        {
            foreach (var (hand, hold) in way.Take(most))
                for (int i = 0; i < 3 && climber.Climbing && climber.Sim.State == ClimbState.OnWall; i++)
                {
                    Hang(0.5f, new ClimbInput { Rise = 1 });
                    Reach(hand, hold.Point, 1);
                    if (l[hand].On && (l[hand].At - hold.Point).magnitude < 0.12f) break;
                }
        }
        void Over(string what)
        {
            for (float t = 0; t < 5 && climber.Climbing; t += Dt) Hang(Dt * 0.5f, new ClimbInput { Rise = 1 });
            Hang(4); Hangs(what); Shot(what == "on the ledge" ? "t1-ledge" : "t2-top"); Hang(12);
        }
        Climb(Up(cliff)); Over("on the ledge");
        Climb(Up(cliff, true)); Over("on the top");
        // Hanging by one tired arm: does the hand open by itself, and how soon?
        foreach (bool tired in new[] { true, false })
        {
            foreach (var limb in l) limb.Strength = 1;
            Climb(Up(cliff, tired), 5); Hangs(tired ? "arms give out" : "shallow edge");
            if (tired) { l[0].Strength = l[1].Strength = 0.02f; float from = clock; for (float t = 0; t < 20 && climber.Climbing; t += Dt) Hang(Dt * 0.5f, new ClimbInput { Left = true }); Hangs($"one arm for {clock - from:0} s"); }
            // Nothing holds any more: only to see the words.
            for (float t = 0; t < 4 && climber.Climbing && climber.Sim.State == ClimbState.OnWall; t += Dt)
            {
                foreach (var limb in l) { var h = limb.Hold; h.Quality = 0; limb.Hold = h; if (limb == l[2] || limb == l[3]) limb.State = LimbState.Free; }
                l[0].Strength = l[1].Strength = tired ? 0 : 1;
                Hang(Dt * 0.5f);
            }
            Hangs("off"); Hang(3); Shot(tired ? "t3-tired" : "t4-slipped"); Hang(14); Hangs("after it");
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Calmly up to the ledge as the chalk shows; both hands resting in time; then one arm that is given no rest: when does it open? Tools/unity.sh WalkCheck.Tired "WALKED".
    public static void Tired()
    {
        float Held(float strength, float seconds, float spent = 0) { for (float t = 0; t < seconds; t += 0.01f) spent = ClimbSim.Spend(spent, strength, 0.01f); return ClimbSim.Grip(strength, spent); }
        Must(Mathf.Abs(Held(0.12f, 60) - 0.516f) < 1e-3f && Held(0, 0.5f) > 0.35f && Held(0, 3.1f) < 0.06f && Mathf.Abs(Held(0.2f, 1.1f, 1) - 0.56f) < 1e-3f, "the grip alone: weak it holds, spent it opens within three seconds, rested it closes again");
        // The scripted climber of ClimbBuilder.Check, without its pictures: to the ledge and to the top as before.
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        var check = new ClimbCheck(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        typeof(ClimbCheck).GetField("pictures", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(check, false);
        foreach (var part in new[] { new object[] { "lower", 1.2f, 4.75f, -1 }, new object[] { "upper", 6f, 10.3f, 4 } })
            Must((bool)typeof(ClimbCheck).GetMethod("Climb", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(check, part), $"the calm climber's {part[0]} way");
        var cliff = AtCliff(11, 2);
        var l = climber.Sim.Limbs;
        float weakest = 1;
        void Climb(System.Collections.Generic.List<(int hand, Hold hold)> way, int most = 99)
        {
            foreach (var limb in l) limb.Strength = 1;
            foreach (var (hand, hold) in way.Take(most))
                for (int i = 0; i < 3 && climber.Climbing && climber.Sim.State == ClimbState.OnWall; i++)
                {
                    Hang(0.5f, new ClimbInput { Rise = 1 }); Reach(hand, hold.Point, 1);
                    weakest = Mathf.Min(weakest, l[0].Strength, l[1].Strength);
                    if (l[hand].On && (l[hand].At - hold.Point).magnitude < 0.12f) break;
                }
        }
        Climb(Up(cliff));
        for (float t = 0; t < 5 && climber.Climbing; t += Dt) Hang(Dt * 0.5f, new ClimbInput { Rise = 1 });
        Hang(4); Hangs("on the ledge"); Must(!climber.Climbing && weakest > 0.1f, $"up calmly, the arms never below {weakest:0.00}"); Hang(8);

        // From every pair of holds on the way: both hands stay, nothing pressed. Weak as when the words ask for a rest, and nearly spent.
        int stood = 0, saved = 0, late = 0; // on edges deep enough to rest at
        foreach (bool ledge in new[] { false, true })
            for (int n = 1; n < 30; n += 2)
            {
                var way = Up(cliff, ledge);
                if (n > way.Count) { if (climber.Climbing) Hang(Dt * 0.5f, new ClimbInput { Let = true }); Hang(8); break; }
                Climb(way, n);
                if (!climber.Climbing || climber.Sim.State != ClimbState.OnWall) { Hang(8); continue; }
                bool rests = Mathf.Min(l[0].Hold.Quality, l[1].Hold.Quality) > 0.45f || Mathf.Max(l[0].Hold.Quality, l[1].Hold.Quality) > 0.7f;
                if (rests) stood++;
                foreach (float weak in new[] { 0.33f, 0.12f })
                {
                    l[0].Strength = l[1].Strength = weak; l[0].Spent = l[1].Spent = 0;
                    string deep = $"q {l[0].Hold.Quality:0.00} {l[1].Hold.Quality:0.00}";
                    for (float t = 0; t < 8 && climber.Climbing && climber.Sim.State == ClimbState.OnWall; t += Dt) Hang(Dt * 0.5f);
                    bool stays = climber.Climbing && climber.Sim.State == ClimbState.OnWall && l[0].On && l[1].On && Mathf.Min(l[0].Strength, l[1].Strength) > weak;
                    if (stays && rests) { if (weak > 0.3f) saved++; else late++; }
                    Hangs($"{(ledge ? "upper" : "lower")} {n}, {deep}, rests from {weak:0.00}: {(stays ? "comes back" : "GIVES OUT")}");
                    if (!climber.Climbing || climber.Sim.State != ClimbState.OnWall) break;
                }
                if (climber.Climbing) Hang(Dt * 0.5f, new ClimbInput { Let = true });
                Hang(8);
            }
        Must(saved == stood, $"of {stood} stands with both hands deep a rest at the words' asking saves {saved}, one far too late {late}");

        Climb(Up(cliff), 5);
        Glance(l[1].Hold.Point);
        l[0].Strength = l[1].Strength = 0.12f;
        float from = clock;
        var tremble = typeof(Climber).GetMethod("Tremble", BindingFlags.NonPublic | BindingFlags.Instance);
        while (clock - from < 30 && climber.Climbing && climber.Sim.State == ClimbState.OnWall) { Hang(0.5f, new ClimbInput { Left = true }); Hangs($"one arm, spent {l[1].Spent:0.00}, trembles {tremble.Invoke(climber, new object[] { 1 }):0.00}, on {l[1].On}"); if (l[1].On && (l[1].Spent < 0.1f || l[1].Spent > 0.3f)) { player.GetComponent<StandInLegs>().Draw(); Shot($"w-spent{l[1].Spent * 100:00}"); } }
        Must(climber.Sim.State != ClimbState.OnWall, $"the arm opened after {clock - from:0.0} s"); Hang(14); Hangs("after it");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    static void OnWall(float hour, int guided, string shot)
    {
        var cliff = AtCliff(hour, guided);
        foreach (var (what, up, into) in new[] { ("the top", 10.6f, 6f), ("the ledge", 4.5f, 2.6f) }) WayDown(cliff, what, cliff.position + Vector3.up * up - cliff.forward * into);
        Stand(cliff.position + cliff.forward * 8, cliff.position + Vector3.up * 3); Play(1); Shot(shot + "1-cliff");
        void Drawn(string name) { player.GetComponent<StandInLegs>().Draw(); Shot(shot + name); }
        var way = Up(cliff);
        Hangs($"on the wall, {way.Count} holds to the ledge"); Hang(1.5f); Hang(18); Hangs("hangs there, does nothing");
        Glance(way[0].hold.Point); Drawn("2-hold");
        // By the chalk and the words: a hand, then W, then the next hand.
        int n = 0;
        foreach (var (hand, hold) in way)
        {
            if (!climber.Climbing || climber.Sim.State != ClimbState.OnWall || n == 7) break;
            if (Hint.Told("climb hand")) Hang(0.5f, new ClimbInput { Rise = 1 });
            Reach(hand, hold.Point, Hint.Told("climb hand") ? 1 : 0);
            if (n++ == 3) Drawn("3-up");
            Hangs($"move {n}, {(climber.Sim.Limbs[hand].At - hold.Point).magnitude * 100:0} cm off");
        }
        Hang(24); Hangs("rests");
        // The arms give out: how long until they are fresh?
        if (climber.Climbing) { foreach (var l in climber.Sim.Limbs) l.Strength = 0.45f; Hang(3); foreach (var l in climber.Sim.Limbs) l.Strength = 0.25f; Hang(1); Drawn("4-tired"); Hang(16); Hangs("after resting"); Hang(10); }
        // Both hands at once, as one does who does not know.
        if (climber.Climbing) { Hang(1.5f, new ClimbInput { Left = true, Right = true }); Hangs("both hands off"); }
        if (climber.Climbing) { Hang(1); Hang(Dt * 0.5f, new ClimbInput { Let = true }); Hangs("let go"); }
        Hang(12); Hangs("after the fall");
        // Again, and down.
        way = Up(cliff);
        Hang(1);
        for (int i = 0; i < 4 && climber.Climbing; i++) { Hang(0.5f, new ClimbInput { Rise = 1 }); Reach(way[i].hand, way[i].hold.Point, 1); }
        Hangs("wants to come down"); Hang(24);
        for (int i = 3; i >= 0 && climber.Climbing; i--)
        {
            Hang(1, new ClimbInput { Rise = -1 });
            if (line.Contains("내려서기")) break;
            Reach(way[i].hand, climber.Sim.Shoulder(way[i].hand, climber.Sim.Hips) - climber.Sim.Out * 0.3f - Vector3.up * 0.1f, -1);
        }
        Hang(1); Hangs("low"); Drawn("5-low"); climber.Sim.StepOff(); Hang(6); Hangs("down");
        Settings.Now.guide = 2;
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Five prints on their line: at noon from the log, near, from behind and from the shore, late in the day near and from the log. Tools/unity.sh WalkCheck.FishPrints "WALKED"
    public static void FishPrints()
    {
        Ready(12.5f, 0); (W, H) = (1600, 900);
        foreach (var (kind, kg, day, away) in new[] { ("잉어", 6.2f, 5, false), ("쏘가리", 2.1f, 4, true), (Species.Taimen, 7.4f, 8, true), ("무지개송어", 2.2f, 4, false), ("붕어", 0.9f, 6, true), ("피라미", 0.05f, 1, true) })
            Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = day * 24 + 7, where = "호수", released = away });
        FishPrint.Read(null);
        var prints = player.GetComponent<PrintLine>(); Call(prints, "Start");
        int made = 0; while (prints.Make()) made++;
        var line = (Transform)Of(prints, "line"); Draw(prints);
        var (at, face, fire) = (line.position, line.forward, camper.fire.transform.position); var mid = at + Vector3.up * 1.25f;
        Debug.Log($"WALK prints: {made} made, the line at {at - fire} from the fire, facing {face}; near it " + string.Join(", ", Physics.OverlapBox(mid, new Vector3(1.6f, 0.9f, 0.5f), line.rotation).Select(c => c.name)));
        foreach (float hour in new[] { 12.5f, 18.9f })
        {
            if (hour > 13) Object.FindAnyObjectByType<Day>().Show(hour);
            string when = hour > 13 ? "late" : "noon";
            Stand(GameObject.Find("camp_seat").transform.position, mid); Play(0.5f); Shot("log-" + when);
            Stand(at + face * 1.5f + line.right * 0.35f, mid); Play(0.3f); Shot("near-" + when);
            if (hour > 13) continue;
            Stand(at - face * 1.8f - line.right * 0.8f, mid); Play(0.3f); Shot("back");
            Stand(fire + new Vector3(-9, 0, 0), fire + Vector3.up); Play(0.3f); Shot("shore");
        }
        FishPrint.Read(null); Close();
    }

    /// As PrintLine.Drawing, whose waiting nothing drives here.
    static void Draw(PrintLine prints)
    {
        void Do(string what, params object[] with) => typeof(PrintLine).GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(prints, with);
        var page = player.GetComponent<LastPage>(); var onto = new RenderTexture(512 * FishPrint.Most, LastPage.High + 3 & ~3, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        NotebookCheck.Picture(page, root => Do("Paint", page, root), $"{folder}/sheet.jpg", onto);
        RenderTexture.active = onto; var read = new Texture2D(onto.width, onto.height, TextureFormat.RGBA32, false); read.ReadPixels(new Rect(0, 0, onto.width, onto.height), 0, 0); RenderTexture.active = null;
        var drawn = read.GetPixels32(); var watch = System.Diagnostics.Stopwatch.StartNew(); double Took() { double t = watch.Elapsed.TotalMilliseconds; watch.Restart(); return t; }
        var asked = AsyncGPUReadback.Request(onto, 0, TextureFormat.RGBA32); asked.WaitForCompletion(); Took(); var texels = asked.GetData<Color32>().ToArray(); double copied = Took();
        var packed = Packed.Dxt1(texels, onto.width, onto.height); double beside = Took(); Do("Hold", packed); double held = Took(); GL.Flush();
        var made = (Texture2D)Of(prints, "picture"); int off = 0; for (int i = 0; i < drawn.Length; i += 97) if (System.Math.Abs(drawn[i].g - texels[i].g) > 2) off++;
        var again = new Texture2D(onto.width, onto.height, TextureFormat.RGB24, true); again.SetPixels32(drawn); again.Apply(true); Took(); again.Compress(true); double fine = Took(); Object.DestroyImmediate(again);
        Debug.Log($"WALK prints: copied {copied:0.0} ms in one go (the game takes eight frames for it), packed beside {beside:0} ms, held {held:0.0} ms; Texture2D.Compress would take {fine:0} ms; {made.format} {made.width} x {made.height}, {made.mipmapCount} mips, {packed.Length / 1e6f:0.00} MB; {off} texels read back otherwise than by ReadPixels");
    }

    /// The day of a water on one cloth (DayCloth): begun, half full and full beside three prints, by day, at dusk and by night, the bench's page and the notebook's first leaf with it. Tools/unity.sh WalkCheck.DayOfWater "WALKED"
    public static void DayOfWater()
    {
        Ready(12.5f, 2); (W, H) = (1600, 900);
        var (pouch, _, _) = Workbench();
        Ink.Paint = Shader.Find("Hidden/WildCamping/Ink") ?? Ink.Paint;
        FishPrint.Read(null); DayCloth.Read(null); Gear.Restore(null); Stuff.Restore(null); Angler.Catches.Clear();
        void Caught(string kind, float kg, double hours, string reach) => Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = hours, where = reach, reach = reach });
        Caught("잉어", 4.2f, 40, Beats.Wood); Caught("쏘가리", 1.1f, 42, Beats.Shore);
        var prints = player.GetComponent<PrintLine>(); if (!prints) prints = player.AddComponent<PrintLine>(); Call(prints, "Start"); while (prints.Make(Recipes.Prints)) { }
        var line = GameObject.Find("Fish prints").transform; var fire = camper.fire.transform.position;
        void See(string name, float near) { Stand(line.position + line.forward * near, line.position + Vector3.up * 1.15f); Play(0.5f); Shot(name); }
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        // Each by the hands as the bench begins it: the cloth laid before the first dab, and the fish done.
        void Print(string name, string kind, float kg, double hours, string reach, string key = "DayCloth")
        {
            Caught(kind, kg, hours, reach); camper.GiveFish(kg, kind); Stuff.Put(Food.Coal); Stuff.Put(Food.Cord);
            var row = Recipes.Of(Recipes.Group.Camp, new Recipes.Now { all = Angler.Catches, have = Stuff.Have }).Find(r => r.key == key);
            Stand(fire + new Vector3(2.4f, 0, 0.6f), fire); Play(0.5f); pouch.Craft(row);
            float T() => (float)Of(making, "t");
            for (int i = 0; i < 200 && T() < 0.75f; i++) Play(0.05f);
            Shot(name + "-laid");
            for (int i = 0; i < 200 && T() >= 0 && T() < 4.2f && making.Busy; i++) Play(0.05f);
            Shot(name + "-done"); Play(5);
            Debug.Log($"WALK {name}: row {row.can}, cloths {DayCloth.All.Count}, prints {FishPrint.Hung.Count}, said {Of(Object.FindAnyObjectByType<Hint>(), "note")}");
            Draw(prints);
        }
        Print("0-own", "산천어", 1.2f, 45, Beats.Bend, "Print");
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.35f, hours = 66, where = Beats.Bend, reach = Beats.Bend }); DayCloth.Print(Angler.Catches[^1]); Draw(prints);
        Print("3-night", Species.Catfish, 1.2f, 72 + 22, Beats.Bend);
        Angler.Catches.Add(new Catch { kind = "곤들매기", kg = 0.5f, hours = 101, where = Beats.Bend, reach = Beats.Bend }); DayCloth.Print(Angler.Catches[^1]);
        Print("4-dawn", "잉어", 4.2f, 96 + 6, Beats.Wood);
        Print("5-night", "잉어", 1.5f, 96 + 22, Beats.Wood);
        DayCloth.Read(new() { new() { reach = Beats.Shore, fish = { new Catch { kind = "산천어", kg = 0.35f, hours = 118, reach = Beats.Shore } } } }); Draw(prints);
        Print("6-dawn", "산천어", 0.6f, 120 + 5, Beats.Shore);
        DayCloth.Read(null); FishPrint.Read(null); Close();
    }

    /// What the camp gains by the traveller's own work: the box by the bench, the wall behind the fire, the shelf, the prints; by day, at dusk and by the fire at night. Tools/unity.sh WalkCheck.OwnCamp "WALKED"
    public static void OwnCamp()
    {
        Ready(12.5f, 0); (W, H) = (1600, 900);
        foreach (var (kind, kg) in new[] { ("잉어", 6.2f), ("쏘가리", 2.1f), (Species.Taimen, 7.4f) }) Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = 103, where = "호수" });
        FishPrint.Read(null); Gear.Restore(null); Stuff.Restore(null);
        var prints = player.GetComponent<PrintLine>(); Call(prints, "Start"); while (prints.Make()) { }
        Draw(prints);
        foreach (var f in new[] { Food.Cord, Food.Resin, Food.Coal, Food.Oil, Food.Leather }) Stuff.Put(f, 2);
        foreach (var t in new[] { Gear.Thing.Rest, Gear.Thing.Rest, Gear.Thing.Seat, Gear.Thing.Crook, Gear.Thing.Wall }) Gear.Made(t);
        var stand = player.GetComponent<Shelf>(); Call(stand, "Update"); Physics.SyncTransforms();
        var fire = camper.fire.transform.position; Transform Thing(string n) => GameObject.Find(n).transform;
        Transform box = Thing("Box of stuffs"), bench = Thing("Bench"), wall = Thing("Wall behind the fire"), shelf = Thing("Shelf"), line = Thing("Fish prints"); var seat = Thing("camp_seat").position;
        foreach (var t in new[] { box, bench, wall, shelf, line })
            Debug.Log($"WALK {t.name} at {t.position - fire} from the fire, facing {t.forward}; by it " + string.Join(", ", Physics.OverlapSphere(t.position + Vector3.up * 0.4f, 0.8f).Select(c => c.name)));
        void Close_(Vector3 from, Vector3 at, string name) { cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Shot(name); cam.transform.localPosition = Vector3.up * Camper.Standing; }
        void Box(string when)
        {
            Stand(box.position + box.forward * 1.1f, box.position); Play(0.3f); Shot("box-" + when);
            Close_(box.position + box.forward * 0.38f + Vector3.up * 0.42f, box.position + Vector3.up * 0.06f, "box-near-" + when);
        }
        void Sat(string when) { Stand(seat - Vector3.forward * 0.3f, wall.position + Vector3.up * 0.3f); Play(0.3f); Shot("seat-" + when); }
        Box("noon"); Sat("noon");
        Stand(shelf.position + shelf.forward * 1.3f + shelf.right * 0.3f, shelf.position + Vector3.up * 0.3f); Play(0.3f); Shot("shelf-noon");
        Stand(fire + new Vector3(2.6f, 0, -2.6f), fire + new Vector3(0, 0.4f, 1)); Play(0.3f); Shot("camp-noon");
        Stand(fire + new Vector3(-2.2f, 0, -0.5f), wall.position + Vector3.up * 0.35f); Play(0.3f); Shot("wall-noon");
        // From behind with the sun behind the cloth: the hour when it shines most through it towards the back.
        var day = Object.FindAnyObjectByType<Day>(); float best = 12.5f, through = 9; for (float h = 6; h < 19; h += 0.5f) { day.Show(h); var f = day.sun.transform.forward; if (f.y < -0.2f && Vector3.Dot(f, line.forward) < through) (best, through) = (h, Vector3.Dot(f, line.forward)); }
        day.Show(best); Debug.Log($"WALK the back at {best:0.0} h, the sun {through:0.00} through the cloth");
        Stand(line.position - line.forward * 1.8f - line.right * 0.8f, line.position + Vector3.up * 1.25f); Play(0.3f); Shot("prints-back");
        Object.FindAnyObjectByType<Day>().Show(18.9f); Kindle();
        Stand(line.position + line.forward * 1.5f + line.right * 0.35f, line.position + Vector3.up * 1.25f); Play(0.3f); Shot("prints-late");
        Object.FindAnyObjectByType<Day>().Show(21.7f); foreach (var f in new[] { Food.Resin, Food.Leather }) while (Stuff.Spend(f)) { }
        Box("night"); Sat("night");
        Stand(fire + new Vector3(-9, 0, 0), fire + Vector3.up * 0.5f); Play(0.3f); Shot("shore-night");
        FishPrint.Read(null); Gear.Restore(null); Stuff.Restore(null); Close();
    }
}
