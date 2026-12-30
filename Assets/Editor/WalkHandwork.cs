using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static partial class WalkCheck
{
    /// Resin seen from the path and picked off a spruce, by day and by the lantern, and a fish cut into the rod's cork, by the second. The cord and the letting go: up to 884fb38cd. Tools/unity.sh WalkCheck.Handworks "WALKED"
    public static void Handworks()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        (W, H) = (1200, 675);
        Begin(17.5f); Known(); Keep("rod", "slept", "bait", "ate");
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        Gear.Restore(null); Stuff.Restore(null);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.5f, 1);
        camper.fire.Sim.Light();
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
        var forage = player.GetComponent<Forage>(); Forage.Find[] all = null;
        // As one who comes along the path sees it, a little beside where he looks.
        void Seen(Forage.Find f, string name)
        {
            Settings.Now.guide = 2; var aside = Vector3.Cross(Vector3.up, f.bark.outward);
            Stand(f.at + f.bark.outward * 7, f.at); Look(f.at + aside * 1.6f - Vector3.up * 0.3f); Play(1); Shot(name); Settings.Now.guide = 0;
        }
        void Picked(Forage.Find find, string name, float[] when)
        {
            Stand(find.at + find.bark.outward * 1.5f, find.at); Look(find.at); Play(1); if (name == "resin-day") Shot(name + "-before");
            Debug.Log($"WALK {name} offered: {line}; box {Stuff.Have(Food.Resin)}");
            Play(Dt * 0.5f, true);
            int n = 0; float t = 0, worst = 0; string where = ""; var wanted = new HandPose();
            while ((bool)forage.Busy && t < 12)
            {
                Play(Dt * 0.5f); t += Dt;
                if (!(bool)forage.Busy) break; // its things are gone
                float into = (float)Of(forage, "t");
                for (int h = 0; h < 2; h++) if (into > 0.7f && camper.Held[h] is { Closed: >= 1 } hold && ((float[])Of(hands, "passing"))[h] <= Dt)
                {
                    hold.Place(h * 2 - 1, wanted);
                    float gap = Vector3.Distance(wanted.Wrist, ((Transform)Of(arms[h], "hand")).position);
                    if (gap > worst) (worst, where) = (gap, $"{(h == 0 ? "left" : "right")} at {into:0.00}");
                }
                if (n < when.Length && into >= when[n]) Shot($"{name}-{++n:00}-{into:0.00}s");
            }
            Debug.Log($"WALK {name} took {t:0.0} s, a hand at most {worst * 100:0.0} cm off its hold, {where}; words: {line}; box {Stuff.Have(Food.Resin)}; {(player.transform.position - find.at).magnitude:0.00} m from it, body {player.GetComponent<CharacterController>().enabled}, seated {walker.Seated}");
        }
        Part("resin", () =>
        {
            forage.Begin(camper);
            Stand(at.position + (at.position - fire).normalized * 1.1f, fire); Play(0.1f);
            var took = System.Diagnostics.Stopwatch.StartNew(); typeof(Forage).GetField("trees", any).SetValue(forage, new Thicket(ground)); took.Restart(); var trunks = typeof(Forage).GetMethod("Weeping", any).Invoke(forage, new object[] { angler }); Debug.Log($"WALK the trunks with resin found in {took.Elapsed.TotalMilliseconds:0.0} ms"); typeof(Forage).GetField("weeping", any).SetValue(forage, trunks);
            forage.Follow(int.MaxValue);
            all = forage.Around.Where(f => f.food == Food.Resin).OrderBy(f => (f.at - fire).sqrMagnitude).ToArray();
            Debug.Log($"WALK resin on {((System.Collections.ICollection)Of(forage, "weeping"))?.Count} trunks in all, {all.Length} within reach, from the fire: {string.Join(", ", all.Select(f => $"{(f.at - fire).magnitude:0} m"))}");
            for (int i = 0; i < 1; i++) Seen(all[i], $"resin-seen-{i}");
            Stand(fire + (all[0].at - fire).normalized * 3, all[0].at); Look(all[0].at + Vector3.right * 2); Play(1); Shot("resin-from-the-fire");
            Picked(all[0], "resin-day", new[] { 0.9f, 1.4f });
            
        });
        Part("resin by night", () =>
        {
            Object.FindAnyObjectByType<Day>().Show(22.5f); typeof(Lamplight).GetField("checkedAt", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -9f);
            var find = all[1]; typeof(Forage).GetField("here", any).SetValue(forage, new Vector2Int(int.MinValue, 0));
            Stand(find.at + find.bark.outward * 2.2f, find.at); Lamp();
            Picked(find, "resin-night", new[] { 1.08f });
        });
        Gear.Restore(null); Stuff.Restore(null); Close();
    }
}
