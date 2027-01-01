using NUnit.Framework;

public class GoalTests
{
    static string Next(Goals.Now s)
    {
        var goal = Goals.Next(s);
        Assert.That(goal.keys, Is.Not.Empty, goal.key + " says how it is done");
        return goal.key;
    }

    /// Sunk, seconds: as measured of a trout, a crucian that lifts it and a catfish (WalkCheck.FloatNow).
    [TestCase(false, 0f, 0.04f, 0.2f, false), TestCase(false, 0f, 0.06f, 0.28f, true), TestCase(false, 0.2f, 0f, 0.3f, false), TestCase(false, 0.5f, 0f, 0.7f, true), TestCase(false, 0f, 0.04f, 1.1f, true), TestCase(true, 0f, 0f, 0f, true)]
    public void NowIsSaidOnceTheFloatHasGone(bool ledger, float raised, float sunk, float since, bool now) => Assert.That(Bout.Gone(ledger, raised, sunk, since), Is.EqualTo(now));

    /// The first time with the willow trap: laid in the evening, carried on into the dusk, lifted by day; never while a line is out.
    [Test]
    public void TheTrapIsLaidInTheEveningAndLiftedByDay()
    {
        var s = new Goals.Now { fish = 1, ate = true, bait = true, trap = 1 };
        Assert.That((Next(s), Goals.Next(s).where, Goals.Next(s).keys), Is.EqualTo(("trap", Goals.Trap, "모닥불 곁의 통발을 보고 F  들기")));
        s.afloat = true; Assert.That(Next(s), Is.Not.EqualTo("trap"));
        (s.afloat, s.night) = (false, true); Assert.That(Next(s), Is.EqualTo("dark"));
        s.trap = 2; Assert.That(Next(s), Is.EqualTo("trap"), "it is in the arms");
        s.trap = 3; Assert.That(Next(s), Is.EqualTo("dark"));
        s.night = false; Assert.That(Goals.Next(s).words, Does.Contain("걷기"));
    }

    /// After the brook's first fish the fall, from five the drowned wood, then the boat: by day and on foot, and not once one has been there.
    [Test]
    public void TheFallAndTheDrownedWoodAreGoals()
    {
        var s = new Goals.Now { cast = true, fish = 2, ate = true, bait = true, rod = true, falls = true, wood = true };
        Assert.That(Next(s), Is.EqualTo("stream"));
        s.stream = 1;
        Assert.That((Next(s), Goals.Next(s).where), Is.EqualTo(("falls", "폭포")));
        s.aboard = true; Assert.That(Next(s), Is.EqualTo("boat out")); s.aboard = false;
        s.falls = false; Assert.That(Goals.Done("falls", s), Is.True);
        Assert.That((Next(s), Goals.Next(s).where), Is.EqualTo(("wood", "잠긴 나무")));
        s.night = true; Assert.That(Next(s), Is.Not.EqualTo("wood")); s.night = false;
        s.wood = false; Assert.That(Next(s), Is.EqualTo("boat"));
    }

    /// With nothing in the bag the trader's line says to bring a fish; and a fish kept after supper is for the trader too.
    [Test]
    public void WhatTheTraderTakesIsSaid()
    {
        var s = new Goals.Now { fish = 1, ate = true, trader = true };
        Assert.That(Goals.Next(s).keys, Does.StartWith("물고기를 한 마리 챙겨").And.Contain("세 시"));
        s.bag = true; Assert.That(Goals.Next(s).keys, Does.StartWith("야영지 물가").And.Contain("세 시"));
        Assert.That(Goals.Next(new Goals.Now { held = true }).keys, Does.Not.Contain("상인"));
        Assert.That(Goals.Next(new Goals.Now { held = true, ate = true }).keys, Does.Contain("아침에 오는 상인"));
    }

    /// On its first morning the trader's boat goes before the errands, not before a line that is out or the brook's first fish; from the boat one is led back.
    [Test]
    public void TheTradersFirstVisitStandsInTheCorner()
    {
        var s = new Goals.Now { fish = 1, ate = true, trader = true };
        Assert.That((Next(s), Goals.Next(s).where), Is.EqualTo(("trader", Goals.Trader)));
        s.afloat = true; Assert.That(Next(s), Is.Not.EqualTo("trader"));
        (s.afloat, s.brook, s.rod) = (false, true, true); Assert.That(Next(s), Is.Not.EqualTo("trader"));
        (s.brook, s.aboard, s.boat) = (false, true, true); Assert.That(Goals.Next(s).keys, Does.Contain("내리기"));
        Assert.That(Goals.Named("호수에서 종소리가 난다. 상인의 배가 야영지 물가에 닿았다"), Is.EqualTo(Goals.Trader));
    }

    [Test]
    public void ANewcomerIsLedFromTheFirstCastToTheFireAndTheBrook()
    {
        var s = new Goals.Now { ground = "섬 둘레" };
        Assert.That(Next(s), Is.EqualTo("cast"));
        Assert.That(Goals.Next(s).keys, Does.Contain("왼쪽 버튼"));
        s.away = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("걷기").And.Not.Contain("왼쪽 버튼"), "nobody is told to throw at the tent");
        s.dry = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("오른쪽 버튼").And.Contain("물가까지"), "nor to watch a float on the grass");
        (s.away, s.dry) = (false, false);
        s.cast = true;
        Assert.That(Next(s), Is.EqualTo("first"));
        Assert.That(Goals.Next(s).keys, Does.Contain("던지기"), "the line is in: it has to go out again");
        s.afloat = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("기다리고"));
        s.shallow = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("얕아"));
        s.shallow = false;
        (s.fish, s.kinds, s.bag) = (1, 1, true);
        Assert.That(Next(s), Is.EqualTo("log"));
        s.bare = true;
        Assert.That(Next(s), Is.EqualTo("chop"), "nobody is sent to an empty pile");
        (s.bare, s.log) = (false, true);
        Assert.That(Next(s), Is.EqualTo("fire"));
        s.lit = true;
        Assert.That(Next(s), Is.EqualTo("cook"));
        string before = Goals.Next(s).words;
        s.roasting = true;
        Assert.That(Goals.Next(s).words, Is.Not.EqualTo(before), "over the fire it says when and how to eat");
        (s.ate, s.bag, s.roasting) = (true, false, false);
        Assert.That(Next(s), Is.EqualTo("bait"));
        Assert.That(Goals.Next(s).where, Is.EqualTo(Goals.Bait));
        s.worm = true;
        Assert.That(Next(s), Is.EqualTo("bait"), "in the pouch it catches nothing yet");
        Assert.That(Goals.Next(s).keys, Does.Contain("Tab"));
        Assert.That(Goals.Next(s).where, Is.Empty);
        (s.worm, s.baited, s.afloat) = (false, true, false);
        Assert.That(Goals.Next(s).where, Is.EqualTo(Goals.Bank));
        Assert.That(Goals.Next(s).keys, Does.Contain("던지기"));
        s.afloat = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("채기"), "the float is watched before anything else is asked");
        (s.baited, s.bait) = (false, true);
        Assert.That(Next(s), Is.EqualTo("rod"));
        s.rod = true;
        Assert.That(Next(s), Is.EqualTo("stream"));
        s.stream = 1;
        Assert.That(Next(s), Is.EqualTo("boat"));
        s.boat = true;
        Assert.That(Goals.Next(s).words, Does.Contain("1 / 14"));
        Assert.That(Goals.Next(s).keys, Does.Contain("섬 둘레"));
        s.kinds = Goals.Kinds;
        Assert.That(Next(s), Is.EqualTo("ground"), "there is always a next thing");
    }

    [Test]
    public void ALostLureComesOutOfThePocketWhileOneIsLeftAndThenFromTheCamp()
    {
        var s = new Goals.Now { lost = true, spares = 1 };
        Assert.That(Next(s), Is.EqualTo("spare"));
        Assert.That(Goals.Next(s).where, Is.Empty, "nobody is sent away for it");
        s.spares = 0;
        Assert.That(Goals.Next(s).where, Is.EqualTo(Goals.Rest));
    }

    [Test]
    public void WithTheBrookToFishEveryRodAtTheLakeIsWoundInAndSentThere()
    {
        foreach (int way in new[] { 0, 1, 2 })
            foreach (bool shallow in new[] { false, true })
            {
                var s = new Goals.Now { fish = 1, ate = true, bait = true, rod = true, afloat = true, shallow = shallow, way = way };
                Assert.That(Next(s), Is.EqualTo("stream"));
                Assert.That(Goals.Next(s).keys, Does.Contain("감은 뒤, 개울로").And.Not.Contain("던지기"));
                s.took = true;
                Assert.That(Goals.Next(s).keys, Does.Not.Contain("개울로"), "a fish at the hook is struck first");
                (s.took, s.brook, s.shallow) = (false, true, false);
                Assert.That(Goals.Next(s).keys, Does.Not.Contain("호수"));
            }
    }

    [Test]
    public void TheNightGoesBeforeWhatIsStillNewAndIsOnlyAskedForOnce()
    {
        var s = new Goals.Now { fish = 1, night = true };
        Assert.That(Next(s), Is.EqualTo("dark"));
        Assert.That(Goals.Next(s).where, Is.EqualTo(Goals.Lamp), "first where the lantern stands");
        s.afloat = true;
        Assert.That(Goals.Next(s).keys, Does.Not.Contain("등불"), "one thing at a time: the line is in the water");
        s.afloat = false;
        s.lamp = 1;
        Assert.That(Goals.Next(s).where, Is.EqualTo(Goals.Bank));
        s.lamp = 2;
        Assert.That(Goals.Next(s).keys, Does.Contain("던지기"), "set down already, it is not asked for again");
        s.dark = 1;
        Assert.That(Next(s), Is.EqualTo("sleep"));
        Assert.That(Goals.Next(s).keys, Does.StartWith("등불을 들고"), "the way back is dark without it");
        s.slept = true;
        Assert.That(Next(s), Is.EqualTo("late"), "worms are looked for by day");
        s.night = false;
        Assert.That(Next(s), Is.EqualTo("bait"));
        Assert.That(Goals.Done("dark", s) && Goals.Done("sleep", s) && !Goals.Done("bait", s) && !Goals.Done(null, s));
    }

    /// Whoever sits by the lake at night with the rod on its rest is not told to walk to the brook.
    [Test]
    public void TheCornerGoesWithWhatOneDoes()
    {
        var s = new Goals.Now { fish = 2, dark = 1, ate = true, slept = true, bait = true, rod = true, night = true, lamp = 2, afloat = true, waits = true, beside = true };
        Assert.That(Next(s), Is.EqualTo("wait"));
        Assert.That(Goals.Next(s).words + Goals.Next(s).keys, Does.Contain("방울").And.Not.Contain("개울"));
        s.beside = false;
        Assert.That(Next(s), Is.EqualTo("late"));
        s.waits = s.afloat = false;
        Assert.That(Goals.Next(s).keys, Does.Contain("던지기"));
        (s.lamp, s.camp) = (0, true);
        Assert.That((Goals.Next(s).where, Goals.Next(s).keys.Contains("침낭")), Is.EqualTo((Goals.Lamp, true)));
        (s.away, s.camp) = (true, false);
        Assert.That(Next(s), Is.EqualTo("stream"), "on the way there already");
        (s.away, s.night) = (false, false);
        Assert.That(Next(s), Is.EqualTo("stream"), "by day the brook is what is new");
        s.night = s.back = true; s.wish = "본 자리에서 꿀럭이던 놈 노리기";
        Assert.That(Next(s), Is.EqualTo("back"));
        (s.slept, s.dark, s.back, s.afloat) = (false, 1, false, true);
        Assert.That(Goals.Next(s).key + Goals.Next(s).keys, Does.StartWith("sleep").And.Not.Contain("침낭"), "first the line that is out");
    }

    /// A plan names its rod in words of its own; the corner says which one that is and where it hangs.
    [Test]
    public void ThePlanSaysWhichRodToTake()
    {
        var s = new Goals.Now { cast = true, fish = 3, ate = true, bait = true, rod = true, stream = 1, boat = true, slept = true, wish = "개울 굽이에서 님프로 한 마리" };
        Assert.That(Goals.Next(s).keys, Does.Contain("야영지 받침에서 플라이"));
        s.way = 1;
        Assert.That(Goals.Next(s).keys, Does.Contain("휠  님프(가라앉는"));
        s.nymph = true;
        Assert.That(Goals.Next(s).keys, Does.StartWith("N  오늘"));
        (s.wish, s.floats) = ("호숫가에서 찌로 한 마리", true);
        Assert.That(Goals.Next(s).keys, Does.StartWith("Q  찌낚싯대"));
        s.wish = "호숫가에서 한 마리";
        Assert.That(Goals.Next(s).keys, Does.StartWith("N  오늘"));
    }

    [Test]
    public void OneNewThingAtATime()
    {
        Assert.That(Pace.May("notebook", 20, false) || Pace.May("craft Rest", 119, false) || Pace.May("lie-Rock", 300, true) || Pace.May("worms out", 60, false) || Pace.May("rain water", 300, true), Is.False);
        Assert.That(Pace.May("notebook", 120, false) && Pace.May("fed", 0, true) && Pace.May("float", 0, false) && Pace.May("sign 메기", 0, true) && Pace.May("open dark", 0, true), Is.True, "what the moment asks for does not wait");
    }

    [Test]
    public void AFishOnTheLineOrInTheHandsGoesBeforeEverything()
    {
        var s = new Goals.Now { cast = true, fight = true, night = true };
        Assert.That(Next(s), Is.EqualTo("fight"));
        // Counted as soon as it is landed: what comes after the first fish is not asked for while it still hangs there.
        (s.fight, s.held, s.fish) = (false, true, 1);
        Assert.That(Next(s), Is.EqualTo("held"));
        Assert.That(Goals.Done("fight", s) || Goals.Done("held", s), Is.False, "nothing to tick off");
        s.held = false;
        Assert.That(Next(s), Is.EqualTo("dark"));
    }

    [Test]
    public void NightDoesNotCallOneBackFromTheBrookBeforeItsFirstFish()
    {
        var s = new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, night = true };
        Assert.That(Next(s), Is.EqualTo("stream"));
        Assert.That(Goals.Next(s).keys, Does.Not.Contain("Shift"), "there already: how to fish, not how to come");
        s.brook = false;
        Assert.That(Next(s), Is.EqualTo("dark"), "still on the way");
        (s.brook, s.stream) = (true, 1);
        Assert.That(Next(s), Is.EqualTo("dark"));
    }

    [Test]
    public void AFightIsToldAsItGoesUntilItIsDoneRight()
    {
        var bout = new Bout();
        Bout.Act now = default;
        void Go(float seconds, bool slips, bool winds, bool loose = false, bool near = false, bool novice = false, float worn = 0) { for (float t = 0; t < seconds; t += 0.02f) now = bout.Tick(0.02f, true, slips, winds, loose, near, novice, worn); }
        void Over() => bout.Tick(0.02f, false, false, false, false, false, false, 0);
        Go(1, false, false);
        Assert.That(now, Is.EqualTo(Bout.Act.None), "the strike has words of its own");
        Go(0.5f, true, true);
        Assert.That(now, Is.EqualTo(Bout.Act.Let));
        Go(0.3f, true, false);
        Assert.That(now, Is.EqualTo(Bout.Act.Stay));
        Go(1, true, false); Go(0.7f, false, false);
        Assert.That((now, bout.let), Is.EqualTo((Bout.Act.Again, 1)));
        Go(1.6f, false, true);
        Assert.That((now, bout.wound), Is.EqualTo((Bout.Act.None, 1)), "wound when it had stopped");
        var brief = new Bout();
        void Brief(float seconds, bool slips, bool winds) { for (float t = 0; t < seconds; t += 0.02f) now = brief.Tick(0.02f, true, slips, winds, false, false, false, 0); }
        Brief(0.5f, true, false); Brief(0.8f, false, false);
        Assert.That(now, Is.EqualTo(Bout.Act.Stay), "a short run: its word stands until it is read");
        Brief(0.1f, false, true);
        Assert.That(now, Is.EqualTo(Bout.Act.Again), "not over a hand that winds again");
        Brief(1.2f, false, true);
        Assert.That(now, Is.EqualTo(Bout.Act.Again), "that one too");
        Brief(0.5f, false, true);
        Assert.That(now, Is.EqualTo(Bout.Act.None));
        Brief(0.5f, true, true); Brief(0.8f, false, true);
        Assert.That(now, Is.EqualTo(Bout.Act.Let), "wound on through a short run: one word, not two");
        Brief(0.1f, false, false);
        Assert.That(now, Is.EqualTo(Bout.Act.Stay));
        Go(1, false, false, true);
        Assert.That(now, Is.EqualTo(Bout.Act.Slack));
        Go(1.6f, false, true, near: true);
        Assert.That(now, Is.EqualTo(Bout.Act.Lift));
        for (int i = 0; i < 2; i++) { Go(1.5f, true, false); Go(1.5f, false, true); }
        Over();
        Go(6, false, false);
        Assert.That((now, bout.let, bout.wound), Is.EqualTo((Bout.Act.None, 3, 3)), "learnt: no more words");
        Go(1, true, true);
        Assert.That(now, Is.EqualTo(Bout.Act.None));
        Go(0.1f, true, true, worn: 0.4f);
        Assert.That(now, Is.EqualTo(Bout.Act.Break), "what is about to lose the fish is said always");
        Go(2, false, false, true);
        Assert.That(now, Is.EqualTo(Bout.Act.Slack));
        Over();
        Go(6, false, false, novice: true);
        Assert.That(now, Is.EqualTo(Bout.Act.Wind), "before the first fish always");
    }

    [Test]
    public void AFlyCastIsToldUntilItIsLetGoInTime()
    {
        var stroke = new Stroke();
        Stroke.Act now = default;
        Stroke.Why Cast(float held, float ripeAt, float loaded, float ahead, bool wet = true)
        {
            for (float t = 0; t < held; t += 0.02f) now = stroke.Tick(0.02f, true, true, t > ripeAt, 0.8f, 0, 1, 5, false, 9, out _);
            stroke.Tick(0.02f, false, true, false, loaded, 0, 1, 5, false, 9, out _);
            stroke.Tick(0.02f, false, false, false, loaded, ahead, 0.7f, 9, wet, 9, out var fell);
            return fell;
        }
        Assert.That((Cast(0.4f, 1.2f, 0, 3), now), Is.EqualTo((Stroke.Why.Early, Stroke.Act.Wait)));
        Assert.That((Cast(1.5f, 1.2f, 1, 9), now, stroke.good), Is.EqualTo((Stroke.Why.None, Stroke.Act.Loose, 1)));
        Assert.That(Cast(1.9f, 1.2f, 0.1f, 4), Is.EqualTo(Stroke.Why.Late));
        Assert.That(Cast(1.9f, 1.2f, 1, 4), Is.EqualTo(Stroke.Why.Late), "the line sank behind");
        Assert.That(Cast(2.5f, 9, 0.1f, 4), Is.EqualTo(Stroke.Why.Hasty));
        for (int i = 0; i < 40; i++) now = stroke.Tick(0.02f, false, true, false, 1, 5, 0.9f, 7, false, 9, out _);
        Assert.That((now, stroke.Tick(0.02f, false, true, false, 1, 5, 0.9f, 10, false, 9, out _)), Is.EqualTo((Stroke.Act.Again, Stroke.Act.Rest)));
        Assert.That(Cast(1.5f, 1.2f, 1, 9, false), Is.EqualTo(Stroke.Why.Land));
        Assert.That(Cast(1, 1.2f, 0, 6.5f), Is.EqualTo(Stroke.Why.Early));
        Assert.That(Cast(1, 1.2f, 0, 9), Is.EqualTo(Stroke.Why.None), "early, but it went out well enough");
        Cast(1.5f, 1.2f, 1, 9); Cast(1.5f, 1.2f, 1, 9);
        Assert.That((Cast(0.4f, 1.2f, 0, 3), now), Is.EqualTo((Stroke.Why.None, Stroke.Act.None)), "learnt, and said twice already");
        Assert.That((Cast(0.4f, 1.2f, 0, 3), Cast(0.4f, 1.2f, 0, 3)), Is.EqualTo((Stroke.Why.None, Stroke.Why.Early)), "the third running");
        stroke = new Stroke();
        Assert.That(Cast(0.4f, 1.2f, 0, 2, false), Is.EqualTo(Stroke.Why.Early), "in a heap on the bank at one's feet: the stroke, not the way one looked");
        stroke = new Stroke();
        Assert.That((Cast(3, 9, 0.1f, 4), now), Is.EqualTo((Stroke.Why.Hasty, Stroke.Act.Wait)), "not said to lie straight before it does");
        Assert.That((Cast(5, 9, 0.1f, 4), now), Is.EqualTo((Stroke.Why.Late, Stroke.Act.Limp)), "held on and on: not told to be slower");
        Assert.That((Cast(3, 1.2f, 0.1f, 4), now), Is.EqualTo((Stroke.Why.Late, Stroke.Act.Limp)), "it lay straight and sank");
    }

    [Test]
    public void TheCornerSpeaksOfTheRodInTheHand()
    {
        string Keys(Goals.Now s) => Goals.Next(s).keys;
        Assert.That(Goals.Next(new Goals.Now { way = 2 }).words, Does.Contain("루어"));
        foreach (bool running in new[] { false, true })
        {
            var lure = new Goals.Now { cast = true, afloat = true, way = 2, brook = running };
            Assert.That(Keys(lure), Does.Contain("감").And.Not.Contain("채기"), "one button, one meaning at a time");
            lure.shallow = true;
            Assert.That(Keys(lure), Does.Contain("얕아"), "as the line of words says");
            lure.took = true;
            Assert.That(Keys(lure), Does.Contain("채기").And.Not.Contain("톡톡"));
        }
        Assert.That(Keys(new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, afloat = true, way = 2, stuck = true }), Does.StartWith("감지 말고"), "as the line of words says");
        Assert.That(Keys(new Goals.Now { fish = 1, ate = true, bait = true, rod = true, afloat = true, way = 2, stuck = true, weed = true }), Does.StartWith("오른쪽 버튼"), "weed is torn out by winding");
        Assert.That(Keys(new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, afloat = true, way = 2 }), Does.Contain("톡톡"), "the brook's trout take a darting lure only");
        Assert.That(Keys(new Goals.Now { cast = true, afloat = true, way = 1 }), Does.Contain("파리가 사라지면"));
        Assert.That(Keys(new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, way = 1, match = "검은 깔따구 파리" }), Does.Contain("휠  검은 깔따구").And.Not.Contain("던지기"), "nothing takes another in a hatch");
        Assert.That(Keys(new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, afloat = true, way = 1, match = "검은 깔따구 파리" }), Does.Contain("오른쪽 버튼").And.Contain("휠로 검은 깔따구"));
        Assert.That(Keys(new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, casts = true, way = 2 }), Does.StartWith("왼쪽 버튼"), "nobody is told where to stand in the middle of a throw");
        var brook = new Goals.Now { fish = 1, ate = true, bait = true, rod = true, brook = true, way = 1 };
        Assert.That(Keys(brook), Does.Contain("하나, 둘"));
        brook.post = true;
        Assert.That(Keys(brook), Does.Contain("설 자리").And.Not.Contain("왼쪽 버튼"), "first to where one stands");
        (brook.post, brook.marked) = (false, true);
        foreach (int way in new[] { 0, 1, 2 }) { brook.way = way; Assert.That(Keys(brook), Does.StartWith("'던질 곳'")); }
        brook.way = 1;
        (brook.afloat, brook.nymph) = (true, true);
        Assert.That(Keys(brook), Does.Contain("털뭉치"));
    }

    [Test]
    public void WithoutTheGoalInTheCornerTheHearthIsSpokenOf()
    {
        var s = new Goals.Now { fish = 1, bag = true, hearth = true };
        string At(bool alone = true) => Goals.Beside(s, Goals.Next(s).key, alone).key;
        Assert.That(At(false), Is.Null, "the corner says it");
        Assert.That(At(), Is.EqualTo("wood here"));
        s.log = true;
        Assert.That(At(), Is.Null, "it is in the hand, which has words of its own");
        s.laid = true;
        Assert.That(At(), Is.EqualTo("light here"));
        s.lit = true;
        Assert.That(At(), Is.EqualTo("cook here"));
        s.roasting = true;
        Assert.That(At(), Is.Null);
        s = new Goals.Now { fish = 1, ate = true, bait = true, rod = true, riffle = true };
        Assert.That((At(false), Goals.Next(s).keys), Is.EqualTo(("shallow 개울", "물을 거슬러 깊은 웅덩이까지 올라가기")));
        s = new Goals.Now { fish = 1, ate = true, bait = true, rod = true, nearing = true };
        Assert.That(At(false), Is.EqualTo("to 개울"));
        Assert.That(Goals.Named(Goals.Beside(s, "stream", false).words), Is.EqualTo(Goals.Stream));
        Assert.That(Goals.Beside(s, "bait", false).key, Is.Null, "not on the way there");
        (s.nearing, s.brook) = (false, true);
        Assert.That(At(false), Is.EqualTo("at 개울"));
    }

    [Test]
    public void BeforeOneLeavesForTheBrookTheRodForItIsNamed()
    {
        var s = new Goals.Now { fish = 1, ate = true, bait = true, camp = true };
        (string key, string words) At(bool alone) => Goals.Beside(s, Goals.Next(s).key, alone);
        Assert.That(Goals.Next(s).words + Goals.Next(s).keys, Does.Contain("개울").And.Contain("루어").And.Contain("플라이"));
        Assert.That((At(false).key, At(true).key), Is.EqualTo(((string)null, "brook rods")), "the corner says it");
        (s.rod, s.way) = (true, 2);
        Assert.That((At(false).key, At(true).key), Is.EqualTo(((string)null, "way to 개울")));
        (s.brook, s.camp, s.floats) = (true, false, true);
        Assert.That(At(false).key + Goals.Next(s).keys, Does.StartWith("float 개울").And.Contain("Q  찌"), "the lure in the hand, the float on the back: that one is taken sooner");
        (s.way, s.floats, s.slung) = (0, false, true);
        Assert.That(At(false).key + Goals.Next(s).keys, Does.StartWith("at 개울").And.Not.Contain("Q  "), "with the float in the hand nobody is sent back to the lure");
    }

    /// The second night: one key after the other from the camp to the cup beside the rod.
    [Test]
    public void TheNightForTheCatfishIsToldKeyByKey()
    {
        var s = new Goals.Now { cast = true, fish = 3, ate = true, bait = true, worm = true, night = true, camp = true, away = true, back = true, wish = "본 자리에서 꿀럭이던 놈 노리기", wishAt = "본 자리", rig = "지렁이 봉돌로", lead = true, onWorm = true };
        string Step() { var g = Goals.Next(s); Assert.That(g.key, Is.EqualTo("back")); return g.where + ": " + g.keys; }
        Assert.That(Step(), Is.EqualTo("등불: 먼저 등불을 보고 E로 들기"));
        s.lamp = 1;
        Assert.That(Step(), Does.StartWith("본 자리: 물가로 가서"));
        (s.lamp, s.away, s.there) = (2, false, true);
        Assert.That(Step(), Does.Contain("휠  찌 대신 봉돌"));
        (s.lead, s.ledger) = (false, true);
        Assert.That(Step(), Does.Contain("Tab  주머니에서 지렁이"));
        s.baited = true;
        Assert.That(Step(), Does.Contain("놓아 던지기"));
        s.afloat = true;
        Assert.That(Step(), Does.Contain("F  낚싯대를 걸쳐").And.Not.Contain("찌"));
        (s.waits, s.tea) = (true, 2);
        Assert.That(Step(), Does.Contain("T  보온병").And.Contain("방울이 세게"));
        s.seat = 1;
        Assert.That(Step(), Does.Contain("통나무를 보고 E  앉기"));
        (s.seat, s.dried) = (2, true);
        Assert.That(Step(), Does.Contain("Tab  말린 생선"));
        (s.dried, s.soup) = (false, true);
        Assert.That(Step(), Does.Contain("T  보온병의 국"));
        (s.seat, s.tea) = (2, 0);
        Assert.That(Step(), Does.Contain("N  수첩"));
        s.rings = true;
        Assert.That(Step(), Is.EqualTo("본 자리: 왼쪽 버튼  지금 채기"));
    }

    [Test]
    public void InTheBoatOneIsToldEachStepUntilTheLineIsOutAndThenTheWayBack()
    {
        var s = new Goals.Now { fish = 1, ate = true, bait = true, rod = true, stream = 1, night = true, aboard = true, rowing = true, ground = "섬 둘레" };
        string Keys() => Goals.Next(s).keys;
        Assert.That((Next(s), Goals.Next(s).where), Is.EqualTo(("boat out", "섬")), "before the night on the shore");
        Assert.That(Keys(), Does.Contain("멈추기"));
        s.over = true;
        Assert.That((Keys().Contains("노 거두기"), Goals.Next(s).where), Is.EqualTo((true, "")));
        Assert.That(Goals.Beside(s, "boat out", true).key, Is.EqualTo("boat stop"));
        Assert.That(Goals.Beside(s, "boat out", false).key, Is.Null, "the corner says it");
        s.rowing = false;
        Assert.That(Keys(), Does.Contain("닻 내리기"));
        s.moored = true;
        Assert.That(Keys(), Does.Contain("던지기"));
        (s.boat, s.afloat) = (true, true);
        Assert.That(Goals.Beside(s, "dark", false).key, Is.Null, "not over the float");
        s.afloat = false;
        Assert.That(Goals.Beside(s, "dark", false).key, Is.EqualTo("boat back"));
        Assert.That((Next(s), Goals.Next(s).where), Is.EqualTo(("dark", Goals.Lamp)));
        Assert.That(Keys(), Does.Contain("노 잡기"), "the lantern stands ashore");
        s.lamp = 1;
        Assert.That(Keys(), Does.Contain("배에 등불 놓기"));
        (s.night, s.bag, s.ate, s.rowing) = (false, true, false, true);
        Assert.That((Next(s), Keys()), Is.EqualTo(("log", "물가로 저어 가, 배가 느려지면 E  내리기")));
    }

    [Test]
    public void WordsThatNameAPlaceLeadThere()
    {
        Assert.That(Goals.Named(System.Array.Find(Gear.Steps, s => s.thing == Gear.Thing.Trap).done), Is.EqualTo(Goals.Trap)); // not the brook it is for
        foreach (var (made, where) in new[] { (Gear.Thing.Smoker, Goals.Smoker), (Gear.Thing.Cradle, Goals.Cradle), (Gear.Thing.Bowlamp, Goals.Pole), (Gear.Thing.Crook, Goals.Crook), (Gear.Thing.Wall, Goals.LogWall), (Gear.Thing.Bell, Goals.Bell) })
            foreach (var step in Gear.Steps) if (step.thing == made) Assert.That(Goals.Named(step.done), Is.EqualTo(where), step.done);
        Assert.That(Goals.Named("비로 개울이 불고 흐려졌다"), Is.EqualTo("개울"));
        Assert.That(Goals.Named("다른 낚싯대는 야영지의 낚싯대 받침에 있습니다"), Is.EqualTo("낚싯대 받침"));
        Assert.That(Goals.Named("섬에서 큰 곤들매기가 천천히 솟았다"), Is.EqualTo("섬"));
        Assert.That(Goals.Named("오늘은 물고기들이 바람이 밀어붙이는 야영지 남쪽 물굽이에 모여 먹는다"), Is.EqualTo(Goals.Ground));
        Assert.That(Goals.Named("남은 물고기들이 조심한다. 자리를 옮기거나 내일 다시 와 보세요"), Is.EqualTo(Goals.Ground));
        Assert.That(Goals.Named("이 물가 얕은 곳에서 허기진 듯 먹는다. 갈대 가까이 찌를 던져 보세요"), Is.EqualTo(Goals.Reeds));
        Assert.That(Goals.Named("줄이 끊어졌다"), Is.Null);
        Assert.That(Goals.Named(Goals.Hook(new Goals.Now { empty = true }).words), Is.EqualTo(Goals.Bait), "no bait left: where there is more");
        Assert.That((Goals.Hook(new Goals.Now { empty = true, worm = true, fight = true }).key, Goals.Hook(new Goals.Now { worm = true }).key, Goals.Hook(new Goals.Now { empty = true, hearth = true }).key), Is.EqualTo(((string)null, (string)null, (string)null)));
        Assert.That((Goals.Wet(new Goals.Now { rain = true, hearth = true, lit = true }).key, Goals.Wet(new Goals.Now { rain = true, hearth = true }).key, Goals.Wet(default).key), Is.EqualTo(("rain fire", "rain", (string)null)));
        foreach (var (name, (words, next)) in Goals.Onward) if (next != null && name != "북벽") Assert.That(Goals.Named(words), Is.EqualTo(next), "coming to " + name + " marks the next place");
        Assert.That(Goals.Named(Goals.Onward["북벽"].words), Is.EqualTo("연습 절벽"));
        Assert.That(Goals.Named("어섬푸레한 물"), Is.Null);
    }

    /// Once the journey's own steps are done the corner speaks of the day's wish, also in the boat, and of the fish kinds when none is left.
    [Test]
    public void TheDaysWishStandsBeforeTheKinds()
    {
        var s = new Goals.Now { cast = true, fish = 3, kinds = 2, ate = true, bait = true, rod = true, stream = 1, boat = true, slept = true, ground = "섬 둘레", wish = "섬 둘레에서 한 마리", wishAt = "섬 둘레" };
        Assert.That(Next(s), Is.EqualTo("wish"));
        s.aboard = true;
        Assert.That((Goals.Next(s).key, Goals.Next(s).words, Goals.Next(s).where), Is.EqualTo(("wish", "섬 둘레에서 한 마리", "섬 둘레")));
        s.aboard = false; s.wish = null;
        Assert.That(Next(s), Is.EqualTo("kinds"));
        s.wish = "저녁에 잠긴 나무에서 놓친 잉어 다시"; s.wishAt = "잠긴 나무"; s.boat = false;
        Assert.That(Next(s), Is.EqualTo("boat"));
        s.back = s.wormless = true; // its hour has come
        Assert.That((Goals.Next(s).key, Goals.Next(s).where, Goals.Next(s).keys), Is.EqualTo(("back", "잠긴 나무", "먼저 돌이나 나무토막을 들춰 지렁이 찾기")));
        s.back = false;
        (s.ready, s.readyKeys, s.readyAt) = ("지렁이  1 / 2", "들추기", Goals.Bait);
        Assert.That((Goals.Next(s).key, Goals.Next(s).where, Goals.Next(s).keys), Is.EqualTo(("ready", Goals.Bait, "들추기")), "before its hour, what to have ready");
        s.bait = false;
        Assert.That(Next(s), Is.EqualTo("bait"), "first how a bait is put on");
    }
}
