using UnityEngine;

public static partial class WalkCheck
{
    /// Things made at the bench: the work at three moments, the thing held up, and where one looks right after. Tools/unity.sh WalkCheck.Results "WALKED"
    public static void Results() => Results(12, Gear.Thing.Trap, Gear.Thing.Window, Gear.Thing.Plumb, Gear.Thing.Lantern, Gear.Thing.Reel, Gear.Thing.Bowlamp, Gear.Thing.Bowlamp, Gear.Thing.Cradle, Gear.Thing.Smoker);
    public static void ResultsOfWood() => Results(12, Gear.Thing.Bowlamp, Gear.Thing.Bowlamp, Gear.Thing.Cradle, Gear.Thing.Smoker);
    /// The smoker lashed turn by turn, then the rest, the crook, the bell and the wall. Tools/unity.sh WalkCheck.Sticks "WALKED"
    public static void Sticks()
    {
        Ready(12, 2); (W, H) = (960, 540);
        var making = Handy();
        foreach (var thing in new[] { Gear.Thing.Smoker, Gear.Thing.Wall, Gear.Thing.Rest, Gear.Thing.Crook, Gear.Thing.Bell })
        {
            Begun(making, thing, out _);
            Play(1.5f);
            for (int i = 0; i < (thing == Gear.Thing.Smoker ? 10 : 3); i++) { Play(thing == Gear.Thing.Smoker ? 0.15f : 2.1f); Shot($"{thing}-work-{i:00}"); }
            Ended(making, $"{thing}");
        }
        Gear.Restore(null); Close();
    }
    /// The wall of logs, a picture every half second. Tools/unity.sh WalkCheck.Stacked "WALKED"
    public static void Stacked()
    {
        Ready(12, 2); (W, H) = (960, 540);
        var making = Handy();
        Begun(making, Gear.Thing.Wall, out _);
        for (int i = 0; i < 40 && making.Busy; i++) { Play(0.5f); Shot($"stacked-{i:00}"); }
        Play(1); Shot("stacked-after");
        Gear.Restore(null); Close();
    }

    /// What one frame has to do when a thing is begun and when it is made, ms. Tools/unity.sh WalkCheck.Costs "WALKED"
    public static void Costs()
    {
        Ready(12, 2);
        var making = Handy();
        foreach (var thing in new[] { Gear.Thing.Trap, Gear.Thing.Smoker, Gear.Thing.Wall, Gear.Thing.Rest, Gear.Thing.Crook, Gear.Thing.Bell, Gear.Thing.Cradle, Gear.Thing.Bowlamp, Gear.Thing.Bowlamp })
        {
            Hint.Over(); Play(1);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            making.Begin(Gear.Next(thing).Value);
            double begun = clock.Elapsed.TotalMilliseconds, work = 0, last = 0;
            for (int i = 0; i < 2000 && making.Busy; i++)
            {
                bool was = (bool)Of(making, "done");
                clock.Restart(); making.Tick(0.03f, default); double ms = clock.Elapsed.TotalMilliseconds;
                if (!was && (bool)Of(making, "done")) last = ms; else work = System.Math.Max(work, ms);
            }
            Debug.Log($"WALK ok cost {thing}: begun {begun:0.0}, at work {work:0.0}, made {last:0.0} ms");
        }
        Gear.Restore(null); Close();
    }
    static void Results(float hour, params Gear.Thing[] things)
    {
        Ready(hour, 2); (W, H) = (1280, 720);
        var making = Handy();
        foreach (var thing in things)
        {
            string name = $"{thing}{Gear.Level(thing)}";
            Begun(making, thing, out float length);
            for (int i = 0; i < 3; i++) { Play(length * 0.3f); Shot($"{name}-{i}"); }
            Ended(making, name);
        }
        Gear.Restore(null); Close();
    }
    static void Begun(Making making, Gear.Thing thing, out float length)
    {
        Hint.Over(); Play(1);
        making.Begin(Gear.Next(thing).Value);
        length = (float)typeof(Making).GetProperty("Long", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(making);
    }
    static void Ended(Making making, string name)
    {
        for (int i = 0; i < 400 && making.Busy && !(bool)Of(making, "done"); i++) Play(0.1f);
        Play(1.2f); Shot($"{name}-3");
        for (int i = 0; i < 100 && making.Busy; i++) Play(0.1f);
        Play(1); Shot($"{name}-4");
        Debug.Log($"WALK made {name}: {line}");
        foreach (var place in new[] { Goals.Smoker, Goals.Cradle, Goals.Pole, Goals.Crook, Goals.LogWall, Goals.Bell })
            if (Of(guide, "called") as string == place && guide.Where(place) is { } at) { Look(at); Play(1); Shot($"{name}-5"); Debug.Log($"WALK {place} {(at - player.transform.position).magnitude:0.0} m off"); }
        Play(6);
    }

    /// The trap woven, a picture every 0.45 s. Tools/unity.sh WalkCheck.Woven "WALKED"
    public static void Woven() => Woven(12);
    public static void WovenAtNight() => Woven(22);
    /// Only how the lantern hangs from its stick, and the bell.
    public static void CrookAndBell() => Results(12, Gear.Thing.Crook, Gear.Thing.Bell);
    static void Woven(float hour)
    {
        Ready(hour, 2); (W, H) = (960, 540);
        var making = Handy();
        Begun(making, Gear.Thing.Trap, out _);
        for (int i = 0; i < 40 && making.Busy && !(bool)Of(making, "done"); i++) { Play(0.45f); Shot($"woven-{i:00}"); }
        Ended(making, "woven");
        Gear.Restore(null); Close();
    }
}
