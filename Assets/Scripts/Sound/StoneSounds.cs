using System.Collections.Generic;
using UnityEngine;

/// The hot stone by ear: water boiling out of raw flesh, then fat spitting once the skin is dry, then hardly anything, which is when to turn it. Rain dances on it while it is hot and ticks on it when it is not.
public class StoneSounds : MonoBehaviour
{
    public HotStone stone;
    public Camper camper;
    public AudioClip wet, fat, dance, rain;
    public AudioClip[] peels, pops;

    AudioSource boiling, frying, dancing, ticking;
    readonly Dictionary<Platter.Piece, bool> held = new();
    float boil, fry, burst;

    void Start()
    {
        var at = stone.slab;
        boiling = Voices.Source("Water boiling off", at, wet, 1.3f);
        frying = Voices.Source("Fat", at, fat, 1.3f);
        dancing = Voices.Source("Drops on the stone", at, dance, 1.2f);
        ticking = Voices.Source("Rain on the slab", at, rain, 0.8f);
    }

    /// How oily its flesh is, 0 to 1: trout and their kin, white fish, mushrooms.
    static float Oil(Platter.Piece p) => p.food != Food.Fish ? 0.05f : Species.Of(p.kind) is { white: true } ? 0.35f : 1;

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.1f), level = SoundLevels.Effects;
        var fire = camper.fire.Sim;
        float hot = fire.Slab ? Mathf.InverseLerp(85, 175, fire.SlabHeat) : 0, steam = 0, spit = 0, charring = 0;
        foreach (var p in stone.On.pieces)
        {
            bool was = held.TryGetValue(p, out bool h) && h;
            // Skin that has browned comes off with a crackle; raw flesh slides, and the other side hisses anew when it falls.
            if (p.held && !was && held.ContainsKey(p) && !p.Herb) Voices.Play(peels, stone.slab.position, Mathf.Lerp(0.15f, 0.6f, p.Down.Brown), 1.2f, 1, 0.1f);
            if (!p.held && (was || !held.ContainsKey(p))) burst = Mathf.Max(burst, hot * (p.Herb ? 0.3f : 0.4f + 0.6f * p.Down.Wet));
            held[p] = p.held;
            if (p.held) continue;
            if (p.Herb) { spit += hot * (p.cooked < 2 ? 0.18f : 0.04f); continue; }
            var side = p.Down;
            float large = Mathf.Clamp(Mathf.Pow(p.kg / 0.3f, 0.4f), 0.4f, 1.3f), warm = Mathf.InverseLerp(60, 98, side.Temperature);
            steam += hot * warm * Mathf.Sqrt(side.Wet) * large;
            spit += hot * Oil(p) * Mathf.InverseLerp(0.75f, 0.25f, side.Wet) * Mathf.InverseLerp(95, 140, side.Temperature) * Mathf.InverseLerp(2.2f, 1.2f, side.Brown) * large;
            charring = Mathf.Max(charring, hot * Mathf.InverseLerp(1.1f, 1.6f, side.Brown)); // past brown the skin crackles dry and sharp: one hears it burn
        }
        if (held.Count > stone.On.pieces.Count) foreach (var gone in new List<Platter.Piece>(held.Keys)) if (!stone.On.pieces.Contains(gone)) held.Remove(gone);

        burst = Mathf.MoveTowards(burst, 0, dt / 1.8f);
        float quick = 1 - Mathf.Exp(-7 * dt);
        // Three pieces are louder than one, but not three times.
        boil = Mathf.Lerp(boil, Mathf.Max(burst, 1 - Mathf.Exp(-1.1f * steam)), quick);
        fry = Mathf.Lerp(fry, 1 - Mathf.Exp(-1.1f * (spit + 0.8f * charring)), quick);
        boiling.pitch = Mathf.Lerp(0.82f, 1.12f, Mathf.Max(hot, burst));
        Voices.Run(boiling, boil < 0.01f ? 0 : level * 0.6f * boil);
        frying.pitch = Mathf.Lerp(0.9f, 1.08f, hot) + 0.3f * charring;
        Voices.Run(frying, fry < 0.01f ? 0 : level * 0.5f * fry);
        if (Random.value < (fry * fry * 2.5f + charring * 6) * dt) Voices.Play(pops, stone.slab.position + Random.insideUnitSphere * 0.1f, Mathf.Lerp(0.04f, 0.3f, Mathf.Pow(Random.value, 3)), 1.2f, 1.7f, 0.2f);

        // Water on a stone that is hot enough skates about on its own steam and is gone.
        float drops = fire.Slab ? fire.SlabWet * Mathf.InverseLerp(70, 130, fire.SlabHeat) : 0;
        dancing.pitch = Mathf.Lerp(0.85f, 1.15f, hot);
        Voices.Run(dancing, drops < 0.01f ? 0 : level * 0.6f * Mathf.Sqrt(drops));
        Voices.Run(ticking, fire.Slab ? level * 0.3f * Mathf.Sqrt(fire.Rain) * (1 - hot) : 0);
    }
}
