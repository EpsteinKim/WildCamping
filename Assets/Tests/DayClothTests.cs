using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class DayClothTests
{
    static Catch Of(double hours, string reach, float kg = 0.4f) => new() { kind = "산천어", kg = kg, hours = hours, reach = reach };

    [SetUp, TearDown] public void Clean() { DayCloth.Read(null); Diary.Seen.Clear(); }

    /// Begun with the latest catch from the third day on; then only that water, a later catch and an empty hour will do. Full, it makes room for another water, not the same.
    [Test]
    public void OneWaterFromDawnToNight()
    {
        var all = new List<Catch> { Of(20, Beats.Shore) };
        Assert.That(DayCloth.Next(all), Is.Null, "the first days have enough");
        all.Add(Of(48 + 18, Beats.Bend)); all.Add(Of(48 + 13, Beats.Bend));
        Assert.That(DayCloth.Next(all)?.hours, Is.EqualTo(66), "noon has no place on it");
        Assert.That(DayCloth.Print(DayCloth.Next(all).Value), Does.Contain("개울 굽이").And.Contain("새벽과 밤"));
        Assert.That(DayCloth.Next(all), Is.Null);
        all.Add(Of(70, Beats.Shore)); all.Add(Of(72 + 18, Beats.Bend));
        Assert.That(DayCloth.Next(all), Is.Null, "another water, an hour that is printed");
        Assert.That((DayCloth.Wanted(Beats.Bend, 72 + 21) != "", DayCloth.Wanted(Beats.Shore, 72 + 21)), Is.EqualTo((true, "")));
        // The next morning it is one of the day's wishes, and the day after again.
        foreach (int day in new[] { 4, 5 })
        {
            Wishes.Choose(all, day * 24 + 4.2);
            Assert.That(Wishes.Of(day, all).Exists(w => w.wish.place == Beats.Bend && w.wish.Words.Contains(DayCloth.Plan)), Is.True, $"day {day}");
        }
        all.Add(Of(96 + 21, Beats.Bend, 0.3f)); all.Add(Of(96 + 24.5, Beats.Bend, 0.5f));
        Assert.That(DayCloth.Next(all)?.kg, Is.EqualTo(0.5f), "after midnight is the night too");
        DayCloth.Print(DayCloth.Next(all).Value);
        all.Add(Of(120 + 5, Beats.Bend));
        Assert.That(DayCloth.Print(DayCloth.Next(all).Value), Does.Contain("다 찼습니다"));
        Assert.That((DayCloth.Open, DayCloth.Done(Beats.Bend), DayCloth.Next(all)?.reach), Is.EqualTo(((DayCloth.Cloth)null, true, Beats.Shore)));
        // A save as it was, and a spoilt one.
        DayCloth.Read(DayCloth.All.ToList());
        Assert.That(DayCloth.Done(Beats.Bend), Is.True);
        DayCloth.Read(new() { null, new() { reach = "없는 물", fish = { Of(66, Beats.Bend) } }, new() { reach = Beats.Pool, fish = { Of(61, Beats.Pool), Of(66, Beats.Pool, float.NaN) } } });
        Assert.That(DayCloth.All, Is.Empty);
    }

    /// Nobody is sent for a fish that is not there.
    [Test]
    public void EveryWaterHasFishInEveryHour()
    {
        foreach (var water in Beats.All) foreach (var part in DayCloth.Parts)
            Assert.That(Wishes.Able(new(water.name, null, null, part, DayCloth.Plan), 7 * 24 + 4), Is.True, $"{water.name} {part}");
    }

    [Test]
    public void TheBenchSaysWhatItWants()
    {
        var all = new List<Catch> { Of(66, Beats.Pool) };
        var bag = new List<Food>();
        Recipes.Recipe Row() => Recipes.Of(Recipes.Group.Camp, new() { all = all, have = f => bag.Count(b => b == f) }).Find(r => r.key == "DayCloth");
        Assert.That((Row().can, Row().lacks), Is.EqualTo((false, (Food?)Food.Coal)));
        bag.AddRange(new[] { Food.Coal, Food.Cord });
        Assert.That(Row().can, Is.True);
        DayCloth.Print(all[0]);
        Assert.That((Row().can, Row().level, Row().hint), Is.EqualTo((false, 1, "폭포 밑에서 새벽과 밤에 낚아 오면 빈 칸을 찍을 수 있다")));
    }
}
