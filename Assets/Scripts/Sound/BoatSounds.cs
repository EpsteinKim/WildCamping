using UnityEngine;

/// Blades, rowlocks, drips, the water along the planks, stones and the beach, from what the Boat does.
[DefaultExecutionOrder(100)]
public class BoatSounds : MonoBehaviour
{
    public Boat boat;
    public AudioClip along;
    public AudioClip[] dips, lifts, drips, locks, knocks, gravel;
    /// The stone anchor: in with a deep plunge and the rope running out over the rail, a dull knock when it finds the bottom; up hand over hand, dripping.
    public AudioClip[] plunges, ropeOut, bottoms, ropeIn;

    static BoatSounds now;
    void Awake() => now = this;

    /// Anchoring calls this. `depth` is metres of water when it goes down, metres of rope when it comes up.
    public static void Anchor(bool down, Vector3 bow, float depth)
    {
        if (!now) return;
        float level = SoundLevels.Effects;
        if (down)
        {
            Voices.Play(now.plunges, bow, 0.8f, 3, 1, 0.06f);
            Voices.Play(now.ropeOut, bow + Vector3.up * 0.3f, 0.7f, 1.5f, Mathf.Lerp(1.1f, 0.9f, Mathf.InverseLerp(1, 8, depth)), 0.05f);
            // It sinks at about a metre and a half a second; the knock comes up the rope into the hull.
            now.StartCoroutine(After(Mathf.Clamp(depth / 1.5f, 0.4f, 6), () => Voices.Play(now.bottoms, bow, 0.45f, 2, 1, 0.08f)));
        }
        else
        {
            Voices.Play(now.ropeIn, bow + Vector3.up * 0.3f, 0.55f, 1.5f, 1, 0.05f);
            now.StartCoroutine(After(Mathf.Clamp(depth / 2.5f, 0.8f, 4), () => { Voices.Play(now.dips, bow, 0.35f, 2, 1.2f, 0.08f); Voices.Play(now.drips, bow, 0.5f, 1.6f, 1, 0.2f); }));
        }
    }

    static System.Collections.IEnumerator After(float seconds, System.Action then) { yield return new WaitForSeconds(seconds); then(); }

    AudioSource hull;
    float loud, ground;

    void Start()
    {
        hull = Voices.Source("Along the hull", boat.transform, along, 2.5f);
        hull.transform.localPosition = new Vector3(0, 0, 0.9f);
    }

    void OnEnable()
    {
        boat.Dipped += Dip; boat.Lifted += Lift; boat.Dripped += Drip; boat.Worked += Work; boat.Knocked += Knock; boat.Struck += Strike;
    }

    void OnDisable()
    {
        boat.Dipped -= Dip; boat.Lifted -= Lift; boat.Dripped -= Drip; boat.Worked -= Work; boat.Knocked -= Knock; boat.Struck -= Strike;
    }

    void Dip(Vector3 at, float hard) => Voices.Play(dips, at, 0.5f * hard, 2, 0.85f, 0.08f);
    void Lift(Vector3 at, float hard) => Voices.Play(lifts, at, 0.4f * hard, 2, 1, 0.1f);
    void Drip(Vector3 at, float hard) => Voices.Play(drips, at, 0.4f * hard, 1.6f, 1, 0.25f);
    void Work(Vector3 at, float hard) => Voices.Play(locks, at, 0.45f * hard, 1.2f, 1, 0.1f);
    void Knock(Vector3 at, float hard) => Voices.Play(knocks, at, 0.5f * hard, 1.5f, 0.95f, 0.1f);
    static readonly Collider[] met = new Collider[4];

    /// Planks on a log only knock; on a stone they scrape as well.
    void Strike(Vector3 at, float hard)
    {
        bool stone = false;
        for (int i = Physics.OverlapSphereNonAlloc(at, 0.4f, met, ~0, QueryTriggerInteraction.Ignore) - 1; i >= 0; i--)
            stone |= met[i].name.Contains("rock") || met[i].name.Contains("stone") || met[i].name.Contains("boulder");
        Voices.Play(knocks, at, 0.4f + 0.6f * hard, 3, stone ? 0.75f : 0.62f, 0.08f);
        if (stone) Voices.Play(gravel, at, 0.4f * hard, 2, 0.7f, 0.1f);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        var sim = boat.Sim;
        float way = sim.Velocity.magnitude;
        bool afloat = sim.Aground < 0;
        // At rest the small waves still chuckle under the planks.
        loud = Mathf.Lerp(loud, afloat ? 0.1f + 0.6f * Mathf.Clamp01(way / 1.6f) : 0, 1 - Mathf.Exp(-2 * dt));
        hull.pitch = 0.82f + 0.2f * Mathf.Clamp01(way / 1.6f);
        Voices.Run(hull, loud * SoundLevels.Effects);
        if (afloat || way < 0.08f) { ground = 0; return; }
        // The keel over the pebbles.
        if ((ground -= dt * way) > 0) return;
        ground = 0.09f;
        Voices.Play(gravel, boat.transform.position, 0.25f + 0.5f * Mathf.Clamp01(way), 2, 0.62f, 0.15f);
    }
}
