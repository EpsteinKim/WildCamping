/// How a kind of fish breaks the surface: a trout clean, carp and crucians in a heavy wallow with a suck of air, the mandarin fish in a hard strike.
public enum WaterVoice { Clean, Wallow, Strike }

public static class WaterVoices
{
    public static WaterVoice Of(string model) => model switch
    {
        "carp" or "crucian" or "catfish" => WaterVoice.Wallow,
        "mandarin" => WaterVoice.Strike,
        _ => WaterVoice.Clean,
    };
}
