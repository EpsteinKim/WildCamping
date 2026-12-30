using UnityEngine;

/// Small fish hung in a tipi of green poles over embers and green alder, the cloth closed round it: done in an evening instead of a day, and rain under the cloth holds nothing up.
/// How far it is goes by the clock alone, from when the fire under it was laid, or from when the fish was hung if that was later. Forgotten after that it dries on and darkens, and is never lost.
public static class Smoke
{
    /// Hours from silver to gold-brown.
    public const float Hours = 4;
    /// Hours past done until it is as dark and dry as it gets.
    public const float Over = 14;

    /// When it began to smoke: the fire laid (NaN while none) or the fish hung, the later of the two.
    public static double From(double hung, double lit) => double.IsNaN(lit) ? double.NaN : System.Math.Max(hung, lit);

    /// 0 just begun, 1 done; 0 while no fire is under it.
    public static float At(double from, double now) => double.IsNaN(from) ? 0 : Mathf.Clamp01((float)((now - from) / Hours));
    /// 0 until done, then up to 1: too long in the smoke.
    public static float Past(double from, double now) => double.IsNaN(from) ? 0 : Mathf.Clamp01((float)((now - from - Hours) / Over));

    /// What the skin takes from the smoke, multiplied on its own colour: silver to straw to gold to mahogany (photographs: smoked mackerel on a grid, hot-smoked salmon), then dark.
    public static Color Tint(float at, float past)
    {
        var silver = Color.white;
        var gold = new Color(0.97f, 0.8f, 0.52f);
        var brown = new Color(0.56f, 0.39f, 0.24f); // the fish's own amber as it dries adds the red
        var dark = new Color(0.32f, 0.19f, 0.1f);
        var c = at < 0.55f ? Color.Lerp(silver, gold, at / 0.55f) : Color.Lerp(gold, brown, (at - 0.55f) / 0.45f);
        return Color.Lerp(c, dark, past);
    }

    /// The words when it is looked at.
    public static string Words(float at, float past, bool lit) =>
        !lit ? "불씨와 생오리나무를 깔고 천을 덮어야 연기가 오른다"
        : at < 0.3f ? "아직 은빛이다. 연기가 막 배기 시작했다"
        : at < 0.7f ? "껍질이 금빛으로 물들고 있다. 반쯤 됐다"
        : at < 1 ? "거의 다 됐다. 껍질이 짙은 금빛이다"
        : past < 0.4f ? "갈색으로 잘 익었다. 천을 열고 E로 걷으세요"
        : "너무 오래 두어 검고 딱딱하다. 그래도 먹을 수 있다. E로 걷으세요";
}
