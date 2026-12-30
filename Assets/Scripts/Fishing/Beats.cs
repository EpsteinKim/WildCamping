using System;
using System.Collections.Generic;
using System.Linq;

/// The places one fishes at, each with its own fish and hours. What lives there is asked of the table of the kinds (Species), never written down twice;
/// the notebook has a line for each, which knows only what was landed there and otherwise wonders.
public static class Beats
{
    public const string Shore = "호숫가", Wood = "잠긴 나무", Pool = "폭포 밑", Run = "개울 여울", Bend = "개울 굽이", Mouth = "개울 어귀", Drop = "배 위 깊은 물", Isle = "섬 둘레";

    public readonly struct Reach
    {
        public readonly string name, riddle;
        public readonly Waters waters;
        public readonly float shallow, deep; // metres, where a line usually lies there
        public readonly string[] ways;       // that reach its fish, see Way; not the lure in the brook, where next to none is taken yet (WalkCheck.RodCount, 2026-12-29)
        public Reach(string name, Waters waters, float shallow, float deep, string ways, string riddle) => (this.name, this.waters, this.shallow, this.deep, this.ways, this.riddle) = (name, waters, shallow, deep, ways.Split(' '), riddle);
    }

    public static readonly Reach[] All =
    {
        new(Shore, Waters.Lake | Waters.Rocks, 1.2f, 4, "float lure ledger", "낮에는 잔물결만 인다. 해가 낮을 때는 어떨까."),
        new(Wood, Waters.Lake | Waters.Bay, 1.2f, 3, "float ledger lure", "물에 선 줄기 사이로 밤이면 무언가 느리게 움직인다."),
        new(Pool, Waters.Fall, 1.5f, 2.7f, "float nymph fly ledger", "흰 거품 밑은 깊고 차다. 무엇이 물살을 거슬러 서 있을까."),
        new(Run, Waters.Stream, 0.45f, 0.7f, "fly nymph", "빠른 물속에도 물 위를 올려다보는 눈이 있다."),
        new(Bend, Waters.Stream, 0.45f, 0.9f, "float fly nymph ledger", "물이 쉬어 가는 곳. 비 온 뒤의 밤에는 바닥이 달라진다."),
        new(Mouth, Waters.Lake | Waters.Mouth, 1.7f, 3, "float lure", "비가 오면 개울이 먹을 것을 싣고 온다. 누가 기다리고 있을까."),
        new(Drop, Waters.Lake | Waters.Middle, 5, 9, "lure float", "배 밑이 갑자기 검어진다. 줄은 어디까지 내려갈까."),
        new(Isle, Waters.Lake | Waters.Island, 2, 5, "float lure", "아침이면 물속에서 은빛이 번쩍인다. 아주 작은 것들이다."),
    };

    /// Where a fish was landed: noted with it since 2026-12-29; of one from before, what its place on the map tells for sure.
    public static string Of(Catch c) => !string.IsNullOrEmpty(c.reach) ? c.reach : c.where switch
    {
        "동쪽 물가" or "먼 물가" or "쓰러진 전나무 끝" => Shore, "잠긴 나무" => Wood, "호수 한가운데" => Drop, "섬" => Isle,
        { } w when w.StartsWith("폭포") => Pool,
        _ => null,
    };

    /// How it was caught, of Catch.by: float, ledger, fly, nymph or lure.
    public static string Way(string by) => by?.Split(':')[0] switch { "ledger" => "ledger", "fly" or "tied" => "fly", "nymph" => "nymph", "lure" => "lure", _ => "float" };
    /// The same with 로, for "저녁에 파리로".
    public static string With(string way) => way switch { "ledger" => "봉돌로", "fly" => "파리로", "nymph" => "님프로", "lure" => "루어로", _ => "찌로" };

    /// Whether `who` can be had there at that hour, dry weather or wet, on a line of the kind that takes it best.
    public static bool Lives(Species who, in Reach r, float hour, float spate = 1, bool ledger = true)
    {
        foreach (float depth in new[] { r.shallow, (r.shallow + r.deep) / 2, r.deep })
        {
            var spot = new Spot { waters = r.waters, depth = depth, hour = hour, weeds = 1, timber = 1, ledger = ledger && Array.IndexOf(r.ways, "ledger") >= 0, spate = spate };
            if (Array.Exists(who.haunts, h => h.Fits(spot))) return true;
        }
        return false;
    }
    /// The heaviest of a kind that can come there at that hour, 0 when none does.
    public static float Largest(Species who, string reach, float hour)
    {
        var r = Array.Find(All, b => b.name == reach);
        float most = 0;
        foreach (float depth in new[] { r.shallow, (r.shallow + r.deep) / 2, r.deep })
        {
            var spot = new Spot { waters = r.waters, depth = depth, hour = hour, weeds = 1, timber = 1, ledger = true, spate = 1 };
            int i = Array.FindIndex(who.haunts, h => h.Fits(spot));
            if (i >= 0) most = Math.Max(most, who.haunts[i].large);
        }
        return most;
    }
    static bool Resident(Species who, Reach r) => !who.single && Enumerable.Range(0, 24).Any(h => Lives(who, r, h + 0.5f));

    /// Its line in the notebook: whom one has met there, when and how; that there are more, when there are; or only what it looks like from the bank.
    public static string Line(Reach r, List<Catch> all)
    {
        var met = all.Where(c => Of(c) == r.name).ToList();
        if (met.Count == 0) return r.riddle;
        static T Most<T>(IEnumerable<T> some) => some.GroupBy(s => s).OrderByDescending(g => g.Count()).First().Key;
        var kinds = met.GroupBy(c => c.kind).OrderByDescending(g => g.Count()).ToList();
        string known = string.Join(", ", kinds.Take(3).Select(g => $"{g.Key} {Most(g.Select(c => Diary.PartOf(c.hours)))}에{(g.Where(c => c.by != null).Select(c => Way(c.by)).ToList() is { Count: > 0 } ways ? " " + With(Most(ways)) : "")}")); // from before it was written down how: not said
        int more = Species.All.Count(s => Resident(s, r) && kinds.TrueForAll(k => k.Key != s.name));
        return known + (kinds.Count > 3 ? $", 그 밖에 {kinds.Count - 3}가지." : ".") + (more > 1 ? " 아직 못 만난 것들이 있다." : more == 1 ? " 하나는 아직 못 만났다." : " 여기 사는 것은 다 만났다.");
    }
}
