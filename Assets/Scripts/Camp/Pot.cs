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
    public GameObject[] steaks; // three cuts of a trout, so that no two pieces look the same (Tools/make_steak.py)
    /// Pieces cut from our own fish (Tools/make_chunks.py), raw and cooked shapes in the same order; the white ones for white-fleshed fish.
    public GameObject[] chunks, cookedChunks, whiteChunks, cookedWhiteChunks;
    GameObject[] Raw => White && whiteChunks is { Length: > 0 } ? whiteChunks : chunks;
    GameObject[] Cooked => White && cookedWhiteChunks is { Length: > 0 } ? cookedWhiteChunks : cookedChunks;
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
    Vector2 steamSize;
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
    /// Over the top of the wood, whose leaning logs Campfire.Top reckons at their high side.
    const float Clear = 0.05f;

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
        if (to == notch || way < 0 && Pole - (0.06f + 0.1f * to) - Drop < fire.Top + Clear) return false;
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
        while (Hung && notch > 0 && HookHeight - Drop < fire.Top + Clear) notch--;
        if (height != HookHeight)
        {
            height = Mathf.MoveTowards(height, HookHeight, dt * 0.3f);
            hanger.localPosition = new Vector3(0, height, 0);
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
            steam.transform.localPosition = Vector3.up * (Level + 0.02f); // it leaves the water and rises out of the pot, not a cloud already over the rim
        }
        if (wet && near)
        {
            Vector4 colour = Look(), boil = new(Sim.Boil, Sim.Has(Food.Fish) ? Mathf.Clamp01(Sim.flavour[(int)Food.Fish]) : 0, turned);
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

        // Hot: a few thin wisps. A rolling boil: steam stands thick over it, in few large soft puffs (they overlap little). Quiet again: thin and calm.
        float rise = wet ? Mathf.SmoothStep(0, 1, (Sim.temperature - 48) / 50) * (0.35f + 0.65f * Sim.Boil) : 0, thick = rise * Sim.Boil * Sim.Boil;
        if (Mathf.Abs(rise - steaming) > 0.02f || rise == 0 && steaming > 0)
        {
            steaming = rise;
            var rate = steam.emission;
            rate.rateOverTime = rise * 8 + thick * 8;
            var main = steam.main;
            main.startColor = new Color(0.92f, 0.93f, 0.95f, 0.12f + 0.25f * rise + 0.5f * thick);
            if (steamSize == Vector2.zero) steamSize = new Vector2(main.startSize.constantMin, main.startSize.constantMax);
            main.startSize = new ParticleSystem.MinMaxCurve(steamSize.x * (1 + 0.45f * thick), steamSize.y * (1 + 0.45f * thick)); // twice as large at the boil made a clump wider than the pot beside it
        }
        if (Mathf.Abs(Sim.Boil - sound) > 0.02f || Sim.Boil == 0 && sound > 0) Bubbling?.Invoke(sound = Sim.Boil);
    }

    void Refill()
    {
        shownPieces = Sim.pieces.Count;
        foreach (var f in afloat) Discard(f.body.gameObject);
        afloat.Clear();
        shownCooked.Clear();
        int n = 0, cut = 0;
        foreach (var p in Sim.pieces)
            for (int i = 0; i < Count[(int)p.food]; i++, n++)
            {
                var body = Instantiate(p.food == Food.Fish && Raw is { Length: > 0 } raw ? raw[i % raw.Length] : p.food == Food.Fish && steaks is { Length: > 0 } ? steaks[i % steaks.Length]
                    : p.food == Food.Mushroom && mushrooms is { Length: > 0 } ? mushrooms[n % mushrooms.Length] : bits[(int)p.food], transform).transform;
                if (p.food == Food.Mushroom && mushrooms is not { Length: > 0 }) body.localScale = Vector3.Scale(body.localScale, new Vector3(1, 0.55f, 1)); // sliced thin
                Tint(body, p.food);
                bool spread = Count[(int)p.food] == 1; // made as one scattered handful
                // Pieces of the fish itself lie round the pot a third of a turn apart, so that none cuts another.
                if (p.food == Food.Fish && Raw is { Length: > 0 }) afloat.Add((body, cut++ * 2.094f + 0.4f, 0.055f, p.food));
                else afloat.Add((body, n * 2.4f, spread ? 0 : 0.028f + 0.045f * Mathf.Repeat(n * 0.618f, 1), p.food));
            }
        Float();
    }

    /// The cut face of a white-fleshed fish, see Tools/make_steak.py.
    public Texture whiteSteak, cookedSteak, cookedWhiteSteak; // Tools/make_steak.py
    /// Pieces of mushroom, each other: a slice with its stem, half a cap, a piece of stem, a thin crooked slice (FoodBuilder).
    public GameObject[] mushrooms;

    /// A white-fleshed fish shows its own cut face, not the trout's.
    public void Tint(Transform bit, Food food, bool cooked = false)
    {
        if (food != Food.Fish) return;
        // Served cooked, the piece in the bowl has the cooked face the pieces in the pot have (Cook): raw salmon pink in the bowl, before the eye.
        var face = cooked ? cookedWhiteSteak ? cookedWhiteSteak : cookedSteak : White && Raw is not { Length: > 0 } ? whiteSteak : null; // boiled, even a trout's flesh goes pale: its own cooked face read salmon pink in the bowl
        if (!face) return;
        var pale = new MaterialPropertyBlock();
        pale.SetTexture("_BaseColorMap", face); // a colour over the trout's picture would tint its skin rim teal too
        foreach (var r in bit.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            if (!cooked || mats.Length < 2) { r.SetPropertyBlock(pale); continue; }
            // A boiled chunk (Cooked shapes): its cut faces the cooked flake picture, its strip of skin grey brown. The live fish's skin shader
            // (FishSkin) drew it black in the bowl whatever the block said, so the strip takes the flesh's own material, tinted.
            var flesh = System.Array.Find(mats, x => x && x.name.Contains("steak"));
            for (int m = 0; m < mats.Length; m++)
            {
                var one = new MaterialPropertyBlock();
                one.SetTexture("_BaseColorMap", face);
                bool skin = !(mats[m] && mats[m].name.Contains("steak"));
                if (skin && flesh) { mats[m] = flesh; one.SetColor("_BaseColor", new Color(0.52f, 0.45f, 0.36f)); }
                r.SetPropertyBlock(one, m);
            }
            if (flesh) r.sharedMaterials = mats;
        }
    }

    /// What is served of the fish: a boiled chunk with its flakes, skin and broken edge (Cooked shapes), or the old piece where there are none.
    public GameObject Served(Food food, int n) => food == Food.Fish && Cooked is { Length: > 0 } c ? c[n % c.Length] : bits[(int)food];

    /// The broth as it looks by how far what is in it has cooked (StewSim and its times untouched): clear water at first, cloudy and pale by a
    /// third, golden when it is done, so the eye tells when it is ready. The colour of the simulation (fish, mushroom, berries) is the golden end.
    public Color Look()
    {
        var sim = Sim.Colour;
        if (Sim.pieces.Count == 0) return sim;
        float done = 0;
        foreach (var p in Sim.pieces) done += Mathf.Clamp01(p.cooked);
        done /= Sim.pieces.Count;
        var cloudy = new Color(0.52f, 0.47f, 0.37f, 0.55f); // a little lighter and less deep than water, not grey
        var golden = Color.Lerp(sim, new Color(0.66f, 0.55f, 0.28f, 0.92f), 0.6f); // straw to light gold, as a clear fish broth (photograph), not pumpkin
        golden.a = Mathf.Max(sim.a, 0.9f);
        return done < 0.33f ? Color.Lerp(new Color(cloudy.r, cloudy.g, cloudy.b, 0), cloudy, done / 0.33f) : Color.Lerp(cloudy, golden, Mathf.SmoothStep(0, 1, (done - 0.33f) / 0.67f));
    }

    /// The flesh of fish turns opaque and pale as it cooks; set only in steps, not each frame.
    void Cook()
    {
        int n = 0;
        foreach (var p in Sim.pieces)
            for (int i = 0; i < Count[(int)p.food]; i++, n++)
            {
                if (p.food is not (Food.Fish or Food.Mushroom) || n >= afloat.Count) continue;
                while (shownCooked.Count <= n) shownCooked.Add(-1);
                float k = Mathf.Round(Mathf.Clamp01(p.cooked) * 10) / 10;
                if (k == shownCooked[n]) continue;
                shownCooked[n] = k;
                done ??= new MaterialPropertyBlock();
                if (p.food == Food.Mushroom)
                {
                    // A mushroom boils limp, darker and wet through (the material is its raw look).
                    done.Clear();
                    done.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(0.72f, 0.65f, 0.58f), k));
                    done.SetFloat("_Smoothness", Mathf.Lerp(0.45f, 0.8f, k));
                    foreach (var r in afloat[n].body.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(done);
                    continue;
                }
                if (Raw is { Length: > 0 } raw)
                {
                    // A piece of the fish itself: cooked, its skin draws back from the cuts (the second shape), goes duller and paler, and the cut faces
                    // turn opaque and pale.
                    bool cooked = k >= 0.6f;
                    var shape = (cooked ? Cooked : raw)[i % raw.Length];
                    var from = shape.GetComponentsInChildren<MeshFilter>();
                    var to = afloat[n].body.GetComponentsInChildren<MeshFilter>();
                    for (int j = 0; j < to.Length && j < from.Length; j++) if (to[j].sharedMesh != from[j].sharedMesh) to[j].sharedMesh = from[j].sharedMesh;
                    foreach (var r in afloat[n].body.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            done.Clear();
                            if (mats[m] && mats[m].name.Contains("steak"))
                            {
                                var face = cooked ? (White ? cookedWhiteSteak : cookedSteak) : White ? whiteSteak : null;
                                if (face) done.SetTexture("_BaseColorMap", face);
                            }
                            else
                            {
                                // Cooked, the skin loses its silver: greyer, dull, no metal left in it.
                                done.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(0.74f, 0.72f, 0.68f), k));
                                done.SetFloat("_SmoothnessRemapMax", Mathf.Lerp(0.85f, 0.3f, k));
                                done.SetFloat("_MetallicRemapMax", Mathf.Lerp(1, 0.05f, k));
                                done.SetFloat("_Metallic", Mathf.Lerp(mats[m].GetFloat("_Metallic"), 0, k));
                            }
                            r.SetPropertyBlock(done, m);
                        }
                    }
                    continue;
                }
                foreach (var r in afloat[n].body.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(done);
                    var cookedFace = White ? cookedWhiteSteak : cookedSteak;
                    if (cookedFace && k >= 0.6f) done.SetTexture("_BaseColorMap", cookedFace); // opaque and pale, the flakes parting at the rim
                    else if (White && whiteSteak) done.SetTexture("_BaseColorMap", whiteSteak);
                    done.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(1.04f, 1.08f, 1.1f), k));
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
            var at = new Vector3(Mathf.Cos(a) * far, Level + sway * Mathf.Sin(now * 5 + angle * 3) - (food == Food.Fish ? 0.009f : food == Food.Mushroom ? 0.004f : 0), Mathf.Sin(a) * far);
            var tilt = Quaternion.Euler(Mathf.Sin(now * 3.1f + angle) * 14 * Sim.Boil, 0, Mathf.Sin(now * 3.7f + angle * 2) * 14 * Sim.Boil);
            if (food == Food.Fish && Raw is { Length: > 0 })
            {
                // On its side, its length pointing to the middle, two thirds under (it is 3.3 cm across; at 0.55 cm down it was seen floating on top), a little askew.
                var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                body.localPosition = new Vector3(at.x, Level + sway * Mathf.Sin(now * 5 + angle * 3) - 0.016f, at.z);
                body.localRotation = tilt * Quaternion.LookRotation(radial) * Quaternion.Euler(6 * Mathf.Sin(angle * 1.7f), 0, 90 + 12 * Mathf.Cos(angle * 2.3f));
                continue;
            }
            body.localPosition = at;
            // A steak lies a little askew, sunk by two thirds, its top edge out of the broth: never flat in the surface, where the two fight.
            var askew = food == Food.Fish ? Quaternion.Euler(10 + 6 * Mathf.Sin(angle * 1.7f), 0, 8 * Mathf.Cos(angle * 2.3f)) : Quaternion.identity;
            body.localRotation = tilt * askew * Quaternion.Euler(0, -a * Mathf.Rad2Deg + angle * 57, 0) * (food == Food.Fish ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
        }
    }

    /// What the pot is doing, said by the fish in it, as the taste judges it (StewSim.Taste): with the fish in first, the mushrooms after it
    /// held "almost" until the fish had fallen apart, and "done" was never said. Herbs are named only when they keep the bowl waiting.
    public static string Line(StewSim sim)
    {
        // Not done yet, it says first what one waits for, then (Kettle) the key.
        if (sim.water < 0.05f || sim.pieces.Count == 0) return sim.Line() switch { "물이 데워지는 중" => "물이 끓기를 기다리세요", "데워지는 중" => "끓기를 기다리세요", var said => said };
        var fish = sim.pieces.Find(p => p.food == Food.Fish);
        float least = float.MaxValue, most = 0;
        foreach (var p in sim.pieces) (least, most) = (Mathf.Min(least, p.cooked), Mathf.Max(most, p.cooked));
        if ((fish?.cooked ?? most) > 2.2f) return fish != null ? "생선이 너무 오래 끓어 풀어졌습니다" : "너무 오래 끓어 풀어졌습니다";
        if (least < 0.3f)
        {
            var raw = sim.pieces.Find(p => p.cooked < 0.3f);
            if (fish != null && raw != fish && fish.cooked >= 1) { var n = Name(raw.food); return $"생선은 익었고, 나중에 넣은 {n}{((n[^1] - 0xAC00) % 28 != 0 ? "이" : "가")} 익기를 기다리세요"; }
            return sim.temperature < 90 ? "끓기를 기다리세요, 아직 덜 익음" : fish != null ? "생선이 익기를 기다리세요" : "익기를 기다리세요";
        }
        return (fish?.cooked ?? least) < 1 ? "거의 익음, 조금 더 기다리세요" : "알맞게 익음, 그릇에 뜨세요";
    }

    static string Name(Food food) => food switch { Food.Mushroom => "버섯", Food.Garlic => "산마늘", Food.Berries => "베리", _ => "생선" };

    public static void Discard(UnityEngine.Object what) { if (Application.isPlaying) Destroy(what); else DestroyImmediate(what); }
}
