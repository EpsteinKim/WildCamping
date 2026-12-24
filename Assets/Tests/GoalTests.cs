using NUnit.Framework;

public class GoalTests
{
    static string Next(Goals.Now s)
    {
        var goal = Goals.Next(s);
        Assert.That(goal.keys, Is.Not.Empty, goal.key + " says how it is done");
        return goal.key;
    }

    [Test]
    public void ANewcomerIsLedFromTheFirstCastToTheFireAndTheBrook()
    {
        var s = new Goals.Now { ground = "섬 둘레" };
        Assert.That(Next(s), Is.EqualTo("cast"));
        s.cast = true;
        Assert.That(Next(s), Is.EqualTo("first"));
        Assert.That(Goals.Next(s).keys, Does.Contain("던지기"), "the line is in: it has to go out again");
        s.afloat = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("기다리고"));
        s.shallow = true;
        Assert.That(Goals.Next(s).keys, Does.Contain("얕아"));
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
        s.bait = true;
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
    public void TheNightGoesBeforeWhatIsStillNewAndIsOnlyAskedForOnce()
    {
        var s = new Goals.Now { fish = 1, night = true };
        Assert.That(Next(s), Is.EqualTo("dark"));
        s.dark = 1;
        Assert.That(Next(s), Is.EqualTo("sleep"));
        s.slept = true;
        Assert.That(Next(s), Is.EqualTo("bait"));
        Assert.That(Goals.Done("dark", s) && Goals.Done("sleep", s) && !Goals.Done("bait", s) && !Goals.Done(null, s));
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
    public void WordsThatNameAPlaceLeadThere()
    {
        Assert.That(Goals.Named("비로 개울이 불고 흐려졌다"), Is.EqualTo("개울"));
        Assert.That(Goals.Named("다른 낚싯대는 야영지의 낚싯대 받침에 있습니다"), Is.EqualTo("낚싯대 받침"));
        Assert.That(Goals.Named("섬에서 큰 곤들매기가 천천히 솟았다"), Is.EqualTo("섬"));
        Assert.That(Goals.Named("오늘은 물고기들이 바람이 밀어붙이는 야영지 남쪽 물굽이에 모여 먹는다"), Is.EqualTo(Goals.Ground));
        Assert.That(Goals.Named("남은 물고기들이 조심한다. 자리를 옮기거나 내일 다시 와 보세요"), Is.EqualTo(Goals.Ground));
        Assert.That(Goals.Named("이 물가 얕은 곳에서 허기진 듯 먹는다. 갈대 가까이 찌를 던져 보세요"), Is.EqualTo(Goals.Reeds));
        Assert.That(Goals.Named("줄이 끊어졌다"), Is.Null);
        foreach (var (name, (words, next)) in Goals.Onward) if (next != null && name != "북벽") Assert.That(Goals.Named(words), Is.EqualTo(next), "coming to " + name + " marks the next place");
        Assert.That(Goals.Named(Goals.Onward["북벽"].words), Is.EqualTo("연습 절벽"));
        Assert.That(Goals.Named("어섬푸레한 물"), Is.Null);
    }
}
