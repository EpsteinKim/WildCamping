using System.Collections.Generic;
using UnityEngine;

/// What the line and the float say, for one who cannot read them yet. A stroke laid over the line at the rod's tip: whole while it is tight, in red pieces when it hangs slack and the hook will
/// soon fall out, and red and trembling when it is wound against a running fish, or a snag, until it is near to breaking. Round the float a ring until two fish have been landed: wait, and now. It reads the rod and changes nothing.
public partial class Guide
{
    const float Late = 0.8f, SnagLoad = 8; // seconds of slack before it is spoken of; newtons, from where on a snagged line reddens
    const int Learnt = 2; // fish landed, after which the float is left alone
    bool warned, sung; // of the slack that hangs there now; of the line that is near to breaking
    float slack, limp, sign; // limp: seconds without a pull, whoever winds
    readonly List<Vector2> stroke = new();

    void Read(float dt)
    {
        var sim = angler ? angler.Sim : null;
        bool rod = sim != null && angler.isActiveAndEnabled, on = rod && sim.Fish == FishState.Hooked;
        // As the hook counts it itself (FishingSim): winding, the slack is being taken in.
        slack = !on || sim.Tension >= 0.2f ? 0 : angler.Reel ? slack : slack + dt;
        limp = on && sim.Tension < 0.2f ? limp + dt : 0;
        sign = Mathf.MoveTowards(sign, on || rod && sim.Stuck && sim.Tension > SnagLoad ? 1 : 0, dt * 3);
        if (Level == 0 || !rod) return;
        // Before the first fish every time: who never winds never lands one (GuideCheck.Fights).
        if (slack > Late && !warned && (Hint.First("slack") || Angler.Catches.Count == 0)) { warned = true; Hint.Explain("줄이 늘어져 있다! 바늘이 빠지기 전에 오른쪽 버튼을 누르고 감으세요"); }
        if (slack == 0 && warned) { warned = false; Hint.Drop("줄이 늘어져 있다!"); }
        if (sim.Worn > 0.35f && !sung && (Hint.First("worn soon") || Hint.First("worn soon 2"))) { sung = true; Hint.Explain("줄이 운다! 오른쪽 버튼에서 손을 떼고 달아나게 두세요"); }
        if (sim.Worn == 0 && sung) { sung = false; Hint.Drop("줄이 운다!"); }
        // Pressed again and again by one who wants to throw anew: nothing at all came of it.
        if (sim.Fish == FishState.None && angler.Way == Tackle.Float && sim.LineLength > 3 && Cursor.lockState == CursorLockMode.Locked && Controls.LeftPressed)
            Hint.Once("not yet", "아직 물지 않았습니다. 다시 던지려면 오른쪽 버튼을 누르고 줄을 끝까지 감으세요");
    }

    Vector2? OnScreen(Vector3 at, float wide, float high)
    {
        var v = cam.worldToCameraMatrix.MultiplyPoint(at);
        float scale = high / 2 / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
        return v.z > -0.05f ? null : new Vector2(wide / 2 - v.x / v.z * scale, high / 2 + v.y / v.z * scale);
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
            bool loose = limp > 0.15f; // not in every small jerk
            float danger = sim.Fish == FishState.Hooked ? Mathf.Max(slack / FishingSim.SlackLimit, sim.Worn) : Mathf.InverseLerp(SnagLoad, sim.BreakingLoad, sim.Tension);
            Ink.Stroke(stroke, high / 260, Fade(Color.Lerp(Ink.White, Alarm, Mathf.Clamp01(danger * 2)), sign * (loose ? 1 : 0.8f)), loose ? high / 60 : 0);
            // The eyes are up here in a run, not on the line of words below: the one thing to do stands beside it, while that explains it.
            if ((sung ? "손을 떼세요" : warned ? "감으세요" : null) is { } act && stroke.Count > 0)
            {
                float tall = high / 32, w = Ink.Wide(act, tall);
                var by = new Vector2(Mathf.Max(stroke[0].x - tall * 1.3f, w + tall), Mathf.Clamp(stroke[0].y + tall, tall * 5, high * 0.7f));
                Ink.Back(by - new Vector2(w / 2, 0), w, tall * 1.6f, Ink.Behind * sign);
                Ink.Text(act, by, tall, Fade(Ink.White, sign), 1);
                taken.Add(new Rect(by.x - w, by.y - tall, w, tall * 2));
            }
        }
        if (Level < 2 || Angler.Catches.Count >= Learnt || angler.Way != Tackle.Float || !angler.isActiveAndEnabled || sim.Fish is not (FishState.Nibbling or FishState.Taking)) return;
        bool now = sim.Fish == FishState.Taking;
        if (OnScreen(sim.Ledger ? sim.Line[0] : sim.FloatPosition, wide, high) is not { } at) return;
        float size = high / (now ? 10 : 12), text = high / 36;
        // Thin and wide: it is the float that one has to learn to look at.
        stroke.Clear();
        for (int i = 0; i <= 32; i++) stroke.Add(at + size / 2 * new Vector2(Mathf.Cos(i * Mathf.PI / 16), Mathf.Sin(i * Mathf.PI / 16)));
        Ink.Stroke(stroke, high / (now ? 330 : 500), Fade(now ? Ink.Warm : Ink.White, now ? 1 : 0.6f));
        string words = now ? Controls.Signs("지금! 왼쪽 버튼") : "아직 기다리기";
        var over = at + new Vector2(0, -size / 2 - text);
        Ink.Back(over, Ink.LineWide(words, text), text * 1.6f, Ink.Behind);
        Ink.Line(words, over, text, now ? Ink.Warm : Ink.White, 0.5f);
    }

    static readonly Color Alarm = new(1, 0.32f, 0.2f);
}
