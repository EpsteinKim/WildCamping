using System.Linq;
using UnityEngine;

/// A living fish. The model is one metre long with the snout at the origin, head +z, back +y; Weigh sets its real size.
/// Each frame the owner calls Swim or Hang; the spine follows through springs, so changing between them never snaps.
public class Fish : MonoBehaviour
{
    /// Length in metres of a 1 kg fish of this kind.
    public float lengthAtKg = 0.44f;
    /// The model's name (BodyBuilder sets it), for the way this kind swims; an older prefab is known by its name.
    public string kind;
    /// Half its width, its lowest and highest point without the fins, in its own lengths: at the belly and at the root of the tail. BodyBuilder measures them.
    /// The corner of its mouth on the +x side, where a hook sits (BodyBuilder.Girths).
    public Vector3 lip = new(0.02f, -0.01f, -0.05f);
    public Vector3 belly = new(0.05f, -0.1f, 0.09f), tail = new(0.024f, -0.037f, 0.045f);
    /// The same a tenth of its length ahead of the root of the tail, and how far behind it the scales reach before the fin begins.
    public Vector3 loin = new(0.032f, -0.06f, 0.062f);
    public float scales = 0.05f;
    /// The body without its fins, in its own lengths, for the hands that close round it (Off): at every twentieth from the snout to the end the height of its middle, and from
    /// there the way to the skin in nine directions, from the back round to the belly. BodyBuilder.Girths measures it.
    public float[] round = { };

    /// The dress few of this kind wear, a courting male's; null where all look alike. The same fish always wears the same (Weigh).
    public Texture dress;

    /// How a kind swims: how many body waves run down it (in radians from gills to tail), how far the head and the tail swing (degrees a bone),
    /// how the swing grows along it, how fast it beats against a trout, and how much it glides between beats.
    public struct Gait
    {
        public float waves, front, back, grows, beat, glide;
        public float gape, flare; // times a trout's: how wide the mouth snaps open on a take, how far the gill covers lift in the hand (a mandarin flares, spines out)
        public float spin, rolls; // hooked: degrees a second it spins about itself in bursts (an eel), or how far it rolls to and fro (a catfish, a carp)
        public static readonly Gait Trout = new() { waves = 4.4f, front = 1.5f, back = 11, grows = 2, beat = 1, glide = 0.15f, gape = 1, flare = 1 };
        public static Gait Of(string kind) => kind switch
        {
            "eel" => new() { waves = 9.5f, front = 6, back = 12, grows = 0.8f, beat = 0.7f, glide = 0, spin = 520, gape = 0.8f, flare = 0 },          // the whole body in one and a half waves, like a snake
            "catfish" => new() { waves = 6.3f, front = 2.5f, back = 12, grows = 1.4f, beat = 0.75f, glide = 0.3f, rolls = 75, gape = 1.3f, flare = 0.8f },  // long, slow, broad swings of a soft body
            "carp" or "crucian" => new() { waves = 4, front = 1.2f, back = 9, grows = 2, beat = 0.85f, glide = 0.5f, rolls = 35, gape = 0.6f, flare = 0.9f }, // deep bodies: short beats and long glides
            "minnow" or "smelt" => new() { waves = 4.4f, front = 1.5f, back = 10, grows = 2, beat = 1.35f, glide = 0.4f, gape = 0.7f, flare = 1 }, // quick little beats, then a dart and a glide
            "mandarin" => new() { waves = 3.8f, front = 1, back = 12, grows = 2.5f, beat = 0.9f, glide = 0.65f, gape = 1.5f, flare = 1.2f },    // a lurker: stiff body, the tail alone, and long stillness
            "taimen" => new() { waves = 4.6f, front = 1.8f, back = 11, grows = 1.8f, beat = 0.8f, glide = 0.25f, gape = 1.2f, flare = 1 },   // big and unhurried
            _ => Trout,
        };
    }
    Gait gait;
    bool gaitKnown;
    float spinning, rolled, applied, bank;

    const int Bones = 9;
    static readonly string[] names = { "spine_1", "spine_2", "spine_3", "spine_4", "spine_5", "spine_6", "spine_7", "tail_1", "tail_2" };

    readonly Transform[] spine = new Transform[Bones];
    readonly Quaternion[] rest = new Quaternion[Bones];
    readonly Vector3[] upright = new Vector3[Bones], across = new Vector3[Bones]; // the fish's up and side axes in the space of each bone's parent
    readonly float[] bend = new float[Bones], bendSpeed = new float[Bones], aim = new float[Bones];
    Transform head, jaw;
    Transform[] gills = { }, paddles = { }; // paddles: breast and belly fins, made lying back along the body
    Quaternion[] paddleRest;
    Vector3[] paddleUp, paddleSide;
    float[] paddleOut, paddleOpen;
    bool[] breast;
    Transform crest; // the dorsal fin; its weights grow with the height above the back, so that a push lays down every ray from its own root
    Vector3 crestRest, crestLaid;
    float rowing;
    Quaternion[] gillRest;
    Vector3[] gillUp;
    float[] gillOut;
    float breath;
    Quaternion headRest, jawRest;
    float look, lookTo; // degrees the head is turned to the eye
    Vector3 headAt, headUp, jawSide, lastAt, com, comSpeed, lastPivot;

    /// A chain of soft bones whose tip is a light weight on a spring: it trails in the water and droops in the air.
    class Barbel
    {
        public Transform[] bones;
        public Quaternion[] rest;
        public Transform skull;
        public Vector3 tip, at, speed; // tip in the space of the skull or jaw, the others in the world
    }
    Barbel[] barbels;
    float clock, phase, gape, gapeSpeed, turn, twist, twistSpeed, lastYaw, hung, flap, nextFlap, flapSide, seed;
    bool hanging, moved;

    public float Length => transform.localScale.z;
    /// 1 when just lifted out, 0 when it has given up.
    public float Life { get; private set; } = 1;

    void Bind()
    {
        if (head) return;
        foreach (var t in GetComponentsInChildren<Transform>())
        {
            if (t.name == "head") head = t;
            if (t.name == "jaw") jaw = t;
            int k = System.Array.IndexOf(names, t.name);
            if (k < 0) continue;
            spine[k] = t;
            rest[k] = t.localRotation;
            (upright[k], across[k]) = (t.parent.InverseTransformDirection(transform.up), t.parent.InverseTransformDirection(transform.right));
            if (k == (scales < 0.02f ? 7 : 8)) { var up = t.InverseTransformDirection(transform.up); fanned = new(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)); }
        }
        gills = GetComponentsInChildren<Transform>().Where(t => t.name is "gill_l" or "gill_r").ToArray();
        gillRest = gills.Select(g => g.localRotation).ToArray();
        gillUp = gills.Select(g => g.parent.InverseTransformDirection(transform.up)).ToArray();
        // Turning about the fish's up axis, this sign takes the rear edge away from the middle (see make_gills.py).
        gillOut = gills.Select(g => -Mathf.Sign(transform.InverseTransformPoint(g.position).x)).ToArray();
        paddles = GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("pectoral_") || t.name.StartsWith("pelvic_")).ToArray();
        paddleRest = paddles.Select(g => g.localRotation).ToArray();
        paddleUp = paddles.Select(g => g.parent.InverseTransformDirection(transform.up)).ToArray();
        paddleOut = paddles.Select(g => -Mathf.Sign(transform.InverseTransformPoint(g.position).x)).ToArray();
        breast = paddles.Select(g => g.name.StartsWith("pec")).ToArray();
        paddleSide = paddles.Select(g => g.parent.InverseTransformDirection(transform.right)).ToArray();
        paddleOpen = new float[paddles.Length];
        crest = GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "dorsal");
        if (crest) (crestRest, crestLaid) = (crest.localPosition, crest.parent.InverseTransformVector(transform.TransformVector(0, -0.1f, -0.06f)));
        corner = new[] { lip, new Vector3(-lip.x, lip.y, lip.z) }.Select(c => head.InverseTransformPoint(transform.TransformPoint(c))).ToArray();
        for (int k = 0; k < Bones; k++) (straight[k], from[k]) = (transform.worldToLocalMatrix * spine[k].localToWorldMatrix, k == 0 ? 0 : transform.InverseTransformPoint(spine[k].position).z);
        from[Bones] = -2;
        headRest = head.localRotation;
        headUp = head.parent.InverseTransformDirection(transform.up);
        jawRest = jaw.localRotation;
        headAt = head.localPosition;
        jawSide = jaw.parent.InverseTransformDirection(transform.right);
        seed = Random.value * 100;
        barbels = GetComponentsInChildren<Transform>().Where(t => (t.name.StartsWith("whisker") || t.name.StartsWith("chin")) && t.name.EndsWith("_1")).Select(first =>
        {
            var chain = new System.Collections.Generic.List<Transform>();
            for (var t = first; t; t = t.childCount > 0 ? t.GetChild(0) : null) chain.Add(t);
            var last = chain[^1];
            // The last bone is as long as the one before it.
            var end = last.position * 2 - last.parent.position;
            return new Barbel { bones = chain.ToArray(), skull = first.parent, rest = chain.Select(t => Quaternion.Inverse(first.parent.rotation) * t.rotation).ToArray(), tip = first.parent.InverseTransformPoint(end) };
        }).ToArray();
    }

    /// Another kind that wears this one's shape.
    public void Dye(Color tint)
    {
        this.tint = tint;
        shownVeil = -1;
        Veil(veil, shownBrown, bottom);
    }

    Color tint = Color.white, tone = Color.white;

    /// No two of a kind have the same colour: some are darker or lighter, some browner or greyer, by the ground they live over. `n` runs from 0 to 1.
    static Color Tone(float n)
    {
        float light = Mathf.Lerp(0.84f, 1.1f, n), warm = Mathf.Lerp(-0.05f, 0.05f, Mathf.Repeat(n * 7.3f, 1));
        return new Color(light * (1 + warm), light, light * (1 - 1.4f * warm));
    }
    Color[] colours;
    float veil, shownVeil = -1, bottom = 9;
    // What a fish lost in glare or dusk takes on: over the deep the water itself; in the clear shallows the stones it lies over, so that it
    // fades into the bed and does not turn into a dark cut-out on it.
    static readonly Color Water = new(0.05f, 0.1f, 0.1f), Bed = new(0.3f, 0.28f, 0.23f);

    /// 0 plain to see, 1 gone into the water: its colours go over to the water's (Holding, from Wary.Sight).
    public void Veil(float hidden) => Veil(hidden, 0);

    /// `brown`: how far the water it is in is up and coloured (Spate.At): there it fades into brown, not the clear water's green.
    /// `bottom`: metres of water under the surface there; within about a metre and a half the bed shows through, and the fish fades into it.
    /// `gleam`: how much brighter than its paint the body is just now, a flank turned to the light, or below 0 darker; the fins are never brighter. Above about half it burns out to a white cut-out.
    public void Veil(float hidden, float brown, float bottom = 9, float gleam = 0)
    {
        veil = hidden;
        if (Mathf.Abs(hidden - shownVeil) < 0.02f && Mathf.Abs(brown - shownBrown) < 0.05f && Mathf.Abs(bottom - this.bottom) < 0.2f && Mathf.Abs(gleam - shownGleam) < 0.05f) return;
        (shownVeil, shownBrown, this.bottom, shownGleam) = (hidden, brown, bottom, gleam);
        Own();
        var into = Color.Lerp(Color.Lerp(Bed, Water, Mathf.InverseLerp(1.2f, 3, bottom)), Muddy, Mathf.Clamp01(brown * 1.5f));
        for (int i = 0; i < skins.Length; i++) { var c = Color.Lerp(colours[i] * tint * tone, into, hidden) * ((thin[i] ? Mathf.Min(1, 1 + gleam) * (glassy && aired == false ? 0.6f : 1) : 1 + gleam) * bears); c.a = 1; skins[i].SetColor("_BaseColor", c); } // the alpha is how much a fin hides
    }
    /// How much of the light of sun and fire it keeps in the hands (Bounce).
    public float Bears
    {
        set
        {
            if (value == bears) return;
            bears = value;
            shownVeil = -1;
            Own();
            for (int i = 0; i < skins.Length; i++) if (thin[i]) skins[i].SetFloat("_TransmissionMask", through[i] * value * value); // the fire through a fin besides the fire on it: they shone like lamps
            Veil(veil, shownBrown, bottom, shownGleam);
            shownDry = -1;
            Wet(0);
        }
    }
    float bears = 1;
    /// 0 to 1: how much of the light on it is a fire's close by; set before Bears.
    public float Firelit { private get; set; }
    static readonly Color Muddy = new(0.13f, 0.09f, 0.045f);
    float shownBrown, shownGleam;

    Renderer looks;
    /// The nearest picture of the body, for where water runs off it.
    public Renderer Looks => looks ? looks : looks = GetComponentInChildren<SkinnedMeshRenderer>();

    bool glassy; // half clear fins: solid under water (Aired), they are as dark as what would show through them, or in the sun they were white shreds
    void Own()
    {
        if (skins != null) return;
        glassy = kind is "minnow" or "smelt";
        var all = GetComponentsInChildren<Renderer>(true);
        skins = all.SelectMany(r => r.materials).ToArray();
        worn = all.Select(r => (r, r.sharedMaterials.Length)).ToArray();
        clear = skins.ToArray();
        if (sunk) solid = new Material(sunk);
        smooth = skins.Select(m => m.HasProperty("_SmoothnessRemapMax") ? m.GetFloat("_SmoothnessRemapMax") : 1).ToArray(); // with a mask map HDRP does not read _Smoothness
        metal = skins.Select(m => m.HasProperty("_MetallicRemapMax") ? m.GetFloat("_MetallicRemapMax") : 0).ToArray();
        coat = skins.Select(m => m.HasProperty("_CoatMask") ? m.GetFloat("_CoatMask") : 0).ToArray();
        sheen = skins.Select(m => m.HasProperty("_Sheen") ? new Vector2(m.GetFloat("_Sheen"), m.GetFloat("_Glints")) : default).ToArray();
        pearl = skins.Select(m => m.HasProperty("_IridescenceMask") ? m.GetFloat("_IridescenceMask") : 0).ToArray();
        lustre = skins.Select(m => m.IsKeywordEnabled("_MATERIAL_FEATURE_SPECULAR_COLOR") ? m.GetColor("_SpecularColor") : Color.white).ToArray();
        through = skins.Select(m => m.HasProperty("_TransmissionMask") ? m.GetFloat("_TransmissionMask") : 0).ToArray();
        plain = skins.Select(m => m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null).ToArray();
        thin = skins.Select(m => m.HasProperty("_MaterialID") && m.GetFloat("_MaterialID") == 5).ToArray();
        colours = skins.Select(m => m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white).ToArray();
    }

    bool? aired;
    /// Out of the water its fins let through what is behind them. In it they are cut out and solid like the body: the water bends only what is solid, and clear ones lay over it as sharp flakes beside a body that swam.
    void Aired(Vector3 at)
    {
        bool now = at.y > WaterLevel.Still(at) + 0.02f;
        if (now == aired) return;
        aired = now;
        Own();
        if (sunk)
        {
            for (int i = 0; i < skins.Length; i++) if (thin[i]) skins[i] = now ? clear[i] : solid;
            int from = 0;
            foreach (var (r, many) in worn) { r.sharedMaterials = skins[from..(from + many)]; from += many; }
        }
        (shownVeil, shownDry) = (-1, -1);
        Veil(veil, shownBrown, bottom, shownGleam);
        Wet(0);
    }
    /// The fins as they are drawn under water.
    public Material sunk;
    Material solid;
    Material[] clear;
    (Renderer, int)[] worn;

    Vector3[] corner;
    float? hooked; // -1 the left corner of the mouth, 1 the right

    /// Where the line leaves the mouth: the corner on the side it comes from, `from`. When the fish is turned over in the hands the line slides round through the open mouth; to the other corner it went straight through the head.
    public Vector3 Lip(Vector3 from, float dt)
    {
        Bind();
        float side = transform.InverseTransformPoint(from).normalized.x;
        hooked = hooked is not float now ? Mathf.Sign(side) : Mathf.Abs(side) < 0.15f ? now : Mathf.MoveTowards(now, Mathf.Sign(side), 5 * dt);
        return head.TransformPoint(Vector3.Lerp(corner[1], corner[0], (hooked.Value + 1) / 2));
    }

    public void Weigh(float kg)
    {
        Bind();
        hooked = null;
        transform.localScale = Vector3.one * (lengthAtKg * Mathf.Pow(kg, 1 / 3f));
        float one = Mathf.Repeat(Mathf.Round(kg * 10000) * 0.618034f, 1); // from its weight, so that on the line, in the hand and on the stringer it is the same fish
        tone = Tone(one);
        Dye(tint);
        if (dress)
        {
            bool bright = one < 0.12f;
            for (int i = 0; i < skins.Length; i++) if (!thin[i]) skins[i].SetTexture("_BaseColorMap", bright ? dress : plain[i]);
        }
        (Life, hanging, moved, Tired, leaveLeft, Current, Rounded) = (1, false, false, 0, 0, Vector3.zero, 0);
        (applied, spinning, rolled, bank, turn, taking, sweep) = (0, 0, 0, 0, 0, 0, default); // the body may have been another fish a moment ago
        transform.rotation = Quaternion.LookRotation(transform.forward); // and lost in the middle of a roll
        Wet(1);
    }

    Material[] skins;
    Texture[] plain;
    bool[] thin; // the fins: a wet film, never the glaze of the body
    float[] smooth, coat, through, metal, pearl;
    Vector2[] sheen;
    Color[] lustre;
    float dry, shownDry = -1;

    /// 0 straight from the water, slime and all; 1 after about a minute and a half in the air, when the skin has gone dull.
    public float Dry => dry;

    // Each fish gets its own materials once, so that drying changes only it.
    void Wet(float by)
    {
        dry = Mathf.Clamp01(dry - by);
        if (Mathf.Abs(dry - shownDry) < 0.02f) return;
        shownDry = dry;
        Own();
        bool under = aired == false;
        float gleams = Mathf.Min(Mathf.InverseLerp(0.03f, 0.25f, bears), 1 - Firelit * Mathf.InverseLerp(0.6f, 0.35f, bears)); // beside a fire the eye is open wide and the colour turned down thirtyfold, and the film's gleam goes by no colour: fins were blank cream, a cheek polished brass. Under a full coat HDRP takes the broad mirror from what lies below it, and leaves sharp glints
        for (int i = 0; i < skins.Length; i++)
        {
            // In the water nothing wet shines: water on a wet skin throws back a hundredth of what air does. What is left is the matt back and the soft silver of the flank.
            skins[i].SetFloat("_SmoothnessRemapMax", under ? smooth[i] * 0.45f : Mathf.Lerp(smooth[i], smooth[i] * 0.7f, dry));
            if (skins[i].HasProperty("_CoatMask")) skins[i].SetFloat("_CoatMask", under ? 0 : Mathf.Lerp(1, Mathf.Lerp(thin[i] ? 0.15f : Mathf.Min(0.85f, coat[i] * 1.7f), thin[i] ? 0 : 0.1f, dry), gleams));
            if (metal[i] > 0) skins[i].SetFloat("_MetallicRemapMax", metal[i] * Mathf.Lerp(0.2f, 1, gleams)); // silver before a fire is all mirror: a cream patch as wide as a hand. What is left is the film's small glints along the scales
            if (pearl[i] > 0) skins[i].SetFloat("_IridescenceMask", under ? 0 : pearl[i] * gleams); // spread over the whole matt back it turned a trout turquoise
            if (thin[i] || !skins[i].HasProperty("_SpecularColor")) continue;
            // By a fire at night (above, `gleams` does it by the metal, for dusk) what it mirrors is turned down with its colour, which only this way of drawing can do: cheek and flank were polished brass. The eel is drawn so always, so the build has the shader.
            bool dim = !under && bears < 0.15f, own = lustre[i] != Color.white;
            if (dim) skins[i].SetFloat("_CoatMask", bears * 0.5f); // the film turned down with the colour. At the step the gleam on a cheek falls by a third; led down to it by degrees it fell by more than half, the broad mirror below showed
            Switch(skins[i], "_MATERIAL_FEATURE_SPECULAR_COLOR", dim || own);
            if (pearl[i] > 0) Switch(skins[i], "_MATERIAL_FEATURE_IRIDESCENCE", !dim);
            if (sheen[i] != default) { var film = sheen[i] * (under || dim ? 0 : (1 - 0.8f * dry) * gleams); skins[i].SetFloat("_Sheen", film.x); skins[i].SetFloat("_Glints", film.y); } // the sky in the water on its back (FishSkin.hlsl)
            skins[i].SetColor("_SpecularColor", (own ? lustre[i] : Silver * (pearl[i] > 0 ? 1 : 0.35f)) * (dim ? bears * 1.4f : 1)); // a little over its share, or it looks dry; at 2.5 the flames stood white on a carp's cheek
        }
    }

    static void Switch(Material skin, string word, bool on) { if (skin.IsKeywordEnabled(word) == on) return; if (on) skin.EnableKeyword(word); else skin.DisableKeyword(word); }
    static readonly Color Silver = new(0.16f, 0.16f, 0.15f); // between wet skin, 0.03, and the silver scales it lies over

    /// In the water with the snout at `at`. `fight` is 0 for calm swimming, 1 for a hooked fish pulling with all it has.
    public void Swim(Vector3 at, float fight, float dt)
    {
        Aired(at);
        clock += dt;
        if (dry > 0) Wet(dt * 3);
        if (!moved) { (lastAt, lastYaw) = (at, transform.eulerAngles.y); moved = true; }
        // Through the water, not over the ground: holding in a current it swims against it, facing it and beating its tail for it.
        var way = at - lastAt - Current * dt;
        lastAt = at;
        float speed = dt > 0 ? way.magnitude / dt : 0;
        if (!gaitKnown) { gait = Gait.Of(string.IsNullOrEmpty(kind) ? name.Split('(')[0].Trim() : kind); gaitKnown = true; }
        // How each fights on the line, about its own length: an eel spins in bursts to throw the hook, a catfish rolls heavily to and fro, a carp turns its flank.
        float hooked = Mathf.Clamp01((fight - 0.25f) * 3);
        if (fight == 0) Tired = Mathf.MoveTowards(Tired, 0, dt / 6); // let go, it rights itself in a few seconds
        if (gait.spin > 0) spinning += gait.spin * hooked * (1 - 0.7f * Tired) * Mathf.SmoothStep(0, 1, Mathf.PerlinNoise(clock * 0.5f, seed + 3) * 2 - 0.7f) * dt;
        float wanted = gait.rolls * hooked * Mathf.Sin(clock * 2.4f + seed);
        // A hooked trout and its kin flash: in a hard turn or a burst of head shakes it twists onto its side for a moment, and the flank catches the sky.
        float shake = fight * Mathf.Max(0, Mathf.PerlinNoise(clock * 1.1f, seed) * 2 - 0.85f) * Mathf.Sin(clock * 31);
        bool twists = gait.spin == 0 && gait.rolls == 0;
        if (twists) wanted += hooked * (1 - Led) * (Mathf.Clamp01((Mathf.Abs(turn) - 50) / 150) * -Mathf.Sign(turn) * 60
            + Mathf.Clamp01(fight * (Mathf.PerlinNoise(clock * 1.1f, seed) * 2 - 0.85f) * 4) * (Mathf.PerlinNoise(seed + 5, clock * 0.4f) > 0.5f ? 50 : -50));
        // Spent, it lies over on its side, more the more it is done, and rights itself for a moment when it kicks: a trout shows its flank, a carp
        // rolls over heavily, a catfish nearly onto its back; an eel never lies on its side.
        float lies = gait.spin > 0 ? 0 : gait.rolls > 50 ? 72 : 62; // not flat: from a standing eye some metres off one looks along the water, and the flank must face it
        float kick = Mathf.Clamp01(Mathf.PerlinNoise(clock * 0.5f, seed + 11) * 2.2f - 1.1f);
        float shows = Viewer is { } from ? Vector3.Dot(Vector3.Cross(Vector3.up, transform.forward), (from - at).normalized) : 0;
        if (side == 0) side = seed > 50 ? 1 : -1;
        if (Mathf.Abs(shows) > 0.25f) side = Mathf.Sign(shows);
        wanted += lies * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1, Tired)) * side * (1 - Mathf.Lerp(0.7f, 0.2f, Mathf.InverseLerp(0.8f, 1, Tired)) * kick); // done for, it hardly rights itself any more
        rolled = Mathf.Lerp(rolled, wanted, 1 - Mathf.Exp(-(twists ? 9 : 3) * dt));
        if (hooked == 0) spinning = Mathf.MoveTowardsAngle(spinning, 0, 200 * dt);
        // The way it faces without the roll last given, so that whoever else turned it (Rest, Holding) is kept.
        var facing = transform.rotation * Quaternion.Inverse(Quaternion.Euler(0, 0, applied));
        // It climbs and dives at a slant, and spent it lies level. Turned wholly the way it moved, one that came up on the spot stood on its tail.
        if (speed > 0.02f || Tired > 0.5f)
        {
            Vector3 level = new(way.x, 0, way.z), ahead = facing * Vector3.forward;
            if (level.magnitude < 0.3f * way.magnitude || speed <= 0.02f) level = new(ahead.x, 0, ahead.z);
            // Beaten and led along the top it swings half a right angle off the line and more, to and fro: coming straight on it is only a hand long to the eye.
            if (Led > 0.3f && Viewer is { } angler) level = Quaternion.Euler(0, (seed > 50 ? 1 : -1) * (52 + 14 * Mathf.Sin(clock * 0.8f)), 0) * new Vector3(angler.x - at.x, 0, angler.z - at.z);
            float steep = speed > 0.02f ? Mathf.Asin(Mathf.Clamp(way.y / way.magnitude, -1, 1)) * Mathf.Rad2Deg : 0, most = Mathf.Lerp(45, 4, Tired);
            if (level.sqrMagnitude > 1e-8f)
                facing = Quaternion.Slerp(facing, Quaternion.LookRotation(level) * Quaternion.Euler(-Mathf.Clamp(steep, -most, most), 0, 0), 1 - Mathf.Exp(-(4 + 4 * fight) * dt));
        }
        // A fish leans into a quick turn, as a bird banks: its back towards the inside, more the faster it turns.
        bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 0.09f, -22, 22), 1 - Mathf.Exp(-5 * dt)); // turning right (turn above 0) leans the back right: z below 0
        applied = spinning + rolled + bank + Leans;
        transform.rotation = facing * Quaternion.Euler(0, 0, applied);
        transform.position = at;
        float yaw = transform.eulerAngles.y;
        turn = Mathf.Lerp(turn, dt > 0 ? Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -300, 300) : 0, 1 - Mathf.Exp(-6 * dt));
        lastYaw = yaw;

        if (!gaitKnown) { gait = Gait.Of(string.IsNullOrEmpty(kind) ? name.Split('(')[0].Trim() : kind); gaitKnown = true; }
        // Beats per second rise with body lengths per second; the wave runs from the gills to the tail and grows on the way.
        float lengths = speed / Length, beat = (1.1f + 0.75f * Mathf.Min(lengths, 6) + 2.2f * fight) * gait.beat * Mathf.Lerp(1, 0.55f, Tired); // a spent fish beats slowly
        phase += beat * 2 * Mathf.PI * dt;
        float strength = Mathf.Clamp01(0.35f + lengths * 0.25f) + fight * 0.75f;
        // Some kinds beat in bursts and glide between them; a fighting fish never glides.
        float burst = Mathf.SmoothStep(0, 1, Mathf.PerlinNoise(clock * 0.6f, seed + 7) * 1.6f - 0.3f);
        strength *= Mathf.Lerp(1, 0.2f + 0.8f * burst, gait.glide * Mathf.Clamp01(1 - fight * 3));
        // A fighting fish also shakes its whole body, in bursts (shake, above).
        Shaking = Mathf.Abs(shake) * (gait.spin > 0 || gait.rolls > 0 ? 0 : 1); // trout and their kin shake their heads; the others spin or roll instead
        float lift = Mathf.Sin(2 * Mathf.PI * slapping), slap = -side * (lift < 0 ? 18 : 8) * lift, calm = 1 - 0.5f * Led; // up out of the water first, then down on it, where the water stops it. The tail third alone: a spent fish lies nearly straight, bent all along it was a boiled shrimp
        for (int k = 0; k < Bones; k++)
        {
            float t = (k + 1f) / Bones;
            aim[k] = calm * (Mathf.Sin(phase - t * gait.waves) * strength * Mathf.Lerp(gait.front, gait.back, Mathf.Pow(t, gait.grows)) + shake * 9 * (1 - t * 0.5f) - turn * 0.035f) - Rounded + slap * Mathf.InverseLerp(0.6f, 1, t);
        }
        slapping = Mathf.Max(0, slapping - dt / 0.45f);
        rowing = Mathf.Clamp01(1.4f - lengths * 0.5f) * (1 - 0.6f * fight);
        Breathe(dt, 3.2f + 3 * fight, 3 + 6 * fight);
        taking = Mathf.MoveTowards(taking, 0, dt / 0.45f);
        float snap = Mathf.Sin(Mathf.PI * Mathf.Clamp01(1 - taking)) * (taking > 0 ? takeHow * gait.gape : 0); // the mouth flies open and shuts on the bait: a mandarin's is a gulf, a carp's a small sucking mouth
        Bend(dt, 900, 0.6f, Mathf.Sin(phase + 1.2f) * strength * 1.5f + shake * 8 - snap * 6, 2 + fight * 5 + 3 * Mathf.Sin(breath + 0.6f) + snap * 28);
        hanging = false;
    }

    /// Degrees it lies over just now, set by the angler as he lets it go. Turned from outside instead, the roll was taken for its way of facing and added up.
    public float Leans { get; set; }

    /// Who looks at it: spent, it lies with the pale side to them. By chance alone half of them turned the dark back to the eye and were lost among the stones.
    public Vector3? Viewer { get; set; }
    float side;
    /// 0 to 1: beaten, it is led along the top by the line (Angler.AtTop).
    public float Led { get; set; }
    float slapping;
    /// One slow beat of the tail that breaks the surface.
    public void Slap() => slapping = 1;

    /// 0 fresh to 1 spent: set by the angler from the hooked fish's stamina, for its looks only (slower beats, lying on its side). Fades when let go.
    public float Tired { get; set; }

    // Let go: it swims on by itself, sinks a little and fades into the bed or the water, and only then goes; in clear water a fish that
    // vanished on the spot three metres off was plain to see.
    float leaveLeft, leaveFor, leaveSpeed;
    Vector3 leaveWay;
    public bool Leaving => leaveLeft > 0;
    public void Leave(Vector3 way, float speed, float seconds)
    {
        (way.y, Leans) = (0, 0);
        (leaveWay, leaveSpeed, leaveLeft, leaveFor) = (way.sqrMagnitude > 1e-4f ? way.normalized : transform.forward, Mathf.Max(0.5f, speed), seconds, seconds);
    }
    /// One step of going; false once it is gone (and hidden).
    public bool Away(float dt)
    {
        if (leaveLeft <= 0) return false;
        leaveLeft -= dt;
        leaveSpeed = Mathf.Max(0.6f, leaveSpeed - 0.6f * dt);
        Swim(transform.position + leaveWay * (leaveSpeed * dt) + Vector3.down * (0.06f * dt), 0, dt);
        Veil(Mathf.SmoothStep(0, 1, 1 - leaveLeft / leaveFor), shownBrown, bottom, shownGleam);
        if (leaveLeft > 0) return true;
        gameObject.SetActive(false);
        return false;
    }
    public void Stop() => leaveLeft = 0;

    /// How the water it swims in moves, m/s (a brook's current, Brook.Drift); zero in still water. Set by whoever moves it, each frame.
    public Vector3 Current { get; set; }
    /// Degrees at each joint, its tail to its right: how it lies bent round the hand that bears it in the water.
    public float Rounded { get; set; }

    float taking, takeHow = 1;
    /// It takes the bait: the mouth opens wide and shuts within half a second, the head lifting a little. `how` below 1: a nibble, a small pluck at it.
    public void Take(float how = 1) => (taking, takeHow) = (1, how);

    /// Held upright in the water with the snout at `at`, looking along `way`: it breathes and lets its tail play.
    public void Rest(Vector3 at, Vector3 way, float dt)
    {
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-6 * dt));
        (lastAt, moved) = (at, true);
        Swim(at, 0, dt);
    }

    /// Out of the water, hanging by the mouth at `at`, one flank towards `viewer`. It flaps in bursts that get weaker and rarer.
    /// Lively: as Nature.wriggle, a carp hangs heavy and a trout fights on. A small fish beats faster.
    /// `byNeck`: `at` is where a hand grips it behind the head (Neck), not the mouth: so an eel is held.
    /// `still`: the hand is on its way. It is steadied, or it swings its tail out of the arm's reach and the hand closes short of it.
    /// `right`: which flank the viewer sees. The one that is seen in the hands too, or it has to flip over as they take it.
    public void Hang(Vector3 at, Vector3 viewer, float dt, float lively = 1, bool byNeck = false, bool right = false, bool still = false)
    {
        if (still) lively *= 0.3f;
        Veil(0); // in the hand nothing veils it; a fish kept in the hands by a way that skipped Angler's own Veil(0) kept the water's dark (a black flank)
        Tired = 0; // out of the water the fight's lean is over; let go, a weak one wobbles by Angler.LetGo's own measure
        float below = Length * 0.45f;
        if (!hanging)
        {
            (hanging, applied, spinning, rolled, bank) = (true, 0, 0, 0, 0);
            (hung, flap, nextFlap, flapSide) = (0, 0, 0.25f, 1);
            com = transform.position - transform.forward * below;
            comSpeed = Vector3.zero;
            (twist, twistSpeed) = (25, 0);
            lastPivot = at;
        }
        hung += dt;
        Life = Mathf.Exp(-hung / 9);
        Wet(-dt / 85);
        if (!gaitKnown) { gait = Gait.Of(string.IsNullOrEmpty(kind) ? name.Split('(')[0].Trim() : kind); gaitKnown = true; }
        bool writhes = gait.waves > 8; // an eel does not flap in bursts: it writhes on and on, round the hand
        flap = Mathf.Max(writhes ? 0.55f * Mathf.Lerp(0.4f, 1, Life) : 0, flap - dt / 0.75f);
        if ((nextFlap -= dt) < 0)
        {
            flap = 1;
            flapSide = Random.value < 0.5f ? -1 : 1;
            nextFlap = Mathf.Lerp(7, 1.1f, Life) * Random.Range(0.7f, 1.3f) / lively;
            twistSpeed += flapSide * 130 * Life * lively;
        }
        float effort = Mathf.Sqrt(flap) * Mathf.Lerp(0.12f, 1, Life) * Mathf.Lerp(0.5f, 1, lively);

        // A weight on a string: the body swings under the moving hand and settles.
        for (float left = dt; left > 1e-5f; left -= 1 / 240f)
        {
            float h = Mathf.Min(left, 1 / 240f);
            var pivot = Vector3.Lerp(at, lastPivot, (left - h) / dt);
            comSpeed += (Vector3.down * 9.81f - comSpeed * (still ? 10 : 1.1f)) * h;
            // Swung in to the hand it goes no further than this to either side: from the rod's tip it went right over the hand, and the arm with it.
            var to = pivot + Vector3.RotateTowards(Vector3.down, com + comSpeed * h - pivot, 50 * Mathf.Deg2Rad, 0).normalized * below;
            comSpeed = Vector3.ClampMagnitude((to - com) / h, 4);
            com = to;
            twistSpeed += (still ? -twist * 36 - twistSpeed * 12 : -twist * 9 - twistSpeed * 1.3f) * h;
            twist += twistSpeed * h;
        }
        lastPivot = at;
        Aired(com);
        var up = (at - com).normalized;
        var flank = Vector3.ProjectOnPlane(viewer - at, up).normalized;
        // A fish shows the viewer its flank; an eel, which bends from side to side all along, is turned partly to its back: with its flank to the eye every curve ran to or from it, and it looked like a pipe or a folded hose.
        var want = Quaternion.LookRotation(up, Vector3.Cross(up, flank)) * Quaternion.Euler(0, 0, twist * (writhes ? 0.5f : 1) + (writhes ? -38 : right ? 0 : 180));
        transform.SetPositionAndRotation(at, Quaternion.Slerp(transform.rotation, want, hung > 0.8f ? 1 : 1 - Mathf.Exp(-(3 + hung * 25) * dt)));
        if (byNeck) transform.position += at - Neck.position; // the grip, not the snout, at the hand

        // Each burst curls the body one way and back at about four beats a second.
        // Its own beat: a minnow flicks fast, a catfish curls slowly; an eel's waves run all along it.
        float wave = hung * 26 * Mathf.Clamp(Mathf.Sqrt(0.3f / Length), 0.8f, 1.7f) * (writhes ? 0.45f : gait.beat);
        float along = writhes ? 7 : 1.1f, swing = writhes ? 15 : 10;
        for (int k = 0; k < Bones; k++)
        {
            float t = (k + 1f) / Bones;
            aim[k] = flapSide * effort * (Mathf.Sin(wave - t * along) * swing + Mathf.Sin(wave * 0.5f) * 4) * (writhes ? 1 : 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI)) + (1 - Life) * 1.2f * Mathf.Sin(hung * 0.6f);
            // An eel is never straight: its rear half hooks up towards the wrist, one way and, slowly, the other.
            if (writhes && k < 2) { aim[k] = 0; continue; } // straight inside the fist (about 9 cm round the grip); the curves begin below it
            if (writhes) aim[k] += Mathf.Lerp(7, 13, t) * Mathf.Sin(hung * 1.3f + seed - t * (3 + 5 * t)) * Mathf.Lerp(0.6f, 1, Life); // curves that tighten towards the tail, no two alike; also at rest, from just below the fist on: hanging straight it was a pole
            if (writhes) aim[k] += (Mathf.Sin(hung * 0.5f + seed) > 0 ? 1 : -1) * Mathf.Lerp(13, 21, Mathf.Abs(Mathf.Sin(hung * 0.5f + seed))) * Mathf.SmoothStep(0, 1, (t - 0.08f) / 0.4f); // from just below the fist, and more than the waves can take away: they cancelled it now and then, and it hung like a pipe
        }
        Breathe(dt, Mathf.Lerp(2.2f, 5.5f, Life), (Mathf.Lerp(5, 12, Life) + effort * 5) * gait.flare);
        Bend(dt, 500, 0.45f, flapSide * effort * Mathf.Sin(wave + 0.6f) * 4, Mathf.Lerp(3, 10, Life) * (0.5f + 0.5f * Mathf.Sin(breath + 0.6f)) + effort * 6);
    }

    /// Taken in the hand it flaps at once, and once more a second later.
    public void Struggle() => (flap, nextFlap) = (1, 1.2f);

    /// Out of the water in two hands, the snout at `at`, lying as `lie` says: too heavy to flap, it gives a slow kick now and then.
    /// `curl`: degrees at each joint, all one way, as a fish lying in a net's bag is bent by it; it then starts afresh each time (no kick).
    public void Carry(Vector3 at, Quaternion lie, float dt, float curl = 0)
    {
        Veil(0);
        Aired(at);
        Tired = 0;
        if (!hanging) { (hanging, applied, spinning, rolled, bank) = (true, 0, 0, 0, 0); (hung, flap, nextFlap, flapSide) = (0, 0, 1.2f, 1); }
        hung += dt;
        Life = Mathf.Exp(-hung / 25);
        Wet(-dt / 85);
        flap = Mathf.Max(0, flap - dt / 1.7f);
        if ((nextFlap -= dt) < 0) { (flap, flapSide) = (1, -flapSide); nextFlap = Random.Range(4f, 7.5f); }
        Kick = Mathf.Sin(Mathf.PI * flap) * Mathf.Lerp(0.4f, 1, Life);
        // Swept into the net's bag it is folded into the bag's lie at once, or for its first moments there its body, still pointing the way it swam, stood out through the mesh.
        transform.SetPositionAndRotation(at, Quaternion.Slerp(transform.rotation, lie, 1 - Mathf.Exp(-(curl > 0 && hung < 0.4f ? 15 : 5) * dt)));
        (lastAt, moved) = (at, true);
        for (int k = 0; k < Bones; k++)
        {
            float t = (k + 1f) / Bones;
            aim[k] = flapSide * Kick * Mathf.Sin(flap * 11 - t * 2) * Mathf.Lerp(1, 4.5f, t) + curl - (Length < 0.17f ? 4 * t : 0); // a very small one lies on the palm: its tail gives to the hand
        }
        Breathe(dt, Mathf.Lerp(1.6f, 3.4f, Life), Mathf.Lerp(4, 9, Life) + Kick * 4);
        // A catfish turns its broad head a little to the eye: straight from the side its wide mouth is only a hole at the tip.
        if (barbels.Length > 2 && Camera.main) lookTo = 13 * Mathf.Clamp(transform.InverseTransformPoint(Camera.main.transform.position).x * 4, -1, 1);
        Bend(dt, 260, 0.7f, Kick * 2 * flapSide, Length < 0.17f ? 3 * Kick : 4 + 4 * Mathf.Sin(breath + 0.6f) + Kick * 5); // a very small one's open mouth was a beak
        if (curl != 0) hanging = false; // out of the bag into a hand, Hang or Carry begins afresh from where it lies
    }

    /// Mouth and gill covers in turn: the mouth opens to draw water (or air), then closes while the covers lift to let it out.
    /// Pace in radians a second, flare in degrees at the rear edge. A fish just out of the water gasps quickly and wide; a tired one slowly.
    public void Breathe(float dt, float pace, float flare)
    {
        breath += pace * dt;
        float lift = flare * Mathf.Pow(Mathf.Max(0, -Mathf.Sin(breath - 0.5f)), 3); // shut most of the time, one short lift a breath
        for (int i = 0; i < gills.Length; i++) gills[i].localRotation = Quaternion.AngleAxis(gillOut[i] * lift, gillUp[i]) * gillRest[i];
        // The paired fins stand out and row while it holds in the water, fold when it darts, and lie against the body in the air.
        (cup, Cupped) = (Mathf.MoveTowards(cup, Cupped, 5 * dt), 0);
        (sag, Sag) = (Mathf.MoveTowards(sag, Sag, 25 * dt), 0);
        (sweep, Swept) = (Vector3.Lerp(sweep, Swept, 1 - Mathf.Exp(-8 * dt)), default);
        (comb, Combed) = (Mathf.MoveTowards(comb, Combed, 5 * dt), 0);
        if (crest) crest.localPosition = crestRest + crestLaid * comb;
        for (int i = 0; i < paddles.Length; i++)
        {
            float open = hanging ? 5 * flap : breast[i] ? Mathf.Lerp(8, 44 + 13 * Mathf.Sin(clock * 3.4f + paddleOut[i]), rowing) : Mathf.Lerp(5, 24 + 4 * Mathf.Sin(clock * 2.1f), rowing);
            paddleOpen[i] = Mathf.MoveTowards(paddleOpen[i], open, 170 * dt);
            var rowed = Quaternion.AngleAxis(paddleOut[i] * paddleOpen[i], paddleUp[i]) * paddleRest[i];
            paddles[i].localRotation = breast[i] ? rowed : Quaternion.AngleAxis(22 * cup, paddleSide[i]) * rowed; // made hanging some 15 degrees below the belly
        }
    }

    /// Set each frame, 0 to 1, by the hand under its belly: the soft belly fins are pressed flat, or they stood through the palm.
    public float Cupped { get; set; }
    /// Set each frame by the hand that carries it in the air: degrees by which its body hangs down behind the hand.
    public float Sag { get; set; }
    /// Set each frame, 0 to 1, by the hand that closes over its back: the dorsal fin lies down under it, or the fingers stood through it.
    public float Combed { get; set; }
    /// Set each frame by the hand round its tail: the soft tail fin gives way to the wrist over it, degrees to the right of the fish and down, and how far its rays fold together, 0 to 1.
    public Vector3 Swept { get; set; }
    float cup, sag, comb;
    Vector3 sweep, fanned; // fanned: the way its fan opens, in the last bone's own space

    /// 0 to 1 as it turns fast and throws its flank to the light: what one sees of a fighting fish in glare.
    public float Flash => Mathf.Clamp01(Mathf.Max((Mathf.Abs(turn) - 60) / 180, Mathf.Abs(Mathf.Sin((spinning + rolled) * Mathf.Deg2Rad)) * 0.8f));

    readonly Matrix4x4[] straight = new Matrix4x4[Bones], into = new Matrix4x4[Bones]; // from each bone's space, and now from the world, into the body as it was modelled
    readonly float[] from = new float[Bones + 1]; // where along it each bone begins

    /// Before the hands ask Off: as it lies and bends now, but for the tail fin, which gives way to the hand and not the hand to it.
    public void Felt()
    {
        Bind();
        for (int k = 0; k < 7; k++) into[k] = straight[k] * spine[k].worldToLocalMatrix;
        var last = spine[6].localToWorldMatrix;
        for (int k = 7; k < Bones; k++) into[k] = straight[k] * (last *= Matrix4x4.TRS(spine[k].localPosition, Bent(k), Vector3.one)).inverse;
    }

    /// The root of its tail fin in its own space, metres: whether it has bent.
    public Vector3 Tip { get { Bind(); return Quaternion.Inverse(transform.rotation) * (spine[Bones - 1].position - transform.position); } }

    /// How far a point is from the skin of its body, metres; below 0 inside it.
    public float Off(Vector3 at)
    {
        if (round.Length == 0) return 9; // a prefab from before Girths measured it
        Vector3 q = default;
        float least = 9;
        for (int k = 0; k < Bones && least > 0; k++)
        {
            var p = into[k].MultiplyPoint3x4(at);
            float beside = Mathf.Max(0, p.z - from[k], from[k + 1] - p.z);
            if (beside < least) (least, q) = (beside, p);
        }
        float s = Mathf.Clamp(-q.z * 20, 0, 19.99f);
        return Mathf.Lerp(Ring((int)s, q), Ring((int)s + 1, q), s % 1) * Length;
    }
    float Ring(int cut, Vector3 q)
    {
        float y = q.y - round[cut * 10], a = Mathf.Min(Mathf.Atan2(Mathf.Abs(q.x), y) / Mathf.PI * 8, 7.99f);
        float one = round[cut * 10 + 1 + (int)a], next = round[cut * 10 + 2 + (int)a], skin = Mathf.Max(Mathf.Lerp(one, next, a % 1), 1e-4f), slope = (next - one) / (Mathf.PI / 8);
        return (new Vector2(q.x, y).magnitude - skin) * skin / Mathf.Sqrt(skin * skin + slope * slope);
    }

    /// How hard a hooked trout-like fish shakes its head just now, 0 to about 1.
    public float Shaking { get; private set; }

    /// How hard it kicks in the hands just now, 0 to 1.
    public float Kick { get; private set; }

    /// How far ahead of the root of the tail a hand closes, in its own lengths: so that its little finger still lies on scales. A hand is as broad on a small fish.
    float Ahead => Mathf.Clamp(0.05f / Length - scales, 0, 0.1f); // as far as `loin` was measured

    /// The thin part before the tail fin where a hand closes, and the way from there to the head.
    public Pose Stem
    {
        get
        {
            Vector3 at = spine[7].position, next = spine[6].position;
            float far = Ahead * Length, step = Vector3.Distance(at, next);
            at = far < step ? Vector3.Lerp(at, next, far / step) : Vector3.MoveTowards(next, spine[5].position, far - step);
            return new(at, Quaternion.LookRotation(spine[5].position - spine[7].position, transform.up));
        }
    }
    /// Half its width there, its lowest and highest point, metres.
    public Vector3 StemSize => Vector3.Lerp(tail, loin, Ahead * 10) * Length;

    /// Whether the anal fin hangs below the body there. It ends 0.02 of the length ahead of the root of the tail, a mandarin's at the root; a catfish's runs on into the tail.
    public bool Skirted(Vector3 at) => Vector3.Dot(at - spine[7].position, (spine[5].position - spine[7].position).normalized) > kind switch { "catfish" => -1, "mandarin" => 0, _ => 0.02f } * Length;

    /// Where a hand grips it behind the head, turned so that forward runs from there towards the snout and up is the fish's back. As Stem is for the tail. For the eel above all.
    /// It lies a quarter of the length behind the snout, on the first bone of the back: behind the breast fins, as anglers hold one, so that the whole head stands free over the fist.
    public Pose Neck { get { Bind(); var at = Vector3.MoveTowards(spine[0].position, spine[1].position, 0.08f * Length); return new(at, Quaternion.LookRotation(transform.position - at, transform.up)); } }
    /// The body's half thickness there, metres: an eel's is about a fortieth of its length, a deep-bodied fish's far more.
    public float NeckThick => Length * (Gait.Of(string.IsNullOrEmpty(kind) ? name.Split('(')[0].Trim() : kind).waves > 8 ? 0.025f : 0.06f);

    void Bend(float dt, float stiffness, float damping, float nod, float open)
    {
        float drag = 2 * damping * Mathf.Sqrt(stiffness);
        for (float left = Mathf.Min(dt, 0.1f); left > 1e-5f; left -= 1 / 240f)
        {
            float h = Mathf.Min(left, 1 / 240f);
            for (int k = 0; k < Bones; k++)
            {
                bendSpeed[k] += ((aim[k] - bend[k]) * stiffness - bendSpeed[k] * drag) * h;
                bend[k] += bendSpeed[k] * h;
            }
            gapeSpeed += ((open - gape) * 400 - gapeSpeed * 30) * h;
            gape += gapeSpeed * h;
        }
        (look, lookTo) = (Mathf.MoveTowards(look, lookTo, 25 * dt), 0);
        for (int k = 0; k < Bones; k++) spine[k].localRotation = k < 7 ? Bent(k) : Quaternion.AngleAxis(-Gives(k) * sweep.y, across[k]) * Quaternion.AngleAxis(Gives(k) * sweep.x, upright[k]) * Bent(k);
        spine[scales < 0.02f ? 7 : 8].localScale = Vector3.one - fanned * sweep.z;
        head.localPosition = headAt;
        head.localRotation = Quaternion.AngleAxis(nod, headUp) * headRest;
        if (look != 0) // the spine hangs from the skull: the body stays in the hands, only the head turns
        {
            var neck = spine[0].position;
            head.localRotation = Quaternion.AngleAxis(nod + look, headUp) * headRest;
            head.position += neck - spine[0].position;
        }
        jaw.localRotation = Quaternion.AngleAxis(Mathf.Max(0, gape), jawSide) * jawRest;
        foreach (var b in barbels) Sway(b, Mathf.Min(dt, 0.1f));
    }

    Quaternion Bent(int k) => Quaternion.AngleAxis(k is > 2 and < 8 ? -sag / 5 : 0, across[k]) * Quaternion.AngleAxis(Mathf.Clamp(bend[k], -24, 24) - (k == 0 ? look : 0), upright[k]) * rest[k];

    /// How the droop is shared by the last two bones, a curve and no kink: most at the one where the fin's root lies. A crucian's scales end a bone sooner than a trout's.
    float Gives(int k) => k == 7 == scales < 0.02f ? 0.7f : 0.3f;

    void Sway(Barbel b, float dt)
    {
        Vector3 root = b.bones[0].position, still = b.skull.TransformPoint(b.tip);
        float length = Vector3.Distance(root, still), stiffness = 16 / length;
        if ((b.at - still).sqrMagnitude > length * length * 9) (b.at, b.speed) = (still, Vector3.zero); // just appeared
        // In still water it feels its way about.
        var push = hanging ? Vector3.down * 9.81f : transform.rotation * new Vector3(Mathf.PerlinNoise(clock * 0.9f, b.tip.x * 50) - 0.5f, Mathf.PerlinNoise(clock * 0.7f, 9 + b.tip.x * 50) - 0.5f, 0) * 14;
        for (float left = dt; left > 1e-5f; left -= 1 / 240f)
        {
            float h = Mathf.Min(left, 1 / 240f);
            b.speed = (b.speed + ((still - b.at) * stiffness + push) * h) / (1 + (hanging ? 4 : 14) * h);
            var to = root + (b.at + b.speed * h - root).normalized * length;
            (b.speed, b.at) = ((to - b.at) / h, to);
        }
        var turned = Quaternion.FromToRotation(still - root, b.at - root);
        for (int i = 0; i < b.bones.Length; i++) b.bones[i].rotation = Quaternion.Slerp(Quaternion.identity, turned, (i + 1f) / b.bones.Length) * b.skull.rotation * b.rest[i];
    }
}
