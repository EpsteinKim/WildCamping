using NUnit.Framework;
using UnityEngine;

public class FireShareTests
{
    static readonly Vector4 night = new(0.19f, 0.45f, 1, 0.3f), whole = new(0.19f, 0.45f, 1, 1);

    [Test]
    public void TheCutTakesOnlyTheLevelLight()
    {
        foreach (float down in new[] { -1, -0.7f, -0.4f, -0.23f }) Assert.That(FireLight.Share(down, night), Is.EqualTo(FireLight.Share(down, whole)).Within(1e-4f), $"the ground at {down}");
        Assert.That(FireLight.Share(0, night), Is.EqualTo(0.3f).Within(1e-4f));
        Assert.That(FireLight.Share(1, night), Is.EqualTo(FireLight.Share(1, whole)).Within(1e-4f), "straight up it was less already");
        for (float rise = -1; rise <= 1; rise += 0.05f) Assert.That(FireLight.Left(rise, night) * FireLight.Share(rise, whole), Is.EqualTo(FireLight.Share(rise, night)).Within(1e-3f), $"what hands reckon with, at {rise}");
    }
}
