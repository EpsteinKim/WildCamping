using UnityEngine;

/// The fire, the wood and the cooking, from the events of Campfire and Camper.
public class CampSounds : MonoBehaviour
{
    public Campfire fire;
    public Camper camper;
    public AudioClip burning, sizzle, dry;
    public AudioClip[] pops, ignite, logs, picks, turns, bites, sits, goneOut;

    AudioSource flames, pan, steam, crisp;
    float burn, burnNow, fry, fryNow, spurt, charNow;
    /// How loud the hot stone fries, 0 to 1 (StoneSounds): the flames step back for it as for the stick.
    public static float Frying;

    Vector3 Hearth => fire.transform.position + Vector3.up * 0.25f;

    void Start()
    {
        flames = Voices.Source("Fire", transform, burning, 2.2f);
        pan = Voices.Source("Sizzle", transform, sizzle, 1.6f);
        crisp = Voices.Source("Skin about to burn", transform, dry, 1.6f);
        crisp.pitch = 1.35f;
        steam = Voices.Source("Rain in the fire", transform, sizzle, 1.8f);
        steam.pitch = 1.45f;
        flames.spread = 40;
    }

    void OnEnable()
    {
        fire.Ignited += Ignited; fire.Dripped += Dripped; fire.LogLanded += LogLanded; fire.WentOut += WentOut; fire.Crackle += Crackle;
        camper.TookLog += TookLog; camper.Turned += Turned; camper.Sizzle += Sizzle; camper.Bit += Bit; camper.Sat += Sat;
        if (camper && camper.TryGetComponent(out Matches matches)) matches.Struck += Struck;
    }

    void OnDisable()
    {
        fire.Ignited -= Ignited; fire.Dripped -= Dripped; fire.LogLanded -= LogLanded; fire.WentOut -= WentOut; fire.Crackle -= Crackle;
        camper.TookLog -= TookLog; camper.Turned -= Turned; camper.Sizzle -= Sizzle; camper.Bit -= Bit; camper.Sat -= Sat;
        if (camper && camper.TryGetComponent(out Matches matches)) matches.Struck -= Struck;
    }

    float struck = -9;
    void Struck() { struck = Time.time; Voices.Play(ignite, Hearth, 0.6f, 1.5f); } // the sound begins with the match
    void Ignited() { if (Time.time - struck > 4) Voices.Play(ignite, Hearth, 0.6f, 1.5f); }
    void Dripped(Vector3 at) { spurt = 1; Voices.Play(pops, at, 0.35f, 1.2f, 1.7f, 0.2f); } // fat spitting on the coals: a small high pop, and it hisses away
    void LogLanded() => Voices.Play(logs, Hearth, 0.7f, 2, 1, 0.08f);
    void WentOut() => Voices.Play(goneOut, Hearth, 0.5f, 1.5f);
    void Crackle(float level) => burn = level;
    void Sizzle(float level) => fry = level;
    void TookLog() => Voices.Play(picks, Hand, 0.6f, 1.5f, 1, 0.08f);
    void Turned() => Voices.Play(turns, Hand, 0.5f, 1.5f, 1, 0.08f);
    void Sat(bool down) => Voices.Play(sits, Hand + Vector3.down * 0.6f, down ? 0.6f : 0.4f, 1.5f, down ? 1 : 1.1f);
    // Burnt skin cracks dry and high, raw flesh hardly at all.
    void Bit(Doneness done) => Voices.Play(bites, Hand, done == Doneness.Raw ? 0.2f : 0.5f, 1, done == Doneness.Burnt ? 1.2f : done == Doneness.Raw ? 0.7f : 1);

    Vector3 Hand => camper.transform.position + Vector3.up * 1.2f + camper.transform.forward * 0.5f;

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.1f), level = SoundLevels.Effects;
        burnNow = Mathf.Lerp(burnNow, burn, 1 - Mathf.Exp(-2 * dt));
        fryNow = Mathf.Lerp(fryNow, fry, 1 - Mathf.Exp(-5 * dt));
        charNow = Mathf.Lerp(charNow, camper.Charring, 1 - Mathf.Exp(-5 * dt));
        spurt = Mathf.MoveTowards(spurt, 0, dt / 0.45f);
        flames.transform.position = Hearth;
        crisp.transform.position = pan.transform.position = Hearth + Vector3.up * 0.3f;
        flames.pitch = Mathf.Lerp(0.88f, 1.05f, burnNow);
        // The fire is as loud as the sizzle in every band (-37 dB against -35), so it steps back by 5 dB for what roasts: the ear goes with the eye.
        float roast = Mathf.Max(fryNow, charNow, Frying);
        Voices.Run(flames, burnNow < 0.01f ? 0 : level * Mathf.Lerp(0.15f, 1, burnNow) * Mathf.Lerp(1, 0.55f, roast));
        pan.pitch = Mathf.Lerp(0.9f, 1.1f, fryNow);
        Voices.Run(pan, fryNow < 0.01f ? 0 : level * Mathf.Min(1, fryNow * (0.8f + 0.35f * spurt)));
        // About to burn, the fat is gone and the skin cracks: dry, high and uneven, as on the stone.
        Voices.Run(crisp, charNow < 0.01f ? 0 : level * 0.8f * charNow);
        if (Random.value < charNow * 7 * dt) Voices.Play(pops, pan.transform.position + Random.insideUnitSphere * 0.1f, Mathf.Lerp(0.1f, 0.5f, Mathf.Pow(Random.value, 2)), 1.2f, 2, 0.2f);
        steam.transform.position = Hearth;
        Voices.Run(steam, level * 0.5f * fire.Hiss * Mathf.Lerp(0.5f, 1.2f, Mathf.PerlinNoise(Time.time * 1.7f, 5)));
        // Snaps come at random, most of them small.
        if (Random.value < burnNow * 3.5f * dt) Voices.Play(pops, Hearth + Random.insideUnitSphere * 0.2f, Mathf.Lerp(0.08f, 0.8f, Mathf.Pow(Random.value, 3)), 1.5f, 1, 0.2f);
    }
}
