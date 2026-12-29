using NUnit.Framework;
using UnityEngine;

public class ChaseTests
{
    /// A fish 5 m behind a lure wound in steadily, 2 m over a deep bed; true when it came alongside (Near) within `seconds`, `took` when it took it.
    static bool Follow(int seed, float speed, float liking, float seconds, out bool took)
    {
        var bait = new Vector3(0, -6, 30);
        var chase = new Chase(bait + new Vector3(0, -1.2f, 5), bait, false, seed) { Liking = liking };
        bool near = false;
        for (float t = 0; t < seconds && chase.State is not (ChaseState.Gone or ChaseState.Taken); t += 1 / 60f)
        {
            bait += Vector3.back * speed / 60;
            chase.Tick(1 / 60f, bait, speed, -8);
            near |= chase.State != ChaseState.Coming;
        }
        took = chase.State == ChaseState.Taken;
        return near;
    }

    [Test]
    public void ALureWoundSteadilyIsCaughtUp()
    {
        for (int seed = 1; seed <= 20; seed++) Assert.That(Follow(seed, 1, 1, 9, out _), $"seed {seed}: at 1 m/s it comes alongside before it gives up");
    }

    [Test]
    public void WoundSteadilyOnlyAKindThatLikesItTakes()
    {
        int liked = 0, not = 0;
        for (int seed = 1; seed <= 40; seed++)
        {
            Follow(seed, 0.96f, 1.8f, 30, out bool a); if (a) liked++;
            Follow(seed, 0.96f, 0.7f, 30, out bool b); if (b) not++;
        }
        TestContext.WriteLine($"took it: {liked} of 40 that like it, {not} of 40 that do not");
        Assert.That(liked, Is.GreaterThan(30));
        Assert.That(not, Is.LessThan(10));
    }

    [Test]
    public void ANymphRidingTheBedIsReached()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            const float bed = -1;
            var bait = new Vector3(0, bed + 0.2f, 0);
            var chase = new Chase(bait + new Vector3(1.8f, -0.1f, 0), bait, true, seed);
            bool near = false;
            for (float t = 0; t < 9 && chase.State != ChaseState.Gone; t += 1 / 60f)
            {
                bait += Vector3.forward * 0.08f / 60; // with the current, a nymph drifting free
                chase.Tick(1 / 60f, bait, 0.05f, bed);
                near |= chase.State != ChaseState.Coming;
            }
            Assert.That(near, $"seed {seed}: it comes up beside a nymph 0.2 m over the bed, not below the bed");
        }
    }

    [Test]
    public void ATwitchHeldIntoTheTakeStrikesOnlyWhenJustBegun()
    {
        int takes = 0;
        for (int seed = 1; seed <= 20; seed++)
        {
            var bait = new Vector3(0, -6, 30);
            var chase = new Chase(bait + new Vector3(0, -1.2f, 5), bait, false, seed) { Liking = 1.8f };
            for (float t = 0; t < 30 && chase.State is not (ChaseState.Gone or ChaseState.Taken); t += 1 / 60f)
            {
                Assert.That(chase.Tapped(0), Is.False, "nothing has taken yet");
                bait += Vector3.back / 60;
                chase.Tick(1 / 60f, bait, 1, -8);
            }
            if (chase.State != ChaseState.Taken) continue;
            takes++;
            Assert.That(chase.Tapped(0.35f), Is.True);
            Assert.That(chase.Tapped(0.5f), Is.False, "held for longer it does not catch by itself");
            chase.Tick(1 / 60f, bait, 1, -8);
            Assert.That(chase.Tapped(0.35f + chase.Since), Is.True, "a frame later still the same twitch");
            Assert.That(chase.Strike(), Is.True);
            Assert.That(chase.Tapped(0), Is.False);
        }
        Assert.That(takes, Is.GreaterThan(10));
    }
}
