using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static partial class WalkCheck
{
    /// Cord twisted, fat and resin melted at the fire, begun as the bench begins them, by the second. Tools/unity.sh WalkCheck.Handworks "WALKED"
    public static void Handworks()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        (W, H) = (1600, 900);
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
        void Run(string name, Food gives, float[] when)
        {
            Stand(at.position + (at.position - fire).normalized * 1.1f, fire); Look(at.position + Vector3.up * 0.33f); Play(0.6f);
            making.Begin(Gear.Stuffs.First(s => s.gives == gives));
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
            Play(1.2f);
            Debug.Log($"WALK {name} after: seated {walker.Seated}, eye {cam.transform.localPosition}, body {player.GetComponent<CharacterController>().enabled}");
        }
        Part("cord", () => Run("cord", Food.Cord, new[] { 1.7f, 2.1f, 2.4f, 2.75f, 3.05f, 7.2f, 9.8f }));
        Part("oil", () => Run("oil", Food.Oil, new[] { 0.45f, 3.2f, 3.8f, 7.4f, 8.5f, 9.3f, 10.6f }));
        Part("resin", () => Run("resin", Food.Resin, new[] { 5.2f, 7.6f }));
        Gear.Restore(null); Stuff.Restore(null); Close();
        // Last: with the trap first the next scene's first picture never came (2026-12-30).
        TrapCheck.Brief = true;
        Part("trap", TrapCheck.Look);
    }
}
