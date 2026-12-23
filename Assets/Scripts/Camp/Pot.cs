using System;
using System.Collections.Generic;
using UnityEngine;

/// The pot: standing, in the hand or on the hook over the fire. Shows what its StewSim says by steam, bubbles and colour.
public class Pot : MonoBehaviour
{
    public Campfire fire;
    public Transform hanger, bail;
    public Renderer broth;
    public ParticleSystem steam;
    /// What each Food looks like in the pot, and how many of it.
    public GameObject[] bits;
    public static readonly int[] Count = { 3, 1, 1, 0, 3 };

    /// For sound: how hard it boils, 0 to 1, every time that changes.
    public event Action<float> Bubbling;

    public StewSim Sim { get; private set; } = new();
    public bool Hung { get; private set; }
    /// The fish in it has white flesh, not a trout's.
    [NonSerialized] public bool White;
    public float Level => Mathf.Lerp(0.008f, 0.118f, Sim.water);

    // The pole's height over the fire, and from the hook down to the pot's bottom.
    const float Pole = 1.17f, Drop = 0.237f;
    const int Notches = 6;
    static readonly int BrothId = Shader.PropertyToID("_Broth"), BoilId = Shader.PropertyToID("_Boil");

    [Serializable] struct State { public StewSim sim; public bool hung; public int notch; public Vector3 at; public Quaternion turn; public bool white; }

    readonly List<(Transform body, float angle, float far, Food food)> afloat = new();
    readonly List<float> shownCooked = new(); // per piece of fish, the doneness its look was last set for
    MaterialPropertyBlock done;
    MaterialPropertyBlock block;
    Transform camp, eye;
    Pose stood, from;
    Vector4 shownBroth = -Vector4.one, shownBoil; // never set yet: clear water (all 0) must be sent too, or the broth stays the material's white
    Vector4 shownHung = -Vector4.one;
    static readonly int HungPotId = Shader.PropertyToID("_HungPot");
    float moving = 1, spin, turned, steaming, sound, bailTurn = 104, height, shownLevel = -1;
    int notch = 3, shownPieces = -1;
    Collider solid;
    bool settled;

    void Start()
    {
        Begin();
        var first = stood;
        Save.Part("pot", () => new State { sim = Sim, hung = Hung, notch = notch, at = stood.position, turn = stood.rotation, white = White }, s =>
        {
            Sim = s.sim ?? new();
            White = s.white;
            notch = Mathf.Clamp(s.notch, 0, Notches - 1);
            shownPieces = -1;
            stood = eye.GetComponentInParent<Camper>().Within(s.at) ? new Pose(s.at, s.turn) : first;
            if (s.hung) Hang(); else Stand(stood);
            moving = 1;
            Place();
        }, s => { s.at = Land.At(s.at, FindAnyObjectByType<Camper>().ground); return s; });
    }

    public void Begin()
    {
        block = new MaterialPropertyBlock();
        camp = transform.parent;
        eye = Camera.main.transform;
        stood = new Pose(transform.position, transform.rotation);
        solid = GetComponent<Collider>();
        height = HookHeight;
        Tick(0);
    }

    void Update() => Tick(Mathf.Min(Time.deltaTime, 0.1f));

    float HookHeight => Pole - (0.06f + 0.1f * notch);

    public void Take()
    {
        transform.SetParent(camp, true);
        Hung = solid.enabled = false;
    }

    public void Stand(Pose at)
    {
        transform.SetParent(camp, true);
        (Hung, stood) = (false, at);
        Go();
    }

    public void Hang()
    {
        Hung = true;
        transform.SetParent(hanger, true);
        Go();
    }

    void Go() => (from, moving, solid.enabled, settled) = (new Pose(transform.position, transform.rotation), 0, true, false);

    /// Up (+1) or down (-1) by one notch. False at the end, or where the wood is in the way.
    public bool Shift(int way)
    {
        int to = Mathf.Clamp(notch - way, 0, Notches - 1);
        if (to == notch || way < 0 && Pole - (0.06f + 0.1f * to) - Drop < fire.Top + 0.02f) return false;
        notch = to;
        return true;
    }

    /// Round with the spoon. The soup goes on turning for a while.
    public void Stir(float dt)
    {
        Sim.Stir(dt);
        spin = Mathf.MoveTowards(spin, 2.4f, dt * 3);
    }

    void Place()
    {
        if (settled || !solid.enabled) return; // in the hand the Kettle moves it
        var to = Hung ? new Pose(hanger.TransformPoint(HungAt), hanger.rotation * Quaternion.Euler(0, 35, 0)) : stood;
        float k = Mathf.SmoothStep(0, 1, moving);
        transform.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, k) + Vector3.up * (0.12f * k * (1 - k)), Quaternion.Slerp(from.rotation, to.rotation, k));
        settled = moving >= 1;
    }

    static readonly Vector3 HungAt = new(0, -Drop, 0);

    public void Tick(float dt)
    {
        // Wood piled higher pushes the pot up.
        while (Hung && notch > 0 && HookHeight - Drop < fire.Top + 0.02f) notch--;
        if (height != HookHeight)
        {
            height = Mathf.MoveTowards(height, HookHeight, dt * 0.3f);
            hanger.localPosition = new Vector3(0, height, 0.024f);
        }
        moving = Mathf.Min(1, moving + dt / 0.7f);
        Place();
        float bow = Hung || !solid.enabled ? 0 : 104;
        if (bailTurn != bow) bail.localRotation = Quaternion.Euler(bailTurn = Mathf.MoveTowards(bailTurn, bow, dt * 200), 0, 0);

        Pass(dt);
        Show(dt);
        // Where it hangs, for the fire's light to stay under it (Campfire); set only when it moves.
        var hungAt = Hung ? new Vector4(transform.position.x, transform.position.y + 0.06f, transform.position.z, 0.13f) : Vector4.zero;
        if ((hungAt - shownHung).sqrMagnitude > 1e-4f) Shader.SetGlobalVector(HungPotId, shownHung = hungAt);
    }

    /// Time going by for what is in it, seen or not.
    public void Pass(float seconds) => Sim.Tick(seconds, Hung && fire.Sim.Lit ? fire.Sim.HeatAt(transform.position - fire.Coals, Vector3.down) : 0);

    void Show(float dt)
    {
        bool wet = Sim.water > 0.02f;
        if (broth.gameObject.activeSelf != wet) broth.gameObject.SetActive(wet);
        bool near = (eye.position - transform.position).sqrMagnitude < 64;
        spin *= Mathf.Exp(-0.9f * dt);
        if (spin < 0.02f) spin = 0;
        turned += spin * dt;
        if (Mathf.Abs(Level - shownLevel) > 0.0005f)
        {
            shownLevel = Level;
            broth.transform.localPosition = Vector3.up * Level;
        }
        if (wet && near)
        {
            Vector4 colour = (Vector4)(Color)Sim.Colour, boil = new(Sim.Boil, Sim.Has(Food.Fish) ? Mathf.Clamp01(Sim.flavour[(int)Food.Fish]) : 0, turned);
            // Set only when it would be seen; the shader itself keeps the bubbles going.
            if ((colour - shownBroth).sqrMagnitude > 1e-5f || (boil - shownBoil).sqrMagnitude > 1e-5f || shownPieces < 0)
            {
                (shownBroth, shownBoil) = (colour, boil);
                block.SetVector(BrothId, colour);
                block.SetVector(BoilId, boil);
                broth.SetPropertyBlock(block);
            }
        }
        if (Sim.pieces.Count != shownPieces) Refill();
        else if (near)
        {
            Cook();
            if (afloat.Count > 0 && (Sim.Boil > 0.05f || spin > 0)) Float();
        }

        float rise = wet ? Mathf.SmoothStep(0, 1, (Sim.temperature - 48) / 50) * (0.35f + 0.65f * Sim.Boil) : 0;
        if (Mathf.Abs(rise - steaming) > 0.02f || rise == 0 && steaming > 0)
        {
            steaming = rise;
            var rate = steam.emission;
            rate.rateOverTime = rise * 26;
            var main = steam.main;
            main.startColor = new Color(0.92f, 0.93f, 0.95f, 0.1f + 0.28f * rise);
        }
        if (Mathf.Abs(Sim.Boil - sound) > 0.02f || Sim.Boil == 0 && sound > 0) Bubbling?.Invoke(sound = Sim.Boil);
    }

    void Refill()
    {
        shownPieces = Sim.pieces.Count;
        foreach (var f in afloat) Discard(f.body.gameObject);
        afloat.Clear();
        shownCooked.Clear();
        int n = 0;
        foreach (var p in Sim.pieces)
            for (int i = 0; i < Count[(int)p.food]; i++, n++)
            {
                var body = Instantiate(bits[(int)p.food], transform).transform;
                if (p.food == Food.Mushroom) body.localScale = Vector3.Scale(body.localScale, new Vector3(1, 0.55f, 1)); // sliced thin
                Tint(body, p.food);
                bool spread = Count[(int)p.food] == 1; // made as one scattered handful
                afloat.Add((body, n * 2.4f, spread ? 0 : 0.028f + 0.045f * Mathf.Repeat(n * 0.618f, 1), p.food));
            }
        Float();
    }

    /// The cut face of a white-fleshed fish, see Tools/make_steak.py.
    public Texture whiteSteak;

    /// A white-fleshed fish shows its own cut face, not the trout's.
    public void Tint(Transform bit, Food food)
    {
        if (food != Food.Fish || !White || !whiteSteak) return;
        var pale = new MaterialPropertyBlock();
        pale.SetTexture("_BaseColorMap", whiteSteak); // a colour over the trout's picture would tint its skin rim teal too
        foreach (var r in bit.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(pale);
    }

    /// The flesh of fish turns opaque and pale as it cooks; set only in steps, not each frame.
    void Cook()
    {
        int n = 0;
        foreach (var p in Sim.pieces)
            for (int i = 0; i < Count[(int)p.food]; i++, n++)
            {
                if (p.food != Food.Fish || n >= afloat.Count) continue;
                while (shownCooked.Count <= n) shownCooked.Add(-1);
                float k = Mathf.Round(Mathf.Clamp01(p.cooked) * 10) / 10;
                if (k == shownCooked[n]) continue;
                shownCooked[n] = k;
                done ??= new MaterialPropertyBlock();
                foreach (var r in afloat[n].body.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(done);
                    done.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(1.08f, 1.2f, 1.3f), k)); // orange-pink raw, pale and opaque done
                    r.SetPropertyBlock(done);
                }
            }
    }

    void Float()
    {
        float now = Time.time;
        foreach (var (body, angle, far, food) in afloat)
        {
            float a = angle + turned, sway = Sim.Boil * 0.006f;
            var at = new Vector3(Mathf.Cos(a) * far, Level + sway * Mathf.Sin(now * 5 + angle * 3) - (food == Food.Fish ? 0.016f : food == Food.Mushroom ? 0.004f : 0), Mathf.Sin(a) * far);
            var tilt = Quaternion.Euler(Mathf.Sin(now * 3.1f + angle) * 14 * Sim.Boil, 0, Mathf.Sin(now * 3.7f + angle * 2) * 14 * Sim.Boil);
            body.localPosition = at;
            body.localRotation = tilt * Quaternion.Euler(0, -a * Mathf.Rad2Deg + angle * 57, 0) * (food == Food.Fish ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
        }
    }

    public static void Discard(GameObject what) { if (Application.isPlaying) Destroy(what); else DestroyImmediate(what); }
}
