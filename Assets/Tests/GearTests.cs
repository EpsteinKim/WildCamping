using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class GearTests
{
    /// Nothing caught, only the brown fly; a fish in a hatch shows that insect and no other, a night fish on a fly the moth. What a hatch asks for is as it was: neither new fly passes for one.
    [Test]
    public void AFishShowsWhichFlyToTie()
    {
        Assert.That(FlyBox.Known(new()), Is.EqualTo(new[] { Hatches.Patterns[0] }));
        foreach (var (on, name) in new[] { (Insect.Midge, "깔따구 파리"), (Insect.Mayfly, "하루살이 파리") })
        {
            double clock = 19;
            while (Hatches.Now(clock, Weather.At(clock).Rain) != on) clock += 24;
            var known = FlyBox.Known(new() { new Catch { kind = "붕어", hours = clock, released = true, by = "float" } });
            Assert.That(known.ConvertAll(d => FlyBox.Name(d)), Is.EqualTo(new[] { null, name }));
            Assert.That(Hatches.Matches(known[1], on), Is.True, name);
        }
        var moth = FlyBox.Known(new() { new Catch { kind = "붕어", hours = 22.5, by = "fly:0" } })[1];
        Assert.That(Hatches.Name(moth), Is.EqualTo("손수 맨 나방 파리"));
        Assert.That(Hatches.Matches(moth, Insect.None) && !Hatches.Matches(moth, Insect.Midge) && !Hatches.Matches(moth, Insect.Mayfly), Is.True, "as the brown fly");
        foreach (float size in Hatches.Sizes) foreach (float shade in new[] { Hatches.Moth, Hatches.Caddis })
            Assert.That(Hatches.Seen(new Dressing(shade, size), 1), Is.EqualTo(Hatches.Seen(new Dressing(0.35f, size), 1)), "in dull water as the brown fly of its size");
        Assert.That(Hatches.Name(new Dressing(0, 1.3f)), Is.EqualTo("손수 맨 검은 큰 파리"), "an old one keeps its name");
    }

    [TearDown] public void Clean() => Gear.Restore(null);

    /// The first fish and a strip of it: the line can be greased, once; the next step asks for more. All steps made, nothing is left, and a kept journey finds them again.
    [Test]
    public void AStepAsksForItsStuffAndWhatWasLearnt()
    {
        Gear.Restore(null);
        var bag = new List<Food> { Food.Scrap };
        int Have(Food f) => bag.FindAll(x => x == f).Count;
        var all = new List<Catch> { };
        Assert.That(Gear.With(Food.Scrap, Have, all), Is.Null, "nothing caught, nothing learnt");
        all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        Assert.That(Gear.With(Food.Scrap, Have, all)?.thing, Is.EqualTo(Gear.Thing.Line));
        Assert.That(Gear.Line(Gear.Thing.Line, _ => 0, all), Does.Contain("챙긴 물고기에서 생선 조각"));
        Gear.Made(Gear.Thing.Line);
        Assert.That((Gear.Throw(0.3f), Gear.Throw(1.5f)), Is.EqualTo((1f, 1f)), "the near throws stay as the hand knows them");
        Assert.That(Gear.Throw(1.6f), Is.EqualTo(1.045f).Within(1e-4f));
        Assert.That((Gear.Turns(0.7f), Gear.Turns(3.8f)), Is.EqualTo((1f, 4.3f)));
        bag.Add(Food.Scrap);
        Assert.That(Gear.With(Food.Scrap, Have, all), Is.Null, "five kinds for the second");
        for (int i = 0; i < 9; i++) foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) Gear.Made(t);
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 4, 3, 1, 2, 2, 3, 2, 1, 1, 2, 2, 1, 2, 1, 2, 1, 1, 1, 1, 1, 1, 6, 2, 2, 1, 1 }));
        Assert.That(Gear.Room, Is.EqualTo(20));
        Gear.Restore(new List<int> { 9, 1 });
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }), "a save from before the later things");
    }

    /// After a night's fish: two hairs and a feather make the pad, two twigs and a hair the stick for the lantern, though the rests would take the same twigs.
    [Test]
    public void TheSeatIsNotKeptWaitingByWhatIsSimpler()
    {
        Gear.Restore(null);
        var bag = new List<Food> { Food.Hair, Food.Hair, Food.Feather, Food.Twigs, Food.Twigs };
        int Have(Food f) => bag.FindAll(x => x == f).Count;
        var all = new List<Catch> { new() { kind = "붕어", kg = 0.3f, hours = 12 } };
        Assert.That(Gear.With(Food.Hair, Have, all), Is.Null);
        all.Add(new() { kind = "붕어", kg = 0.3f, hours = 22 });
        Assert.That(Gear.With(Food.Hair, Have, all)?.thing, Is.EqualTo(Gear.Thing.Seat));
        Assert.That(Gear.With(Food.Twigs, Have, all)?.thing, Is.EqualTo(Gear.Thing.Crook));
        bag.RemoveAll(f => f == Food.Hair);
        Assert.That(Gear.With(Food.Twigs, Have, all)?.thing, Is.EqualTo(Gear.Thing.Rest));
        bag.Add(Food.Coal);
        Assert.That(Gear.With(Food.Coal, Have, all)?.thing, Is.EqualTo(Gear.Thing.Lantern), "the glass is for charcoal");
    }

    /// What the notebook promises is what the reel then does, each step quicker than the last; and it is told once, at the first use.
    [Test]
    public void EachStepIsFeltAndSaysByHowMuch()
    {
        float last = Gear.Empty(0, 0);
        for (int i = 1; i <= 4; i++) { float now = Gear.Empty(i, 0); Assert.That(last - now, Is.GreaterThan(0.5f), "reel " + i); last = now; }
        for (int i = 1; i <= 2; i++) { float now = Gear.Empty(4, i); Assert.That(last - now, Is.GreaterThan(0.4f), "grip " + i); last = now; }
        var told = new List<string>();
        void Hear(string words) => told.Add(words);
        Gear.Proved += Hear;
        try
        {
            string gain = Gear.Gain(Gear.Thing.Reel);
            Gear.Made(Gear.Thing.Reel);
            float line = Gear.Usual, t = 0;
            for (; line > 1.2f; t += 0.01f) line -= Gear.Winds(t, line) * 0.01f;
            Assert.That(gain, Is.EqualTo("빈 찌 거두기 10초에서 9초"));
            Assert.That(t, Is.EqualTo(9).Within(0.25f), "as the reel then does");
            Assert.That(Gear.Used(Gear.Thing.Grip), Is.False);
            Assert.That((Gear.Used(Gear.Thing.Reel), Gear.Used(Gear.Thing.Reel)), Is.EqualTo((true, false)));
            Assert.That(told, Is.EqualTo(new[] { "손본 보람이 있다. " + gain }));
        }
        finally { Gear.Proved -= Hear; }
        foreach (Gear.Thing thing in System.Enum.GetValues(typeof(Gear.Thing)))
            for (; Gear.Next(thing) != null; Gear.Made(thing)) Assert.That((Gear.Gain(thing) != "", Gear.Name(thing) != thing.ToString()), Is.EqualTo((true, true)), thing.ToString());
        Assert.That(Gear.Now(Gear.Thing.Reel), Does.Match("^빈 찌 거두기 5초, 처음보다 [234].*초 빠름$"));
        foreach (Gear.Thing thing in System.Enum.GetValues(typeof(Gear.Thing))) if (Gear.Most(thing) > 0) Assert.That(Gear.Now(thing), Is.Not.Empty, thing.ToString());
    }

    /// Two or three plain fish a day by day: something new to be made opens on each of the first five days.
    [Test]
    public void EachOfTheFirstFiveDaysOpensSomething()
    {
        var all = new List<Catch>();
        var known = new HashSet<string>();
        for (int day = 0; day < 5; day++)
        {
            foreach (int hour in new[] { 9, 18 }) all.Add(new() { kind = "붕어", kg = 0.3f, hours = day * 24 + hour });
            int before = known.Count;
            foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing)))
                while (Gear.Next(t) is { } s && s.Learnt(all)) { known.Add(s.does); Gear.Made(t); }
            Assert.That(known.Count, Is.GreaterThan(before), $"day {day + 1}");
        }
    }

    /// Every carved lure is one of the standing four to a fish: the same depth step for step as the bought one it goes by, and the same liking for every kind at every hour.
    [Test]
    public void ACarvedLureIsBittenAsTheBoughtOne()
    {
        var seen = new HashSet<(bool, bool)>();
        for (int c = 0; c < 8; c++)
        {
            var cut = (Carving.Cut)c;
            var (wooden, other) = Carving.Rule(cut);
            foreach (var marks in new[] { Carving.Cut.Bars, Carving.Cut.Spots, Carving.Cut.Net }) Assert.That(Carving.Rule(cut | marks), Is.EqualTo((wooden, other)), "nor are its marks");
            seen.Add((wooden, other));
            Assert.That(wooden, Is.Not.EqualTo(cut.Has(Carving.Cut.Weighted)));
            Assert.That(Carving.Rule(cut ^ Carving.Cut.Stout), Is.EqualTo((wooden, other)), "its form is nothing to a fish");
        }
        Assert.That(seen.Count, Is.EqualTo(4));
        // The four that stand: the minnow plain and silvered, the spoon plain and blackened.
        foreach (var (cut, wooden, other) in new[] { (Carving.Cut.Dark, true, false), (Carving.Cut.Slim, true, true), (Carving.Cut.Weighted, false, false), (Carving.Cut.Weighted | Carving.Cut.Dark, false, true) })
        {
            var rule = Carving.Rule(cut);
            UnityEngine.Vector3 tip = new(0, 2, 0);
            FishingSim own = new(tip, 0, 3, true, rule.wooden) { Floor = -4 }, bought = new(tip, 0, 3, true, wooden) { Floor = -4 };
            foreach (var sim in new[] { own, bought }) sim.Cast(new UnityEngine.Vector3(0, 6, 9));
            for (int i = 0; i < 900; i++)
            {
                float reel = i < 300 || i % 200 < 60 ? 0 : 0.8f;
                own.Tick(1 / 60f, tip, 0, reel); bought.Tick(1 / 60f, tip, 0, reel);
                Assert.That(own.FloatPosition, Is.EqualTo(bought.FloatPosition));
                float deep = -own.FloatPosition.y;
                Assert.That(Appetite.ForLure(19, deep, false), Is.EqualTo(Appetite.ForLure(19, -bought.FloatPosition.y, false)));
            }
            foreach (var kind in new[] { "무지개송어", "산천어", "열목어", Species.Taimen, "쏘가리", "곤들매기" })
                for (int hour = 0; hour < 24; hour++)
                    foreach (float cloud in new[] { 0, 0.9f })
                        Assert.That(Retrieve.LureLiking(kind, rule.wooden, hour, cloud, rule.other), Is.EqualTo(Retrieve.LureLiking(kind, wooden, hour, cloud, other)));
        }
    }

    [Test]
    public void ALureIsWhittledChoiceByChoice()
    {
        var work = new Carving.Work(Carving.Cut.Hair);
        void Do() { for (int i = 0; i < 1000 && !work.Choosing && !work.Made; i++) work.Tick(0.05f); }
        work.Tick(60);
        Assert.That(work.Step, Is.EqualTo(Carving.Step.Shape), "it waits to be told");
        work.Turn(); work.Turn(); work.Turn(); work.Next(); work.Turn(); Do();
        Assert.That(work.Step, Is.EqualTo(Carving.Step.Weight));
        work.Next();
        Assert.That(work.Step, Is.EqualTo(Carving.Step.Colour), "left light there is nothing to put in");
        work.Turn(); work.Next(); Do();
        Assert.That((work.Made, work.Cut), Is.EqualTo((true, Carving.Cut.Stout | Carving.Cut.Dark | Carving.Cut.Hair)));
        for (int i = 0; i < 100; i++) work.Tick(0.05f);
        Assert.That(work.Step, Is.EqualTo(Carving.Step.Done));
    }

    /// Marks go on one that is made: nothing else of it changes, a save keeps them, and they are drawn from the tail on over a paint that stays.
    [Test]
    public void MarksAreOnlyForTheEye()
    {
        const Carving.Cut Pale = Carving.Cut.Stout | Carving.Cut.Hair;
        var work = Carving.Work.On(Pale);
        var met = new List<Carving.Cut>();
        for (int i = 0; i < 4; i++) { met.Add(work.Cut); Assert.That(work.Made, Is.False); Assert.That(PadMap.Words(work.Says, PadFamily.Xbox), Does.Not.Match("Tab|휠|E  ")); work.Tick(60); work.Turn(); }
        Assert.That(met, Is.EqualTo(new[] { Pale | Carving.Cut.Bars, Pale | Carving.Cut.Spots, Pale | Carving.Cut.Net, Pale | Carving.Cut.Bars }));
        work.Next();
        Assert.That(work.Step, Is.EqualTo(Carving.Step.Draw));
        for (int i = 0; i < 1000 && !work.Made; i++) work.Tick(0.05f);
        Assert.That((work.Step, work.Cut), Is.EqualTo((Carving.Step.Seen, Pale | Carving.Cut.Spots)));
        Carving.Restore(new() { (int)work.Cut });
        Assert.That(Carving.Name(Carving.All[0]), Is.EqualTo("희고 통통한 뜨는 점무늬 루어"));
        Carving.All.Clear();

        const int Wide = 128;
        var wood = new UnityEngine.Color32[Wide * Wide]; var layers = new UnityEngine.Color32[Wide * Wide];
        for (int i = 0; i < wood.Length; i++) (wood[i], layers[i]) = (new(200, 170, 130, 255), new(255, 255, 0, 0));
        foreach (var marks in new[] { Carving.Cut.Bars, Carving.Cut.Spots, Carving.Cut.Net })
            foreach (var dark in new[] { Carving.Cut.Slim, Carving.Cut.Dark })
            {
                var plain = Carving.Painted(wood, layers, Wide, dark, 0); var made = Carving.Painted(wood, layers, Wide, dark | marks, 0);
                var on = Enumerable.Range(0, made.Length).Where(i => System.Math.Abs(made[i].g - plain[i].g) > 40).ToList();
                Assert.That(on.Count / (0.78f * Wide * Wide / 2), Is.InRange(0.04f, 0.4f), $"{dark} {marks}");
                Assert.That(on.All(i => i / Wide >= Wide / 2 && i % Wide is > 18 and < 100), Is.True, "on the skin, the head left free");
            }
    }

    /// Left alone, whatever happens meanwhile, it waits; until the hooks are on it all goes back into the pouch, and says so.
    [Test]
    public void WhittlingBrokenOffGivesBackWhatItTook()
    {
        foreach (int until in new[] { 0, 1, 2, 3, 4, 5, 6 })
        {
            var work = new Carving.Work(0);
            work.Next(); // stout or slim: carves
            for (int i = 0; (int)work.Step < until && i < 1000; i++) { if (work.Step == Carving.Step.Weight && !work.Cut.HasFlag(Carving.Cut.Weighted)) work.Turn(); work.Next(); work.Tick(0.1f); }
            if (until > 0) Assert.That((int)work.Step, Is.EqualTo(until));
            Assert.That(work.Made, Is.False);
            Assert.That(work.Says, Does.Contain("Tab  그만두기"));
            var step = work.Step; work.Turn(); if (!work.Choosing) work.Next();
            Assert.That(work.Step, Is.EqualTo(step), "a stray key does not hurry the hands");
            Assert.That(PadMap.Words(work.Says, PadFamily.Xbox), Does.Not.Match("Tab|휠|E  "), "every key has its pad button");
            if (work.Choosing) { work.Tick(3600); Assert.That(work.Step, Is.EqualTo(step), "it waits for one who walked off"); }
        }
        var done = new Carving.Work(0);
        for (int i = 0; i < 1000 && !done.Made; i++) { done.Next(); done.Tick(0.1f); }
        Assert.That(done.Says, Does.Not.Contain("Tab"), "a lure cannot be put back as twigs");
        Assert.That((Carving.Enough(0), Carving.Enough(1), Carving.Enough(2)), Is.EqualTo((false, false, true)), "the last spare stays");
    }

    [Test]
    public void TheTailIsNeverLargerThanTheLure()
    {
        Assert.That(Carving.Tail(false, 0.038f, 0.077f), Is.EqualTo((0.0112f, 0.042f)));
        Assert.That(Carving.Tail(true, 0.038f, 0.077f), Is.EqualTo((0.0176f, 0.037f)));
        Assert.That(Carving.Tail(true, 0.009f, 0.02f), Is.EqualTo((0.009f, 0.02f)), "near it is as tied");
    }

    [Test]
    public void TheNotebookKeepsWhatACarvedLureCaught()
    {
        Carving.Restore(null); // a save from before
        Assert.That(Carving.All, Is.Empty);
        Carving.Restore(new() { 0, 7 });
        List<Catch> all = new() { new() { kind = "산천어", kg = 0.4f, by = "lure:1" }, new() { kind = "열목어", kg = 1.24f, by = "lure:1" }, new() { kind = "산천어", kg = 0.3f, by = "lure:1" }, new() { kind = "쏘가리", kg = 2, by = "lure" }, new() { kind = "붕어", by = null } };
        Assert.That(Beats.Way(all[0].by), Is.EqualTo("lure"));
        Assert.That(Carving.Of(1, all).Count, Is.EqualTo(3));
        Assert.That(Carving.Line(0, all), Is.EqualTo("희고 날씬한 뜨는 루어. 아직 문 물고기가 없다."));
        Assert.That(Carving.Line(1, all), Is.EqualTo("검고 통통한 가라앉는 루어. 산천어 2마리, 열목어 1마리. 가장 큰 놈은 1.2 kg."));
        Carving.Lose(1);
        Assert.That((Carving.There(0), Carving.There(1), Carving.There(2)), Is.EqualTo((true, false, false)));
        Assert.That(Carving.Kept(), Is.EqualTo(new[] { 0, 23 }));
        Assert.That(Carving.Line(1, all), Does.Contain("물에 잃었다"));
        Carving.All.Clear();
    }

    [Test]
    public void TheWallWarmsAsItSays()
    {
        Assert.That(FireSim.Warms(0, 45), Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(FireSim.Warms(0, 22.5f, true), Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(FireSim.Warms(0, 99, true), Is.EqualTo(0.65f).Within(1e-4f));
        Assert.That(FireSim.Warms(0.8f, 9, true), Is.EqualTo(0.8f), "it takes nothing away");
    }

    /// Feathers and hair laid into the box are counted, spent and kept with the rest; the pouch's other finds are not taken.
    [Test]
    public void TheBoxTakesFeathersAndHair()
    {
        Stuff.Restore(null);
        Stuff.Put(Food.Feather, 3); Stuff.Put(Food.Hair, 2); Stuff.Put(Food.Cord);
        var kept = Stuff.Kept(new Food[0]);
        Stuff.Restore(null);
        Assert.That(Stuff.Have(Food.Feather), Is.Zero);
        Stuff.Restore(kept);
        Assert.That(Stuff.Spend(Food.Hair), Is.True);
        Assert.That((Stuff.Have(Food.Feather), Stuff.Have(Food.Hair), Stuff.Have(Food.Cord), Stuff.Have(Food.Twigs)), Is.EqualTo((3, 1, 1, 0)));
        Assert.That(Stuff.Takes(Food.Twigs), Is.False);
        Stuff.Restore(null);
    }
}
