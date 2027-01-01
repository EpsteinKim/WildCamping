using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// What is made for the tackle at the fire (Gear), as it is seen on it: the float rod's grip wound with cord, the long wooden handle on its reel, the fish cut into its cork.
public partial class Angler
{
    const float Longer = 0.018f; // m by which the new arm of the crank is longer
    GameObject cordFore, cordRear, brassRing;
    bool carvedHandle;
    GameObject signs;
    Transform cork;
    Renderer cutLines; // of the piece in the hands
    static Material coal, fresh;
    /// Charcoal, and what is black with it.
    internal Material Coal => coal ? coal : coal = Stained(new Color(0.03f, 0.029f, 0.028f), 0.12f);

    /// Any plain stuff in one colour, for small things made in code.
    internal Material Stained(Color colour, float smooth)
    {
        var m = new Material(whiteSkin);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0);
        return m;
    }

    void ShowMended()
    {
        var rod = models[0];
        int wound = Gear.Level(Gear.Thing.Grip);
        if (wound > 0 && !cordFore)
        {
            var cord = Stained(new Color(0.42f, 0.29f, 0.16f), 0.3f);
            // Turned cork before and behind the reel (make_rods.py, `rear` and `fore`): the cord lies on it, turn beside turn.
            cordFore = Wound("Cord on the fore grip", 0.236f, 0.284f, 0.0126f, 0.0114f, cord, rod.transform);
            cordRear = Wound("Cord on the rear grip", 0.012f, 0.074f, 0.0125f, 0.0128f, cord, rod.transform);
        }
        if (cordFore) { cordFore.SetActive(wound > 0); cordRear.SetActive(wound > 1); }
        bool signed = Gear.Level(Gear.Thing.Sign) > 0;
        if (signed && !signs)
        {
            signs = new GameObject("Cut into the cork");
            signs.transform.SetParent(rod.transform, false);
            // A small one before the cord, always seen, only its outline and in broad cuts, or from the eye it was a few specks; a large one behind it, seen while the reel is wound (make_rods.py, the corks).
            var lines = new List<CombineInstance>();
            Fish(0.306f, 1.1f, z => z < 0.318f ? Mathf.Lerp(0.0109f, 0.0092f, Mathf.InverseLerp(0.29f, 0.318f, z)) : Mathf.Lerp(0.0092f, 0.008f, Mathf.InverseLerp(0.318f, 0.328f, z)), lines, 3);
            Fish(SignAt, 1.6f, z => z < -0.02f ? Mathf.Lerp(0.0125f, 0.0123f, Mathf.InverseLerp(-0.12f, -0.02f, z)) : Mathf.Lerp(0.0123f, 0.0127f, Mathf.InverseLerp(-0.02f, 0.04f, z)), lines);
            var group = signs.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.08f, new[] { Lines(lines, Coal, signs.transform) }) }); // gone from some four metres on
            group.RecalculateBounds();
        }
        if (signs) signs.SetActive(signed);
        if (signed && cutLines) cutLines.sharedMaterial = Coal;
        ShowRings();
        ShowBands();
        if (Gear.Level(Gear.Thing.Reel) > 2 && !carvedHandle) Handle(rod);
        if (Gear.Level(Gear.Thing.Reel) > 3 && !brassRing)
        {
            var brass = Stained(new Color(0.72f, 0.5f, 0.2f), 0.7f);
            brass.SetFloat("_Metallic", 1);
            brassRing = Small("Brass ring", Tube.Along(new[] { Vector3.left * 0.0176f, Vector3.left * 0.0212f }, _ => 0.0078f, 24), brass, rod.crank); // over the hub (make_rods.py)
        }
        if (brassRing) brassRing.SetActive(Gear.Level(Gear.Thing.Reel) > 3);
    }

    public const string BandsName = "Bands on the float";
    /// How thick the float is there, with the paint on it.
    static float Bulge(float y) => 0.025f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow((y + 0.05f) / 0.087f, 0.62f)), 0.7f) + 0.0016f; // make_tackle.py, the float
    Transform bands;
    Material resinBand, ochre;
    GameObject foot;
    /// The middle of the n-th band on the bought float's shape, m from its waterline: on the white belly, below the waterline, so that nothing of what is read off the tip changes.
    public static float BandAt(int n) => -0.011f - 0.006f * n;
    /// The bands on the quill float (FloatBook), the first next to the waist: one mesh, a part for each of the two colours.
    public void ShowBands()
    {
        if (!bobber || !tackle) return;
        if (!bands) { bands = Small(BandsName, new Mesh(), Coal, bobber).transform; if (!resinBand) resinBand = Stained(new Color(0.4f, 0.18f, 0.05f), 0.55f); }
        bool own = Gear.Level(Gear.Thing.Float) > 0;
        var filter = bands.GetComponent<MeshFilter>();
        Pot.Discard(filter.sharedMesh);
        var on = own ? FloatBook.Now : new();
        var (each, skins) = (new List<CombineInstance>(), new List<Material>());
        foreach (bool brown in new[] { false, true })
        {
            var some = new List<CombineInstance>();
            for (int i = 0; i < on.Count; i++)
            {
                if (FloatBook.Brown(on[i]) != brown) continue;
                float at = BandAt(i);
                var path = new[] { Vector3.up * (at - 0.0009f), Vector3.up * (at - 0.0008f), Vector3.up * (at + 0.0008f), Vector3.up * (at + 0.0009f) };
                some.Add(new CombineInstance { mesh = Tube.Along(path, k => Bulge(at + (k - 0.5f) * 0.0018f) + (k is > 0.1f and < 0.9f ? 0.00025f : -0.0003f), 28), transform = Matrix4x4.identity });
            }
            if (some.Count == 0) continue;
            var part = new Mesh();
            part.CombineMeshes(some.ToArray(), true);
            foreach (var c in some) Pot.Discard(c.mesh);
            each.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
            skins.Add(brown ? resinBand : Coal);
        }
        var mesh = new Mesh { name = BandsName };
        if (each.Count > 0) mesh.CombineMeshes(each.ToArray(), false);
        foreach (var c in each) Pot.Discard(c.mesh);
        filter.sharedMesh = mesh;
        var r = bands.GetComponent<MeshRenderer>();
        r.sharedMaterials = skins.ToArray();
        r.enabled = on.Count > 0;
        // The trader's ochre on the foot of the float, below the last band: always under water, and the white above it, by which a float lying flat is read, stays.
        if (Favours.Ochre && !foot)
        {
            if (!ochre) ochre = Stained(new Color(0.5f, 0.27f, 0.07f), 0.3f);
            const float from = -0.0385f, to = -0.0495f;
            var path = new Vector3[9];
            for (int i = 0; i < path.Length; i++) path[i] = Vector3.up * Mathf.Lerp(from, to, i / (path.Length - 1f));
            foot = Small("Ochre on the float", Tube.Along(path, k => Bulge(Mathf.Lerp(from, to, k)) + 0.0002f, 28), ochre, bobber);
        }
        if (foot) foot.SetActive(Favours.Ochre);
    }

    const float RingsApart = 0.027f; // from middle to middle: nearly as much bare blank as thread, or at arm's length they run together
    readonly List<GameObject> rings = new();
    string ringed = "";
    static readonly Material[] threads = new Material[5];
    Material Thread(Deeds.Dye dye) => threads[(int)dye] ? threads[(int)dye] : threads[(int)dye] = Stained(dye switch { Deeds.Dye.Red => new Color(0.52f, 0.1f, 0.075f), Deeds.Dye.Orange => new Color(0.71f, 0.41f, 0.11f), Deeds.Dye.Yellow => new Color(0.7f, 0.56f, 0.16f), Deeds.Dye.Jade => new Color(0.2f, 0.41f, 0.33f), _ => new Color(0.83f, 0.78f, 0.65f) }, 0.12f);

    /// The rings of thread on every rod, from the grip on (Deeds): each on the bone it lies by, or it would stand off the blank when that bends.
    void ShowRings()
    {
        var wound = new List<string>();
        for (int i = 0; i < Gear.Level(Gear.Thing.Rings); i++) wound.Add(i < Deeds.Wound.Count ? Deeds.Wound[i] : null);
        string now = string.Join("|", wound);
        if (now == ringed) return;
        ringed = now;
        foreach (var r in rings) { Pot.Discard(r.GetComponent<MeshFilter>().sharedMesh); Pot.Discard(r); }
        rings.Clear();
        foreach (var rod in models)
            for (int i = 0; i < wound.Count; i++)
            {
                float at = rod.free + 0.018f + RingsApart * i;
                int bone = 2;
                while (bone + 1 < rod.places.Length && Mathf.Abs(rod.places[bone + 1] - at) < Mathf.Abs(rod.places[bone] - at)) bone++;
                float thick = Mathf.Lerp(rod.radii[bone], rod.radii[bone + 1], Mathf.InverseLerp(rod.places[bone], rod.places[bone + 1], at));
                rings.Add(Ring(at - rod.places[bone], thick, Thread(Deeds.Of(wound[i])), rod.bones[bone]));
            }
    }

    /// Fifteen millimetres of matt thread laid turn beside turn; the turns are a little coarser than real ones, or nothing of them is seen from the eye.
    static GameObject Ring(float at, float thick, Material skin, Transform on)
    {
        const int turns = 9;
        const float half = 0.0075f;
        var path = new Vector3[turns * 2 + 1];
        for (int i = 0; i < path.Length; i++) path[i] = Vector3.forward * (at + Mathf.Lerp(-half, half, i / (path.Length - 1f)));
        int k = 0;
        return Small("Ring of thread", Tube.Along(path, _ => thick + (k++ % 2 == 0 ? 0.0003f : 0.0009f), 14), skin, on);
    }

    Transform ringLook;
    /// A piece of the blank with the ring that is being wound, for the hands at the fire (Making).
    public Transform RingLook
    {
        get
        {
            if (ringLook) Pot.Discard(ringLook.gameObject);
            ringLook = new GameObject("Blank for the hands").transform;
            ringLook.SetParent(transform, false);
            ringLook.gameObject.SetActive(false);
            var along = new GameObject("Along").transform;
            along.SetParent(ringLook, false);
            along.localRotation = Quaternion.LookRotation(Vector3.right, new Vector3(0, 0.4f, -1));
            Small("Blank", Tube.Along(new[] { Vector3.back * 0.075f, Vector3.forward * 0.075f }, _ => 0.0046f, 20), Stained(new Color(0.03f, 0.035f, 0.032f), 0.6f), along);
            // Those before it stand towards the hand that holds it.
            for (int i = 0; i < 3 && i <= Deeds.Wound.Count; i++) Ring(0.02f - RingsApart * i, 0.0046f, Thread(Deeds.Of(i == 0 ? Deeds.Next(Catches) : Deeds.Wound[^i])), along);
            return ringLook;
        }
    }

    // A fish in strokes of the knife, mm: along the rod with the nose to its tip, and round it. The belly is a little flatter.
    static readonly Vector2[][] Strokes =
    {
        new Vector2[] { new(15, 0), new(13, 1.7f), new(9, 3.3f), new(3, 4.3f), new(-3, 3.2f), new(-8, 1.4f), new(-10.5f, 1), new(-15.5f, 4.6f) },
        new Vector2[] { new(15, 0), new(12.5f, -1.5f), new(8, -3), new(2, -3.6f), new(-4, -2.6f), new(-8, -1.3f), new(-10.5f, -0.9f), new(-15, -4.4f) },
        new Vector2[] { new(-15.5f, 4.6f), new(-13.6f, 1.6f), new(-13.2f, 0), new(-13.6f, -1.5f), new(-15, -4.4f) },
        new Vector2[] { new(9.2f, 3), new(7.7f, 1.4f), new(7.6f, -0.8f), new(8.6f, -2.6f) },
        new Vector2[] { new(4.4f, 4.4f), new(2, 6.6f), new(-1.6f, 6.1f), new(-2.6f, 3.6f) },
        new Vector2[] { new(5, -1.2f), new(3, -2.1f), new(1.4f, -1.9f) },
        new Vector2[] { new(12, 1), new(11.6f, 1.4f), new(11.2f, 1), new(11.6f, 0.6f), new(12, 1) },
        new Vector2[] { new(5.5f, 0.7f), new(1, 0.9f), new(-4, 0.4f), new(-8.5f, 0.1f) },
    };

    /// Lines cut into a round grip, on its upper side; `thick` its radius along it, m.
    void Fish(float at, float size, Func<float, float> thick, List<CombineInstance> into, float broad = 1)
    {
        foreach (var stroke in broad > 1 ? Strokes[..3] : Strokes)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < stroke.Length - 1; i++)
                for (int k = 0; k < 3 || i == stroke.Length - 2 && k == 3; k++)
                {
                    Vector2 a = stroke[Mathf.Max(0, i - 1)], b = stroke[i], c = stroke[i + 1], d = stroke[Mathf.Min(stroke.Length - 1, i + 2)];
                    float u = k / 3f;
                    var p = 0.0005f * size * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * (u * u) + (3 * b - a - 3 * c + d) * (u * u * u)); // Catmull-Rom
                    float r = thick(at + p.x) - 0.0003f * (broad - 1), round = p.y / r;
                    path.Add(new Vector3(-Mathf.Sin(round) * r, Mathf.Cos(round) * r, at + p.x));
                }
            into.Add(new CombineInstance { mesh = Tube.Along(path, k => 0.0003f * broad * Mathf.Sqrt(size) * (0.55f + 0.45f * Mathf.Sin(Mathf.PI * k)), LineSides) });
        }
    }
    /// For the hands that cut it (Engraving): the float rod itself, the large fish line by line about the middle of its place on the rod, and the look of a line just cut.
    internal RodModel FloatRod => models?[0];
    internal const float SignAt = -0.016f;
    internal const int LineSides = 3;
    internal Mesh[] SignLines() { var lines = new List<CombineInstance>(); Fish(0, 1.6f, _ => 0.01255f, lines); return lines.ConvertAll(l => l.mesh).ToArray(); }
    internal Material Fresh => fresh ? fresh : fresh = Stained(new Color(0.46f, 0.31f, 0.18f), 0.1f);
    static Renderer Lines(List<CombineInstance> strokes, Material skin, Transform on)
    {
        var mesh = new Mesh { name = "Cut lines" };
        mesh.CombineMeshes(strokes.ToArray(), true, false);
        foreach (var s in strokes) Pot.Discard(s.mesh);
        return Small("Cut lines", mesh, skin, on).GetComponent<Renderer>();
    }

    /// The end of a grip for the hands at the fire (Making): its lines pale as cut, dark once the charcoal is in them.
    public Transform CorkLook
    {
        get
        {
            if (cork) return cork;
            cork = new GameObject("Cork for the hands").transform;
            cork.SetParent(transform, false);
            cork.gameObject.SetActive(false);
            var along = new GameObject("Along").transform;
            along.SetParent(cork, false);
            along.localRotation = Quaternion.LookRotation(Vector3.right, new Vector3(0, 0.4f, -1)); // its upper side to the eye
            var line = new Vector3[17];
            for (int i = 0; i < line.Length; i++) line[i] = Vector3.forward * Mathf.Lerp(-0.052f, 0.052f, i / 16f);
            var mesh = Tube.Along(line, k => k is <= 0 or >= 1 ? 0.0115f : 0.0125f, 32);
            mesh.uv = Array.ConvertAll(mesh.vertices, v => new Vector2(Mathf.Atan2(v.x, v.y) / (2 * Mathf.PI), v.z / 0.546f)); // as make_rods.py lays it, the seam on the side away from the fish
            mesh.RecalculateTangents();
            var skin = Array.Find(models[0].GetComponentsInChildren<Renderer>(true), r => r.sharedMaterial && r.sharedMaterial.name.StartsWith("cork"));
            Small("Cork", mesh, skin ? skin.sharedMaterial : Stained(new Color(0.62f, 0.47f, 0.31f), 0.15f), along);
            var lines = new List<CombineInstance>();
            Fish(0.012f, 1.6f, _ => 0.01255f, lines);
            cutLines = Lines(lines, Fresh, along);
            return cork;
        }
    }

    /// A close winding of cord round the rod from one place to another. `from` and `to` in metres along it, with the radius under the cord at both.
    static GameObject Wound(string name, float from, float to, float thickFrom, float thickTo, Material skin, Transform rod)
    {
        const float half = 0.0012f;
        const int round = 14;
        int n = Mathf.CeilToInt((to - from) / (half * 1.95f) * round);
        var path = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, a = i * Mathf.PI * 2 / round, r = Mathf.Lerp(thickFrom, thickTo, u) + half * 0.8f;
            path[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Lerp(from, to, u));
        }
        return Small(name, Tube.Along(path, _ => half, 5), skin, rod);
    }

    internal static GameObject Small(string name, Mesh mesh, Material skin, Transform parent)
    {
        var part = Part(name, mesh, skin, parent);
        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        Bounce.On(part);
        return part.gameObject;
    }

    /// The arm of the crank longer by a third, and a knob whittled of a twig on its pin.
    void Handle(RodModel rod)
    {
        carvedHandle = true;
        if (!rod.crank.TryGetComponent<MeshFilter>(out var arm)) return;
        var mesh = Instantiate(arm.sharedMesh);
        float end = rod.knob.localPosition.y; // how far below the axle the pin is
        mesh.vertices = Array.ConvertAll(mesh.vertices, v => new Vector3(v.x, v.y - Longer * Mathf.InverseLerp(end * 0.2f, end * 0.85f, v.y), v.z));
        mesh.RecalculateBounds();
        arm.sharedMesh = mesh;
        rod.knob.localPosition += Vector3.down * Longer;
        foreach (var r in rod.knob.GetComponentsInChildren<Renderer>()) r.enabled = false;
        // Along the pin, outwards at -x: a waist by the arm, the belly where the fingers close, a cut end.
        var path = new List<Vector3>();
        for (int i = 0; i <= 14; i++) path.Add(Vector3.right * Mathf.Lerp(0.015f, -0.019f, i / 14f));
        Small("Whittled knob", Tube.Along(path, u => 0.006f + 0.0036f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.3f)), 11), Stained(new Color(0.4f, 0.3f, 0.2f), 0.35f), rod.knob);
    }
}
