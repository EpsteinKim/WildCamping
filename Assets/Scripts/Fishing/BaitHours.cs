/// When a natural bait is most taken, by what the water brings at that hour: grasshoppers blown onto the water from the warm afternoon into the evening,
/// caddis on running water at dusk, when they hatch and the fish turn to them. Every other bait, place and hour: as it was.
public static class BaitHours
{
    public const float Hoppers = 1.6f, Caddis = 1.5f;   // times the taste in their hours
    public const float NoHoppers = 0.6f;                 // at night and dawn none fall in

    /// Grasshoppers are about from mid afternoon to the end of the evening.
    public static bool HopperHour(float hour) => hour is >= 14 and < 20.5f;
    /// Caddis come off the brook at dusk.
    /// When the grown ones flutter low over the brook: after dark falls and the evening's swarms are gone (Midges).
    public static bool CaddisFlight(double clock) => clock % 24 is >= 21 and < 23;
    public static bool CaddisHour(float hour) => hour is >= 18 and < 22;
    static bool Running(Waters w) => (w & (Waters.Stream | Waters.Fall)) != 0;

    public static float Factor(Offer offer, in Spot spot) => offer switch
    {
        Offer.Hopper => HopperHour(spot.hour) ? Hoppers : spot.hour is >= 21.5f or < 8 ? NoHoppers : 1,
        Offer.Caddis => Running(spot.waters) && CaddisHour(spot.hour) ? Caddis : 1,
        _ => 1,
    };

    /// The bait and its hours are worth a line in the notebook.
    public static bool InItsHour(Offer offer, Waters waters, float hour) => offer == Offer.Hopper ? HopperHour(hour) : offer == Offer.Caddis && Running(waters) && CaddisHour(hour);
}
