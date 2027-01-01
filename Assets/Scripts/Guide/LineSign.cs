using System.Collections.Generic;
using UnityEngine;

/// What the line and the float say, for one who cannot read them yet. A stroke laid over the line at the rod's tip: whole while it is tight, in red pieces when it hangs slack and the hook will
/// soon fall out, and red and trembling when it is wound against a running fish, or a snag, until it is near to breaking. Round the float, the fly or the lure rod's tip a ring until two fish have been landed that way: wait, and now. It reads the rod and changes nothing.
public partial class Guide
{
    const float SnagLoad = 8; // newtons, from where on a snagged line reddens
    const int Learnt = 2; // fish landed, after which the float is left alone
    Bout.Act act; // what the reel should do now, in the first fights
    float slack, limp, sign; // limp: seconds without a pull, whoever winds
    readonly List<Vector2> stroke = new();

    float bitten, sat; // seconds since the bite, and how high the float stood before it

    void Read(float dt)
    {
        var sim = angler ? angler.Sim : null;
        if (sim is { Fish: FishState.Taking }) bitten += dt; else (bitten, sat) = (0, sim?.FloatPosition.y ?? 0);
        bool rod = sim != null && angler.isActiveAndEnabled, on = rod && sim.Fish == FishState.Hooked;
        // As the hook counts it itself (FishingSim): winding, the slack is being taken in.
        slack = !on || sim.Tension >= 0.2f ? 0 : angler.Reel ? slack : slack + dt;
        limp = on && sim.Tension < 0.2f ? limp + dt : 0;
        sign = Mathf.MoveTowards(sign, on || rod && sim.Stuck && sim.Tension > SnagLoad ? 1 : 0, dt * 3);
        act = kept.bout.Tick(dt, on, on && sim.Tension >= sim.Drag * 0.98f, angler.Reel, on && sim.Tension < 0.2f, on && sim.Stamina < 0.3f && sim.LineLength < 6, Angler.Catches.Count == 0, on ? sim.Worn : 0);
        // With the guide off too: these words are all there is then. The net has its own.
        if (act != Bout.Act.None && !angler.Nets) { Hint.Drop("물고기가 걸렸다!"); Hint.Offer(Whole(act)); }
        if (Level == 0 || !rod) return;
        // Pressed again and again by one who wants to throw anew: nothing at all came of it.
        if (sim.Fish == FishState.None && angler.Way == Tackle.Float && sim.LineLength > 3 && Cursor.lockState == CursorLockMode.Locked && Controls.LeftPressed)
            Hint.Once("not yet", "아직 물지 않았습니다. 다시 던지려면 오른쪽 버튼을 누르고 줄을 끝까지 감으세요");
    }

    static string Whole(Bout.Act act) => act switch
    {
        Bout.Act.Break => "줄이 운다! 곧 끊어지니 오른쪽 버튼에서 손을 떼세요",
        Bout.Act.Let => "달아난다! 오른쪽 버튼에서 손을 떼세요",
        Bout.Act.Stay => "달아난다. 멈출 때까지 감지 말고 기다리세요",
        Bout.Act.Again => "멈췄다. 지금 오른쪽 버튼을 누르고 감으세요",
        Bout.Act.Slack => "줄이 늘어져 있다! 바늘이 빠지기 전에 오른쪽 버튼을 누르고 감으세요",
        Bout.Act.Lift => "다 왔다. 오른쪽 버튼을 누르고 발밑까지 감으세요",
        _ => "오른쪽 버튼을 누르고 감으세요",
    };

    Vector2? OnScreen(Vector3 at, float wide, float high)
    {
        var v = cam.worldToCameraMatrix.MultiplyPoint(at);
        float scale = high / 2 / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
        return v.z > -0.05f ? null : new Vector2(wide / 2 - v.x / v.z * scale, high / 2 + v.y / v.z * scale);
    }

    RodModel blank; // the rod in hand

    bool OnRod(Rect box, float wide, float high)
    {
        if (!blank || !blank.isActiveAndEnabled) blank = angler.Rod.GetComponentInChildren<RodModel>();
        if (blank) foreach (var bone in blank.bones) if (OnScreen(bone.position, wide, high) is { } p && box.Contains(p)) return true;
        return false;
    }

    void DrawLine(float wide, float high)
    {
        var sim = angler ? angler.Sim : null;
        if (sim == null) return;
        if (sign > 0 && sim.Line.Length > 1)
        {
            stroke.Clear();
            float left = high * 0.17f;
            for (int i = 0; i < sim.Line.Length && left > 0; i++)
            {
                if (OnScreen(sim.Line[i], wide, high) is not { } p) break;
                if (stroke.Count > 0) { float far = (p - stroke[^1]).magnitude; if (far > left) p = Vector2.Lerp(stroke[^1], p, left / far); left -= far; }
                stroke.Add(p);
            }
            // With the rod pointed at the fish the line runs along it: then the stroke stands off to the left, over the water, for the rod leans up from the right.
            if (stroke.Count > 1 && OnScreen(angler.Rod.position, wide, high) is { } butt)
            {
                Vector2 way = stroke[^1] - stroke[0], along = butt - stroke[0], off = new Vector2(-along.y, along.x).normalized;
                off *= (off.x > 0 ? -1 : 1) * high / 45 * Mathf.InverseLerp(16, 7, Vector2.Angle(way, along));
                for (int i = 0; i < stroke.Count; i++) stroke[i] += off;
            }
            float danger = sim.Fish == FishState.Hooked ? Mathf.Max(slack / FishingSim.SlackLimit, sim.Worn) : Mathf.InverseLerp(SnagLoad, sim.BreakingLoad, sim.Tension);
            // Hardly there while all is well: at its full width it was taken for a white stick on the rod's tip (Logs/walk/484). It grows as the line comes near to breaking or the hook to falling out.
            float warn = Mathf.Clamp01(danger * 2);
            // In pieces only once the slack begins to matter (a third of the way to the hook falling out): the moment's slack after every strike,
            // and the fish hanging at the tip, drew it in white pieces over the line, and the line itself was read as broken into dashes (catch-092, 120).
            bool loose = limp > 0.15f && warn > 0.3f; // not in every small jerk
            Ink.Stroke(stroke, high / Mathf.Lerp(600, 260, loose ? 1 : warn), Fade(Color.Lerp(Ink.White, Alarm, warn), sign * (loose ? 1 : Mathf.Lerp(0.12f, 0.8f, warn))), loose ? high / 60 : 0);
            // The eyes are up here in a run, not on the line of words below: the one thing to do stands beside it, while that explains it.
            if ((act switch { Bout.Act.None => Angler.Catches.Count == 0 && angler.Reel && sim.Fish == FishState.Hooked ? "계속 감으세요" : null, Bout.Act.Let or Bout.Act.Break => "손을 떼세요", Bout.Act.Stay => "감지 말고 기다리세요", _ => "감으세요" }) is { } word && stroke.Count > 0)
            {
                float tall = high / 32, w = Ink.Wide(word, tall);
                // Over the line that runs down to the water, under one that rises to a leap: never on it.
                float over = stroke[^1].y < stroke[0].y ? 1.2f : -1;
                var by = new Vector2(Mathf.Max(stroke[0].x - tall * 1.3f, w + tall) - w, Mathf.Clamp(stroke[0].y + tall * over, tall * 5, high * 0.7f)); // where the word begins
                // With the fish off to the right the rod arches over from the left, and the word hid the bend one is to watch: then beyond the tip.
                if (OnRod(new Rect(by.x - tall / 2, by.y - tall, w + tall, tall * 2), wide, high)) by.x = Mathf.Min(stroke[0].x + tall * 1.3f, wide - w - tall);
                Ink.Back(by + new Vector2(w / 2, 0), w, tall * 1.6f, Ink.Behind * sign);
                Ink.Text(word, by, tall, Fade(Ink.White, sign));
                taken.Add(new Rect(by.x, by.y - tall, w, tall * 2));
            }
        }
        if (Level < 2 || !angler.isActiveAndEnabled) return;
        float text = high / 36;
        // The cast: the line behind cannot be seen, and the rod is up beside the head. Near the middle, where the eyes are on the water ahead, and left of the rod's way forward.
        bool lands = angler.Way != Tackle.Fly && Throwing && angler.Hold && angler.Casting && met > 0.95f; // the float or lure let go now comes down in the ring: a change of its colour alone was not read as "now"
        if (beat != Stroke.Act.None || lands)
        {
            bool loose = lands || beat is Stroke.Act.Loose or Stroke.Act.Again;
            string beats = lands ? Controls.Signs("지금! 왼쪽 버튼 놓기") : beat switch { Stroke.Act.Wait => "기다리기", Stroke.Act.Loose => Controls.Signs("지금! 왼쪽 버튼 놓기"), Stroke.Act.Limp => Controls.Signs("왼쪽 버튼 놓기"), Stroke.Act.Again => Controls.Signs("왼쪽 버튼 다시 누르기"), _ => "그대로 두기" };
            var middle = new Vector2(wide * 0.46f, high * 0.6f);
            Ink.Back(middle, Ink.LineWide(beats, text), text * 1.6f, Ink.Behind);
            Ink.Line(beats, middle, text, loose ? Ink.Warm : Ink.White, 0.5f);
            return;
        }
        // Where the fly came down: a dot of yarn at the end of the line, which the eye has not seen fall. And the lure under the water, which nobody saw at all.
        bool spoon = angler.Way == Tackle.Lure && sunk > 0;
        float age = spoon ? sunk : fresh;
        Vector3? out_ = spoon ? sim.FloatPosition : angler.Way == Tackle.Fly && !angler.Nymph && (fresh < 2.5f || Floats) ? angler.Loop?.Fly : null;
        if (out_ is { } end && Own < Learnt && sim.Fish == FishState.None && angler.Pursuit is not { State: ChaseState.Taken } && OnScreen(end, wide, high) is { } lit)
        {
            stroke.Clear();
            for (int i = 0; i <= 32; i++) stroke.Add(lit + high / 24 * new Vector2(Mathf.Cos(i * Mathf.PI / 16), Mathf.Sin(i * Mathf.PI / 16)));
            float seen = Mathf.Clamp01((2.5f - age) * 2), room = Ink.LineWide(spoon ? "루어" : Dry, text);
            Ink.Stroke(stroke, high / 500, Fade(Ink.White, Mathf.Lerp(0.45f, 0.7f, seen))); // it stays, paler: once it had gone nobody found the fly again
            // Without a name it was taken for the place to throw at next.
            if (seen > 0)
            {
                var name = lit - new Vector2(high / 24 + text * 0.7f + room / 2, 0);
                Ink.Back(name, room, text * 1.6f, Ink.Behind * seen);
                Ink.Line(spoon ? "루어" : Dry, name, text, Fade(Ink.White, seen), 0.5f);
            }
        }
        bool other = angler.Way != Tackle.Float, now;
        Vector3 bite;
        if (other)
        {
            // The dry fly is struck a breath after it is gone, or it is pulled out of the open mouth.
            if (Own >= Learnt || angler.Pursuit is not { State: ChaseState.Taken } fish || angler.Way == Tackle.Fly && !angler.SoftTake && fish.Since < Chase.Breath) return;
            now = true;
            bite = angler.Loop is { } fly && !angler.SoftTake ? fly.Points[Mathf.Max(0, fly.Indicator)] : angler.Way == Tackle.Lure ? sim.FloatPosition : sim.Line[0]; // where its white circle was: at the rod's tip nobody saw what had happened
        }
        else
        {
            if (Angler.Catches.Count >= Learnt || sim.Fish is not (FishState.Nibbling or FishState.Taking)) return;
            now = sim.Fish == FishState.Taking && Bout.Gone(sim.Ledger, sim.Raised, sat - sim.FloatPosition.y, bitten);
            bite = sim.Ledger ? sim.Line[0] : sim.FloatPosition;
        }
        if (OnScreen(bite, wide, high) is not { } at) return;
        float size = high / (now ? 10 : 12);
        // Thin and wide: it is the float that one has to learn to look at.
        stroke.Clear();
        for (int i = 0; i <= 32; i++) stroke.Add(at + size / 2 * new Vector2(Mathf.Cos(i * Mathf.PI / 16), Mathf.Sin(i * Mathf.PI / 16)));
        Ink.Stroke(stroke, high / (now ? 330 : 500), Fade(now ? Ink.Warm : Ink.White, now ? 1 : 0.6f));
        string words = now ? Controls.Signs("지금! 왼쪽 버튼") : "아직 기다리기";
        // Beside the float, not over it, where the line comes down; the rod leans in from the right.
        float broad = Ink.LineWide(words, text), gap = size / 2 + text * 0.7f;
        var beside = at + new Vector2(at.x - gap - broad < text ? gap + broad / 2 : -gap - broad / 2, 0);
        Ink.Back(beside, broad, text * 1.6f, Ink.Behind);
        Ink.Line(words, beside, text, now ? Ink.Warm : Ink.White, 0.5f);
    }

    const string Dry = "가짜 파리"; // "feather fly" was taken for a live one
    static readonly Color Alarm = new(1, 0.32f, 0.2f);
}
