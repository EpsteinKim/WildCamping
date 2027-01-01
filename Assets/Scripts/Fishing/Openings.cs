using System;
using System.Collections.Generic;
using System.Linq;

/// What a catch leads to: a fly to tie or a lure in other colours, each opened by a fish that showed why. Read off the catches alone, so an older journey has whatever it has earned.
public static class Openings
{
    public readonly struct Opening
    {
        public readonly string key, learnt, told; // for the diary; and once on the screen: what the fish showed and what to do with it
        internal readonly Predicate<Catch> by;
        internal Opening(string key, string learnt, string told, Predicate<Catch> by) => (this.key, this.learnt, this.told, this.by) = (key, learnt, told, by);
    }

    public const string Midge = "midge", Mayfly = "mayfly", Moth = "moth", Larva = "larva", Caddis = "caddis", Dark = "dark", Silver = "silver";

    // A stomach is only seen in a fish that was kept.
    static bool Insects(Catch c) => !c.released && Species.Of(c.kind) is { } who && who.Taste(Offer.Caddis) >= 0.5f;

    static bool Under(Insect on, Catch c) => Hatches.Now(c.hours, Weather.At(c.hours).Rain) == on;

    public static readonly Opening[] All =
    {
        new(Midge, "깔따구 떼 밑에서 한 마리 낚고 닮은 파리 매는 법을 알았다", "깔따구가 떼로 나는 때에 물었다. 불가의 작업대에서 깃털과 털로 닮은 파리를 맬 수 있습니다", c => Under(Insect.Midge, c)),
        new(Mayfly, "하루살이 떼 밑에서 한 마리 낚고 닮은 파리 매는 법을 알았다", "하루살이가 떼로 나는 때에 물었다. 불가의 작업대에서 깃털과 털로 닮은 파리를 맬 수 있습니다", c => Under(Insect.Mayfly, c)),
        new(Moth, "밤 물고기가 떨어진 나방을 먹는 것을 보고 닮은 파리 매는 법을 알았다", "밤에는 물에 떨어진 나방을 먹는다. 불가의 작업대에서 깃털과 털로 닮은 파리를 맬 수 있습니다", c => Night(c.hours) && Beats.Way(c.by) == "fly"),
        new(Caddis, "개울 위를 나는 날도래를 물고기가 받아먹는 것을 보고 닮은 파리 매는 법을 알았다", "개울 위를 낮게 나는 날도래를 먹고 있다. 불가의 작업대에서 깃털과 털로 닮은 파리를 맬 수 있습니다",
            c => BaitHours.CaddisFlight(c.hours) && Weather.At(c.hours).Rain <= 0.12f && Beats.Way(c.by) == "fly" && Beats.Of(c) is Beats.Pool or Beats.Run or Beats.Mouth),
        new(Larva, "배 속의 날도래 애벌레를 보고 닮은 님프 매는 법을 알았다", "배 속에 날도래 애벌레가 가득하다. 불가의 작업대에서 깃털과 털로 닮은 님프를 맬 수 있습니다",
            c => Insects(c) && Beats.Of(c) is Beats.Pool or Beats.Run or Beats.Mouth),
        new(Dark, "밤 물고기는 검은 그림자를 보고 문다. 스푼 하나를 그을렸다", "밤 물고기는 위로 지나는 검은 그림자를 보고 문다. 그을린 검은 스푼이 생겼습니다",
            c => Night(c.hours)),
        new(Silver, "큰 물고기가 쫓는 은빛 잔고기를 보고 나무 루어 하나를 은빛으로 칠했다", "큰 물고기가 쫓는 은빛 잔고기다. 이 빛깔로 칠한 나무 루어가 생겼습니다",
            c => c.kind is "피라미" or "빙어"),
    };

    public static bool Night(double clock) => clock % 24 is >= 20.5 or < 4.5;
    public static bool Open(string key, List<Catch> all) => all.Exists(Array.Find(All, o => o.key == key).by);
    /// What was learnt on a day, for its note in the diary.
    public static IEnumerable<string> On(int day, List<Catch> all) =>
        All.Where(o => all.Where(c => o.by(c)).Select(c => c.hours).DefaultIfEmpty(-1).Min() is var first && first >= 0 && (int)(first / 24) == day).Select(o => o.learnt);
}
