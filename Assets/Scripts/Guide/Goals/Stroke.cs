using System;

/// The fly line's two strokes as one who has never cast needs them told: hold until the line lies straight behind, let go, press again when it lies straight ahead, until enough of it is out; and with the line down, what spoiled it. The first is said until it has been done right three times, the second always.
[Serializable]
public class Stroke
{
    public enum Act { None, Wait, Loose, Limp, Again, Rest } // Limp: it never lay straight behind, or no longer does
    public enum Why { None, Early, Late, Hasty, Land } // Hasty: the strokes before followed each other too fast, and the line never lay straight again; Land: no water under the fly

    public const int Learnt = 3;
    /// How well a stroke must load the rod (FlyLine.Loaded), or the line is thrown in a heap; metres in front of the angler that a cast should reach, and one that was let go at the wrong moment: let go a second in it lies 6.0 m off, and nothing was said; how straight it lies, 1 a rod's line; seconds after which it is as straight behind as it will get;
    /// seconds it may lie there before it sinks to the ground, and into the stroke before which it cannot lie there yet.
    const float Poor = 0.4f, Short = 6, Spoilt = 7.5f, Heap = 0.5f, Enough = 2.2f, Sinks = 0.35f, First = 0.7f, Droops = 1.4f, Longest = 4;

    public int good; // casts let go in time
    public int[] told = new int[5]; // how often each fault was made; these two are saved
    int run; // the same fault so many times running
    Why last;
    float held, lay, since; // lay: how long it has lain straight behind
    bool was, cast;
    Why why;

    /// back: the rod is held back; casting: until the fly is down; ripe: the line lies out straight behind; loaded: how well the last stroke loaded the rod; ahead: metres from the angler to the fly the way he looks; straight: tip to fly by the line that is out; length: of that line; wet: the fly is on water; enough: metres of line that reach the fish here.
    /// `fell`: why the cast that has just come down was a poor one, the first two times and whenever it comes a third time running: more would be nagging.
    public Act Tick(float dt, bool back, bool casting, bool ripe, float loaded, float ahead, float straight, float length, bool wet, float enough, out Why fell)
    {
        fell = Why.None;
        if (back)
        {
            if (!was) held = lay = 0;
            held += dt;
            if (ripe && held > First || lay > 0) lay += dt;
        }
        else if (was) (since, why) = (0, loaded >= Poor ? Why.None : lay > 0 ? Why.Late : held < Enough ? Why.Early : held > 2 * Enough ? Why.Late : Why.Hasty); // held so long it was not hurried, though the line never lay straight
        since += dt;
        if (cast && !casting)
        {
            bool poor = ahead < (why == Why.None ? Short : Spoilt) || straight < Heap;
            // Fallen in a heap on the bank at one's feet it was the stroke, not the way one looked.
            fell = poor && why != Why.None ? why : !wet ? Why.Land : !poor ? Why.None : why == Why.None && lay > Sinks ? Why.Late : why;
            if (why == Why.None && wet && !poor) good++;
            (run, last) = (fell == last ? run + 1 : 1, fell);
            if (fell != Why.None && ++told[(int)fell] > 2 && run % 3 != 0) fell = Why.None;
        }
        (was, cast) = (back, casting);
        if (!casting || good >= Learnt) return Act.None;
        // Told only when it is so: after 2.2 s it was said to lie straight whether it did or not, and whoever felt for the tug learnt nothing.
        if (back) return lay > Droops || lay == 0 && held > Longest ? Act.Limp : lay > 0 ? Act.Loose : Act.Wait;
        return since < 0.5f || straight < 0.8f || ahead < 2 ? Act.None : length >= enough ? Act.Rest : Act.Again;
    }
}
