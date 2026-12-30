using NUnit.Framework;
using UnityEngine;

public class PackedTests
{
    [Test]
    public void InkOnClothComesBackNearlyTheSame()
    {
        const int wide = 8, high = 12;
        var drawn = new Color32[wide * high];
        for (int i = 0; i < drawn.Length; i++) { float k = i % wide / 7f; drawn[i] = new((byte)(158 - 130 * k), (byte)(145 - 120 * k), (byte)(120 - 100 * k), 255); }
        var made = Packed.Dxt1(drawn, wide, high);
        Assert.That(made.Length, Is.EqualTo((6 + 2 + 1 + 1) * 8), "8x12, 4x6, 2x3 and 1x1");
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int at = (y / 4 * (wide / 4) + x / 4) * 8, a = made[at] | made[at + 1] << 8, b = made[at + 2] | made[at + 3] << 8, pick = made[at + 4 + y % 4] >> 2 * (x % 4) & 3;
                Assert.That(a, Is.GreaterThan(b));
                float p = (a >> 5 & 63) * 255 / 63f, q = (b >> 5 & 63) * 255 / 63f, green = pick switch { 0 => p, 1 => q, 2 => (2 * p + q) / 3, _ => (p + 2 * q) / 3 };
                Assert.That(green, Is.EqualTo(drawn[y * wide + x].g).Within(4), $"{x}, {y}");
            }
        Assert.That(Packed.Dxt1(new Color32[16], 4, 4)[4], Is.Zero, "one colour");
    }
}
