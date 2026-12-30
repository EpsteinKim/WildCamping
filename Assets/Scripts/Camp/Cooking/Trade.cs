using System;
using System.Collections.Generic;
using System.Linq;

/// What the trader's boat has aboard. Saves hold the numbers: new ones only at the end.
public enum Ware { Yarn, Tea, Salt, Flies, Rumour, Cloth, Floats, Leather, Blanket, Mantle, Handle, Tar }
/// What the traveller can hand over. Saves hold the numbers.
public enum Barter { Fish, Dried, Lure, Fly, Feather, Hair }

/// Barter with a tally: what one brings is written down in 푼, what one takes is written off, never below nothing. No good changes when, where or how readily fish bite, how they strike or fight, or what the line bears.
public static class Trade
{
    public readonly struct Good
    {
        public readonly Ware ware;
        public readonly string name, does; // in the list; what it is good for, short enough to stand beside the price
        public readonly int price, most, lot; // most: of these in one visit; lot: how many uses of it are kept for later (Have), 0 for what is given at once
        public readonly Gear.Thing? step;
        internal Good(Ware ware, string name, int price, int most, string does, int lot = 0, Gear.Thing? step = null) =>
            (this.ware, this.name, this.price, this.most, this.does, this.lot, this.step) = (ware, name, price, most, does, lot, step);
    }

    /// The one table of prices, in the order they stand in the list. A day of ordinary fishing brings 11 or so.
    public static readonly Good[] Goods =
    {
        new(Ware.Tea, "찻잎", 8, 1, "끓인 물이 차가 된다. 보온병 세 번", 3),
        new(Ware.Salt, "소금", 9, 1, "생선이 반나절에 마른다. 세 마리", 3),
        new(Ware.Flies, "플라이", 8, 1, "상자에 아직 없는 것 하나"),
        new(Ware.Yarn, "털실", 10, 1, "사슴 털 두 줌을 대신한다"),
        new(Ware.Rumour, "소문 쪽지", 10, 1, "못 만난 물고기 하나의 때와 자리"),
        new(Ware.Tar, "타르 한 통", 12, 1, "배 밑을 메운다", 1),
        new(Ware.Cloth, "덧댈 천", 14, 1, "주머니에 네 개를 더 담는다", step: Gear.Thing.Cloth),
        new(Ware.Floats, "깃대 찌", 20, 1, "가늘고 가벼운 찌", step: Gear.Thing.Float),
        new(Ware.Leather, "노에 감을 가죽", 22, 1, "배가 더 빨리 나간다", step: Gear.Thing.Oar),
        new(Ware.Blanket, "털 담요", 24, 1, "앉아 있으면 몸이 천천히 식는다", 1),
        new(Ware.Mantle, "맑은 등불 유리", 26, 1, "등불이 더 밝다", step: Gear.Thing.Lantern),
        new(Ware.Handle, "릴 손잡이", 28, 1, "빈 찌를 더 빨리 거둔다", step: Gear.Thing.Reel),
    };

    /// How many of a sort are taken in one visit, by Barter.
    static readonly int[] most = { 6, 3, 2, 3, 2, 2 };
    /// What one of a sort is worth; `kg` only for fresh fish.
    public static int Worth(Barter sort, float kg = 0) => sort switch
    {
        Barter.Fish => Math.Min(8, 1 + (int)Math.Round(Math.Max(0, kg) * 4)),
        Barter.Dried => 4, Barter.Lure => 5, Barter.Fly => 3, _ => 1,
    };

    [Serializable] public class Book { public int tally, day = -1; public List<int> sold = new(), taken = new(), have = new(); public bool told, warned; }
    static Book book = new();

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Restore(null);

    public static Book Kept() => new() { tally = book.tally, day = book.day, told = book.told, warned = book.warned, sold = new(book.sold), taken = new(book.taken), have = new(book.have) };
    /// Also a save from before the trader (null) or from before the last goods (shorter lists).
    public static void Restore(Book kept)
    {
        static List<int> Fit(List<int> of, int many) => Enumerable.Range(0, many).Select(i => of != null && i < of.Count ? Math.Max(0, of[i]) : 0).ToList();
        kept ??= new();
        book = new() { tally = Math.Max(0, kept.tally), day = kept.day, told = kept.told, warned = kept.warned, sold = Fit(kept.sold, Goods.Length), taken = Fit(kept.taken, most.Length), have = Fit(kept.have, Goods.Length) };
    }

    public static int Tally => book.tally;
    public static int Have(Ware ware) => book.have[(int)ware];
    /// Uses up one. False when there is none.
    public static bool Spend(Ware ware) { if (Have(ware) == 0) return false; book.have[(int)ware]--; return true; }

    /// A visit begins: he has new goods and room for more. The same day again changes nothing.
    public static void Moor(int day) { if (book.day != day) (book.day, book.told, book.warned, book.sold, book.taken) = (day, false, false, new(new int[Goods.Length]), new(new int[most.Length])); }
    /// True once in a visit: for the word that it has come, and the one that it goes.
    public static bool Tell(bool going) { bool was = going ? book.warned : book.told; if (going) book.warned = true; book.told = true; return !was; }

    /// Stuff nothing can be made of yet; whoever adds a use for it takes it out of here.
    public static readonly HashSet<Ware> Useless = new() { Ware.Tar };
    /// Whether it is aboard at all: not what one has already or could not use.
    public static bool Aboard(in Good good) => !Useless.Contains(good.ware) && book.sold[(int)good.ware] < good.most
        && (good.step is not { } thing || Gear.Next(thing) != null) && (good.ware != Ware.Blanket || Have(Ware.Blanket) == 0);

    /// Written off and handed over; what is given at once is the caller's to give, but for a step of the gear.
    public static bool Take(in Good good)
    {
        if (!Aboard(good) || good.price > book.tally) return false;
        book.tally -= good.price;
        book.sold[(int)good.ware]++;
        book.have[(int)good.ware] += good.lot;
        if (good.step is { } thing) Gear.Made(thing);
        return true;
    }

    /// How many more of a sort he takes today.
    public static int Room(Barter sort) => most[(int)sort] - book.taken[(int)sort];
    /// Written down; what it was worth, 0 when he has enough of them.
    public static int Bring(Barter sort, float kg = 0)
    {
        if (Room(sort) <= 0) return 0;
        book.taken[(int)sort]++;
        int worth = Worth(sort, kg);
        book.tally += worth;
        return worth;
    }
}
