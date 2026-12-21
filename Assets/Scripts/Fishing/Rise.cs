/// How a fish shows itself at the surface. What it eats there decides it, and so the ring tells an angler what to tie on.
public enum Rise
{
    Sip,    // a nose takes a fly and is gone: one small quiet ring
    Roll,   // a larger one taking flies: head, back and tail in turn, without haste
    Splash, // after small fish: it comes through the surface, and drops fly
    Pop,    // minnows and smelt: a flick, two or three close together
    Back,   // carp and crucian: a broad back heaves and sinks, nothing breaks
    Swirl,  // what keeps to the ground turns below: a swell and no fish
    Slap,   // the one great fish of the deep
}

public static class Rises
{
    /// Flies hatch in the evening and the early morning, and as rain clears a day of them comes at once.
    public static bool Hatch(double hour) => hour % 24 is > 16.5 and < 21 or > 4.3 and < 8.5;

    public static Rise Of(Species who, float kg, double hour)
    {
        if (who.name == Species.Taimen) return Rise.Slap;
        if (who.nature.hugs && who.nature.wedges == 0) return Rise.Swirl; // the mandarin fish lies between its stones, but hunts upwards
        bool flies = who.Taste(Offer.Fly) >= 0.5f, hunts = who.Taste(Offer.SmallFish) >= 0.5f;
        if (kg < 0.12f) return flies && kg > 0.05f && !who.shoals && who.model != "minnow" ? Rise.Sip : Rise.Pop;
        if (!flies) return hunts ? Rise.Splash : Rise.Back;
        // By day the large ones do not trouble with flies.
        if (hunts && kg > 0.9f && !Hatch(hour)) return Rise.Splash;
        return kg > 0.5f ? Rise.Roll : Rise.Sip;
    }
}
