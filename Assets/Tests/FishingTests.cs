using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class FishingTests
{
    static readonly Vector3 Tip = new Vector3(0, 2.5f, 0);

    /// An angler at a given frame rate who only decides at moments that 30 and 120 fps share.
    class Angler
    {
        public readonly FishingSim Sim;
        public readonly List<(FishingEvent what, float when)> Log = new List<(FishingEvent, float)>();
        public Func<float, Vector3> Rod = _ => Tip;
        public Func<float, float> Water = _ => 0;
        public Action EachFrame = () => { };
        public float Reel;
        bool lets; // go of the handle while a fish runs, as one has to
        readonly int fps;
        int frame;
        Vector3 lastFloat, lastHook, lastFish;

        public float Now => frame / (float)fps;

        public Angler(int fps, int seed = 1)
        {
            this.fps = fps;
            Sim = new FishingSim(Tip, 0, seed);
            Sim.Happened += e => Log.Add((e, Now));
        }

        public bool Saw(FishingEvent e) => Log.Any(x => x.what == e);

        public void Run(float seconds, Func<bool> until = null)
        {
            for (int end = frame + Mathf.RoundToInt(seconds * fps); frame < end;)
            {
                if (frame % (fps / 30) == 0 && until != null && until()) return;
                if (frame % (fps / 30) == 0) lets = Sim.Fish == FishState.Hooked && Reel > 0 && Sim.Tension > 7;
                frame++;
                Sim.Tick(1f / fps, Rod(Now), Water(Now), lets ? 0 : Reel);
                CheckSane();
                EachFrame();
            }
        }

        void CheckSane()
        {
            float length = 0;
            for (int i = 1; i < Sim.Line.Length; i++) length += Vector3.Distance(Sim.Line[i - 1], Sim.Line[i]);
            float limit = Sim.LineLength * (1 + Sim.BreakingLoad / 130);
            Assert.That(length, Is.LessThanOrEqualTo(limit + 0.002f), $"line too long at {Now}");
            foreach (var p in Sim.Line.Append(Sim.FloatPosition).Append(Sim.HookPosition).Append(Sim.FishPosition))
                Assert.That(p.magnitude, Is.LessThan(200), $"flew off at {Now}"); // also fails on NaN
            Assert.That(Sim.Tension, Is.InRange(0, Sim.BreakingLoad));

            // Nothing may jump: the cast, at about 16 m/s, is the fastest thing here.
            float most = 20f / fps;
            if (frame > 1)
            {
                Assert.That(Vector3.Distance(Sim.FloatPosition, lastFloat), Is.LessThan(most), $"float jumped at {Now}");
                Assert.That(Vector3.Distance(Sim.HookPosition, lastHook), Is.LessThan(most), $"hook jumped at {Now}");
                if (lastFish != Vector3.zero) Assert.That(Vector3.Distance(Sim.FishPosition, lastFish), Is.LessThan(most / 4), $"fish jumped at {Now}");
            }
            (lastFloat, lastHook, lastFish) = (Sim.FloatPosition, Sim.HookPosition, Sim.FishPosition);
        }

        public void CastAndSettle()
        {
            Run(1);
            Assert.That(Sim.Cast(new Vector3(2, 8, 13)));
            Run(8);
            Assert.That(Saw(FishingEvent.Splash));
        }

        public void Bite(float weight = 1.2f, float strength = 12)
        {
            CastAndSettle();
            Assert.That(Sim.SendFish(Sim.HookPosition + new Vector3(2, -0.5f, 2), weight, strength));
            Run(40, () => Saw(FishingEvent.Take));
            Assert.That(Saw(FishingEvent.Take));
        }

        public void Hook(float weight = 1.2f, float strength = 12)
        {
            Bite(weight, strength);
            Run(0.4f);
            Sim.Strike();
            Assert.That(Sim.Fish, Is.EqualTo(FishState.Hooked));
        }

        public string Summary => $"t={Now:F2} {Sim.Fish} line={Sim.LineLength:F2} tension={Sim.Tension:F2} stamina={Sim.Stamina:F2} float={Sim.FloatPosition} fish={Sim.FishPosition} | "
            + string.Join(", ", Log.Select(x => $"{x.what}@{x.when:F2}"));
    }

    static Angler FullRun(int fps, int seed, bool sway)
    {
        var a = new Angler(fps, seed);
        if (sway)
        {
            a.Rod = t => Tip + new Vector3(Mathf.Sin(t * 1.3f), Mathf.Sin(t * 2.1f) * 0.3f, 0) * 0.5f;
            a.Water = t => Mathf.Sin(t * 1.7f) * 0.05f;
        }
        a.Hook();
        a.Reel = 0.8f;
        a.Run(120, () => a.Sim.Fish != FishState.Hooked);
        TestContext.WriteLine($"{fps} fps seed {seed}: {a.Summary}");
        return a;
    }

    [Test]
    public void CastToLanded([Values(1, 2, 3, 4, 5)] int seed)
    {
        var a = FullRun(60, seed, true);
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Landed));
        var gap = a.Sim.FishPosition - a.Sim.Line[0]; // how high the rod is held does not count
        Assert.That(new Vector2(gap.x, gap.z).magnitude, Is.LessThan(3.1f));
        a.Reel = 0;
        a.Run(5);
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Landed));
    }

    [Test]
    public void SameAt30And120Fps([Values(1, 2, 3)] int seed, [Values] bool sway)
    {
        Angler slow = FullRun(30, seed, sway), fast = FullRun(120, seed, sway);
        Assert.That(fast.Log.Select(x => x.what), Is.EqualTo(slow.Log.Select(x => x.what)));
        for (int i = 0; i < slow.Log.Count; i++) Assert.That(fast.Log[i].when, Is.EqualTo(slow.Log[i].when).Within(0.1f));
        // A swaying rod is sampled at different moments, so only its outcome can match that closely.
        float tolerance = sway ? 0.1f : 0.001f;
        Assert.That(Vector3.Distance(fast.Sim.FishPosition, slow.Sim.FishPosition), Is.LessThan(tolerance));
        Assert.That(Vector3.Distance(fast.Sim.FloatPosition, slow.Sim.FloatPosition), Is.LessThan(tolerance));
        Assert.That(fast.Sim.LineLength, Is.EqualTo(slow.Sim.LineLength).Within(tolerance));
    }

    [Test]
    public void FloatSettlesAtItsDraught()
    {
        var a = new Angler(60);
        a.CastAndSettle();
        // Archimedes: 12 g on a float that displaces 19.6 g when fully under.
        float expected = FishingSim.FloatHeight * (0.5f - 0.012f / 0.0196f);
        float low = 1, high = -1;
        a.EachFrame = () => { low = Mathf.Min(low, a.Sim.FloatPosition.y); high = Mathf.Max(high, a.Sim.FloatPosition.y); };
        a.Run(3);
        TestContext.WriteLine($"expected {expected}, {low}..{high}, {a.Summary}");
        Assert.That(low, Is.EqualTo(expected).Within(0.003f));
        Assert.That(high, Is.EqualTo(expected).Within(0.003f));
        Assert.That(a.Sim.HookPosition.y, Is.EqualTo(expected - FishingSim.Leader).Within(0.01f));

        a.Water = _ => 0.3f;
        a.Run(5);
        Assert.That(a.Sim.FloatPosition.y, Is.EqualTo(0.3f + expected).Within(0.003f));
    }

    [Test]
    public void LineLiesStill()
    {
        var a = new Angler(60);
        a.CastAndSettle();
        a.Run(10);
        Vector3[] start = a.Sim.Line.ToArray(), last = start.ToArray();
        var travel = new float[last.Length];
        a.EachFrame = () =>
        {
            for (int i = 0; i < last.Length; i++) travel[i] += Vector3.Distance(last[i], a.Sim.Line[i]);
            a.Sim.Line.CopyTo(last, 0);
        };
        a.Run(3);
        // A line may still be sliding slowly into place; going back and forth is what would show as shivering.
        float shiver = 0;
        for (int i = 0; i < last.Length; i++) shiver = Mathf.Max(shiver, (travel[i] - Vector3.Distance(start[i], last[i])) / 180);
        TestContext.WriteLine($"slides {travel.Max() / 3 * 1000} mm/s, shivers {shiver * 1000} mm per frame");
        Assert.That(travel.Max() / 3, Is.LessThan(0.05f));
        Assert.That(shiver, Is.LessThan(0.0002f));
    }

    [Test]
    public void FightPullsSmoothly()
    {
        var a = new Angler(120);
        a.Hook();
        a.Reel = 0.8f;
        float last = a.Sim.Tension, change = 0, floatShake = 0;
        string at = "";
        Vector3 was = a.Sim.FloatPosition, step = Vector3.zero;
        a.EachFrame = () =>
        {
            change = Mathf.Max(change, Mathf.Abs(a.Sim.Tension - last));
            var now = a.Sim.FloatPosition - was;
            if (a.Now > 20 && (now - step).magnitude > floatShake) { floatShake = (now - step).magnitude; at = a.Summary; }
            (last, was, step) = (a.Sim.Tension, a.Sim.FloatPosition, now);
        };
        a.Run(20);
        TestContext.WriteLine($"tension changes by at most {change} N, float step by {floatShake * 1000} mm, per 120 fps frame; {at}");
        Assert.That(change, Is.LessThan(2));
        Assert.That(floatShake, Is.LessThan(0.005f));
    }

    [Test]
    public void FloatTellsNibbleFromTake([Values(1, 2, 3, 4, 5)] int seed)
    {
        var a = new Angler(60, seed);
        float rest = FishingSim.FloatHeight * (0.5f - 0.012f / 0.0196f), lowest = 1;
        a.EachFrame = () => { if (a.Sim.Fish == FishState.Nibbling) lowest = Mathf.Min(lowest, a.Sim.FloatPosition.y); };
        a.Bite();
        TestContext.WriteLine($"nibble dip {rest - lowest}");
        Assert.That(rest - lowest, Is.GreaterThan(0.01f), "a nibble must show");
        Assert.That(lowest + FishingSim.FloatHeight / 2, Is.GreaterThan(0), "a nibble must not sink the float");

        a.Run(0.5f);
        TestContext.WriteLine($"take after 0.5 s {a.Sim.FloatPosition.y}");
        Assert.That(a.Sim.FloatPosition.y + FishingSim.FloatHeight / 2, Is.LessThan(-0.03f), "a take must sink it");
    }

    /// A catfish: no plucking, the float goes down slowly, and the fish stays near the ground longer than another of its size.
    [Test]
    public void DiggerDrawsTheFloatUnderAndHugsTheGround([Values(1, 2, 3, 4, 5)] int seed)
    {
        var a = new Angler(60, seed);
        a.CastAndSettle();
        a.Sim.Bottom = 3;
        Assert.That(a.Sim.SendFish(a.Sim.HookPosition + new Vector3(2, -0.5f, 2), 1.5f, 19, Nature.Digger));
        a.Run(40, () => a.Saw(FishingEvent.Take));
        Assert.That(a.Saw(FishingEvent.Take) && !a.Saw(FishingEvent.Nibble));
        float before = a.Sim.FloatPosition.y;
        a.Run(1.5f);
        Assert.That(before - a.Sim.FloatPosition.y, Is.InRange(0.1f, 0.8f));
        a.Sim.Strike();
        a.Run(12);
        Assert.That(-a.Sim.FishPosition.y, Is.InRange(2, 3));
        float hooked = a.Now;
        a.EachFrame = () => a.Reel = a.Sim.Tension < 7 ? 0.95f : 0;
        a.Run(240, () => a.Saw(FishingEvent.Landed));
        Assert.That(a.Saw(FishingEvent.Landed), $"still {a.Sim.Fish}, stamina {a.Sim.Stamina}");
        Assert.That(a.Now - hooked, Is.GreaterThan(15));
    }

    [Test]
    public void StrikeTooEarly()
    {
        var a = new Angler(60);
        a.CastAndSettle();
        a.Sim.SendFish(a.Sim.HookPosition + Vector3.right * 2, 1, 10);
        a.Run(40, () => a.Saw(FishingEvent.Nibble));
        a.Sim.Strike();
        a.Run(10);
        Assert.That(a.Log.Last().what, Is.EqualTo(FishingEvent.Spooked));
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.None));
    }

    [Test]
    public void StrikeInTime()
    {
        var a = new Angler(60);
        a.Hook();
        Assert.That(a.Log.Last().what, Is.EqualTo(FishingEvent.Hooked));
    }

    [Test]
    public void StrikeTooLate()
    {
        var a = new Angler(60);
        a.Bite();
        a.Run(1.6f);
        a.Sim.Strike();
        a.Run(10);
        Assert.That(a.Log.Last().what, Is.EqualTo(FishingEvent.SpatHook));
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.None));
        Assert.That(a.Sim.FloatPosition.y, Is.EqualTo(0).Within(0.03f), "the float comes back up");
    }

    [Test]
    public void LineBreaksOnOverload()
    {
        var a = new Angler(60);
        a.Hook(6, 60);
        a.Sim.Drag = 100;
        a.Run(30, () => a.Sim.LineBroken);
        Assert.That(a.Log.Last().what, Is.EqualTo(FishingEvent.LineBroke));
        Assert.That(a.Sim.Tension, Is.Zero);
        a.Run(10);
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.None));
        Assert.That(a.Sim.Cast(Vector3.up), Is.False);
    }

    [Test]
    public void DragSavesTheLine()
    {
        var a = new Angler(60);
        a.Hook(6, 60);
        float before = a.Sim.LineLength, most = 0;
        a.EachFrame = () => most = Mathf.Max(most, a.Sim.Tension);
        a.Run(5);
        Assert.That(a.Sim.LineBroken, Is.False);
        Assert.That(most, Is.EqualTo(a.Sim.Drag).Within(0.01f));
        Assert.That(a.Sim.LineLength, Is.GreaterThan(before + 1));
    }

    [Test]
    public void WindingAgainstABigFishThatRunsCostsTheLineAndLettingGoSavesIt()
    {
        // One that never lets go, and one that does when the line is heard to sing.
        FishingSim Fight(float kg, bool heeds)
        {
            var sim = new FishingSim(Tip, 0, 3) { Bottom = 3 };
            sim.Hook(new Vector3(1, -0.6f, 15), kg, kg * 10);
            float rest = 0;
            for (int i = 0; i < 120 * 60 && sim.Fish == FishState.Hooked; i++)
            {
                if (heeds && sim.Tension > 0.8f * sim.BreakingLoad) rest = 1.2f;
                sim.Tick(1 / 60f, Tip, 0, (rest -= 1 / 60f) > 0 ? 0 : 0.95f);
            }
            return sim;
        }
        Assert.That(Fight(2, false).LineBroken, Is.True);
        Assert.That(Fight(2, true).Fish, Is.EqualTo(FishState.Landed));
        Assert.That(Fight(0.4f, false).Fish, Is.EqualTo(FishState.Landed), "a small one may be wound in as anyone would");
    }

    [Test]
    public void SlackLineLosesTheFish()
    {
        var a = new Angler(60);
        a.Hook();
        a.Reel = -5;
        a.Run(10, () => a.Sim.Fish != FishState.Hooked);
        Assert.That(a.Log.Last().what, Is.EqualTo(FishingEvent.ThrewHook));
    }

    [Test]
    public void ReelsTheFloatBackIn()
    {
        var a = new Angler(60);
        a.CastAndSettle();
        a.Reel = 1.5f;
        a.Run(40);
        Assert.That(a.Sim.LineLength, Is.EqualTo(0.5f).Within(0.01f));
        Assert.That(Vector3.Distance(a.Sim.FloatPosition, Tip), Is.LessThan(0.52f));
        Assert.That(a.Sim.Cast(new Vector3(0, 8, 13)));
    }

    [Test]
    public void SurvivesAbuse([Values(0, 1, 2, 3, 4, 5, 6, 7)] int seed)
    {
        var random = new System.Random(seed);
        float Any(float size) => (float)(random.NextDouble() * 2 - 1) * size;
        var sim = new FishingSim(Tip, 0, seed) { Drag = seed % 2 == 0 ? 8 : 1000, BreakingLoad = seed % 4 == 3 ? 1e6f : 20 };
        var tip = Tip;
        for (int i = 0; i < 6000; i++)
        {
            if (random.Next(20) == 0) tip = Tip + new Vector3(Any(10), Any(3), Any(10));
            if (random.Next(50) == 0) sim.Strike();
            if (random.Next(50) == 0) sim.Cast(new Vector3(Any(500), Any(500), Any(500)));
            if (random.Next(50) == 0) sim.SendFish(sim.HookPosition + Vector3.one * Any(1), Any(30), Any(400));
            bool bad = random.Next(100) == 0;
            sim.Tick(bad ? Any(3) : (float)random.NextDouble() * 0.05f, bad ? Vector3.one * float.NaN : tip, bad ? float.PositiveInfinity : Any(0.3f), bad ? float.NaN : Any(30));
            foreach (var p in sim.Line.Append(sim.FloatPosition).Append(sim.HookPosition).Append(sim.FishPosition))
                Assert.That(p.magnitude, Is.LessThan(1000), $"tick {i}");
            Assert.That(sim.Tension, Is.InRange(0, sim.BreakingLoad));
        }
    }

    [Test]
    public void TheCurrentCarriesTheFloatAsFarAsTheLineLets()
    {
        var sim = new FishingSim(Tip, 0, 1);
        sim.Cast(new Vector3(0, 4, 8));
        for (int i = 0; i < 300; i++) sim.Tick(1 / 60f, Tip, 0, 0);
        var lay = sim.FloatPosition;
        sim.Current = new Vector3(0.2f, 0, 0);
        for (int i = 0; i < 300; i++) sim.Tick(1 / 60f, Tip, 0, 0);
        Assert.That(sim.FloatPosition.x - lay.x, Is.InRange(0.4f, 1.05f));
        Assert.That(sim.FloatPosition.y, Is.EqualTo(0).Within(0.1f));
        for (int i = 0; i < 6000; i++) sim.Tick(1 / 60f, Tip, 0, 0);
        Assert.That(Vector3.Distance(sim.FloatPosition, Tip), Is.LessThan(sim.LineLength + 0.5f));
    }

    /// The float rig, to the last digit: a cast, a fish sent, plucks, the take, a strike and the fight, with fixed seeds. The ledger rig was added
    /// beside it; these numbers were taken from the code before it and must not move.
    [Test]
    public void TheFloatPathIsUnchanged()
    {
        double sum = 0;
        int events = 0;
        foreach (int seed in new[] { 1, 7, 23 })
        {
            var a = new Angler(240, seed);
            a.Sim.Happened += _ => events++;
            a.Sim.Cast(new Vector3(-9, 6, 2));
            a.Run(4);
            a.Sim.SendFish(a.Sim.FloatPosition + new Vector3(3, -1.2f, 1), 0.8f, 6, Nature.Plain);
            a.Run(8, () => a.Sim.Fish == FishState.Taking);
            a.Sim.Strike();
            a.Reel = 0.6f;
            a.Run(6);
            foreach (var p in new[] { a.Sim.FloatPosition, a.Sim.HookPosition, a.Sim.FishPosition }) sum += p.x * 1.3 + p.y * 2.7 + p.z * 0.9;
            sum += a.Sim.Tension + a.Sim.LineLength + (int)a.Sim.Fish * 10 + a.Now;
        }
        Assert.That(events, Is.EqualTo(12));
        Assert.That(sum, Is.EqualTo(-56.961799503769726).Within(1e-6), $"{sum:R}");
    }

    /// The ledger: the lead goes down and lies on the bed, and a fish that takes the bait pulls the line tight.
    [Test]
    public void TheLedgerLiesOnTheBedAndATakePulls()
    {
        var sim = new FishingSim(Tip, 0, 3, ledger: true) { Floor = -2.5f };
        Assert.That(sim.Ledger && !sim.Lure);
        sim.Cast(new Vector3(-9, 6, 2));
        for (int i = 0; i < 60 * 8; i++) { sim.Hang = 0.05f; sim.Tick(1 / 60f, Tip, 0, 0); }
        Assert.That(sim.FloatPosition.y, Is.EqualTo(-2.5f).Within(0.05f), "on the bed");
        var bed = sim.FloatPosition;
        Assert.That(sim.SendFish(bed + new Vector3(3, 0.3f, 1), 2, 10, Nature.Plain));
        float most = 0, taken = 0, dragged = 0;
        for (int i = 0; i < 60 * 30 && sim.Fish != FishState.Hooked; i++)
        {
            sim.Tick(1 / 60f, Tip, 0, 0);
            if (sim.Fish != FishState.Taking) continue;
            (most, dragged) = (Mathf.Max(most, sim.Tension), Mathf.Max(dragged, Vector3.Distance(sim.FloatPosition, bed)));
            if ((taken += 1 / 60f) > 0.6f) sim.Strike();
        }
        Assert.That(most > 0.5f || dragged > 0.05f, $"the take is felt: tension {most}, lead moved {dragged}");
        Assert.That(sim.Fish, Is.EqualTo(FishState.Hooked));
    }

    /// The landing net changes only the very end: frame by frame the fight of a heavy fish is the same to the last digit until the moment
    /// the fish without the net would be lifted out at the tip; with the net the fish stays on until it is drawn over the hoop, and then it is landed.
    [Test]
    public void TheNetChangesOnlyTheLanding([Values(1, 2, 3)] int seed)
    {
        Angler plain = new(60, seed), netted = new(60, seed);
        netted.Sim.NetOnly = true;
        foreach (var a in new[] { plain, netted }) { a.Hook(1.6f); a.Reel = 0.8f; }
        for (int i = 0; i < 60 * 120 && plain.Sim.Fish == FishState.Hooked; i++)
        {
            plain.Run(1 / 60f); netted.Run(1 / 60f);
            if (plain.Sim.Fish != FishState.Hooked) break;
            Assert.That(netted.Sim.FishPosition, Is.EqualTo(plain.Sim.FishPosition), $"frame {i}");
            Assert.That(netted.Sim.Tension, Is.EqualTo(plain.Sim.Tension), $"frame {i}");
        }
        Assert.That(plain.Sim.Fish, Is.EqualTo(FishState.Landed), plain.Summary);
        Assert.That(netted.Sim.Fish, Is.EqualTo(FishState.Hooked), "the net on its way down: not lifted out at the tip meanwhile");
        netted.Run(4);
        Assert.That(netted.Sim.Fish, Is.EqualTo(FishState.Hooked), "the net on its way down: not lifted out at the tip meanwhile");
        // The hoop sunk a hand under the water a metre to the side: the rod swung over it leads the fish there.
        var under = new Vector3(netted.Sim.FishPosition.x, -0.15f, netted.Sim.FishPosition.z);
        var aside = Vector3.Cross(under - new Vector3(Tip.x, under.y, Tip.z), Vector3.up).normalized;
        netted.Sim.Net = under + aside;
        float from = netted.Now;
        var over = netted.Sim.Net.Value + new Vector3(0, 2.5f, 0);
        netted.Rod = t => Vector3.Lerp(Tip, over, (t - from) / 2); // the rod swung over the net in two seconds
        netted.Run(20, () => netted.Sim.Fish != FishState.Hooked);
        Assert.That(netted.Sim.Fish, Is.EqualTo(FishState.Landed), netted.Summary);
        var gap = netted.Sim.FishPosition - netted.Sim.Net.Value;
        Assert.That(new Vector2(gap.x, gap.z).magnitude, Is.LessThan(FishingSim.NetReach + 0.01f));
    }

    /// Standing still and only reeling with the net in the water and the rod held over it, a tired fish of any size is netted in fair time.
    [Test]
    public void ATiredFishIsLedIntoTheNet([Values(1.2f, 2.4f, 5f)] float kg)
    {
        var a = new Angler(60, 3);
        a.Sim.NetOnly = true;
        a.Hook(kg, 6 + 5 * kg);
        a.Reel = 0.8f;
        a.Run(180, () => a.Sim.Stamina <= 0.1f && new Vector2(a.Sim.FishPosition.x, a.Sim.FishPosition.z).magnitude < 6);
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Hooked), a.Summary);
        Assert.That(a.Sim.Stamina, Is.LessThanOrEqualTo(0.1f), "tired within three minutes: " + a.Summary);
        // The hoop a metre and a half out from the angler, to one side of where the fish lies; the rod swung over it.
        var net = new Vector3(1.4f, 0.015f, 0.6f);
        a.Sim.Net = net;
        float from = a.Now;
        a.Rod = t => Vector3.Lerp(Tip, net + new Vector3(0, 2.6f, 0), (t - from) / 1.5f);
        a.Run(30, () => a.Sim.Fish != FishState.Hooked);
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Landed), $"{kg} kg after {a.Now - from:0.0} s: {a.Summary}");
        TestContext.WriteLine($"{kg} kg netted in {a.Now - from:0.0} s");
    }

    /// The net is offered, not required: a fish of any weight that the net is never sunk for lands at the tip in the very frame it always did,
    /// and so does one for which the net was sunk and taken back again (F twice), even when it was taken back with the fish tired at the feet.
    [Test]
    public void WithoutTheNetAFishLandsAtTheTipAsBefore([Values(1.2f, 2.4f, 5f)] float kg)
    {
        Angler plain = new(60, 5), never = new(60, 5), back = new(60, 5);
        foreach (var a in new[] { plain, never, back }) { a.Hook(kg, 6 + 5 * kg); a.Reel = 0.8f; }
        float sunk = -1;
        for (int i = 0; i < 60 * 240 && plain.Sim.Fish == FishState.Hooked; i++)
        {
            foreach (var a in new[] { plain, never, back }) a.Run(1 / 60f);
            if (plain.Sim.Fish != FishState.Hooked) break;
            // F at the first frame the fish is tired: the net goes down, and a second later it is taken back.
            if (sunk < 0 && back.Sim.Stamina < 0.4f) { sunk = back.Now; back.Sim.NetOnly = true; }
            if (sunk >= 0 && back.Now - sunk > 1) back.Sim.NetOnly = false;
        }
        Assert.That(plain.Sim.Fish, Is.EqualTo(FishState.Landed), plain.Summary);
        Assert.That(never.Sim.Fish, Is.EqualTo(FishState.Landed), "never sunk: the same frame");
        Assert.That(never.Sim.FishPosition, Is.EqualTo(plain.Sim.FishPosition));
        back.Run(10, () => back.Sim.Fish != FishState.Hooked);
        Assert.That(back.Sim.Fish, Is.EqualTo(FishState.Landed), "sunk and taken back: at the tip all the same: " + back.Summary);
        var gap = back.Sim.FishPosition - back.Sim.Line[0];
        Assert.That(new Vector2(gap.x, gap.z).magnitude, Is.LessThan(3.1f), "at the tip");
    }

    /// From the moment the fish is spent (Stamina 0.1) within ten metres, where the net is offered, to in the net, for one who keeps reeling, with the hoop where Angler.NetHoop puts it
    /// (NetReach, from a hand under the eye, `stand` metres over the water) and the tip where the raised rod holds it, right over the hoop.
    [Test]
    public void TheNetTakesASpentFishSoon([Values(0f, 0.3f, 0.5f, 0.75f)] float stand, [Values(1.2f, 2.4f, 5f)] float kg)
    {
        var a = new Angler(60, 3);
        a.Sim.NetOnly = true;
        a.Hook(kg, 6 + 5 * kg);
        a.Reel = 0.8f;
        a.Run(180, () => a.Sim.Stamina <= 0.1f);
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Hooked), a.Summary);
        var feet = new Vector3(Tip.x, stand, Tip.z);
        // Reeled on until the net is offered: spent and within ten metres.
        float far = a.Now;
        a.Run(60, () => new Vector2(a.Sim.FishPosition.x - feet.x, a.Sim.FishPosition.z - feet.z).magnitude < 10 && a.Sim.Stamina <= 0.1f);
        TestContext.WriteLine($"{kg} kg: spent at {far:0.0} s, within 10 m and spent after {a.Now - far:0.0} s more");
        float spent = a.Now;
        var dir = Vector3.ProjectOnPlane(a.Sim.FishPosition - feet, Vector3.up).normalized;
        var eye = feet + Vector3.up * 1.65f;
        var hoop = NetReach.Hoop(eye + Vector3.up * NetReach.Hand.y + dir * NetReach.Hand.z, 0.015f, dir, 1.699f, out _);
        Assert.That(hoop, Is.Not.Null, "the net reaches the water");
        var butt = eye + dir * 0.32f + Vector3.down * 0.32f;
        var reach = Vector3.ProjectOnPlane(hoop.Value - butt, Vector3.up);
        var tip = butt + reach + Vector3.up * Mathf.Sqrt(Mathf.Max(0.25f, 2.6f * 2.6f - reach.sqrMagnitude));
        a.Sim.Net = hoop;
        a.Rod = t => Vector3.Lerp(Tip, tip, (t - spent) / 0.7f); // the rod goes up as the net goes in
        var trail = new System.Text.StringBuilder();
        for (int k = 0; k < 40 && a.Sim.Fish == FishState.Hooked; k++)
        {
            var g = a.Sim.FishPosition - hoop.Value;
            trail.Append($" {k}s:{new Vector2(g.x, g.z).magnitude:0.0}/{g.y:0.00}/{a.Sim.Stamina:0.00}");
            a.Run(1, () => a.Sim.Fish != FishState.Hooked);
        }
        float took = a.Now - spent;
        Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Landed), $"{kg} kg from {stand} m: {a.Summary}");
        Assert.That(took, Is.LessThanOrEqualTo(10), $"{kg} kg from {stand} m: {took:0.0} s from spent within 10 m to netted;{trail}");
    }

    /// The words under the net say to hold the button: one who never lets go of it from there on does not break the line by it, though the spent fish still has its "runs".
    [Test]
    public void HoldingTheButtonAtTheNetDoesNotBreakTheLine([Values(1.2f, 2.4f, 5f)] float kg, [Values(3f, 8f)] float from)
    {
        int seen = 0, broke = 0;
        float worst = 0, slowest = 0;
        for (int seed = 1; seed <= 20; seed++)
        {
            var a = new Angler(60, seed);
            a.Sim.NetOnly = true;
            a.Hook(kg, 6 + 5 * kg);
            a.Reel = 0.8f;
            a.Run(240, () => a.Sim.Fish != FishState.Hooked || a.Sim.Stamina <= 0.2f && a.Sim.LineLength < from + 2);
            if (a.Sim.Fish != FishState.Hooked) continue;
            seen++;
            var hoop = new Vector3(Tip.x, 0.015f, Tip.z + 1.3f);
            var tip = hoop + new Vector3(0, 2.6f, 0.4f); // the rod raised over the hoop
            a.Sim.Net = hoop;
            int k = 0;
            for (; k < 60 * 60 && a.Sim.Fish == FishState.Hooked; k++)
            {
                a.Sim.Tick(1f / 60, Vector3.Lerp(Tip, tip, k / 42f), 0, 1);
                worst = Mathf.Max(worst, a.Sim.Worn);
            }
            slowest = Mathf.Max(slowest, k / 60f);
            if (a.Saw(FishingEvent.LineBroke)) broke++;
        }
        TestContext.WriteLine($"{kg} kg from {from} m: {seen} led to the net with the button held, {broke} broke the line, worn to {worst:0.00}, in it after {slowest:0.0} s at most");
        Assert.That(seen, Is.GreaterThan(10));
        Assert.That(broke, Is.Zero);
        Assert.That(worst, Is.LessThan(0.3f), "nor does it sound and look as if it were about to");
    }

    /// A mandarin fish that lies wedged among the stones as the net goes in is not drawn out through them, nor lost as snagged on its way to the net,
    /// nor does it get its strength back and throw the hook because it is led faster than a gentle hand reels.
    [Test]
    public void AWedgedFishIsNotLedThroughTheStones([Values(0.3f, 0.8f)] float reel)
    {
        int netted = 0, snagged = 0, other = 0, seen = 0;
        float furthest = 0;
        var wedged = typeof(FishingSim).GetField("wedged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int seed = 1; seed <= 40; seed++)
        {
            var a = new Angler(60, seed);
            a.Sim.NetOnly = true;
            a.Sim.Bottom = 2;
            a.Sim.Hook(new Vector3(Tip.x, -1.7f, Tip.z + 9), 1.5f, 21, Species.Of("쏘가리").nature);
            a.Reel = 0.8f;
            a.Run(120, () => a.Sim.Fish != FishState.Hooked || a.Sim.Stamina <= 0.2f && (bool)wedged.GetValue(a.Sim));
            if (a.Sim.Fish != FishState.Hooked) continue;
            seen++;
            a.Reel = reel;
            a.Sim.Net = new Vector3(Tip.x, 0.015f, Tip.z - 0.5f);
            var hole = a.Sim.FishPosition;
            a.Run(5, () => a.Sim.Fish != FishState.Hooked || !(bool)wedged.GetValue(a.Sim) || a.Sim.Tension > 11);
            furthest = Mathf.Max(furthest, Vector3.Distance(hole, a.Sim.FishPosition));
            a.Run(60, () => a.Sim.Fish != FishState.Hooked);
            if (a.Sim.Fish == FishState.Landed) netted++; else if (a.Saw(FishingEvent.Snagged)) snagged++; else other++;
        }
        TestContext.WriteLine($"wedged mandarin, reel {reel}: {seen} seen, netted {netted}, snagged {snagged}, other {other}; out of the hole by {furthest:0.0} m under a light pull");
        Assert.That(seen, Is.GreaterThan(5));
        Assert.That(furthest, Is.LessThan(2));
        Assert.That(netted, Is.EqualTo(seen), $"snagged {snagged}, lost otherwise {other}");
    }

    /// The great fish of the game are not lost for resting the reel a minute with the spent fish at the sunk net.
    [Test]
    public void ASpentGreatFishWaitsAtTheNet([Values(Species.Old, Species.Taimen)] string kind)
    {
        for (int seed = 1; seed <= 40; seed++)
        {
            var a = new Angler(60, seed);
            a.Sim.NetOnly = true;
            a.Sim.Bottom = 2;
            a.Sim.Hook(new Vector3(Tip.x, -1, Tip.z + 9), 5, 31, Species.Of(kind).nature);
            a.Reel = 0.8f;
            a.Run(300, () => a.Sim.Stamina <= 0.2f || a.Sim.Fish != FishState.Hooked);
            Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Hooked), $"seed {seed}: spent, {a.Summary}");
            a.Sim.Net = new Vector3(Tip.x, 0.015f, Tip.z - 0.5f);
            a.Reel = 0;
            a.Run(60, () => a.Sim.Fish != FishState.Hooked);
            Assert.That(a.Sim.Fish, Is.EqualTo(FishState.Hooked).Or.EqualTo(FishState.Landed), $"seed {seed}: {a.Summary}");
        }
    }

    /// A light quick fish swims at the angler faster than the reel takes line in. Winding all the while, the slack does not throw the hook:
    /// the 0.15 kg 산천어 with the simple hand (strike, then reel whenever the tension is under 7) lands 95 of 100 at least. Let the reel go
    /// for 2.5 s with the line slack, and the hook comes out as before, also when the reel is touched in between.
    [Test]
    public void WindingTheSlackDoesNotThrowTheHook()
    {
        var trout = Species.Of("산천어");
        float kg = 0.15f, strength = trout.might + trout.pull * kg;
        int landed = 0;
        for (int seed = 1; seed <= 100; seed++)
        {
            var sim = new FishingSim(Tip, 0, seed) { Bottom = 3 };
            sim.Cast(new Vector3(2, 8, 13));
            for (int i = 0; i < 9 * 60; i++) sim.Tick(1 / 60f, Tip, 0, 0);
            if (!sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, trout.nature)) continue;
            for (int i = 0; i < 60 * 60 && sim.Fish != FishState.Taking; i++) sim.Tick(1 / 60f, Tip, 0, 0);
            for (int i = 0; i < 24; i++) sim.Tick(1 / 60f, Tip, 0, 0);
            sim.Strike();
            for (int i = 0; i < 180 * 60 && sim.Fish == FishState.Hooked; i++) sim.Tick(1 / 60f, Tip, 0, sim.Tension < 7 ? 0.95f : 0);
            if (sim.Fish == FishState.Landed) landed++;
        }
        Assert.That(landed, Is.GreaterThanOrEqualTo(95), $"{landed} of 100 landed");

        var a = new Angler(60, 2);
        a.Hook(1.2f, 12);
        bool threw = false;
        a.Sim.Happened += e => threw |= e == FishingEvent.ThrewHook;
        a.Reel = 0;
        var near = a.Sim.FishPosition + Vector3.up * 2; // the rod pushed out over the fish: the line hangs slack
        a.Rod = _ => near;
        a.Run(3.5f, () => a.Sim.Fish != FishState.Hooked);
        Assert.That(threw, Is.True, $"slack 2.5 s without winding throws the hook: {a.Summary}");

        // A touch of the reel now and then does not make good the slack; winding without a stop, the hook stays in.
        float Out(System.Func<float, bool> wind)
        {
            var b = new Angler(60, 2);
            b.Hook(1.2f, 12);
            bool off = false;
            b.Sim.Happened += e => off |= e == FishingEvent.ThrewHook;
            float t = 0;
            for (; t < 8 && !off; t += 1 / 60f) b.Sim.Tick(1 / 60f, b.Sim.FishPosition + Vector3.up * 2, 0, wind(t) ? 0.95f : 0); // the rod kept over the fish: slack all the while
            return off ? t : float.PositiveInfinity;
        }
        Assert.That(Out(t => t % 1 > 0.9f), Is.InRange(2.5f, 3), "the reel touched for 0.1 s in each second");
        Assert.That(Out(_ => true), Is.EqualTo(float.PositiveInfinity), "winding all the while");
    }

    static readonly System.Reflection.FieldInfo CapFloat = typeof(FishingSim).GetField("capFloat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

    /// The rod swung round with the float out: the line draws the float no faster than 10 m/s (review measured 5.9 m in 0.3 s for 90
    /// degrees, 33 m in 0.25 s for 180). And what else the float does is the same within 5 cm with the cap and without it: drifting on a
    /// brook's current, the lead on the bed, a strike into nothing on a taut line, the line picked up to cast again.
    [Test]
    public void TheFloatIsNotFlungByASwungRod()
    {
        foreach (float turn in new[] { 90f, 180f })
        foreach (bool capped in new[] { false, true })
        {
            CapFloat.SetValue(null, capped);
            var sim = new FishingSim(Tip, 0, 4);
            sim.Cast(new Vector3(2, 8, 13));
            for (int k = 0; k < 9 * 60; k++) sim.Tick(1 / 60f, Tip, 0, 0);
            var arm = new Vector3(0, 0, 2.6f); // the rod's length from the hands: its tip swings round on that
            float fastest = 0;
            var was = sim.FloatPosition;
            for (int k = 1; k <= 60; k++)
            {
                sim.Tick(1 / 60f, Tip - arm + Quaternion.Euler(0, turn * Mathf.Clamp01(k / 18f), 0) * arm, 0, 0);
                fastest = Mathf.Max(fastest, Vector3.Distance(sim.FloatPosition, was) * 60);
                was = sim.FloatPosition;
            }
            TestContext.WriteLine($"{turn} degrees, capped {capped}: the float at most {fastest:0.0} m/s");
            if (capped) Assert.That(fastest, Is.LessThan(10.5f), $"{turn} degrees in 0.3 s");
            else Assert.That(fastest, Is.GreaterThan(10.5f), $"without the cap it was flung: {turn} degrees, {fastest:0.0} m/s");
        }
        CapFloat.SetValue(null, true);

        float Differ(System.Func<Angler, IEnumerable<Vector3>> play)
        {
            CapFloat.SetValue(null, false);
            var without = play(new Angler(60, 6)).ToList();
            CapFloat.SetValue(null, true);
            var with = play(new Angler(60, 6)).ToList();
            return with.Zip(without, Vector3.Distance).Max();
        }
        IEnumerable<Vector3> Brook(Angler a) { a.CastAndSettle(); a.Sim.Current = new Vector3(0.8f, 0, 0.2f); for (int i = 0; i < 600; i++) { a.Run(1 / 60f); yield return a.Sim.FloatPosition; } }
        IEnumerable<Vector3> Lead(Angler _)
        {
            var sim = new FishingSim(Tip, 0, 6, ledger: true) { Floor = -2.5f };
            sim.Cast(new Vector3(-9, 6, 2));
            for (int i = 0; i < 60 * 10; i++) { sim.Hang = 0.05f; sim.Tick(1 / 60f, Tip, 0, i > 300 && i < 360 ? 0.95f : 0); yield return sim.FloatPosition; }
        }
        IEnumerable<Vector3> Strike(Angler a) { a.CastAndSettle(); a.Reel = 0.95f; a.Run(1.5f); a.Reel = 0; a.Sim.Strike(); for (int i = 0; i < 90; i++) { a.Run(1 / 60f); yield return a.Sim.FloatPosition; } }
        IEnumerable<Vector3> PickUp(Angler a)
        {
            a.CastAndSettle();
            float from = a.Now;
            a.Rod = t => Tip + new Vector3(0, 1.2f, -0.6f) * Mathf.Clamp01((t - from) / 0.5f); // the rod lifted back to cast again
            a.Reel = 4;
            for (int i = 0; i < 180; i++) { a.Run(1 / 60f); yield return a.Sim.FloatPosition; }
        }
        float brook = Differ(Brook), lead = Differ(Lead), strike = Differ(Strike), pick = Differ(PickUp);
        TestContext.WriteLine($"with the cap and without, at most: brook {brook:0.000} m, lead {lead:0.000}, strike into nothing {strike:0.000}, picked up {pick:0.000}");
        Assert.That(new[] { brook, lead, strike, pick }, Has.All.LessThan(0.05f), $"brook {brook:0.000} m, lead {lead:0.000}, strike {strike:0.000}, picked up {pick:0.000}");
    }
}
