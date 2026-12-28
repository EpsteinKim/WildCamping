using System;

/// What the hand on the reel should do about the fish on the line right now: it takes line, let go; it has stopped, wind. Said in the first fights only: what has been done right three times is not said any more. What is about to lose the fish is said always.
[Serializable]
public class Bout
{
    /// What the words tell to wait for is there to be seen: the float drawn under, or lifted and lying down; on the lead the bell. "Now!" came a third of a second before it (2026-12-28) and taught to strike at a float that stood.
    /// One that only slides off counts after a second: the fish that do so hold the bait for two or more.
    public static bool Gone(bool ledger, float raised, float sunk, float since) => ledger || raised > 0.4f || sunk > 0.05f || since > 1;

    public enum Act { None, Let, Stay, Wind, Again, Slack, Lift, Break } // Stay: the hand is off already; Again: it has stopped after a run; Break: wound on against a run until the line is near to parting

    /// Runs and rests met rightly after which each is left to the player.
    public const int Learnt = 3;
    /// Seconds: of line running out until it counts as a run, of none until it has stopped, of slack until it is spoken of, of the right thing until it counts, and after the strike, which has words of its own.
    const float Runs = 0.35f, Rests = 0.5f, Late = 0.8f, Right = 0.8f, First = 4;
    /// Seconds a word stands at least: a short run was over in 0.5 s, and nobody had read it. Only another run, slack or a line near to breaking cuts in.
    const float Reads = 1.5f;
    /// How far the line is worn (FishingSim.Worn) from where on it is about to break: some 2.3 s are left.
    const float Frays = 0.35f;

    public int let, wound; // how often done right: all that is saved
    float slipping, still, slack, right, age, since; // since: how long the word has stood
    bool runs, ran, counted, says, hand; // hand: on the reel a moment ago
    Act said;

    /// slips: the spool gives line; loose: no pull on the line; near: tired and at the feet; novice: nothing landed yet; worn: how near the line is to breaking, 0 to 1.
    public Act Tick(float dt, bool on, bool slips, bool winds, bool loose, bool near, bool novice, float worn)
    {
        var next = Now(dt, on, slips, winds, loose, near, novice, worn);
        since += dt;
        if (said is Act.Let or Act.Break && !winds) said = Act.Stay; // let go
        // Whoever winds again has seen for himself that it has stopped.
        bool sees = said == Act.Stay && winds && !hand;
        hand = winds;
        if (!on || sees || since > Reads || said == Act.None || next is Act.Let or Act.Stay or Act.Break or Act.Slack) { if (next != said) since = 0; said = next; }
        return said;
    }

    Act Now(float dt, bool on, bool slips, bool winds, bool loose, bool near, bool novice, float worn)
    {
        if (!on) { slipping = still = slack = right = age = 0; runs = ran = counted = says = false; return Act.None; }
        bool was = runs, begins = age == 0;
        age += dt;
        still = slips ? 0 : still + dt;
        slipping = slips ? slipping + dt : still > 0.2f ? 0 : slipping; // it gives in jerks
        runs = was ? still < Rests : slipping > Runs;
        if (runs != was || begins) (right, counted, says) = (0, false, novice || (runs ? let : wound) < Learnt);
        ran |= runs;
        right = winds != runs ? right + dt : 0;
        slack = !loose ? 0 : winds ? slack : slack + dt; // as the hook counts it itself (FishingSim): winding, the slack is being taken in
        if (right > Right && !counted) { counted = true; if (runs) let++; else wound++; }
        if (runs && winds && worn > Frays) return Act.Break;
        if (slack > Late) return Act.Slack;
        if (!says) return Act.None;
        if (runs) return winds ? Act.Let : Act.Stay;
        if (near) return Act.Lift;
        if (right > Right || age < First && !ran) return Act.None;
        return ran ? Act.Again : Act.Wind;
    }
}
