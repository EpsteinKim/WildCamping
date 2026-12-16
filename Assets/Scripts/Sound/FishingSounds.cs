using UnityEngine;

/// Cast, float, bites, reel, drag and a line under load, from what Angler and its FishingSim do. Sits on the player.
[DefaultExecutionOrder(100)] // after the Angler has moved the line
[RequireComponent(typeof(Angler))]
public class FishingSounds : MonoBehaviour
{
    public AudioClip[] casts, plops, nibbles, takes, thrashes, landings, snap, slack;
    public AudioClip reel, drag, strain;

    const float ReelPace = 0.8f, DragPace = 2; // line speeds in m/s at which the loops were made

    Angler angler;
    FishingSim sim;
    AudioSource reeling, slipping, straining;
    Transform eye;
    float length, turn, slip, load;
    bool flying, splashed;

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        reeling = Voices.Source("Reel", eye, reel, 0);
        slipping = Voices.Source("Drag", eye, drag, 0);
        straining = Voices.Source("Strain", eye, strain, 0);
        reeling.panStereo = slipping.panStereo = 0.2f;
    }

    void OnEnable() { angler = GetComponent<Angler>(); angler.Threw += OnThrow; angler.Did += OnDid; }
    void OnDisable() { angler.Threw -= OnThrow; angler.Did -= OnDid; Watch(null); }

    void Watch(FishingSim next)
    {
        if (sim != null) sim.Happened -= On;
        sim = next;
        if (sim == null) return;
        sim.Happened += On;
        length = sim.LineLength;
        flying = splashed = false;
    }

    void OnThrow(float power)
    {
        flying = true;
        Voices.Play(casts, sim.Line[0], Mathf.Lerp(0.3f, 0.7f, power), 3, Mathf.Lerp(0.85f, 1.1f, power));
    }

    /// The fly, the lure and the changing of rods, with the sounds of line and water that are there.
    void OnDid(TackleSound what, Vector3 at)
    {
        switch (what)
        {
            case TackleSound.FlyDown: Voices.Play(nibbles, at, 0.25f, 8, 1.5f, 0.1f); break;
            case TackleSound.Rise: Voices.Play(takes, at, 1, 14, 1.1f, 0.1f); break;
            case TackleSound.Bump: Voices.Play(nibbles, sim.Line[0], 0.35f, 3, 0.7f, 0.1f); break;
            case TackleSound.Strip: Voices.Play(slack, at, 0.16f, 1.5f, 1.5f, 0.15f); break;
            case TackleSound.Branch: Voices.Play(casts, at, 0.3f, 4, 0.6f, 0.1f); break;
            case TackleSound.Snag: Voices.Play(slack, sim.Line[0], 0.6f, 3, 0.7f); break;
            case TackleSound.Change: Voices.Play(slack, at, 0.4f, 2, 0.9f, 0.1f); break;
        }
    }

    void On(FishingEvent e)
    {
        Vector3 bob = sim.FloatPosition, fish = sim.FishPosition, tip = sim.Line[0];
        fish.y = Mathf.Max(fish.y, bob.y - 0.1f); // heard where it breaks the surface
        switch (e)
        {
            case FishingEvent.Splash: splashed = true; Voices.Play(plops, bob, 1, 10); break;
            case FishingEvent.Nibble: Voices.Play(nibbles, bob, 0.9f, 14, 1, 0.12f); break;
            case FishingEvent.Take: Voices.Play(takes, bob, 1, 12); break;
            case FishingEvent.Hooked: Voices.Play(thrashes, fish, 1, 10); break;
            case FishingEvent.Landed: Voices.Play(landings, Vector3.Lerp(fish, eye.position, 0.3f), 0.8f, 4); break;
            case FishingEvent.Spooked: Voices.Play(thrashes, fish, 0.4f, 8, 1.15f); break;
            case FishingEvent.SpatHook: Voices.Play(plops, bob, 0.5f, 7, 0.85f); break;
            case FishingEvent.ThrewHook: Voices.Play(slack, tip, 0.8f, 4); Voices.Play(thrashes, fish, 0.45f, 8); break;
            case FishingEvent.Leapt: Voices.Play(plops, fish, 0.8f, 10, 1.2f); break;
            case FishingEvent.FellBack: Voices.Play(thrashes, fish, 1, 12, 0.9f); break;
            case FishingEvent.LineBroke: Voices.Play(snap, tip, 1, 4); break;
        }
    }

    void LateUpdate()
    {
        if (angler.Sim != sim) Watch(angler.Sim);
        if (sim == null || Time.deltaTime <= 0) return;
        float out_ = (sim.LineLength - length) / Time.deltaTime, winding = 0, slipped = 0;
        length = sim.LineLength;
        if (angler.Reel) flying = false; // turning the handle stops a cast
        bool inHand = angler.isActiveAndEnabled && !sim.LineBroken && sim.Fish != FishState.Landed;
        if (inHand && !flying)
        {
            // When the drag slips the handle still turns, so the reel's speed is not simply the line's.
            bool turning = angler.Reel && length > 0.55f;
            winding = turning ? Mathf.Max(Angler.Winding, -out_) : Mathf.Max(0, -out_);
            slipped = Mathf.Max(0, out_ + (turning ? Angler.Winding : 0));
            if (slipped < 0.05f) slipped = 0;
        }
        if (splashed) flying = splashed = false; // the line still flew out in this frame
        float quick = 1 - Mathf.Exp(-18 * Time.deltaTime), level = SoundLevels.Effects;
        turn = Mathf.Lerp(turn, winding, quick);
        slip = Mathf.Lerp(slip, slipped, quick);
        // Silent in an easy fight, then up and higher all the way to the breaking load.
        load = Mathf.Lerp(load, inHand ? Mathf.InverseLerp(4, sim.BreakingLoad, sim.Tension) : 0, quick);

        reeling.pitch = Mathf.Clamp(turn / ReelPace, 0.3f, 2.4f);
        Voices.Run(reeling, turn < 0.03f ? 0 : level * 0.3f * Mathf.Clamp01(turn / 0.4f));
        slipping.pitch = Mathf.Clamp(slip / DragPace, 0.35f, 2.2f);
        Voices.Run(slipping, slip < 0.03f ? 0 : level * 0.4f * Mathf.Clamp01(slip / 0.5f));
        straining.pitch = Mathf.Lerp(0.8f, 1.45f, load);
        Voices.Run(straining, load < 0.01f ? 0 : level * Mathf.Lerp(0.05f, 0.8f, load));
    }
}
