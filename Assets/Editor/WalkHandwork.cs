using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static partial class WalkCheck
{
    /// Every 0.1 s: a round taken up from the pile, and the first lump of resin off the trunk by the path. Tools/unity.sh WalkCheck.LogLift "WALKED", and WalkCheck.FirstLump
    public static void LogLift()
    {
        Ready(12, 0); (W, H) = (960, 540);
        Call(player.GetComponent<Pouch>(), "Awake");
        var stool = player.GetComponent<Stool>();
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Vector3 fire = camper.fire.transform.position, heap = player.GetComponent<Chopper>().rounds.position;
        Stand(heap + (fire - heap).normalized * 1.3f, heap); Look(heap + Vector3.up * 0.1f); Play(1);
        Call(stool, "Take");
        for (int i = 0; i < 30; i++)
        {
            Play(0.1f); Shot($"log-{i:00}");
            Debug.Log($"LIFT log {i}: {Of(stool, "act")} {(float)Of(stool, "t"):0.00}, eye {cam.transform.localPosition:F2} pitch {walker.Pitch:0}, foot {((Transform)Of(stool, "seat")).position.y - player.transform.position.y:0.00}");
        }
        Close();
    }
    public static void FirstLump()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic;
        Ready(12, 0); (W, H) = (960, 540);
        Call(player.GetComponent<Pouch>(), "Awake");
        typeof(Camper).GetField("chores", any).SetValue(camper, player.GetComponents<Chore>());
        var forage = player.GetComponent<Forage>(); var fire = camper.fire.transform.position;
        forage.Begin(camper); Stand(fire + Vector3.forward * 2, fire); Play(0.1f);
        typeof(Forage).GetField("trees", any).SetValue(forage, new Thicket(ground));
        typeof(Forage).GetField("weeping", any).SetValue(forage, typeof(Forage).GetMethod("Weeping", any).Invoke(forage, new object[] { angler }));
        forage.Follow(int.MaxValue);
        var find = forage.Around.Where(f => f.food == Food.Resin).OrderBy(f => (f.at - fire).sqrMagnitude).First();
        Stand(find.at + find.bark.outward * 1.5f, find.at); Look(find.at); Play(1); Hint.Over();
        forage.Use(null);
        for (int i = 0; i < 28 && forage.Busy; i++)
        {
            Play(0.1f); Shot($"lump-{i:00}");
            Debug.Log($"LIFT lump {i}: {(float)Of(forage, "t"):0.00}, eye to the lump {(find.at - cam.transform.position).magnitude:0.00} m");
        }
        Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// A ring of thread wound on the blank by day, and the first one by the fire at night. The resin off a spruce and the fish in the cork: up to 6424f4af1. The cord and the letting go: up to 884fb38cd. Tools/unity.sh WalkCheck.Handworks "WALKED"
    public static void Handworks()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        (W, H) = (1120, 630);
        Begin(17.5f); Known(); Keep("rod", "slept", "bait", "ate");
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        Gear.Restore(null); Stuff.Restore(null);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Settings.Now.guide = 0;
        Transform at = GameObject.Find("Bench").transform; var fire = camper.fire.transform.position;
        Play(4);
        var arms = (Arm[])Of(hands, "arms");
        // How far a hand is from the hold it should have, every frame.
        void Run(string name, Gear.Step what, float[] when, System.Action after = null)
        {
            Stand(at.position + (at.position - fire).normalized * 1.1f, fire); Look(at.position + Vector3.up * 0.33f); Play(0.6f);
            making.Begin(what);
            var stood = player.transform.position; float t = 0, worst = 0, last = -1; string where = ""; int n = 0; var wanted = new HandPose();
            while ((bool)making.Busy && t < 30)
            {
                Play(Dt * 0.5f); t += Dt;
                float into = (float)Of(making, "t");
                if (last <= 0 && into > 0) { Debug.Log($"WALK {name} begins after {t:0.00} s, {Vector3.Distance(stood, player.transform.position):0.00} m on, {(player.transform.position - fire).magnitude:0.00} m from the fire, eye {cam.transform.position.y - fire.y:0.00} over it"); }
                last = into; if ((int)(t * 60) % 60 == 0) Debug.Log($"WALK {name} {t:0.0} s, work {into:0.0}");
                for (int h = 0; h < 2; h++) if (into > 1 && camper.Held[h] is { Closed: >= 1 } hold && ((float[])Of(hands, "passing"))[h] <= Dt)
                {
                    hold.Place(h * 2 - 1, wanted);
                    float gap = Vector3.Distance(wanted.Wrist, ((Transform)Of(arms[h], "hand")).position);
                    if (gap > worst) (worst, where) = (gap, $"{(h == 0 ? "left" : "right")} at {into:0.00}");
                }
                if (n < when.Length && into >= when[n]) Shot($"{name}-{n++:00}-{into:0.00}s");
            }
            Debug.Log($"WALK {name} took {t:0.0} s; a hand at most {worst * 100:0.0} cm off its hold, {where}; words: {line}");
            after?.Invoke();
            Play(1.2f);
            Debug.Log($"WALK {name} after: seated {walker.Seated}, eye {cam.transform.localPosition}, body {player.GetComponent<CharacterController>().enabled}");
        }
        Part("ring", () =>
        {
            Angler.Catches.Clear();
            foreach (int hour in new[] { 5, 18, 22 }) { Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = 5 * 24 + hour, reach = Beats.Bend }); DayCloth.Print(DayCloth.Next(Angler.Catches).Value); }
            Deeds.Restore(new() { "water 폭포 밑", "old 무지개송어" }); Gear.Made(Gear.Thing.Rings); Gear.Made(Gear.Thing.Rings);
            Run("ring-day", Gear.Next(Gear.Thing.Rings).Value, new[] { 9.2f, 10.3f, 11.5f, 12.5f, 13.6f, 13.9f, 14.2f, 14.5f, 14.8f });
            Kindle(); Object.FindAnyObjectByType<Day>().Show(22.5f); HDCamera.GetOrCreate(cam).Reset(); Deeds.Restore(new());
            Gear.Restore(null); Run("ring-fire", Gear.Next(Gear.Thing.Rings).Value, new[] { 9.2f, 10.3f, 11.5f, 12.5f, 13.6f, 13.9f, 14.2f, 14.5f, 14.8f });
            Deeds.Restore(null); DayCloth.Read(null);
        });
        Gear.Restore(null); Stuff.Restore(null); Close();
    }
}
