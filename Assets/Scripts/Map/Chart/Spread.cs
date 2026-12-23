using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Which piece of the land the two pages of the map show.
public static class Spread
{
    /// Dots a place keeps from the rim, for its drawing and its words; and from the fold, where it can.
    const float Rim = 130, Fold = 60;

    /// Metres to a dot, and the land at the lower left corner: all `places` lie on the two pages, each `wide` dots and `high`, as large as they can, the fold runs as far from every place as it can, and little paper lies beyond the land, which ends `edge` metres from its middle.
    public static (float scale, Vector2 corner) Of(IReadOnlyCollection<Vector2> places, float wide, float high, float edge)
    {
        float x0 = places.Min(p => p.x), x1 = places.Max(p => p.x), z0 = places.Min(p => p.y), z1 = places.Max(p => p.y);
        float tall = Mathf.Max((z1 - z0) / (high - 2 * Rim), 0.5f), least = float.MaxValue, scale = tall, fold = x0;
        for (int i = 0; i <= 400; i++)
        {
            float f = Mathf.Lerp(x0, x1, i / 400f), need = Mathf.Max(tall, (f - x0) / (wide - Rim), (x1 - f) / (wide - Rim)), clear = places.Min(p => Mathf.Abs(p.x - f)) / need;
            float page = wide * need, blank = Mathf.Max(0, Mathf.Abs(f) + page - edge) / page;
            float cost = need * (1 + Mathf.Max(0, Fold - clear) / Fold + blank) - clear * 1e-4f;
            if (cost < least) (least, scale, fold) = (cost, need, f);
        }
        return (scale, new Vector2(fold - wide * scale, (z0 + z1 - high * scale) / 2));
    }
}
