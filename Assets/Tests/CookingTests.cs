using NUnit.Framework;
using UnityEngine;

public class CookingTests
{
    static FireSim Fire(float seconds = 90)
    {
        var fire = new FireSim();
        for (int i = 0; i < 4; i++) fire.Add();
        Assert.That(fire.Light());
        fire.Tick(seconds);
        return fire;
    }

    [Test]
    public void ASavedFireBurnsOnAsItWould()
    {
        var one = Fire(150);
        var two = new FireSim();
        two.Restore(JsonUtility.FromJson<FireSim.State>(JsonUtility.ToJson(one.Keep())));
        Assert.That(two.Lit);
        one.Tick(60); two.Tick(60);
        Assert.That(two.Logs, Has.Count.EqualTo(one.Logs.Count));
        Assert.That(two.Flame, Is.EqualTo(one.Flame).Within(0.02f));
        Assert.That(two.Coals, Is.EqualTo(one.Coals).Within(0.02f));
        for (int i = 0; i < 360; i++) two.Tick(10);
        Assert.That(two.Lit, Is.False, "an hour later it is cold");
        two.Restore(new FireSim.State { lit = true, flame = float.NaN, coals = 99 }); // a file anyone can edit
        Assert.That(two.Flame + two.Coals, Is.LessThan(2));
    }

    /// Holds a 0.5 kg fish `up` metres above the coals, turning it over every `turn` seconds.
    static CookingSim Cook(float up, float seconds, float turn, int fps = 60)
    {
        var fire = Fire();
        var fish = new CookingSim(0.5f);
        for (int i = 0; i < seconds * fps; i++)
        {
            bool over = (int)(i / (float)fps / turn) % 2 == 1;
            var left = over ? Vector3.up : Vector3.down;
            var at = new Vector3(0.1f, up, 0);
            fish.Tick(1f / fps, fire.HeatAt(at, left), fire.HeatAt(at, -left));
        }
        Debug.Log($"{up} m, {seconds} s, turn {turn}: L {fish.Left.Cooked:0.00}/{fish.Left.Brown:0.00} R {fish.Right.Cooked:0.00}/{fish.Right.Brown:0.00} {fish.Is}");
        return fish;
    }

    [Test]
    public void TheSkinWaitsForTheFleshButStillBurns()
    {
        foreach (float up in new[] { 0.12f, 0.35f })
            foreach (float kg in new[] { 0.3f, 0.5f, 1.5f })
            {
                var fire = Fire();
                var fish = new CookingSim(kg);
                float done = -1;
                for (int i = 0; i < 1200 * 30 && fish.Left.Brown < 1.7f; i++)
                {
                    var at = new Vector3(0.1f, up, 0);
                    fish.Tick(1f / 30, fire.HeatAt(at, Vector3.down), fire.HeatAt(at, Vector3.up));
                    if (done < 0 && fish.Left.Cooked >= 0.75f) { done = fish.Left.Brown; Assert.That(done, Is.LessThanOrEqualTo(1.05f), $"{up} m, {kg} kg: brown {done:0.00} when done"); }
                    if (i % 300 == 0) fire.Add(); // kept burning
                }
                Assert.That(done, Is.GreaterThanOrEqualTo(0), $"{up} m, {kg} kg: never done");
                Assert.That(fish.Left.Brown, Is.GreaterThanOrEqualTo(1.7f), $"{up} m, {kg} kg: left lying it does not burn");
            }
    }

    [Test] public void PatientTurningCooksItRight() => Assert.That(Cook(0.45f, 130, 33).Is, Is.EqualTo(Doneness.Right));
    [Test] public void TooCloseBurns() => Assert.That(Cook(0.12f, 90, 45).Is, Is.EqualTo(Doneness.Burnt));
    [Test] public void TooFarStaysRaw() => Assert.That(Cook(1.2f, 130, 33).Is, Is.EqualTo(Doneness.Raw));

    [Test]
    public void OneSideAloneLeavesTheOtherBehind()
    {
        var fish = Cook(0.4f, 80, 1000);
        Assert.That(fish.Left.Brown, Is.GreaterThan(fish.Right.Brown + 0.3f));
        Assert.That(fish.Is, Is.Not.EqualTo(Doneness.Right));
    }

    [Test]
    public void FrameRateDoesNotMatter() =>
        Assert.That(Cook(0.4f, 100, 25, 120).Left.Brown, Is.EqualTo(Cook(0.4f, 100, 25, 30).Left.Brown).Within(0.03f));

    [Test]
    public void FireBurnsDownAndCanBeFedFromItsCoals()
    {
        var fire = Fire(60);
        Assert.That(fire.Flame, Is.GreaterThan(0.8f));
        while (fire.Logs.Count > 0) fire.Tick(1);
        fire.Tick(20);
        Assert.That(fire.Flame, Is.LessThan(0.05f));
        Assert.That(fire.Coals, Is.GreaterThan(0.2f));
        Assert.That(fire.Add());
        fire.Tick(60);
        Assert.That(fire.Flame, Is.GreaterThan(0.2f));
        fire.Tick(1500);
        Assert.That(fire.Lit, Is.False);
        Assert.That(fire.Light(), Is.False, "nothing left to light");
    }

    [Test]
    public void RainLowersASmallFireMoreThanAFedOne()
    {
        float Burn(int logs, float rain)
        {
            var fire = new FireSim { Rain = rain };
            for (int i = 0; i < logs; i++) fire.Add();
            fire.Light();
            fire.Tick(80);
            return fire.Flame;
        }
        Assert.That(Burn(2, 1), Is.InRange(0.15f, 0.8f * Burn(2, 0)));
        Assert.That(Burn(4, 1) / Burn(4, 0), Is.GreaterThan(Burn(2, 1) / Burn(2, 0)));
    }
    [Test]
    public void TheCookIsToldPlainlyWhatTheSideDownIsDoing()
    {
        var sim = new CookingSim(0.5f);
        Assert.That(sim.Line(true), Is.EqualTo("아래쪽: 아직 날것"));
        string was = "";
        int steps = 0;
        for (int t = 0; t < 4000 && sim.Left.Cooked < 0.7f; t++) { sim.Tick(1, 230, 0); if (sim.Line(true, true) != was) (was, steps) = (sim.Line(true, true), steps + 1); }
        Assert.That(steps, Is.EqualTo(4), "it is seen to come on");
        for (int t = 0; t < 4000 && sim.Left.Is != Doneness.Right; t++) sim.Tick(1, 230, 0);
        Assert.That(sim.Line(true), Is.EqualTo("아래쪽: 알맞게 익음, 뒤집으세요"), "the side down done, the other raw");
        Assert.That(sim.Line(true, true), Does.Contain("왼쪽 버튼"));
        Assert.That(sim.Line(false, true), Does.StartWith("위쪽은 다 익었습니다"), "turned over");
        for (int t = 0; t < 4000 && sim.Left.Brown <= 1.25f; t++) sim.Tick(1, 230, 0);
        Assert.That(sim.Line(true), Does.StartWith("아래쪽: 타기 직전").Or.StartWith("아래쪽: 탔습니다"));
        var even = new CookingSim(0.5f);
        for (int t = 0; t < 4000 && even.Is != Doneness.Right; t++) even.Tick(1, 230, 230);
        Assert.That(even.Line(false), Does.StartWith("다 익었습니다"), "both sides done");
    }

    [TestCase(0.15f), TestCase(0.5f), TestCase(2f)]
    public void ItSizzlesLoudestWhenItIsTimeToTurnItWhateverItsSize(float kg)
    {
        var sim = new CookingSim(kg);
        float raw = 0, turn = 0;
        for (int t = 0; t < 9000 && sim.Left.Brown < 1; t++)
        {
            sim.Tick(0.1f, 190, 0);
            if (sim.Left.Cooked < 0.35f) raw = Mathf.Max(raw, sim.Sizzle(true));
            if (turn == 0 && sim.Left.Is == Doneness.Right) turn = sim.Sizzle(true);
        }
        Assert.That(raw, Is.LessThan(0.15f));
        Assert.That(turn, Is.GreaterThan(0.95f));
        Assert.That(sim.Left.Burning, Is.Zero, "no crackle while it is golden");
        for (int t = 0; t < 9000 && sim.Left.Brown < 1.4f; t++) sim.Tick(0.1f, 190, 0);
        Assert.That((sim.Left.Near, sim.Left.Burning), Is.EqualTo((0f, 1f)), "then only the crackle, before it is burnt");
        sim.Tick(20, 0, 0);
        Assert.That(sim.Left.Burning, Is.Zero, "off the fire it falls silent");
    }

    [Test]
    public void AFireWarmsHalfwayAndTakesNothingAway()
    {
        Assert.That(FireSim.Warms(0, 9), Is.EqualTo(0.1f).Within(1e-4f));
        Assert.That(FireSim.Warms(0.1f, 900), Is.EqualTo(0.5f));
        Assert.That(FireSim.Warms(0.8f, 9), Is.EqualTo(0.8f), "a meal warms further, and the fire leaves that");
    }
}
