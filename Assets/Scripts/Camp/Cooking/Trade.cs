using System;
using System.Collections.Generic;
using System.Linq;

/// What the trader's boat has aboard. Saves hold the numbers: new ones only at the end.
public enum Ware { Yarn, Tea, Salt, Flies, Rumour, Cloth, Floats, Leather, Blanket, Mantle, Handle, Tar, Brass, Nails, Cord, Sheet, Wick, Glass, Keel, Cradle, Bowlamp, Glasses, Pane, Lead } // Tar to Glass, and Pane and Lead, are parts: kept until something is made of them (Trade.Have, Spend)
/// What the traveller can hand over. Saves hold the numbers.
public enum Barter { Fish, Dried, Lure, Fly, Feather, Hair, Smoked }

/// Barter with a tally: what one brings is written down in 푼, what one takes is written off, never below nothing. No good changes when, where or how readily fish bite, how they strike or fight, or what the line bears.
public static class Trade
{
    /// On every visit; one of three that change; one that comes every third time.
    public enum Comes { Always, Now, Seldom }
    public readonly struct Good
    {
        public readonly Ware ware;
        readonly string name, does;
        /// In the list, and what it is good for. Of a step of the gear both are the gear's own words for the step that comes next, so that they cannot differ from what one gets.
        public string Name => step is { } thing ? Gear.Name(thing) : name;
        public string Does => step is { } thing ? Gear.Gain(thing) : does;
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
        new(Ware.Pane, "판유리 한 장", 11, 1, "창경 바닥에 댄다", 1), // flat: the lantern's glass is a curved chimney
        new(Ware.Lead, "납 한 덩이", 12, 1, "녹여서 수심추를 붓는다", 1),
        new(Ware.Sheet, "돛천 한 폭", 11, 1, "질긴 천이 드는 데 쓴다", 1),
        new(Ware.Brass, "놋쇠 붙이", 12, 1, "릴과 낚싯대를 손볼 때 쓴다", 1),
        new(Ware.Tar, "타르 한 통", 12, 1, "배 바닥을 손볼 때 쓴다", 1),
        // What three to four days bring, a little above the dearest step of the gear: nobody can make them, and they are always aboard, to be saved up for.
        new(Ware.Glasses, "편광 안경", 36, 1, "낮에 4~5 m 앞 물속이 더 또렷하다", 1),
        new(Ware.Flies, "플라이", 8, 1, "상자에 아직 없는 것 하나", comes: Comes.Now),
        new(Ware.Yarn, "털실", 12, 1, "사슴 털 두 줌을 대신한다", comes: Comes.Now),
        new(Ware.Cloth, null, 24, 1, null, step: Gear.Thing.Cloth, comes: Comes.Now),
        new(Ware.Floats, null, 26, 1, null, step: Gear.Thing.Float, comes: Comes.Now),
        new(Ware.Leather, null, 28, 1, null, step: Gear.Thing.Oar, comes: Comes.Now),
        new(Ware.Handle, null, 33, 1, null, step: Gear.Thing.Reel, comes: Comes.Now),
        new(Ware.Keel, null, 33, 1, null, step: Gear.Thing.Hull, comes: Comes.Now),
        new(Ware.Cradle, null, 24, 1, null, step: Gear.Thing.Cradle, comes: Comes.Now),
        new(Ware.Bowlamp, null, 26, 1, null, step: Gear.Thing.Bowlamp, comes: Comes.Now),
        new(Ware.Rumour, "소문 쪽지", 10, 1, "못 만난 물고기 하나의 때와 자리", comes: Comes.Seldom),
        new(Ware.Blanket, "털 담요", 26, 1, "앉아 있으면 몸이 천천히 식는다", 1, comes: Comes.Seldom),
        new(Ware.Mantle, null, 30, 1, null, step: Gear.Thing.Lantern, comes: Comes.Seldom),
    };

    /// How many of a sort are taken in one visit, by Barter.
    static readonly int[] most = { 6, 3, 2, 3, 2, 2, 3 };
    /// What one of a sort is worth; `kg` only for fresh fish.
    public static int Worth(Barter sort, float kg = 0) => sort switch
    {
        Barter.Fish => Math.Min(8, 1 + (int)Math.Round(Math.Max(0, kg) * 4)),
        Barter.Dried => 4, Barter.Lure => 5, Barter.Fly => 3, Barter.Smoked => 6, _ => 1,
    };

    /// What the trader would like to find next time and pays double for; nothing is lost by leaving it. `many` 0: nothing. `kind` "": any fish.
    [Serializable] public class Wish
    {
        public Barter sort; public string kind = ""; public float kg; public int many;
        public Wish Copy() => (Wish)MemberwiseClone();
        internal bool Fits(Barter s, float weight, string of) => many > 0 && s == sort && weight >= kg && (string.IsNullOrEmpty(kind) || of == kind);
        /// "말린 생선 둘", "300 g 넘는 산천어 하나".
        public string Words => many <= 0 ? null : (sort == Barter.Fish ? $"{kg * 1000:0} g 넘는 {kind}" : Name(sort)) + (many > 1 ? " 둘" : " 하나");
    }
    public static string Name(Barter sort) => sort switch { Barter.Dried => "말린 생선", Barter.Lure => "깎은 루어", Barter.Fly => "손수 맨 플라이", Barter.Feather => "새 깃털", Barter.Hair => "사슴 털", Barter.Smoked => "훈제 생선", _ => "물고기" };

    [Serializable] public class Book { public int tally, day = -1; public List<int> sold = new(), taken = new(), have = new(), stock = new(); public Wish asks = new(), next = new(); public bool told, warned, worn; }
    static Book book = new();

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Restore(null);

    public static Book Kept() => new() { tally = book.tally, day = book.day, told = book.told, warned = book.warned, worn = book.worn, asks = book.asks.Copy(), next = book.next.Copy(), stock = new(book.stock), sold = new(book.sold), taken = new(book.taken), have = new(book.have) };
    /// Also a save from before the trader (null) or from before the last goods (shorter lists).
    public static void Restore(Book kept)
    {
        static List<int> Fit(List<int> of, int many) => Enumerable.Range(0, many).Select(i => of != null && i < of.Count ? Math.Max(0, of[i]) : 0).ToList();
        kept ??= new();
        book = new() { tally = Math.Max(0, kept.tally), day = kept.day, told = kept.told, warned = kept.warned, asks = kept.asks?.Copy() ?? new(), next = kept.next?.Copy() ?? new(), stock = kept.stock ?? new(), sold = Fit(kept.sold, Goods.Length), taken = Fit(kept.taken, most.Length), have = Fit(kept.have, Goods.Length) };
        Worn = kept.worn;
    }

    public static int Tally => book.tally;
    public static int Have(Ware ware) => book.have[(int)ware];
    /// The polarised glasses are on; only whoever has them can wear them.
    public static bool Worn { get => book.worn; set => book.worn = value && Have(Ware.Glasses) > 0; }
    /// Uses up one. False when there is none.
    public static bool Spend(Ware ware) { if (Have(ware) == 0) return false; book.have[(int)ware]--; return true; }

    /// A visit begins: new goods, room for more, and what was asked for last time counts now. The same day again changes nothing. `can`: whether a good is of use to the traveller at all, for what this cannot know; `caught` and `ties`: what fish the traveller has had, and whether flies are tied.
    public static void Moor(int day, Func<Good, bool> can = null, List<Catch> caught = null, bool ties = false)
    {
        if (book.day == day) return;
        (book.day, book.told, book.warned, book.sold, book.taken) = (day, false, false, new(new int[Goods.Length]), new(new int[most.Length]));
        var dice = new Random(day * 7919); // shortcut: the same for every journey, until a journey has a number of its own
        List<int> Some(Comes comes, int many) => Goods.Where(g => g.comes == comes && Fits(g) && (can == null || can(g))).OrderBy(_ => dice.Next()).Take(many).Select(g => (int)g.ware).ToList();
        book.stock = Some(Comes.Now, 3);
        if ((day / 5 * 2 + (day % 5 > 2 ? 1 : 0)) % 3 == 2) // the third visit, the sixth
            book.stock.AddRange(Some(Comes.Seldom, 1));
        (book.asks, book.next) = (book.next, new Wish { sort = Barter.Dried, many = 2 });
        // A fish only of a kind that was caught in the last days, and lighter than that one: such a one can be had again by then.
        var may = new List<Wish> { book.next };
        if (Gear.Level(Gear.Thing.Smoker) > 0) may.Add(new Wish { sort = Barter.Smoked, many = 2 });
        if (ties) may.Add(new Wish { sort = Barter.Fly, many = 2 });
        foreach (var k in (caught ?? new()).Where(c => c.hours > (day - 4) * 24 && c.kg >= 0.13f).GroupBy(c => c.kind))
            may.Add(new Wish { sort = Barter.Fish, kind = k.Key, kg = MathF.Floor(k.Max(c => c.kg) * 8) / 10, many = 1 });
        may.RemoveAll(w => may.Count > 1 && w.Words == book.asks.Words);
        book.next = may[dice.Next(may.Count)];
    }

    /// What is asked for on this visit while some of it is wanting, and for the next one; null for nothing.
    public static string Asks => book.asks.Words;
    public static string Next => book.next.Words;
    /// What one of a sort brings above its worth because it was asked for: as much again.
    public static int More(Barter sort, float kg = 0, string kind = "") => book.asks.Fits(sort, kg, kind) ? Worth(sort, kg) : 0;

    /// True once in a visit: for the word that it has come, and the one that it goes.
    public static bool Tell(bool going) { bool was = going ? book.warned : book.told; if (going) book.warned = true; book.told = true; return !was; }

    /// Whether the traveller could use it: a step left to make that takes none of the trader's parts, a part one of the steps to come asks for; one blanket and one pair of glasses are enough.
    static bool Fits(in Good good) => (Stuff.Of(good.ware) is not { } part || Gear.Wants(part)) && (good.ware is not (Ware.Blanket or Ware.Glasses) || Have(good.ware) == 0) && (good.step is not { } thing || Gear.Next(thing) is { } next && !next.needs.Any(Stuff.Bought));
    /// Whether it is aboard on this visit.
    public static bool Aboard(in Good good) => Fits(good) && book.sold[(int)good.ware] < good.most && (good.comes == Comes.Always || book.stock.Contains((int)good.ware));

    /// Kilograms of a fish as one mostly has them: what it brings is said beside the prices.
    public const float Usual = 0.3f;
    /// A part that something one could make now, by what one has caught, is still short of.
    public static bool Wanted(in Good good, List<Catch> caught) => Stuff.Of(good.ware) is { } part && Enum.GetValues(typeof(Gear.Thing)).Cast<Gear.Thing>().Any(t => Gear.Next(t) is { } s && s.Learnt(caught) && Gear.Missing(s.needs, Stuff.Have).Any(m => m.food == part));
    /// Its place in the list, smallest first: what can be had now, then what the bench is short of, then the rest. In each the order of the table.
    public static int Rank(in Good good, bool now, List<Catch> caught) => now ? 0 : Wanted(good, caught) ? 1 : 2;

    /// Written off and handed over; what is given at once is the caller's to give, but for a step of the gear.
    public static bool Take(in Good good)
    {
        if (!Aboard(good) || good.price > book.tally) return false;
        book.tally -= good.price;
        book.sold[(int)good.ware]++;
        if (Stuff.Of(good.ware) is { } part) Stuff.Put(part, good.lot); else book.have[(int)good.ware] += good.lot;
        if (good.step is { } thing) Gear.Made(thing);
        return true;
    }

    /// How many more of a sort he takes today.
    public static int Room(Barter sort) => most[(int)sort] - book.taken[(int)sort];
    /// Written down; what it was worth, 0 when he has enough of them.
    public static int Bring(Barter sort, float kg = 0, string kind = "")
    {
        if (Room(sort) <= 0) return 0;
        book.taken[(int)sort]++;
        int more = More(sort, kg, kind), worth = Worth(sort, kg) + more;
        if (more > 0) book.asks.many--;
        book.tally += worth;
        return worth;
    }
}
