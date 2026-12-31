using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static partial class WalkCheck
{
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
