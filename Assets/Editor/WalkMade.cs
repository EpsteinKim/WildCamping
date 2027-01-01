using UnityEngine;

public static partial class WalkCheck
{
    /// Things made at the bench: the work half done, the thing held up, and where one looks right after. Tools/unity.sh WalkCheck.Results "WALKED"
    public static void Results() => Results(false);
    public static void ResultTrap() => Results(true);
    static void Results(bool only)
    {
        Ready(12, 2); (W, H) = (1280, 720);
        var making = Handy();
        foreach (var thing in only ? new[] { Gear.Thing.Trap } : new[] { Gear.Thing.Trap, Gear.Thing.Window, Gear.Thing.Plumb, Gear.Thing.Lantern, Gear.Thing.Reel, Gear.Thing.Bowlamp, Gear.Thing.Cradle, Gear.Thing.Smoker })
        {
            Hint.Over(); Play(1);
            making.Begin(Gear.Next(thing).Value);
            float length = (float)typeof(Making).GetProperty("Long", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(making);
            Play(length / 2); Shot($"{thing}-0");
            for (int i = 0; i < 400 && making.Busy && !(bool)Of(making, "done"); i++) Play(0.1f);
            Play(1.2f); Shot($"{thing}-1");
            if (only) { Play(0.8f); Shot($"{thing}-1b"); }
            for (int i = 0; i < 100 && making.Busy; i++) Play(0.1f);
            Play(1); Shot($"{thing}-2");
            Debug.Log($"WALK made {thing}: {line}");
            Play(6);
        }
        Gear.Restore(null); Close();
    }
}
