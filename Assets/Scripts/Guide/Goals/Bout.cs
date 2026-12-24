using System;

/// What the hand on the reel should do about the fish on the line right now: it takes line, let go; it has stopped, wind. Said in the first fights only: what has been done right three times is not said any more.
[Serializable]
public class Bout
{
    public enum Act { None, Let, Stay, Wind, Again, Slack, Lift } // Stay: the hand is off already; Again: it has stopped after a run

    /// Runs and rests met rightly after which each is left to the player.
    public const int Learnt = 3;
    /// Seconds: of line running out until it counts as a run, of none until it has stopped, of slack until it is spoken of, of the right thing until it counts, and after the strike, which has words of its own.
    const float Runs = 0.35f, Rests = 0.5f, Late = 0.8f, Right = 0.8f, First = 4;

    public int let, wound; // how often done right: all that is saved
    float slipping, still, slack, right, age;
    bool runs, ran, counted, says;

    /// slips: the spool gives line; loose: no pull on the line; near: tired and at the feet; novice: nothing landed yet.
    public Act Tick(float dt, bool on, bool slips, bool winds, bool loose, bool near, bool novice)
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
        if (!says) return Act.None;
        if (runs) return winds ? Act.Let : Act.Stay;
        if (near) return Act.Lift;
        if (right > Right || age < First && slack < Late && !ran) return Act.None;
        return slack > Late ? Act.Slack : ran ? Act.Again : Act.Wind;
    }
}
