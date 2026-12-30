using System;
using System.Collections.Generic;
using System.Linq;

/// What the trader's boat has aboard. Saves hold the numbers: new ones only at the end.
public enum Ware { Yarn, Tea, Salt, Flies, Rumour, Cloth, Floats, Leather, Blanket, Mantle, Handle, Tar, Brass, Nails, Cord, Sheet, Wick, Glass } // Tar and what follows are parts: kept until something is made of them (Trade.Have, Spend)
/// What the traveller can hand over. Saves hold the numbers.
public enum Barter { Fish, Dried, Lure, Fly, Feather, Hair }

/// Barter with a tally: what one brings is written down in 푼, what one takes is written off, never below nothing. No good changes when, where or how readily fish bite, how they strike or fight, or what the line bears.
public static class Trade
{
    /// On every visit; one of three that change; one that comes every third time.
    public enum Comes { Always, Now, Seldom }
    public readonly struct Good
    {
        public readonly Ware ware;
        public readonly string name, does; // in the list; what it is good for, short enough to stand beside the price
        public readonly int price, most, lot; // most: of these in one visit; lot: how many uses of it are kept for later (Have), 0 for what is given at once
        public readonly Gear.Thing? step;
        public readonly Comes comes;
        internal Good(Ware ware, string name, int price, int most, string does, int lot = 0, Gear.Thing? step = null, Comes comes = Comes.Always) =>
            (this.ware, this.name, this.price, this.most, this.does, this.lot, this.step, this.comes) = (ware, name, price, most, does, lot, step, comes);
    }

    /// The one table of prices, in the order they stand in the list. A day of ordinary fishing brings 11 or so: a small thing or a part, and three days a step of the gear ready made, which one can also make oneself.
    public static readonly Good[] Goods =
    {
        new(Ware.Tea, "찻잎", 8, 1, "끓인 물이 차가 된다. 보온병 세 번", 3),
        new(Ware.Salt, "소금", 9, 1, "생선이 반나절에 마른다. 세 마리", 3),
        new(Ware.Nails, "쇠고리와 못", 7, 2, "큰 것을 짜 맞출 때 쓴다", 1),
        new(Ware.Cord, "밀랍 먹인 끈", 7, 2, "젖어도 풀리지 않게 묶는다", 1),
        new(Ware.Wick, "등불 심지", 8, 1, "등불을 손볼 때 쓴다", 1),
        new(Ware.Glass, "등불 유리", 11, 1, "등불을 손볼 때 쓴다", 1),
        new(Ware.Sheet, "돛천 한 폭", 11, 1, "질긴 천이 드는 데 쓴다", 1),
        new(Ware.Brass, "놋쇠 붙이", 12, 1, "릴과 낚싯대를 손볼 때 쓴다", 1),
        new(Ware.Tar, "타르 한 통", 12, 1, "배 바닥을 손볼 때 쓴다", 1),
        new(Ware.Flies, "플라이", 8, 1, "상자에 아직 없는 것 하나", comes: Comes.Now),
        new(Ware.Yarn, "털실", 10, 1, "사슴 털 두 줌을 대신한다", comes: Comes.Now),
        new(Ware.Cloth, "덧댈 천", 24, 1, "", step: Gear.Thing.Cloth, comes: Comes.Now),
        new(Ware.Floats, "깃대 찌", 26, 1, "", step: Gear.Thing.Float, comes: Comes.Now),
        new(Ware.Leather, "노에 감을 가죽", 28, 1, "", step: Gear.Thing.Oar, comes: Comes.Now),
        new(Ware.Handle, "릴 손잡이", 33, 1, "", step: Gear.Thing.Reel, comes: Comes.Now),
        new(Ware.Rumour, "소문 쪽지", 10, 1, "못 만난 물고기 하나의 때와 자리", comes: Comes.Seldom),
        new(Ware.Blanket, "털 담요", 26, 1, "앉아 있으면 몸이 천천히 식는다", 1, comes: Comes.Seldom),
        new(Ware.Mantle, "맑은 등불 유리", 30, 1, "", step: Gear.Thing.Lantern, comes: Comes.Seldom),
    };

    /// How many of a sort are taken in one visit, by Barter.
    static readonly int[] most = { 6, 3, 2, 3, 2, 2 };
    /// What one of a sort is worth; `kg` only for fresh fish.
    public static int Worth(Barter sort, float kg = 0) => sort switch
    {
        Barter.Fish => Math.Min(8, 1 + (int)Math.Round(Math.Max(0, kg) * 4)),
        Barter.Dried => 4, Barter.Lure => 5, Barter.Fly => 3, _ => 1,
    };

    [Serializable] public class Book { public int tally, day = -1; public List<int> sold = new(), taken = new(), have = new(), stock = new(); public int asks = -1, left, next = -1; public bool told, warned; }
    static Book book = new();

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Restore(null);

    public static Book Kept() => new() { tally = book.tally, day = book.day, told = book.told, warned = book.warned, asks = book.asks, left = book.left, next = book.next, stock = new(book.stock), sold = new(book.sold), taken = new(book.taken), have = new(book.have) };
    /// Also a save from before the trader (null) or from before the last goods (shorter lists).
    public static void Restore(Book kept)
    {
        static List<int> Fit(List<int> of, int many) => Enumerable.Range(0, many).Select(i => of != null && i < of.Count ? Math.Max(0, of[i]) : 0).ToList();
        kept ??= new();
        book = new() { tally = Math.Max(0, kept.tally), day = kept.day, told = kept.told, warned = kept.warned, asks = Asked(kept.asks), left = Asked(kept.asks) < 0 ? 0 : kept.left, next = Asked(kept.next), stock = kept.stock ?? new(), sold = Fit(kept.sold, Goods.Length), taken = Fit(kept.taken, most.Length), have = Fit(kept.have, Goods.Length) };
    }

    public static int Tally => book.tally;
    public static int Have(Ware ware) => book.have[(int)ware];
    /// Uses up one. False when there is none.
    public static bool Spend(Ware ware) { if (Have(ware) == 0) return false; book.have[(int)ware]--; return true; }

    static int Asked(int wish) => wish >= 0 && wish < Wishes.Length ? wish : -1;

    /// A visit begins: new goods, room for more, and what was asked for last time counts now. The same day again changes nothing. `can`: whether a good is of use to the traveller at all, for what this cannot know.
    public static void Moor(int day, Func<Good, bool> can = null)
    {
        if (book.day == day) return;
        (book.day, book.told, book.warned, book.sold, book.taken) = (day, false, false, new(new int[Goods.Length]), new(new int[most.Length]));
        var dice = new Random(day * 7919); // shortcut: the same for every journey, until a journey has a number of its own
        List<int> Some(Comes comes, int many) => Goods.Where(g => g.comes == comes && Fits(g) && (can == null || can(g))).OrderBy(_ => dice.Next()).Take(many).Select(g => (int)g.ware).ToList();
        book.stock = Some(Comes.Now, 3);
        if ((day / 5 * 2 + (day % 5 > 2 ? 1 : 0)) % 3 == 2) // the third visit, the sixth
            book.stock.AddRange(Some(Comes.Seldom, 1));
        book.asks = book.next;
        book.left = book.asks < 0 ? 0 : Wishes[book.asks].many;
        book.next = (Math.Max(0, book.next) + 1 + dice.Next(Wishes.Length - 1)) % Wishes.Length; // never the same twice
    }

    /// What the trader would like to find next time, and pays more for: so many of them, so much more for each. Nothing is lost by leaving it.
    static readonly (Barter sort, float kg, int many, int more, string words)[] Wishes =
    {
        (Barter.Dried, 0, 2, 3, "말린 생선 둘"),
        (Barter.Fish, 0.4f, 2, 3, "400 g이 넘는 갓 잡은 물고기 둘"),
        (Barter.Fly, 0, 2, 2, "손수 맨 플라이 둘"),
    };
    /// What is asked for on this visit while some of it is wanting, and for the next one; null for nothing.
    public static string Asks => book.left > 0 ? Wishes[book.asks].words : null;
    public static string Next => book.next >= 0 ? Wishes[book.next].words : null;
    /// What one of a sort brings above its worth because it was asked for.
    public static int More(Barter sort, float kg = 0) => book.left > 0 && Wishes[book.asks] is var w && w.sort == sort && kg >= w.kg ? w.more : 0;

    /// True once in a visit: for the word that it has come, and the one that it goes.
    public static bool Tell(bool going) { bool was = going ? book.warned : book.told; if (going) book.warned = true; book.told = true; return !was; }

    /// Parts nothing is made of yet: not offered. Whoever adds a recipe for one takes it out of here.
    static readonly HashSet<Ware> Unused = new() { Ware.Tar, Ware.Brass, Ware.Nails, Ware.Cord, Ware.Sheet, Ware.Wick, Ware.Glass };
    /// Whether the traveller could use it: the step it is must be the one that comes next, and one blanket is enough.
    static bool Fits(in Good good) => !Unused.Contains(good.ware) && (good.ware != Ware.Blanket || Have(Ware.Blanket) == 0) && (good.step is not { } thing || Gear.Next(thing) != null)
        && (good.ware != Ware.Handle || Gear.Level(Gear.Thing.Reel) == 2) && (good.ware != Ware.Leather || Gear.Level(Gear.Thing.Oar) == 0);
    /// Whether it is aboard on this visit.
    public static bool Aboard(in Good good) => Fits(good) && book.sold[(int)good.ware] < good.most && (good.comes == Comes.Always || book.stock.Contains((int)good.ware));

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
        int more = More(sort, kg), worth = Worth(sort, kg) + more;
        if (more > 0) book.left--;
        book.tally += worth;
        return worth;
    }
}
