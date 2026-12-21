using NUnit.Framework;

public class SoundTests
{
    [Test]
    public void EachKindBreaksTheSurfaceInItsOwnWay()
    {
        Assert.That(WaterVoices.Of("carp"), Is.EqualTo(WaterVoice.Wallow));
        Assert.That(WaterVoices.Of("crucian"), Is.EqualTo(WaterVoice.Wallow));
        Assert.That(WaterVoices.Of("mandarin"), Is.EqualTo(WaterVoice.Strike));
        Assert.That(WaterVoices.Of("trout"), Is.EqualTo(WaterVoice.Clean));
        Assert.That(WaterVoices.Of(null), Is.EqualTo(WaterVoice.Clean));
        // Every kind there is has a voice that is one of the three, and the trout-like ones stay clean.
        foreach (var kind in Species.All)
            if (kind.model is "trout" or "masu" or "char" or "lenok" or "taimen" or "minnow" or "smelt") Assert.That(WaterVoices.Of(kind.model), Is.EqualTo(WaterVoice.Clean), kind.name);
    }
}
