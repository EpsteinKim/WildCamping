using System;
using System.Collections.Generic;
using UnityEngine;

/// What lies on the hot stone: fish, fillets and mushrooms that are turned over, and herbs that give them their taste. Its public fields are its save.
[Serializable]
public class Platter
{
    [Serializable]
    public class Piece
    {
        public Food food;
        public int slot;
        /// Whole: a small fish as it was caught, which takes a row of its own. Turned: the left flank is down.
        public bool whole, turned;
        public float kg;
        public string kind = "";
        public CookingSim.Side left = new(), right = new();
        public bool garlic, berries; // has taken on their taste
        public float cooked; // herbs only: 1 done, over 4 burnt
        /// In the fingers: nothing happens to it.
        [NonSerialized] public bool held;
        [NonSerialized] CookingSim sim;

        public CookingSim Sim => sim ??= new CookingSim(kg, left, right);
        public CookingSim.Side Down => turned ? left : right;
        public bool Herb => food is Food.Garlic or Food.Berries;
        public bool Edible => !Herb && !held && left.Cooked > 0.3f && right.Cooked > 0.3f && Sim.Is != Doneness.Raw; // half raw it stays on the stone: nobody eats that by a stray press
    }

    public const int Slots = 6; // three rows of two, the nearest first
    public const float Whole = 0.5f; // kilograms up to which a fish goes on the stone whole: a 35 cm trout lies in a row of the slab (56 cm); a larger one is cut across in two

    public List<Piece> pieces = new();

    public float Sizzle { get; private set; }
    public float Steam { get; private set; }
    public float Smoke { get; private set; }

    public Piece At(int slot) => pieces.Find(p => p.slot == slot || p.whole && p.slot / 2 == slot / 2);

    /// A place for one more, or -1.
    public int Free(bool whole)
    {
        for (int s = 0; s < Slots; s += whole ? 2 : 1) if (At(s) == null && (!whole || At(s + 1) == null)) return s;
        return -1;
    }

    /// Heat is the temperature of the stone.
    public void Tick(float dt, float stone)
    {
        Sizzle = Steam = Smoke = 0;
        float hot = Mathf.InverseLerp(60, 150, stone);
        foreach (var h in pieces)
        {
            if (!h.Herb || h.held) continue;
            h.cooked = Mathf.Min(6, h.cooked + hot * dt / 32);
            Sizzle = Mathf.Max(Sizzle, hot * (h.cooked < 2 ? 0.35f : 0.1f));
            Smoke = Mathf.Max(Smoke, hot * Mathf.InverseLerp(3, 5, h.cooked) * 0.5f);
            if (h.cooked < 0.6f) continue;
            foreach (var p in pieces) if (!p.Herb && !p.held) { p.garlic |= h.food == Food.Garlic; p.berries |= h.food == Food.Berries; }
        }
        foreach (var p in pieces)
        {
            if (p.Herb || p.held) continue;
            p.Sim.Lie(dt, stone, p.turned);
            Sizzle = Mathf.Max(Sizzle, p.Sim.Sizzle(p.turned));
            Steam = Mathf.Max(Steam, p.Sim.Steam);
            Smoke = Mathf.Max(Smoke, p.Sim.Smoke);
        }
    }

    /// The last bite of it is gone, and with the last piece the herbs.
    public void Eat(Piece piece)
    {
        pieces.Remove(piece);
        if (pieces.TrueForAll(p => p.Herb)) pieces.Clear();
    }

    public string Taste(Piece p)
    {
        bool mushroom = p.food == Food.Mushroom, one = p.left.Is != p.right.Is;
        if (p.Sim.Is == Doneness.Burnt) return one ? mushroom ? "한쪽이 타서 쓰다. 반대쪽은 아직 향이 남아 있다" : "한쪽이 돌에 눌어 새까맣다. 입안이 쓰다" : mushroom ? "숯 조각 같다. 버섯이었다는 것만 안다" : "겉이 온통 탔다. 속살까지 쓰다";
        if (p.Sim.Is == Doneness.Raw) return mushroom ? "아직 물컹하고 풋내가 난다" : one ? "한쪽은 잘 익었는데 다른 쪽은 아직 차다" : "겉만 따뜻하다. 비리고 물컹하다";
        if (pieces.Exists(h => h.Herb && h.cooked > 4)) return "잘 익었는데 곁에서 탄 풀 맛이 배었다";
        if (mushroom) return p.garlic ? "산마늘 향이 밴 버섯이 쫄깃하다. 숲 맛이 난다" : p.berries ? "구수한 버섯에 베리즙이 스며 달고 시다" : "물기가 빠진 버섯이 쫄깃하고 구수하다";
        if (p.garlic && p.berries) return "알싸하고 새콤한 즙이 살에 배었다. 손가락까지 핥게 된다";
        if (p.garlic) { if (p.Sim.Is == Doneness.Right) Flavour.Ate(p.kind); return "산마늘 향이 기름에 배었다. 비린내가 하나도 없다"; }
        if (p.berries) return "터진 베리가 살에 스며 새콤하다. 뜻밖에 잘 어울린다";
        if (Flavour.StillMuddy(p.kind, p.left.Cooked, p.right.Cooked, p.garlic)) return "익긴 했는데 흙내가 난다. 더 오래 익히거나 산마늘을 곁들일 걸 그랬다";
        if (Flavour.For(p.kind).line is { } line) { Flavour.Ate(p.kind); return line; }
        return p.whole ? "돌에 닿은 껍질이 바삭하다. 작은 가시까지 씹힌다" : "겉은 노릇하고 속살이 결대로 떨어진다. 몸이 따뜻해진다";
    }

    /// What eating it adds to the player's warmth.
    public float Warms(Piece p) => p.food == Food.Mushroom ? 0.12f : p.Sim.Is == Doneness.Raw ? 0.08f : 0.28f + 0.12f * Flavour.For(p.kind).oily;
}
