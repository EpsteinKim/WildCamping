using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static partial class WalkCheck
{
    /// Cord twisted, resin picked off a spruce, a fish cut into the rod's cork, and hands letting go, begun as the bench begins them, by the second. Tools/unity.sh WalkCheck.Handworks "WALKED"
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
        // A hand that has let go, 0.2 and 0.35 s after (0.03, 0.1 and 0.25 s: run 11).
        void LetGo(string name)
        {
            float t = 0;
            while ((camper.Held[0] != null || camper.Held[1] != null) && t < 4) { Play(Dt * 0.5f); t += Dt; }
            Debug.Log($"WALK {name} let go after {t:0.00} s");
            Play(0.2f - Dt * 0.5f); Shot($"{name}-let-go-0.20s"); Play(0.15f - Dt * 0.5f); Shot($"{name}-let-go-0.35s");
        }
        Part("resin", () =>
        {
            var forage = player.GetComponent<Forage>(); forage.Begin(camper);
            Stand(at.position + (at.position - fire).normalized * 1.1f, fire); Play(0.1f);
            forage.Follow(int.MaxValue);
            var all = forage.Around.Where(f => f.food == Food.Resin).OrderBy(f => (f.at - fire).sqrMagnitude).ToArray();
            Debug.Log($"WALK resin on {all.Length} trunks, from the fire: {string.Join(", ", all.Select(f => $"{(f.at - fire).magnitude:0} m"))}");
            var find = all[0]; var before = find.at + find.bark.outward * 1.5f;
            Stand(before, find.at); Look(find.at); Play(1); Shot("resin-00-seen");
            Debug.Log($"WALK resin offered: {line}; box {Stuff.Have(Food.Resin)}");
            Play(Dt * 0.5f, true);
            var when = new[] { 0.4f, 0.6f, 0.7f, 0.8f, 0.9f, 1, 1.08f, 1.15f, 1.25f, 1.4f, 1.6f, 5.3f }; int n = 0; float t = 0, worst = 0; string where = ""; var wanted = new HandPose();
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
                if (n < when.Length && into >= when[n]) Shot($"resin-{++n:00}-{into:0.00}s");
            }
            Debug.Log($"WALK resin took {t:0.0} s, a hand at most {worst * 100:0.0} cm off its hold, {where}; words: {line}; box {Stuff.Have(Food.Resin)}; {(player.transform.position - find.at).magnitude:0.00} m from it, body {player.GetComponent<CharacterController>().enabled}, seated {walker.Seated}");
        });
        Part("fish", () => Run("fish", Gear.Steps.First(s => s.thing == Gear.Thing.Sign), new[] { 0.5f, 0.9f, 2.6f, 2.7f, 2.8f, 2.9f, 3, 3.1f, 6.5f, 7.15f, 7.9f, 8.05f, 8.2f, 8.35f, 11 }));
        Part("cord", () => Run("cord", Gear.Stuffs.First(s => s.gives == Food.Cord), new float[0], () => LetGo("hank")));
        Part("wood", () =>
        {
            typeof(Camper).GetMethod("TakeLog", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(camper, new[] { typeof(Camper).GetMethod("Pile", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(camper, null) });
            Play(3);
            Stand(fire + (at.position - fire).normalized * 1.5f, fire); Look(fire + Vector3.up * 0.2f); Play(1);
            Debug.Log($"WALK wood in hand {camper.HasLog}, offered: {line}");
            Play(Dt * 0.5f, true); LetGo("wood");
        });
        Part("kettle", () =>
        {
            var pot = camper.kettle.pot.transform.position;
            Stand(pot + Vector3.ProjectOnPlane(pot - fire, Vector3.up).normalized * 1.1f, pot); Look(pot + Vector3.up * 0.08f); Play(1);
            Debug.Log($"WALK pot offered: {line}"); Play(Dt * 0.5f, true); Play(1.5f);
            Debug.Log($"WALK pot carried: {camper.Held[1] != null}, offered: {line}"); Play(Dt * 0.5f, true); LetGo("kettle");
        });
        Gear.Restore(null); Stuff.Restore(null); Close();
        Part("trap", TrapCheck.Short); // last: before it the other scene hung at its first picture
    }
}
