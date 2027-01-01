using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum Food { Mushroom, Berries, Garlic, Twigs, Fish, Caddis, Worm, Hopper, Scrap, Feather, Hair, Dried, Smoked, Cord = 20, Oil, Coal, Resin, Leather, Tar, Brass, Nails, Thread, Sheet, Wick, Glass, Pane, Lead } // Caddis to Scrap are bait, Feather and Hair for tying flies; saves hold the numbers; from Cord on it lies in the box at the bench (Stuff)

/// A pot of water and what was put into it. Its public fields are its save.
[Serializable]
public class StewSim
{
    [Serializable] public class Piece { public Food food; public float cooked; public string kind = ""; } // cooked: 1 done, over 2.2 falling apart; kind: of fish, see Flavour

    public const int Most = 6;
    const float Air = 12, Step = 0.1f, Bowl = 0.3f;

    /// 0 to 1, a full pot.
    public float water;
    public float temperature = Air;
    public List<Piece> pieces = new();
    /// What each food has given to the water, by Food. 1 is a good strength.
    public float[] flavour = new float[5];
    /// Scorched at the bottom, 0 to 1.
    public float stuck;

    /// 0 still, 0.2 simmering, 1 a rolling boil.
    public float Boil { get; private set; }
    float left, settled;

    public bool Has(Food food) => flavour[(int)food] > 0.12f || pieces.Exists(p => p.food == food);
    public bool Plain => pieces.Count == 0 && !Has(Food.Mushroom) && !Has(Food.Fish) && !Has(Food.Garlic) && !Has(Food.Berries);
    public bool Hot => water > 0.02f && temperature > 45;
    /// Nothing solid in it that would not go through the neck of a flask.
    /// Hot, enough of it, and nothing raw in it: it can go into the thermos.
    public bool Pours => temperature > 70 && water > 0.35f && (Tea || Edible);
    public bool Tea => !Has(Food.Fish) && !Has(Food.Mushroom);
    /// Something in it has been cooking for a while.
    /// What the pot is doing, plainly, for the one at it: never a guess when to eat it.
    public string Line()
    {
        if (water < 0.05f) return "냄비가 비었습니다";
        if (pieces.Count == 0) return Plain ? temperature < 90 ? "물이 데워지는 중" : "끓습니다" : temperature < 90 ? "데워지는 중" : "끓습니다";
        float least = float.MaxValue, most = 0;
        foreach (var p in pieces) (least, most) = (Mathf.Min(least, p.cooked), Mathf.Max(most, p.cooked));
        if (most > 2.2f) return "너무 오래 끓어 풀어졌습니다";
        if (least < 0.3f) return temperature < 90 ? "덜 익음, 데워지는 중" : "덜 익음";
        if (least < 1) return "거의 익음";
        return "알맞게 익음, 그릇에 뜨세요";
    }

    public bool Edible => water > 0.02f && pieces.TrueForAll(p => p.cooked >= (p.food == Food.Fish ? 0.8f : 0.3f)) && !Plain;

    /// Tops it up with cold water, to the brim or so far.
    public void Fill(float to = 1)
    {
        if (to <= water) return;
        temperature = Mathf.Lerp(Air, temperature, water / to);
        Thin(water / to);
        water = to;
    }

    void Thin(float share) { for (int i = 0; i < flavour.Length; i++) flavour[i] *= share; }

    public void Empty()
    {
        pieces.Clear();
        Array.Clear(flavour, 0, flavour.Length);
        water = stuck = settled = Boil = 0;
        temperature = Air;
    }

    /// cooked: how far it already is (a fish half roasted on the stick goes on from there).
    public bool Add(Food food, string kind = "", float cooked = 0)
    {
        if (food == Food.Twigs || pieces.Count >= Most || water < 0.1f) return false;
        pieces.Add(new Piece { food = food, kind = kind ?? "", cooked = cooked });
        temperature = Mathf.Max(Air, temperature - (food == Food.Fish ? 14 : 4));
        return true;
    }

    public void Stir(float dt) => settled = Mathf.Max(0, settled - dt * 0.6f);

    /// Heat is what FireSim.HeatAt gives for the bottom of the pot.
    public void Tick(float dt, float heat)
    {
        for (left += dt; left >= Step; left -= Step) Advance(heat);
    }

    void Advance(float heat)
    {
        float to = Air + heat * 0.85f; // the sides lose some of it
        temperature += (to - temperature) * Step / (190 * (0.25f + water));
        if (water <= 0.02f)
        {
            Boil = 0;
            if (pieces.Count > 0 && temperature > 130) stuck = Mathf.Min(1, stuck + Step / 30);
            temperature = Mathf.Min(temperature, 250);
            return;
        }
        // Water gets no hotter than boiling; what the fire gives beyond that makes it boil harder.
        temperature = Mathf.Min(temperature, 100);
        Boil = Mathf.Max(0.22f * Mathf.SmoothStep(0, 1, (temperature - 84) / 13), temperature > 99 ? Mathf.Clamp01((to - 105) / 170) : 0);
        water = Mathf.Max(0, water - Boil * Step / 900);

        float cooking = Mathf.SmoothStep(0, 1, (temperature - 62) / 30), solid = 0;
        foreach (var p in pieces)
        {
            float before = Mathf.Min(1, p.cooked);
            p.cooked = Mathf.Min(3, p.cooked + cooking * Step / (p.food switch { Food.Fish => 60, Food.Mushroom => 50, Food.Berries => 30, _ => 18 }));
            flavour[(int)p.food] += (Mathf.Min(1, p.cooked) - before) / Mathf.Max(0.3f, water);
            solid += p.food is Food.Fish or Food.Mushroom ? 1 : 0.3f;
        }
        settled = Mathf.Min(2, settled + Boil * solid * Step / 120);
        if (settled > 1) stuck = Mathf.Min(1, stuck + Boil * Step / 60);
    }

    /// Murk in alpha: 0 clear water to 1 opaque.
    public Color Colour
    {
        get
        {
            var sum = Color.clear;
            void Mix(Color c, float amount) { sum += c * amount; sum.a += amount - c.a * amount; }
            Mix(new Color(0.62f, 0.52f, 0.36f), flavour[(int)Food.Fish]);
            Mix(new Color(0.30f, 0.16f, 0.06f), flavour[(int)Food.Mushroom]);
            Mix(new Color(0.16f, 0.012f, 0.06f), flavour[(int)Food.Berries] * 1.3f);
            Mix(new Color(0.34f, 0.36f, 0.12f), flavour[(int)Food.Garlic] * 0.4f);
            Mix(new Color(0.05f, 0.03f, 0.02f), stuck * 1.5f);
            float all = sum.a;
            if (all < 1e-4f) return Color.clear;
            return new Color(sum.r / all, sum.g / all, sum.b / all, 1 - Mathf.Exp(-1.5f * all));
        }
    }

    /// One bowl out of the pot: what floats in it. The pot keeps the rest.
    public List<Food> Ladle()
    {
        int bowls = Mathf.Max(1, Mathf.CeilToInt(water / Bowl - 0.15f)), take = Mathf.CeilToInt(pieces.Count / (float)bowls);
        var served = new List<Food>();
        for (int i = 0; i < take; i++) { served.Add(pieces[0].food); pieces.RemoveAt(0); }
        water -= Bowl;
        if (bowls == 1 || water < 0.06f) Empty();
        return served;
    }

    /// Hot liquid into the flask. False when there is too little.
    public bool Draw(float amount)
    {
        if (water < amount) return false;
        water -= amount;
        if (water < 0.06f) Empty();
        return true;
    }

    static bool Closed(string word) => word.Length > 0 && word[^1] >= 0xAC00 && word[^1] <= 0xD7A3 && (word[^1] - 0xAC00) % 28 != 0;
    static string With(string word) => Closed(word) ? "과" : "와";
    static string Subject(string word) => Closed(word) ? "이" : "가";

    public string Taste()
    {
        bool fish = Has(Food.Fish), mushroom = Has(Food.Mushroom), garlic = Has(Food.Garlic), berries = Has(Food.Berries);
        if (stuck > 0.4f) return "바닥이 눌었다. 국물에서 탄내가 난다";
        if (pieces.Exists(p => p.food == Food.Fish && p.cooked < 0.8f)) return "생선 속이 아직 차다. 조금 더 끓일 걸 그랬다";
        if (temperature < 45) return "다 식어 버렸다. 그래도 맛은 남아 있다";
        if (pieces.Exists(p => p.food == Food.Fish && p.cooked > 2.2f)) return "너무 오래 끓었다. 살이 다 풀어져 걸쭉하다";
        // What the fish themselves gave: the mud of a carp goes only with long simmering or wild garlic, oily ones make it rich, two kinds make it deep.
        var kinds = pieces.Where(p => p.food == Food.Fish && p.kind != "").Select(p => p.kind).Distinct().ToList();
        if (pieces.Exists(p => p.food == Food.Fish && Flavour.For(p.kind).muddy > 0.5f && p.cooked < 1.6f) && !garlic) return "국물에서 흙내가 난다. 더 오래 끓이거나 산마늘을 넣을 걸 그랬다";
        if (kinds.Count >= 2) return $"{kinds[0]}{With(kinds[0])} {kinds[1]}{(kinds.Count > 2 ? " 들이" : Subject(kinds[1]))} 한 냄비에서 섞였다. 국물이 여러 겹으로 깊다";
        if (kinds.Count == 1 && Flavour.For(kinds[0]).oily >= 0.6f && !mushroom && !garlic && !berries) return $"{kinds[0]}{Subject(kinds[0])} 기름을 내어 국물이 진하고 고소하다";
        if (fish && mushroom && garlic) return "버섯 향이 밴 국물에 산마늘이 알싸하다. 더 바랄 것이 없다";
        if (fish && berries) return "베리가 터져 국물이 새콤하다. 생선과 뜻밖에 어울린다";
        if (fish && garlic) return "산마늘이 비린내를 걷어 갔다. 국물이 맑고 알싸하다";
        if (fish && mushroom) return "버섯이 국물을 깊게 만들었다. 생선살이 부드럽게 풀린다";
        if (fish) return "아무것도 더하지 않은 맑은 맛이다. 호수 냄새가 난다";
        if (mushroom && berries) return "버섯과 베리가 서로 모르는 척한다. 그래도 따뜻하다";
        if (mushroom && garlic) return "버섯은 쫄깃하고 산마늘은 달큰하다. 숲을 떠먹는 것 같다";
        if (mushroom) return "흙냄새가 나는 진한 국물이다. 뒷맛이 고소하다";
        if (garlic && berries) return "알싸하고 새콤하다. 이상한데 자꾸 손이 간다";
        if (garlic) return "산마늘 향이 코끝까지 올라온다";
        if (berries) return "새콤하고 달다. 혀끝이 보랏빛으로 물든다";
        return "뜨거운 물이다. 맛은 없어도 손이 녹는다";
    }
}
