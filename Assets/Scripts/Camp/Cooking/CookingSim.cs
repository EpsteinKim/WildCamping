using System;
using UnityEngine;

public enum Doneness { Raw, Right, Burnt }

/// One fish over a fire. Its two flanks heat, dry, brown and cook through separately.
public class CookingSim
{
    [Serializable]
    public class Side
    {
        public float Temperature = 15, Wet = 1, Cooked, Brown; // Brown: 1 golden, 1.7 burnt, 2.5 charcoal
        public Doneness Is => Brown > 1.7f ? Doneness.Burnt : Cooked < 0.75f ? Doneness.Raw : Doneness.Right;
        /// How far it is told by steam (Camper, HotStone) and sizzle (CampSounds, StoneSounds), 0 to 1: Near grows from half raw to the turn and is over when the skin is dry;
        /// then comes Burning, a black rim, thin pale smoke and a dry crackle. Water boils off a side long before a thick one is done, so steam and noise by that said "now" too early.
        /// Off the heat both die away within seconds.
        public float Near => Mathf.InverseLerp(0.35f, 0.75f, Cooked) * (1 - Mathf.InverseLerp(1, 1.25f, Brown)) * Mathf.InverseLerp(70, 95, Temperature);
        public float Burning => Mathf.InverseLerp(1.05f, 1.35f, Brown) * Mathf.InverseLerp(80, 110, Temperature);
    }

    const float Step = 1 / 30f;

    public readonly Side Left, Right;
    public readonly float Kg;
    /// 0..1, for what is seen and heard.
    public float Steam { get; private set; }
    public float Smoke { get; private set; }
    /// What is heard of the side below, 0 to 1: a breath of water at first, then fat that grows to the turn.
    public float Sizzle(bool leftDown) => Mathf.Max(0.12f * Steam, (leftDown ? Left : Right).Near);

    float left;

    public CookingSim(float kg) : this(kg, new(), new()) { }

    /// Goes on with flanks that were cooking before.
    public CookingSim(float kg, Side left, Side right) => (Kg, Left, Right) = (Mathf.Max(0.05f, kg), left, right);

    /// The worse flank decides, and burnt is worse than raw.
    public Doneness Is => Left.Is == Doneness.Burnt || Right.Is == Doneness.Burnt ? Doneness.Burnt
        : Left.Is == Doneness.Raw || Right.Is == Doneness.Raw ? Doneness.Raw : Doneness.Right;

    /// What the cook needs, plainly, for the flank that faces the coals: never a guess when to turn it or take it off.
    /// On the stick (`stick`) the key stands with it; on the stone the offer names it (HotStone.Offer). The side down counts up in quarters: "not done" for a minute on end told nobody whether anything happened.
    public string Line(bool leftDown, bool stick = false, string almost = "아래쪽: 거의 익음, 곧 뒤집을 때")
    {
        var (down, up) = leftDown ? (Left, Right) : (Right, Left);
        // Done stays done until a side is black (Brown 1.7): from 1.25 the side below is about to burn and is said so, or "done" ran straight into "burnt".
        if (Is == Doneness.Right) return down.Brown > 1.25f ? "다 익었고 아래쪽이 타기 직전입니다!   E  먹기" : "다 익었습니다   E  먹기";
        if (down.Is == Doneness.Burnt) return stick ? "아래쪽: 탔습니다. 왼쪽 버튼을 길게 눌러 뒤집거나, 불 밖을 보고  E  먹기" : "아래쪽: 탔습니다. 뒤집거나 불에서 떼세요";
        if (down.Brown > 1.25f) return stick ? "아래쪽: 타기 직전! 가장자리가 검어지고 타닥거린다. 왼쪽 버튼을 길게 눌러 뒤집으세요" : "아래쪽: 타기 직전! 가장자리가 검어지고 타닥거린다. 뒤집으세요";
        if (down.Is == Doneness.Right) return up.Is != Doneness.Raw ? "아래쪽: 알맞게 익음" : stick ? "아래쪽: 알맞게 익음. 왼쪽 버튼을 길게 눌러 뒤집으세요" : "아래쪽: 알맞게 익음, 뒤집으세요";
        bool other = up.Is == Doneness.Right;
        return down.Cooked switch
        {
            > 0.56f => other ? "위쪽은 다 익었습니다. 아래쪽: 거의 익음" : almost,
            > 0.375f => other ? "위쪽은 다 익었습니다. 아래쪽: 반쯤 익음" : "아래쪽: 반쯤 익음",
            > 0.19f => other ? "위쪽은 다 익었습니다. 아래쪽: 4분의 1쯤 익음" : "아래쪽: 4분의 1쯤 익음",
            _ => other ? "위쪽은 다 익었습니다. 아래쪽: 아직 날것" : "아래쪽: 아직 날것",
        };
    }

    /// The side down is not hot enough to cook, or so slowly (over a minute and a half) that one would think it does not.
    public bool Cool(bool leftDown) => (leftDown ? Left : Right).Temperature < 80;

    /// Heat is what FireSim.HeatAt gives for each flank.
    public void Tick(float dt, float heatLeft, float heatRight)
    {
        for (left += dt; left >= Step; left -= Step)
        {
            float steam = 0, smoke = 0;
            Advance(Left, heatLeft, ref steam, ref smoke);
            Advance(Right, heatRight, ref steam, ref smoke);
            Steam = Mathf.Min(1, steam);
            Smoke = Mathf.Min(1, smoke);
        }
    }

    /// On a stone of some temperature: the flank that lies on it takes nearly all of the heat, the other only what rises past.
    public void Lie(float dt, float stone, bool leftDown)
    {
        float under = Mathf.Max(0, stone - 15) * 0.95f, over = Mathf.Max(0, stone - 15) * 0.2f;
        Tick(dt, leftDown ? under : over, leftDown ? over : under);
    }

    void Advance(Side s, float heat, ref float steam, ref float smoke)
    {
        // Water leaving the skin holds it near boiling; only dry skin gets hot enough to brown.
        float to = 15 + heat;
        to -= s.Wet * Mathf.Max(0, to - 100) * 0.85f;
        s.Temperature += (to - s.Temperature) * Step / 5;
        float size = Mathf.Pow(Kg / 0.5f, 0.6f), drying = s.Wet > 0 ? Mathf.Max(0, s.Temperature - 70) / 1300 : 0;
        s.Wet = Mathf.Max(0, s.Wet - drying * Step);
        s.Cooked = Mathf.Min(1.5f, s.Cooked + Mathf.Clamp01((s.Temperature - 60) / 50) * Step / (48 * size));
        float browning = Mathf.Max(0, s.Temperature - 125) / 90;
        // While the flesh is not done its juice still comes out and keeps the skin from charring: over a fierce fire the skin ran ahead, and the
        // game said done on a fish about to burn. From done on as before, so one left lying still burns.
        if (s.Cooked < 0.75f) browning *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.85f, 1.05f, s.Brown));
        s.Brown = Mathf.Min(2.5f, s.Brown + browning * Step / 50);
        steam += drying * 26 + Mathf.Clamp01((s.Temperature - 90) / 60) * 0.25f * (2.5f - s.Brown) / 2.5f;
        smoke += browning * Mathf.SmoothStep(0, 1, (s.Brown - 0.8f) / 0.8f) * 0.5f;
    }
}
