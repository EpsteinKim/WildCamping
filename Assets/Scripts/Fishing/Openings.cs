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

    public const string Larva = "larva", Hopper = "hopper", Dark = "dark", Silver = "silver";

    // A stomach is only seen in a fish that was kept.
    static bool Insects(Catch c) => !c.released && Species.Of(c.kind) is { } who && who.Taste(Offer.Caddis) >= 0.5f;
    static bool Midday(Catch c) => c.hours % 24 is >= 11 and < 18;

    public static readonly Opening[] All =
    {
        new(Larva, "배 속의 날도래 애벌레를 보고 닮은 님프 매는 법을 알았다", "배 속에 날도래 애벌레가 가득하다. 모닥불 곁에서 깃털과 털로 닮은 님프를 맬 수 있습니다",
            c => Insects(c) && Beats.Of(c) is Beats.Pool or Beats.Run or Beats.Mouth),
        new(Hopper, "배 속의 메뚜기를 보고 닮은 파리 매는 법을 알았다", "배 속에 메뚜기가 들어 있다. 모닥불 곁에서 깃털과 털로 메뚜기 파리를 맬 수 있습니다",
            c => Insects(c) && Midday(c) && Beats.Of(c) is Beats.Shore or Beats.Wood or Beats.Bend || c.by != null && c.by.EndsWith(":7")),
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
