using UnityEngine;

public enum Doneness { Raw, Right, Burnt }

/// One fish over a fire. Its two flanks heat, dry, brown and cook through separately.
public class CookingSim
{
    public class Side
    {
        public float Temperature = 15, Wet = 1, Cooked, Brown; // Brown: 1 golden, 1.7 burnt, 2.5 charcoal
        public Doneness Is => Brown > 1.7f ? Doneness.Burnt : Cooked < 0.75f ? Doneness.Raw : Doneness.Right;
    }

    const float Step = 1 / 30f;

    public readonly Side Left = new(), Right = new();
    public readonly float Kg;
    /// 0..1, for what is seen and heard.
    public float Steam { get; private set; }
    public float Smoke { get; private set; }
    public float Sizzle { get; private set; }

    float left;

    public CookingSim(float kg) { Kg = Mathf.Max(0.05f, kg); }

    /// The worse flank decides, and burnt is worse than raw.
    public Doneness Is => Left.Is == Doneness.Burnt || Right.Is == Doneness.Burnt ? Doneness.Burnt
        : Left.Is == Doneness.Raw || Right.Is == Doneness.Raw ? Doneness.Raw : Doneness.Right;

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
            Sizzle = Mathf.Clamp01(steam * 0.8f + smoke * 0.5f);
        }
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
        s.Brown = Mathf.Min(2.5f, s.Brown + browning * Step / 50);
        steam += drying * 26 + Mathf.Clamp01((s.Temperature - 90) / 60) * 0.25f * (2.5f - s.Brown) / 2.5f;
        smoke += browning * Mathf.SmoothStep(0, 1, (s.Brown - 0.8f) / 0.8f) * 0.5f;
    }
}
