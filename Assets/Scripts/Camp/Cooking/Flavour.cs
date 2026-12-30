using System.Collections.Generic;

/// How each kind eats when it is done right, and what that asks of the cook. The line is also what the notebook keeps from the first time it was eaten.
public static class Flavour
{
    public readonly struct Of
    {
        public readonly string line;
        /// Oily kinds crisp their skin and warm one longer; muddy ones taste of the bottom unless cooked long or eaten with wild garlic.
        public readonly float oily, muddy;
        public Of(string line, float oily = 0, float muddy = 0) => (this.line, this.oily, this.muddy) = (line, oily, muddy);
    }

    static readonly Dictionary<string, Of> table = new()
    {
        ["무지개송어"] = new("무지개송어는 기름이 돌아 껍질이 바삭하고 살이 분홍빛으로 달다", oily: 0.6f),
        ["곤들매기"] = new("곤들매기는 기름지고 살이 단단하다. 찬물 냄새가 난다", oily: 0.7f),
        ["피라미"] = new("피라미는 통째로 씹힌다. 잔가시까지 고소하다", oily: 0.2f),
        ["메기"] = new("메기는 살이 희고 기름져 진하다. 오래 든든하다", oily: 0.8f, muddy: 0.3f),
        ["뱀장어"] = new("뱀장어는 기름이 배어 나와 달고 진하다. 몸이 오래 따뜻하다", oily: 1, muddy: 0.1f),
        ["늙은 곤들매기"] = new("늙은 곤들매기는 살이 질기고 진하다. 오래 산 맛이다", oily: 0.7f),
        ["붕어"] = new("붕어는 살이 희고 부드러운데 잔가시가 많다", muddy: 0.6f),
        ["잉어"] = new("잉어는 오래 익히니 흙내가 빠지고 살이 차지고 달다", muddy: 1),
        ["빙어"] = new("빙어는 통째로 먹는다. 오이 냄새가 나고 고소하다", oily: 0.3f),
        ["쏘가리"] = new("쏘가리는 살이 희고 달다. 결대로 쫀득하게 떨어진다"),
        ["산천어"] = new("산천어는 살이 곱고 담백하다. 계곡물 맛이 난다", oily: 0.4f),
        ["은곤들매기"] = new("은곤들매기는 기름이 맑고 살이 곱다. 깊고 찬 물 맛이다", oily: 0.6f),
    };

    public static Of For(string kind) => kind != null && table.TryGetValue(kind, out var f) ? f : default;

    /// Cooked long enough on both sides for the taste of the bottom to go: CookingSim's Cooked runs to 1.5.
    public static bool StillMuddy(string kind, float leftCooked, float rightCooked, bool garlic) => For(kind).muddy > 0.5f && !garlic && UnityEngine.Mathf.Min(leftCooked, rightCooked) < 1.3f;

    /// Kinds eaten at least once, done right. The notebook writes their line.
    public static readonly HashSet<string> Tasted = new();

    public static void Ate(string kind) { if (For(kind).line != null) Tasted.Add(kind); }

    /// How it eats out of the smoker: warm in the mouth, and of the alder.
    public static string Smoked(string kind)
    {
        var of = For(kind);
        string who = string.IsNullOrEmpty(kind) ? "물고기" : kind;
        return of.oily >= 0.6f ? $"훈제 {who}는 기름이 배어 촉촉하고, 오리나무 연기 맛이 짙다"
            : of.muddy > 0.5f ? $"훈제 {who}는 흙내가 가시고 연기 맛만 남았다. 살이 단단하다"
            : $"훈제 {who}는 껍질이 금빛으로 바삭하고 살이 결대로 떨어진다. 연기 냄새가 오래 남는다";
    }

    /// How it eats when it has hung in wind and smoke for a day: like the fish it was, only more so.
    public static string Dried(string kind)
    {
        var of = For(kind);
        string who = string.IsNullOrEmpty(kind) ? "물고기" : kind;
        return of.muddy > 0.5f ? $"말린 {who}는 흙내가 빠지고 쫀득하다. 오래 씹을수록 달다"
            : of.oily >= 0.6f ? $"말린 {who}는 기름이 배어 꾸덕하고 진하다. 연기 냄새가 난다"
            : $"말린 {who}는 결대로 찢어진다. 담백하고 고소하다";
    }
}
