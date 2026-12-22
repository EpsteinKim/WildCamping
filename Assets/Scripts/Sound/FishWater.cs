using System;
using UnityEngine;

/// What a fish does to the water, by kind of movement and by its weight: the heavier, the lower and the further it carries.
public class FishWater : MonoBehaviour
{
    public enum Mark { Dimple, Pop, Sip, Dip, Patter, Bolt, Swirl, Roll, Burst, Slap, Wallow, Slurp, Strike }
    /// In the order of Mark.
    [Serializable] public class Set { public AudioClip[] takes; }
    public Set[] marks;

    static FishWater now;
    static Angler angler;

    void OnEnable() => now = this;
    void OnDisable() { if (now == this) now = null; }

    /// Metres up to which it is heard at full volume, for a fish of about half a kilogram. The small marks carry a little
    /// further than their size would say: a minnow's pop at 8 m must stand out of the lapping, never loud.
    static readonly float[] near = { 3, 6, 6, 3.5f, 5, 4, 6, 8, 12, 20, 10, 5, 10 };

    /// How much lower than a half-kilogram fish this one sounds.
    public static float Tone(float kg) => Mathf.Clamp(Mathf.Pow(Mathf.Max(kg, 0.01f) / 0.5f, -0.14f), 0.68f, 1.4f);

    /// What this kind of fish makes of a mark (WaterVoices).
    public static Mark As(Mark what, string model) => WaterVoices.Of(model) switch
    {
        WaterVoice.Wallow => what switch { Mark.Slap or Mark.Burst or Mark.Roll => Mark.Wallow, Mark.Sip or Mark.Pop => Mark.Slurp, _ => what },
        WaterVoice.Strike => what is Mark.Slap or Mark.Burst ? Mark.Strike : what,
        _ => what,
    };

    /// `model` is the kind's model name (Species.model); without it only the weight tells.
    public static void Say(Mark what, Vector3 at, float kg, float loud, bool ambience = true, float carry = 1, string model = null)
    {
        if (!now) return;
        what = As(what, model);
        Voices.Play(now.marks[(int)what].takes, at, loud, carry * near[(int)what] * Mathf.Clamp(Mathf.Pow(kg / 0.5f, 0.2f), 0.6f, 1.6f), Tone(kg), 0.08f, ambience);
    }

    /// A fish that goes through the surface with force: small ones patter, the large ones slap it.
    public static void Crash(Vector3 at, float kg, float loud, bool ambience = true, string model = null, float carry = 1)
    {
        if (kg < 0.12f) Say(Mark.Patter, at, kg, loud * 0.7f, ambience, carry, model);
        else Say(kg > 1.2f ? Mark.Slap : Mark.Burst, at, kg, loud, ambience, carry, model);
    }

    /// What the animals tell: only how loud it was is known, and each kind of rise has its own loudness (Risers).
    public static void Heard(WildSound what, Vector3 at, float loud)
    {
        if (!angler) angler = FindAnyObjectByType<Angler>();
        // Only the water by the hands is the fish being let go; a rise or a splash further off stays what it is.
        if (angler && angler.Kneeling && (at - angler.transform.position).sqrMagnitude < 4 * 4) { LetGo(at, loud); return; }
        switch (what)
        {
            case WildSound.FishDimple: Say(Mark.Dimple, at, 0.05f, loud); break;
            case WildSound.FishScatter: Say(Mark.Patter, at, 0.05f, loud * 0.6f); break;
            case WildSound.FishBolt: Say(Mark.Bolt, at, 0.8f, loud); break;
            case WildSound.FishRise:
                if (loud < 0.18f) Say(Mark.Pop, at, 0.04f, 0.6f);
                else if (loud < 0.24f) Say(Mark.Sip, at, 0.3f, 0.8f);
                else if (loud < 0.33f) Say(Mark.Swirl, at, 2, 0.8f);
                else if (loud < 0.5f) Say(Mark.Roll, at, 0.7f, 0.6f);
                else Say(Mark.Burst, at, 0.6f, loud * 0.8f);
                break;
            case WildSound.Splash: Say(loud > 0.95f ? Mark.Slap : Mark.Burst, at, loud > 0.95f ? 6 : 1, loud); break;
        }
    }

    /// Laid in the water, and off with a flick of the tail.
    static void LetGo(Vector3 at, float loud)
    {
        float kg = angler.Kilograms;
        if (loud < 0.35f) { Say(Mark.Dip, at, kg, 0.6f, false); return; }
        Say(Mark.Bolt, at, kg, 0.8f, false);
        Crash(at, Mathf.Min(kg, 1), loud * 0.7f, false, angler.Model);
    }
}
