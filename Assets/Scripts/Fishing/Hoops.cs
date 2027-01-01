using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The casting hoop of willow (Gear.Thing.Hoop): five casts a round into it from the stake on the bank, at 9 m, then 12, then 15. Three of five and it may float further out, and a strip of cloth is tied on.
/// It changes nothing about fish: what it leaves is the hand that has learnt how long to press, and the best round of each distance.
public static class Hoops
{
    public static readonly int[] Far = { 9, 12, 15 }; // m from the stake. Further out the aim ring runs 100 m a second while the button is held: the hoop lay under it for 15 ms, which no hand can learn
    public static readonly string[] Cloths = { "빨간", "파란", "노란" };
    public const int Round = 5, Enough = 3;
    public const float Wide = 0.7f, Edge = 0.12f; // m: its radius; and how far beside it a cast still counts, the float being as broad as the rim
    const float Meant = 5, Aside = 3; // m: a cast that comes down further off was not meant for it

    [Serializable] public class Kept { public int at = -1, thrown, hits; public int[] best = new int[3]; }
    static Kept now = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => now = new();
    public static Kept Keep() => now;
    public static void Restore(Kept kept)
    {
        now = kept?.best is { Length: 3 } ? kept : new();
        for (int i = 0; i < 3; i++) now.best[i] = Math.Clamp(now.best[i], 0, Round);
        now.at = Math.Clamp(now.at, -1, Math.Min(Learnt, 2));
        (now.thrown, now.hits) = (Math.Clamp(now.thrown, 0, Round - 1), Math.Clamp(now.hits, 0, Math.Max(0, now.thrown)));
    }

    /// Which distance it floats at, -1 on the bank.
    public static int At => now.at;
    public static int Best(int i) => now.best[i];
    public static int Thrown => now.thrown;
    /// Distances mastered, one after the other.
    public static int Learnt { get { int n = 0; while (n < 3 && now.best[n] >= Enough) n++; return n; } }

    /// Where it goes from here: from the bank to the distance one is learning, or the first when all are; then outward as far as one may, and back to the bank.
    public static int Next => now.at < 0 ? Learnt % 3 : now.at < Math.Min(Learnt, 2) ? now.at + 1 : -1;
    public static void Move(int to) => (now.at, now.thrown, now.hits) = (to, 0, 0);

    public static bool Aimed(float beyond, float right) => Math.Abs(beyond) < Meant && Math.Abs(right) < Aside;

    /// A cast came down so many metres beyond the middle of it and to the right: what is said. `tied`: a strip of cloth comes on now.
    public static string Cast(float beyond, float right, bool press, out bool tied)
    {
        bool inside = beyond * beyond + right * right < (Wide + Edge) * (Wide + Edge);
        now.thrown++;
        if (inside) now.hits++;
        int i = now.at, before = Learnt;
        string count = $"   {Round}번 중 {now.thrown}번째, 들어간 것 {now.hits}", said = inside ? "고리 안이다!" : Off(beyond, right, press);
        tied = false;
        if (now.thrown < Round) return said + count;
        int hits = now.hits;
        bool better = hits > now.best[i];
        if (better) now.best[i] = hits;
        (now.thrown, now.hits) = (0, 0);
        tied = Learnt > before;
        string all = $"다섯 번에 {Times(hits)}";
        if (tied) return $"{all}! 고리에 {Cloths[i]} 천을 묶었다. " + (Learnt < 3 ? $"말뚝을 보고 E로 고리를 {Far[Learnt]} m로 보내세요" : "이제 세 거리가 모두 손에 익었습니다");
        if (hits >= Enough) return better ? $"{all}! {Far[i]} m에서 가장 잘 던졌다" : $"{all}. {Far[i]} m에서 가장 잘한 것은 {Times(now.best[i])}";
        return inside ? $"{all}. 세 번 들어가면 익힌 것입니다. 다시 던져 보세요" : $"{all}. 마지막은 {said}";
    }

    static string Times(int n) => n switch { 0 => "한 번도 못 넣었다", 1 => "한 번", 2 => "두 번", 3 => "세 번", 4 => "네 번", _ => "다섯 번" };

    /// The larger of the two errors, and what to do about it; `press`: a longer press throws further. The fly goes as far as there is line out: each stroke lets out more, winding takes it in.
    static string Off(float beyond, float right, bool press)
    {
        string M(float m) => Math.Max(0.5, Math.Round(Math.Abs(m) * 2) / 2).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " m";
        if (Math.Abs(right) > Math.Abs(beyond)) return right > 0 ? $"오른쪽으로 {M(right)} 벗어났다. 조금 왼쪽을 보세요" : $"왼쪽으로 {M(right)} 벗어났다. 조금 오른쪽을 보세요";
        return beyond < 0 ? $"{M(beyond)} 짧았다." + (press ? " 조금 더 오래 누르세요" : " 앞뒤로 한 번 더 흔들어 줄을 늘이세요") : $"{M(beyond)} 길었다." + (press ? " 조금 더 짧게 누르세요" : " 줄을 조금 감고 다시 던지세요");
    }

    /// For the notebook, a line each.
    public static IEnumerable<string> Lines() => Enumerable.Range(0, Math.Min(Learnt + 1, 3)).Select(i => now.best[i] == 0 ? $"{Far[i]} m: 아직 한 번도 못 넣었다." : $"{Far[i]} m: 다섯 번에 {Times(now.best[i])}." + (now.best[i] >= Enough ? $" {Cloths[i]} 천." : ""));
    /// What is still to be learnt, or null.
    public static string Ahead => Learnt > 2 ? null : $"버들 고리에 {Far[Learnt]} m에서 다섯 번 던져 세 번 넣어 보기.";
}
