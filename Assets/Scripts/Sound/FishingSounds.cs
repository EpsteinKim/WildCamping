using UnityEngine;

/// The three rods, from what Angler, its FishingSim and its FlyLine do: cast, bites, reel, drag, a line under load, and the fish on it. Sits on the player.
/// What the hands would feel through the rod (the tug of a straight back cast, a beating spoon, a fish at the lure) is heard close by, the rest where it happens.
[DefaultExecutionOrder(100)] // after the Angler has moved the line
[RequireComponent(typeof(Angler))]
public class FishingSounds : MonoBehaviour
{
    // The float.
    public AudioClip[] casts, plops, nibbles, takes, thrashes, landings, snap, slack;
    public AudioClip reel, drag, strain, hum;
    // Fly line and lure, and the bait on the hook.
    public AudioClip[] strokes, tugs, strips, pickups, flyDowns, spoons, minnows, knocks, snags, shakes, frees, tears, baits, gear, twigs;
    // A landed fish hanging from the line.
    public AudioClip[] drips;
    // A big fish in the arms.
    public AudioClip[] armKicks, unhooks, woodSnags, sucks, mends;
    public AudioClip lineAir, flyReel, flyRun, throb, shoot, cut, wake, jangle;
    // The little bell on the ledger rod's tip.
    public AudioClip[] tings;
    // The eel: it never breaks the surface; a heavy slow thump comes up the line, and in the hand it slithers.
    public AudioClip[] thumps, slithers;
    // While waiting: the line flicking the blank in a gust, the rod creaking in its rest, a click of the reel as the line settles.
    public AudioClip[] lineTicks, restCreaks, pawls;
    public AudioClip[] bails; // the spinning reel's bail snapping shut
    // The landing net: the hoop slipping into the water, water running out of the mesh, the pole on the stones.
    public AudioClip[] netIns, netPours, netPoles;

    const float ReelPace = 0.8f, DragPace = 2; // line speeds in m/s at which the loops were made

    Angler angler;
    Baiting baiting;
    FishingSim sim;
    AudioSource reeling, slipping, straining, singing, air, beating, shooting, slicing, ripping, ringing;
    Transform eye;
    float flyLength, shot, waking;
    float length, turn, slip, load, swish, beat, thrash, pushed, kneaded, hung, twist, drip, kicked;
    bool flying, splashed, stuck, weed;
    Vector3 lure;
    readonly Vector3[] was = new Vector3[72];
    int had;

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        baiting = GetComponent<Baiting>();
        reeling = Voices.Source("Reel", eye, reel, 0);
        slipping = Voices.Source("Drag", eye, drag, 0);
        straining = Voices.Source("Strain", eye, strain, 0);
        singing = Voices.Source("Line near breaking", eye, hum, 0);
        beating = Voices.Source("Lure at work", eye, throb, 0);
        shooting = Voices.Source("Line shooting through the rings", eye, shoot, 0);
        shooting.panStereo = 0.15f;
        slicing = Voices.Source("Line slicing the water", transform, cut, 8);
        ripping = Voices.Source("Wake of a fish under the surface", transform, wake, 8);
        ringing = Voices.Source("Bell on the tip", transform, jangle, 6);
        air = Voices.Source("Fly line in the air", transform, lineAir, 4);
        reeling.panStereo = slipping.panStereo = beating.panStereo = 0.2f;
    }

    void OnEnable() { angler = GetComponent<Angler>(); angler.Threw += OnThrow; angler.Did += OnDid; angler.Bell += Ring; }
    void OnDisable() { angler.Threw -= OnThrow; angler.Did -= OnDid; angler.Bell -= Ring; Watch(null); }

    float knocked, jangling;

    /// The bell on the ledger tip: a ting at each knock, as hard as it knocks; a jangle that follows the pull while a fish draws it round.
    void Ring(float knock, float pull)
    {
        if (!ringing) return; // a journey continued with the ledger on rings before Start
        var at = sim != null ? sim.Line[0] : transform.position;
        float near = angler.Laid ? Gear.Rings(angler.Belled ? 1 : 0) : 6; // left on its rest it has to be heard at the camp fire: 6 dB under the crackle in its own band there, 13 at 6 m
        if (knock > 0.5f && knocked <= 0.5f) Voices.Play(tings, at, Mathf.Lerp(0.55f, 0.9f, Random.value), near, 1, 0.04f); // over the crickets and the lantern by night: +3 to +7 dB in its own band
        knocked = knock;
        jangling = Mathf.Lerp(jangling, pull, 1 - Mathf.Exp(-8 * Time.deltaTime));
        ringing.transform.position = at;
        ringing.minDistance = near;
        Voices.Run(ringing, jangling < 0.03f ? 0 : SoundLevels.Effects * Mathf.Lerp(0.3f, 0.8f, jangling));
    }

    void Watch(FishingSim next)
    {
        if (sim != null) sim.Happened -= On;
        sim = next;
        if (sim == null) return;
        sim.Happened += On;
        length = sim.LineLength;
        flying = splashed = stuck = false;
        thrash = 0;
        bool fly = angler.Way == Tackle.Fly;
        Wear(reeling, fly ? flyReel : reel);
        Wear(slipping, fly ? flyRun : drag);
    }

    static void Wear(AudioSource s, AudioClip clip)
    {
        if (!s || s.clip == clip) return;
        s.Stop();
        s.clip = clip;
    }

    /// Close to the hands.
    Vector3 Hand => eye.position + eye.forward * 0.5f + eye.right * 0.15f + Vector3.down * 0.25f;
    void Felt(AudioClip[] what, float volume, float pitch = 1, float spread = 0.06f) => Voices.Play(what, Hand, volume, 1.5f, pitch, spread);

    void OnThrow(float power)
    {
        if (angler.Way != Tackle.Fly)
        {
            (flying, splashed) = (true, false);
            Voices.Play(casts, sim.Line[0], Mathf.Lerp(0.3f, 0.7f, power), 3, Mathf.Lerp(0.85f, 1.1f, power));
            return;
        }
        var line = angler.FlyCast;
        Voices.Play(strokes, sim.Line[0], Mathf.Lerp(0.25f, 0.6f, power), 2.5f, Mathf.Lerp(0.85f, 1.15f, power), 0.07f);
        // The line tears off the water at the start of the back cast.
        if (!line.Back && line.Wet) Voices.Play(pickups, Vector3.Lerp(line.Fly, sim.Line[0], 0.4f), Mathf.InverseLerp(3, 11, line.Length) * 0.7f, 4, 1, 0.08f);
    }

    void OnDid(TackleSound what, Vector3 at)
    {
        switch (what)
        {
            case TackleSound.FlyDown: Voices.Play(flyDowns, at, 0.7f, 12, 1, 0.12f); break;
            case TackleSound.Bail: if (bails != null && bails.Length > 0) Felt(bails, 0.55f, 1, 0.05f); break;
            case TackleSound.Rise:
                float kg = angler.Kilograms;
                FishWater.Say(kg < 0.15f ? FishWater.Mark.Pop : kg < 0.6f ? FishWater.Mark.Sip : FishWater.Mark.Roll, at, kg, 1, false, 2, angler.Model); // the one sound he waits for
                FishWater.Say(FishWater.Mark.Bolt, at, kg, 0.45f, false, 1, angler.Model);
                break;
            case TackleSound.Bump: RainSounds.Duck(); Felt(knocks, 0.5f, 1.15f); break;
            case TackleSound.Take: RainSounds.Duck(); Felt(knocks, 0.9f, Mathf.Lerp(0.85f, 1.1f, FishWater.Tone(angler.Kilograms) - 0.5f)); break;
            case TackleSound.Strip:
                if (angler.FlyCast.Casting && (angler.FlyCast.Back || angler.Ahead)) Felt(tugs, angler.FlyCast.Back ? 0.7f : 0.45f, 1, 0.03f);
                else Voices.Play(strips, at, 0.7f, 1.2f, 1, 0.1f);
                break;
            // The belly peels off the water and is laid down again upstream, a little further off than the hand.
            case TackleSound.Mend: Voices.Play(mends, at, 1, 9, 1, 0.08f); break;
            // The hoop reaches the water about 0.6 s after it is put down (Netting blends it in over 0.7 s).
            case TackleSound.NetIn: StartCoroutine(Later(0.6f, () => Voices.Play(netIns, at, 0.4f, 3, 1, 0.08f))); break;
            case TackleSound.NetOut: StartCoroutine(Later(0.4f, () => Voices.Play(netPours, at, 0.25f, 3, 1.15f, 0.08f))); break;
            case TackleSound.Netted: // lifted with the fish: the water pours through the mesh, the more the heavier, and drips after
                float heavy = Mathf.InverseLerp(1, 6, angler.Kilograms);
                StartCoroutine(Later(0.25f, () => Voices.Play(netPours, at, Mathf.Lerp(0.45f, 0.85f, heavy), 3, Mathf.Lerp(1.05f, 0.85f, heavy), 0.06f)));
                for (int k = 0; k < 6; k++) StartCoroutine(Later(1.2f + k * Random.Range(0.25f, 0.6f) * (1 + k * 0.3f), () => Voices.Play(drips, at, Random.Range(0.08f, 0.2f), 1.2f, 1.2f, 0.2f)));
                break;
            case TackleSound.NetLaid: Voices.Play(netPoles, at, 0.3f, 1.2f, 1, 0.08f); break;
            case TackleSound.Unhook: Voices.Play(unhooks, at, 1, 0.6f, 1, 0.1f); break;
            case TackleSound.Branch: Voices.Play(twigs, at, 0.6f, 3, 0.8f, 0.12f); break;
            case TackleSound.Snag:
                // A twitch on a lure that hangs, or the moment it catches.
                if (stuck) { Felt(shakes, 0.5f); break; }
                weed = Shallows.At(at).weeds > 0.45f;
                if (angler.SnagOnWood) Felt(woodSnags, 0.7f);
                else Felt(snags, 0.7f, weed ? 0.85f : 1);
                break;
            case TackleSound.Change:
                if (!stuck) { Felt(gear, 0.4f, 1, 0.1f); break; }
                if (weed) Voices.Play(tears, sim.FloatPosition, 0.9f, 6, 1, 0.1f);
                Felt(frees, 0.5f);
                break;
        }
    }

    void On(FishingEvent e)
    {
        Vector3 bob = sim.FloatPosition, fish = sim.FishPosition, tip = sim.Line[0];
        fish.y = Mathf.Max(fish.y, bob.y - 0.1f); // heard where it breaks the surface
        float kg = angler.Kilograms;
        switch (e)
        {
            case FishingEvent.Splash: RainSounds.Duck(); splashed = true; Voices.Play(!sim.Lure ? plops : sim.Wooden || angler.Carved >= 0 ? minnows : spoons, bob, 1, 10 * Carry); break;
            // A catfish on the bottom sucks the bait in: the float hardly stirs, the rod feels a slow gulp.
            case FishingEvent.Nibble when angler.Model == "catfish": RainSounds.Duck(); Felt(sucks, 0.45f, 1, 0.08f); Voices.Play(nibbles, bob, 0.35f, 14 * Carry, 0.8f, 0.12f); break;
            case FishingEvent.Take when angler.Model == "catfish": RainSounds.Duck(); Felt(sucks, 0.7f, 0.85f, 0.06f); Voices.Play(takes, bob, 0.5f, 12 * Carry, FishWater.Tone(kg)); break;
            case FishingEvent.Nibble: RainSounds.Duck(); Voices.Play(nibbles, bob, 0.9f, 14 * Carry, 1, 0.12f); break;
            case FishingEvent.Take: RainSounds.Duck(); Voices.Play(takes, bob, 1, 12 * Carry, Mathf.Lerp(1, FishWater.Tone(kg), 0.5f)); break;
            case FishingEvent.Hooked: RainSounds.Duck(); Thrash(fish, 1); if (sim.Lure || angler.Way == Tackle.Fly) Felt(knocks, 0.7f, 0.8f); break;
            case FishingEvent.Landed: Voices.Play(landings, Vector3.Lerp(fish, eye.position, 0.3f), Mathf.Lerp(0.4f, 1, Mathf.Sqrt(kg / 2)), 4, FishWater.Tone(kg)); break;
            case FishingEvent.Spooked: Thrash(fish, 0.4f); break;
            case FishingEvent.SpatHook: Voices.Play(plops, bob, 0.5f, 7, 0.85f); break;
            case FishingEvent.Snagged: Voices.Play(slack, tip, 0.8f, 4); break;
            case FishingEvent.ThrewHook: Voices.Play(slack, tip, 0.8f, 4); Thrash(fish, 0.45f); break;
            // As loud as the spray is high (Rings.Heft): a fingerling's fall is a patter, a big fish's a slap.
            case FishingEvent.Leapt: FishWater.Say(kg < 0.12f ? FishWater.Mark.Pop : FishWater.Mark.Burst, fish, kg, 0.5f * Hefty(kg), false, 2, angler.Model); break;
            case FishingEvent.FellBack: FishWater.Crash(fish, kg, Hefty(kg), false, angler.Model, 2); break; // the fish one is watching: heard from as far as a rise
            case FishingEvent.LineBroke: Voices.Play(snap, tip, 1, 4); break;
        }
    }

    /// The middling ones as they always sounded; the smallest only patter and the large ones slap.
    bool Eel => angler.Model == "eel";

    void Thrash(Vector3 at, float loud)
    {
        float kg = angler.Kilograms;
        if (Eel) { Felt(thumps, Mathf.Lerp(0.4f, 0.8f, loud), 0.9f); return; } // it bores down instead of splashing
        if (kg is < 0.12f or > 1.2f || FishWater.As(FishWater.Mark.Burst, angler.Model) != FishWater.Mark.Burst) FishWater.Crash(at, kg, loud, false, angler.Model);
        else Voices.Play(thrashes, at, loud, 10, Mathf.Clamp(FishWater.Tone(kg), 0.88f, 1.15f));
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (angler.Sim != sim) Watch(angler.Sim);
        if (sim == null || dt <= 0) return;
        // The rod can be put out of the hands with a fish on (pouch, cup, rock): the line then stands still as it was, and its loops must not run on.
        bool fight = sim.Fish == FishState.Hooked && angler.isActiveAndEnabled;
        if (!angler.isActiveAndEnabled) Voices.Run(ringing, jangling = 0);
        float out_ = (sim.LineLength - length) / dt, winding = 0, slipped = 0;
        length = sim.LineLength;
        if (angler.Reel) flying = false; // turning the handle stops a cast
        bool inHand = angler.isActiveAndEnabled && !sim.LineBroken && sim.Fish != FishState.Landed;
        if (inHand && !flying)
        {
            // When the drag slips the handle still turns, so the reel's speed is not simply the line's.
            bool turning = angler.Reel && !angler.Leads && length > 0.55f && (angler.Way != Tackle.Fly || fight);
            winding = angler.Leads ? 0 : turning ? Mathf.Max(Angler.Winding, -out_) : Mathf.Max(0, -out_);
            slipped = Mathf.Max(0, out_ + (turning ? Angler.Winding : 0));
            if (slipped < 0.05f || sim.Spooling) slipped = 0; // behind a sinking spoon the line falls off an open spool
        }
        if (splashed) flying = false; // the line still flew out in this frame
        float quick = 1 - Mathf.Exp(-18 * dt), level = SoundLevels.Effects;
        turn = Mathf.Lerp(turn, winding, quick);
        slip = Mathf.Lerp(slip, slipped, quick);
        // Silent in an easy fight, then up and higher all the way to the breaking load.
        load = Mathf.Lerp(load, inHand ? Mathf.InverseLerp(4, sim.BreakingLoad, sim.Tension) : 0, quick);

        reeling.pitch = Mathf.Clamp(turn / ReelPace, 0.3f, 2.4f);
        Voices.Run(reeling, turn < 0.03f ? 0 : level * 0.3f * Mathf.Clamp01(turn / 0.4f));
        // The drag gives at one load, so a harder pull is heard as a faster run of line; no fish runs evenly.
        slipping.pitch = Mathf.Clamp(slip / DragPace, 0.35f, 2.2f) * (0.95f + 0.1f * Mathf.PerlinNoise(Time.time * 6, 2));
        // The drag runs on for seconds, too long to duck the rain under: in rain it is a little louder instead (up to +3 dB).
        Voices.Run(slipping, slip < 0.03f ? 0 : level * Mathf.Lerp(1, 1.4f, Mathf.Sqrt(Weather.Now.Rain)) * (0.4f * Mathf.Clamp01(slip / 0.5f) + 0.25f * Mathf.InverseLerp(0.5f, 3, slip)));
        straining.pitch = Mathf.Lerp(0.8f, 1.45f, load);
        Voices.Run(straining, load < 0.01f ? 0 : level * Mathf.Lerp(0.05f, 0.8f, load));
        // The last third before it breaks has a voice of its own, and a line wound against a running fish has it early, while there is still time to let go: over the drag and the waves from Worn 0.35 on (Tools/sound/singing.py).
        float edge = Mathf.Max(Mathf.InverseLerp(0.62f, 0.95f, load), inHand ? Mathf.InverseLerp(0.15f, 1, sim.Worn) : 0);
        singing.pitch = Mathf.Lerp(0.9f, 1.5f, edge);
        Voices.Run(singing, Mathf.Pow(edge, 0.4f) * level);

        FlyLineInTheAir(dt, level);
        LureAtWork(dt, level, inHand);
        AtTheBank(dt, fight);
        Boring(dt, fight);
        Waiting(dt);
        BaitOn(dt);
        Hanging(dt);
        InTheWater(dt, fight);
        stuck = sim.Stuck;
    }

    /// As loud and as high as the quickest of the line flies, and there where it flies: past the ear to the back, silence while it straightens, and past it again.
    void FlyLineInTheAir(float dt, float level)
    {
        var line = angler.FlyCast;
        float fastest = 0, sum = 0;
        var middle = Vector3.zero;
        if (line != null && angler.Way == Tackle.Fly && line.Casting && angler.isActiveAndEnabled)
        {
            // Points are counted from the fly, so a longer line only adds new ones at the end.
            for (int i = 0; i < Mathf.Min(had, line.Count); i++)
            {
                float v = (line.Points[i] - was[i]).magnitude / dt, share = v * v * v;
                if (v > 60) continue; // a new rig
                fastest = Mathf.Max(fastest, v);
                sum += share;
                middle += line.Points[i] * share;
            }
            System.Array.Copy(line.Points, was, line.Count);
            had = line.Count;
        }
        else had = 0;
        if (sum > 1) air.transform.position = middle / sum;
        // The final cast lets line go: it hisses off the fingers and rattles out through the rings, as fast as it runs.
        float paid = line != null && had > 0 && line.Casting ? (line.Length - flyLength) / Mathf.Max(dt, 1e-4f) : 0;
        flyLength = line != null ? line.Length : 0;
        shot = Mathf.Lerp(shot, Mathf.InverseLerp(0.5f, 12, paid), 1 - Mathf.Exp(-25 * dt));
        shooting.pitch = Mathf.Lerp(0.8f, 1.3f, shot);
        Voices.Run(shooting, shot < 0.02f ? 0 : level * Mathf.Lerp(0.15f, 0.6f, shot));
        swish = Mathf.Lerp(swish, Mathf.InverseLerp(5, 26, fastest), 1 - Mathf.Exp(-22 * dt));
        air.pitch = Mathf.Lerp(0.55f, 1.5f, swish);
        Voices.Run(air, swish < 0.01f ? 0 : level * 0.75f * Mathf.Pow(swish, 1.4f));
    }

    /// The blade beats in the rod as it is drawn; stopped, it is still.
    void LureAtWork(float dt, float level, bool inHand)
    {
        float pace = (sim.FloatPosition - lure).magnitude / dt;
        lure = sim.FloatPosition;
        bool works = inHand && sim.Lure && splashed && angler.Reel && !sim.Stuck && sim.Fish == FishState.None && sim.LineLength > 1.5f;
        beat = Mathf.Lerp(beat, works ? Mathf.InverseLerp(0.12f, 1, pace) : 0, 1 - Mathf.Exp(-9 * dt));
        beating.pitch = angler.Flutter * Mathf.Lerp(0.8f, 1.1f, beat);
        Voices.Run(beating, beat < 0.01f ? 0 : level * (sim.Wooden || angler.Carved >= 0 ? 0.35f : 0.5f) * beat);
    }

    /// A large fish led in close beats the water with its tail, less and less as it tires.
    void AtTheBank(float dt, bool fight)
    {
        if (Eel) return; // it keeps down, nothing at the surface
        float kg = angler.Kilograms;
        var at = sim.FishPosition;
        var gap = at - sim.Line[0];
        if (!fight || kg < 0.7f || new Vector2(gap.x, gap.z).magnitude > 6 || at.y < sim.Line[^1].y - 0.9f) { thrash = Mathf.Max(thrash, 0.4f); return; }
        if ((thrash -= dt * Mathf.Lerp(0.45f, 1.3f, sim.Stamina)) > 0) return;
        // In bursts of two or three beats.
        thrash = Random.value < 0.6f ? Random.Range(0.14f, 0.3f) : Random.Range(0.9f, 2.4f);
        at.y = Mathf.Max(at.y, sim.Line[^1].y);
        float hard = Mathf.Lerp(0.35f, 0.9f, sim.Stamina) * Random.Range(0.6f, 1);
        FishWater.Say(Random.value < 0.4f ? FishWater.Mark.Bolt : kg > 1.2f && hard > 0.5f ? FishWater.Mark.Slap : FishWater.Mark.Burst, at, kg, hard, false, 1, angler.Model);
    }

    /// Lifted in front of the angler it drips, less and less, and twists now and then, more seldom as it tires; the landing sound covers the first moments.
    void Hanging(float dt)
    {
        if (sim.Fish != FishState.Landed || angler.Kneeling || angler.Lifted < 0.7f) { hung = 0; twist = 2.4f; return; }
        hung += dt;
        float kg = angler.Kilograms;
        var at = sim.FishPosition;
        // In step with the drops Angler lets fall: quick at first, then one now and then, dry after half a minute.
        if (hung < 30 && (drip -= dt) < 0)
        {
            drip = Random.Range(0.5f, 1.5f) * (0.05f + hung * 0.035f);
            Voices.Play(drips, at + Vector3.down * 0.4f, Random.Range(0.1f, 0.3f) * Mathf.Clamp(kg * 2, 0.5f, 1.5f) * Mathf.Lerp(1, 0.4f, hung / 30), 1, 1.25f, 0.2f);
        }
        // It lies in the arms or, small, in the palm: each slow kick is heard against them, as hard as the fish kicks. Only an eel hangs.
        if (!angler.Eel)
        {
            float kick = angler.Kick;
            if (kick > 0.2f && kicked < 0.05f) Voices.Play(armKicks, eye.position + (angler.InArms ? eye.forward * 0.4f + Vector3.down * 0.3f : eye.forward * 0.35f + Vector3.down * 0.2f), Mathf.Lerp(0.15f, 0.75f, kick) * Mathf.Clamp(Mathf.Sqrt(kg / 2), 0.35f, 1.2f), 1, FishWater.Tone(kg), 0.08f);
            kicked = kick;
            return;
        }
        if ((twist -= dt) > 0) return;
        twist = Random.Range(0.6f, 1.6f) * (1 + hung / 20); // never still in the hand
        Voices.Play(slithers, at, Mathf.Lerp(0.35f, 0.6f, Random.value), 1.5f, 1, 0.1f);
    }

    /// On a still night small sounds on the water carry further: up to half as far again in a calm.
    static float Carry => Day.IsNight ? Mathf.Lerp(1.5f, 1, Mathf.InverseLerp(2, 5, Wind.Force)) : 1;

    float Hefty(float kg) => Mathf.Lerp(0.5f, 1, Mathf.InverseLerp(0.3f, 2.2f, Rings.Heft(kg, sim.FishVelocity.y)));

    /// While a fish is on: the line zips through the water as fast as it is dragged, and a fish just under the surface tears it softly.
    void InTheWater(float dt, bool fight)
    {
        float level = SoundLevels.Effects, quick = 1 - Mathf.Exp(-10 * dt);
        float cutting = fight && sim.Tension > 1 ? Mathf.InverseLerp(0.6f, 4, angler.Cutting) : 0;
        slicing.transform.position = angler.CutAt;
        slicing.pitch = Mathf.Lerp(0.85f, 1.3f, cutting);
        Voices.Run(slicing, cutting < 0.02f ? 0 : level * Mathf.Lerp(0.15f, 0.6f, cutting));
        var at = sim.FishPosition;
        float surface = Wildlife.Still(at), under = surface - at.y, fast = new Vector2(sim.FishVelocity.x, sim.FishVelocity.z).magnitude;
        float wakes = fight && under is > 0 and < 0.25f ? (1 - under / 0.25f) * Mathf.InverseLerp(0.6f, 3.5f, fast) : 0;
        waking = Mathf.Lerp(waking, wakes, quick);
        ripping.transform.position = new Vector3(at.x, surface, at.z);
        ripping.pitch = Mathf.Lerp(1.1f, 0.8f, Mathf.InverseLerp(0.2f, 3, angler.Kilograms));
        Voices.Run(ripping, waking < 0.02f ? 0 : level * Mathf.Lerp(0.1f, 0.6f, waking) * Mathf.Clamp(Mathf.Sqrt(angler.Kilograms), 0.4f, 1.3f));
    }

    float bored = 1, idle = 20;

    static System.Collections.IEnumerator Later(float seconds, System.Action then) { yield return new WaitForSeconds(seconds); then(); }

    /// The quiet of waiting has its own small sounds, all at the angler's end of the line and rare; none while a fish is at the bait or for a while after.
    void Waiting(float dt)
    {
        bool quiet = angler.isActiveAndEnabled && splashed && !sim.LineBroken && sim.Fish is FishState.None or FishState.Approaching && !angler.Reel && !angler.Hold && angler.Way != Tackle.Fly;
        if (!quiet) { idle = Mathf.Max(idle, 8); return; }
        if ((idle -= dt) > 0) return;
        if (!Lull.Take()) { idle = Random.Range(3f, 8f); return; }
        float gust = Mathf.Clamp01(Wind.Gust(transform.position) * Wind.Force / Wind.Speed);
        idle = Random.Range(18f, 50f) / Mathf.Lerp(0.8f, 1.6f, gust);
        var tip = sim.Line[0];
        if (sim.Ledger && Random.value < 0.5f) Voices.Play(restCreaks, Vector3.Lerp(tip, transform.position, 0.8f), Mathf.Lerp(0.25f, 0.5f, gust), 1.5f, 1, 0.08f);
        else if (gust > 0.35f) Voices.Play(lineTicks, Vector3.Lerp(Hand, tip, 0.3f), Mathf.Lerp(0.25f, 0.5f, gust), 1.2f, 1, 0.1f);
        else Felt(pawls, 0.35f, 1, 0.08f);
    }

    /// An eel on the line bores for the bottom: slow heavy head-shakes felt in the rod, as hard as the line is loaded.
    bool nodded;

    void Boring(float dt, bool fight)
    {
        // Any other fish that holds: a quiet creak of the blank at the top of each nod, for one without a pad (Angler.Nod, the same curve).
        if (fight && !Eel) { bool up = angler.Nod > 0.45f; if (up && !nodded) Felt(thumps, Mathf.Lerp(0.08f, 0.22f, Mathf.Clamp01(sim.Tension / 8)), Random.Range(1.15f, 1.35f)); nodded = up; return; }
        if (!fight || !Eel || (bored -= dt) > 0) return;
        bored = Random.Range(0.9f, 1.8f);
        Felt(thumps, Mathf.Lerp(0.25f, 0.7f, Mathf.Clamp01(sim.Tension / 8)), Random.Range(0.85f, 1));
    }

    /// Two small pushes as it is worked onto the hook.
    void BaitOn(float dt)
    {
        if (!baiting || !baiting.Busy) { pushed = 0; kneaded = 0.95f; return; }
        if ((pushed += dt) < kneaded) return;
        kneaded = kneaded < 1 ? 1.6f : float.MaxValue;
        Felt(baits, 0.6f, 1, 0.12f);
    }
}
