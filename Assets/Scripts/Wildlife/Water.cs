using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Rings that spread on the water, and the fish that make them. They rise where and when they would bite, see Appetite; the one that shows is one that could be caught there.
public class Rings : Creature
{
    class One { public WaterDecal decal; public float age = 9, life, reach, height, force; }
    readonly One[] pool = new One[14];
    // Running water is a mesh of its own, which decals do not touch: its rings are drawn by StreamWater.hlsl and carried by the current.
    readonly Vector4[] running = new Vector4[8];
    readonly float[] runningForce = new float[8], runningLevel = new float[8];
    int nextRunning;
    // While it rains the lake's shader draws them too (LakeRings.hlsl).
    readonly Vector4[] lake = new Vector4[8];
    readonly float[] lakeForce = new float[8];
    int lakeMany;
    /// How much of that broad wave a ring far off has on calm water too, 0 to 1: at a third one of two 25 m off at dusk was found, at two thirds both (WalkCheck.DuskRing).
    public static float Calm = 2 / 3f;
    static readonly int RunningId = Shader.PropertyToID("_RiseRings"), RunningForceId = Shader.PropertyToID("_RiseForce"),
        LitId = Shader.PropertyToID("_SprayLit"), LakeId = Shader.PropertyToID("_LakeRings"), LakeForceId = Shader.PropertyToID("_LakeForce"), LakeManyId = Shader.PropertyToID("_LakeMany");
    ParticleSystem spray, foam, sheets;
    float wait = 2;
    int next;
    /// For the play test: feeding fish seen so far.
    public int Shown { get; private set; }

    protected override void Begin()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(w.transform, false);
            go.SetActive(false);
            var d = go.AddComponent<WaterDecal>();
            d.material = w.ring; d.resolution = new Vector2Int(256, 256);
            pool[i] = new One { decal = d };
        }
        spray = w.transform.Find("Spray").GetComponent<ParticleSystem>();
        foam = spray.transform.Find("Foam") is { } f ? f.GetComponent<ParticleSystem>() : null;
        sheets = spray.transform.Find("Sheets") is { } s ? s.GetComponent<ParticleSystem>() : null;
        for (int i = 0; i < running.Length; i++) running[i].z = -1;
        Send();
        Shader.SetGlobalFloat(LakeManyId, 0);
    }

    void Send()
    {
        Shader.SetGlobalVectorArray(RunningId, running);
        Shader.SetGlobalFloatArray(RunningForceId, runningForce);
    }

    void SendLake()
    {
        int had = lakeMany;
        lakeMany = 0;
        bool rain = Weather.Now.Rain > 0.05f;
        if (rain || Calm > 0)
            foreach (var o in pool)
            {
                if (o.age > o.life || lakeMany == lake.Length) continue;
                var p = o.decal.transform.position;
                float far = rain ? 1 : Calm * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10, 22, Flat(p, w.Feet)));
                if (far < 0.01f) continue;
                lakeForce[lakeMany] = o.force * far * far; // Risen takes its root
                lake[lakeMany++] = new Vector4(p.x, p.z, o.age, o.reach);
            }
        if (lakeMany == 0 && had == 0) return;
        Shader.SetGlobalVectorArray(LakeId, lake);
        Shader.SetGlobalFloatArray(LakeForceId, lakeForce);
        Shader.SetGlobalFloat(LakeManyId, lakeMany);
    }

    /// Ages the rings on running water and lets the current take them along.
    void Carry(float dt)
    {
        bool any = false;
        for (int i = 0; i < running.Length; i++)
        {
            ref var r = ref running[i];
            if (r.z < 0) continue;
            any = true;
            r.z += dt;
            if (r.z > 1 + r.w * 0.6f) { r.z = -1; continue; }
            var drift = Brook.Drift(new Vector3(r.x, runningLevel[i], r.y));
            r.x += drift.x * dt; r.y += drift.z * dt;
        }
        if (any) Send();
    }

    /// A ring that grows to `reach` metres. `force` 1 is a fish breaking the surface.
    public void Drop(Vector3 at, float reach, float force)
    {
        if (Flat(at, w.Feet) > 30) return; // the rippling patch of the lake ends there
        if (Brook.Level(at) is var level && !float.IsNaN(level))
        {
            int i = nextRunning++ % running.Length;
            running[i] = new Vector4(at.x, at.z, 0, reach);
            (runningForce[i], runningLevel[i]) = (force, level);
            Send();
            return;
        }
        // In a wind the lake's own ripples swallow a ring a few metres off: it stands higher and spreads a little further, as it does on choppy water.
        float chop = Mathf.Clamp01((Wind.Force - 3) / 6); // Wind.Speed is an ordinary afternoon
        reach *= 1 + 0.25f * chop + 0.6f * Mathf.Sqrt(Weather.Now.Rain); // and among drops it is told by going on when theirs are gone
        var o = pool[next++ % pool.Length];
        o.age = 0; o.force = force * (1 + 1.6f * chop); o.reach = reach; o.life = 1.1f + reach * 1.1f; o.height = Mathf.Min(0.09f * force * (1 + 1.6f * chop), 0.19f); // drawn longer than real ripples (3 cm texels), so they stand higher to slope as much; no higher than the biggest was before
        // Far off in the rain Rings.hlsl draws it (Risen); the ripples of the decal, finer than a pixel there, only stippled it.
        if (Weather.Now.Rain > 0.05f) o.height *= 1 - 0.9f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10, 22, Flat(at, w.Feet)));
        o.decal.transform.position = new Vector3(at.x, Wildlife.Still(at), at.z);
        Shape(o);
        o.decal.gameObject.SetActive(true);
    }

    /// How hard something hits the water: 1 a fish of a kilogram falling at 1.5 m/s; roughly as its momentum. Small fish stay small.
    public static float Heft(float kg, float fall) => Mathf.Clamp(Mathf.Sqrt(kg) * (0.4f + 0.4f * Mathf.Abs(fall)), 0.3f, 2.2f);

    /// Whether the sun reaches the water here, asked once a second: behind the mountain in the evening the splash of a take glowed like embers on dark water.
    void Light(Vector3 at)
    {
        if (w.Now < judged) return;
        judged = w.Now + 1;
        Shader.SetGlobalFloat(LitId, Physics.Raycast(at + Vector3.up, w.Sunward, 1500) ? 0 : 1);
    }
    float judged;

    /// Drops thrown up from `at`, more and higher with `heft` (see Heft). From 4 drops on it is something breaking the surface: torn sheets thrown up for a moment and lace left on the water, and above heft 0.8 a crown of drops round it.
    /// `sheets` x `sheetLife` x `rise`: how large the torn sheets are, how long they last and how high they go, for the one as filmed (CF79Frposak) and the checks; 1 as before.
    public void Spray(Vector3 at, int drops, float heft = 1, float sheetSize = 1, float sheetLife = 1, float rise = 1)
    {
        spray.transform.position = at;
        Light(at);
        float lift = Mathf.Sqrt(heft);
        var e = new ParticleSystem.EmitParams();
        for (int i = 0, n = Mathf.RoundToInt(drops * 3 * heft); i < n; i++)
        {
            var round = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            e.position = at + round * Vector3.forward * Random.Range(0, 0.06f * heft);
            e.velocity = round * Quaternion.Euler(Random.Range(0, 42f), 0, 0) * Vector3.up * (Random.Range(0.7f, 2.3f) * lift);
            spray.Emit(e, 1);
        }
        if (drops < 4 || heft < 0.5f) return; // a drip, a wading step or a sip: two blots of foam were all one saw of a trout's take
        // Along one line, as the body lay: one large patch, and smaller ones strewn off it.
        var along = Quaternion.Euler(0, Random.Range(0, 360f), 0);
        for (int i = 0, n = 3 + Mathf.RoundToInt(drops * 0.18f * heft); i < n; i++)
        {
            float small = i == 0 ? 0 : Random.value;
            var off = along * new Vector3(Random.Range(-0.18f, 0.18f), 0, i == 0 ? 0 : Random.Range(-0.45f, 0.45f)) * lift;
            Lace(at + off * 0.6f, Mathf.Lerp(0.5f, 0.14f, Mathf.Sqrt(small)) * lift, Random.Range(1.7f, 2.3f) * Mathf.Lerp(1, 0.6f, small) * Mathf.Min(1, lift), off * 0.35f);
        }
        float tall = Mathf.Clamp(1 + (Flat(at, w.Feet) - 10) / 7, 1, 3), more = Mathf.Sqrt(tall), loose = 1 / (tall * tall); // far off the lace is seen from its edge: the sheets show where a cast fell in, there larger, longer and close together, one body and not two tufts like eyes
        if (sheets)
            for (int i = 0, n = 2 + Mathf.RoundToInt(drops * 0.25f * heft) + Mathf.RoundToInt(3 * (more - 1)); i < n; i++)
            {
                var side = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward;
                float big = i == 0 && tall > 1 ? 1 : Random.value;
                sheets.Emit(new ParticleSystem.EmitParams
                {
                    position = at + along * Vector3.forward * (Random.Range(-0.2f, 0.2f) * lift * loose) + side * (0.04f * lift),
                    velocity = side * (Random.Range(0.2f, 0.8f) * lift * loose) + Vector3.up * (Mathf.Lerp(0.9f, 1.9f, big) * lift * rise),
                    startSize = Mathf.Lerp(0.09f, 0.2f, big) * lift * more * sheetSize, startLifetime = Mathf.Lerp(0.16f, 0.32f, big) * lift * tall * sheetLife, startColor = Kind(false)
                }, 1);
            }
        if (heft < 0.8f) return;
        // The crown: a ring of drops thrown up and out where the body went in.
        int ring = Mathf.RoundToInt(14 * heft);
        for (int i = 0; i < ring; i++)
        {
            var out_ = Quaternion.Euler(0, 360f * i / ring + Random.Range(-8f, 8f), 0) * Vector3.forward;
            e.position = at + out_ * 0.08f * heft;
            e.velocity = out_ * Random.Range(0.6f, 1.1f) * lift + Vector3.up * Random.Range(1.3f, 2.1f) * lift;
            spray.Emit(e, 1);
        }
    }

    ParticleSystem low;
    /// The white a small fish throws turning hard at the top, as filmed (CF79Frposak 144 to 145 s): not a tall puff but a few narrow torn sheets along the body's line,
    /// each wider than high, thrown low and out to both sides, falling back by gravity within a third of a second; single drops beyond their edge; lace left
    /// lying. `wide` and `high` the whole, in metres, at its highest. One system more beside Sheets (same material, 16 cards at most), made at the first.
    public void Sheet(Vector3 at, float wide, float high, int cards, int drops, float lace = 1)
    {
        if (!sheets) return;
        if (!low)
        {
            low = Object.Instantiate(sheets, sheets.transform.parent);
            low.name = "Low sheets";
            var m = low.main; (m.maxParticles, m.startSize3D, m.gravityModifier) = (32, true, 1); // a hooked fish and two wild ones at once, none taking the others' cards
            var look = low.GetComponent<ParticleSystemRenderer>(); look.renderMode = ParticleSystemRenderMode.Billboard; // wide and low, not drawn out along the flight
            var grow = low.sizeOverLifetime; grow.enabled = true; grow.separateAxes = true;
            (grow.x, grow.y) = (new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.7f, 1, 1.5f)), new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.35f, 1), new Keyframe(1, 0.6f))));
        }
        spray.transform.position = at;
        judged = 0; Light(at); // a new spot: asked once a second, it could still say shade from the last one
        // Far off, as Spray's sheets: larger and a little longer, or past 15 m a splash is finer than a pixel (10 m 1, 24 m 3 times).
        float tall = Mathf.Clamp(1 + (Flat(at, w.Feet) - 10) / 7, 1, 3);
        (wide, high) = (wide * Mathf.Pow(tall, 0.75f), high * tall); // the height most: from low down a flat white 30 m off was a thread (r0101), and it is what tells where to cast
        var along = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward;
        var aside = Vector3.Cross(along, Vector3.up);
        // Under it from the first moment a churned patch lying on the water, breaking up over one and a half to two seconds: what the eye finds (as filmed,
        // the white is one body near a metre across round the fish); the sheets are its first third of a second.
        Lace(at, wide * 1.5f, Random.Range(1.5f, 2f) * lace, Vector3.zero, true);
        for (int i = 0; i < 2; i++) Lace(at + along * Random.Range(-0.35f, 0.35f) * wide, wide * Random.Range(0.5f, 0.8f), Random.Range(1.2f, 1.7f) * lace, Vector3.zero, true);
        float up = Mathf.Sqrt(2 * 9.81f * high * 0.12f); // the card itself grows upward: thrown higher, its foot left the water and the white hung over its own foam like a small cloud (w0106)
        for (int i = 0; i < cards; i++)
        {
            // Close together and overlapping, one ragged body; each standing on the water, not half in it (at noon the waves before them hid five of six, w0105).
            float u = cards > 1 ? i / (cards - 1f) - 0.5f : 0, out_ = (i % 2 == 0 ? 1 : -1) * Random.Range(0.15f, 0.4f);
            float h = high * Random.Range(0.55f, 0.75f), w = wide / Mathf.Max(1, cards * 0.4f) * Random.Range(0.9f, 1.2f);
            low.Emit(new ParticleSystem.EmitParams
            {
                position = at + along * (u * wide * 0.35f) + aside * (out_ * 0.03f) + Vector3.up * (h * 0.4f),
                velocity = aside * out_ + along * (u * 0.3f) + Vector3.up * (up * Random.Range(0.75f, 1.05f)),
                startSize3D = new Vector3(w, h, 1),
                startLifetime = Random.Range(0.3f, 0.4f) * Mathf.Min(tall, 1.8f), startColor = Kind(false),
            }, 1);
        }
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < drops; i++)
        {
            var out_ = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward;
            e.position = at + out_ * wide * 0.45f + Vector3.up * 0.03f;
            e.velocity = out_ * Random.Range(0.6f, 1.2f) + Vector3.up * Random.Range(1.3f, 2f);
            spray.Emit(e, 1);
        }
    }

    /// Foam that lies on the water at `at` and goes with the current.
    public void Lace(Vector3 at, float wide, float life, Vector3 way, bool churned = false)
    {
        if (!foam) return;
        if (Brook.Level(at) is var level && !float.IsNaN(level)) at.y = level;
        foam.Emit(new ParticleSystem.EmitParams { position = at + Vector3.up * 0.01f, velocity = way + Brook.Drift(at), startSize = wide, startLifetime = life, startColor = churned ? Kind(true) * new Color(0.75f, 1, 1, 1) : Kind(true) }, 1);
    }
    /// What Spray.shader reads from the colour of white water: red says whether it lies flat, the rest makes each one different.
    static Color Kind(bool flat) => new(flat ? 1 : 0, Random.value, Random.value, 1);

    /// A single drop that falls from a wet thing, which moved `way`.
    public void Drip(Vector3 from, Vector3 way = default, float heft = 1) => spray.Emit(new ParticleSystem.EmitParams { position = from, velocity = way + Vector3.down * 0.1f, startSize = Random.Range(0.003f, 0.009f) * heft }, 1);

    /// Water torn off by something drawn fast along the surface, going `way` at `speed`: a line (`size` 1), or the back of a fish (more).
    public void Cut(Vector3 at, Vector3 way, float speed, float size)
    {
        spray.transform.position = at;
        Light(at);
        float lift = Mathf.Sqrt(Mathf.Min(speed, 3) / 2 * Mathf.Max(size, 0.5f));
        var e = new ParticleSystem.EmitParams();
        for (int i = 0, n = 1 + (int)(size * 1.5f); i < n; i++)
        {
            e.position = at + Random.insideUnitSphere * 0.02f * size;
            e.velocity = way * (speed * Random.Range(0.2f, 0.6f)) + Random.insideUnitSphere * 0.3f + Vector3.up * (Random.Range(0.4f, 1f) * lift);
            spray.Emit(e, 1);
        }
        if (Random.value < 0.3f * size) Lace(at, Random.Range(0.06f, 0.14f) * Mathf.Max(size, 1), Random.Range(0.8f, 1.6f), way * (speed * 0.1f)); // left lying behind as a trail
    }

    readonly WaterDecal[] vees = new WaterDecal[2]; // 0 a wild fish passing (Signs), 1 the hooked one (Angler): neither takes the other's
    Texture2D veeShape;
    const float Vee = 5; // metres a side of the picture below, the fish at the middle of its front edge
    /// The V that a big fish just under the surface pushes up: a hump over its back, and on either side a few waves slanting away that die out behind it.
    /// `size` 1 is the full picture, `high` the first crest in metres, 0 takes it away. `which`: 0 a wild fish's, 1 the hooked one's; one picture for both.
    public void Wake(Vector3 head, Vector3 way, float size, float high, int which = 0)
    {
        var vee = vees[which];
        if (high <= 0) { if (vee) vee.gameObject.SetActive(false); return; }
        const int n = 256;
        if (!veeShape)
        {
            var picture = new Texture2D(n, n, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp };
            var h = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float aside = Mathf.Abs((x + 0.5f) / n - 0.5f) * Vee, behind = (1 - (y + 0.5f) / n) * Vee - 0.4f;
                    float inside = 0.12f + 0.42f * Mathf.Max(0, behind) - aside; // from the arm inwards; 23 degrees to a side
                    float arm = Mathf.Cos(inside * 2 * Mathf.PI / 0.42f) * Mathf.Exp(-Mathf.Pow((inside - 0.15f) / 0.42f, 2)) * Mathf.Exp(-Mathf.Max(0, behind) / 4);
                    float hump = Mathf.Exp(-(aside * aside + (behind - 0.15f) * (behind - 0.15f)) / 0.05f);
                    float edge = Mathf.Clamp01((Vee / 2 - aside) / 0.4f) * Mathf.Clamp01((Vee - 0.4f - behind) / 1.2f) * Mathf.Clamp01((behind + 0.35f) / 0.25f);
                    h[y * n + x].r = Mathf.Max(arm * Mathf.Clamp01((behind + 0.2f) / 0.4f), hump) * edge;
                }
            picture.SetPixels(h); picture.Apply(false, true);
            veeShape = picture;
        }
        if (!vee)
        {
            vees[which] = vee = new GameObject(which == 0 ? "Wake of a fish" : "Wake of the hooked fish").AddComponent<WaterDecal>();
            vee.transform.SetParent(w.transform, false);
            vee.material = new Material(w.ring);
            vee.material.SetTexture("_Deformation_Texture", veeShape);
            vee.resolution = new Vector2Int(n, n);
        }
        vee.regionSize = Vector2.one * (Vee * size);
        // No steeper than the rings in Shape, or its far slopes fold into black lines: the waves of the arms lie 0.42 m apart in the picture, slanting by 23 degrees.
        float slope = Mathf.Lerp(0.45f, 0.7f, Mathf.InverseLerp(12, 25, Flat(head, w.eye ? w.eye.transform.position : head)));
        vee.amplitude = Mathf.Min(high, slope * 0.42f * 0.92f * size / (2 * Mathf.PI));
        var middle = head - way * ((Vee / 2 - 0.4f) * size);
        vee.transform.SetPositionAndRotation(new Vector3(middle.x, Wildlife.Still(head), middle.z), Quaternion.LookRotation(way));
        if (!vee.gameObject.activeSelf) vee.gameObject.SetActive(true);
    }

    void Shape(One o)
    {
        // Ripples on water about this long travel at some 0.7 m/s and die out as they widen.
        float t = o.age / o.life, wide = Mathf.Lerp(0.25f, o.reach, 1 - (1 - t) * (1 - t)) * 2;
        o.decal.regionSize = new Vector2(wide, wide);
        float height = o.height;
        // No wave stands steeper than slope 0.45, near what a real ring has: steeper, its far slopes mirrored what lies below the horizon and it read as a
        // black record on the water instead of sky (and near the eye it folded into black zigzags). From 12 to 25 m off up to 0.7, or a rise is not read from there.
        // The outermost wave is the steepest of a ring: it is the highest, and the ring's edge (WildlifeBuilder.Ring) closes it off within a sixth
        // of the radius, which steepens it by about a third again. And rings that lie over one another add their slopes: a released fish
        // leaves two at the same spot, one as it touches the water and one as it kicks off. Both count here.
        if (w.eye)
        {
            int over = 0;
            foreach (var other in pool)
                if (other.age <= other.life && Flat(other.decal.transform.position, o.decal.transform.position) < (other.decal.regionSize.x + wide) / 2) over++;
            float wave = wide / 2 / 3.6f, steepest = 1.0f / 1.3f / Mathf.Max(1, over) * wave / (2 * Mathf.PI);
            float slope = Mathf.Lerp(0.45f, 0.7f, Mathf.InverseLerp(12, 25, Flat(o.decal.transform.position, w.eye.transform.position)));
            height = Mathf.Min(height, steepest * slope);
        }
        o.decal.amplitude = height * Mathf.Min(1, o.age * 12) * (1 - t) * (1 - t * 0.5f);
    }

    Vector3 stirredAt;
    float stirred;
    bool sleeve;

    /// Small rings from hand and fish while they move in the water, by turns round the fish and round the sleeve.
    void Stir(Angler who)
    {
        var at = who.Cradle;
        float under = w.WaterAt(at) - at.y;
        if (!who.Kneeling || !(under is > 0 and < 0.35f)) { stirredAt = at; return; }
        stirred += Mathf.Min(Vector3.Distance(at, stirredAt), 0.05f);
        stirredAt = at;
        if (stirred < 0.035f) return;
        stirred = 0;
        if (sleeve = !sleeve) at = Vector3.Lerp(at, w.Feet, 0.45f);
        Drop(at, 0.45f, 0.3f);
    }

    public override void Tick(float dt)
    {
        Carry(dt);
        if (w.Angler) Stir(w.Angler);
        foreach (var o in pool)
        {
            if (o.age > o.life) continue;
            o.age += dt;
            if (o.age > o.life) o.decal.gameObject.SetActive(false); else Shape(o);
        }
        SendLake();
        if ((wait -= dt) > 0) return;
        wait = Appetite.Beat;
        Omens(Save.Clock());
        if (w.Feet.y - Wildlife.Around(w.Feet) > 12) return;
        if (Appetite.Rises(w.Feet, w.Depth, Wildlife.Kind, Save.Clock(), () => Random.value, out var at, out float deep, p => (1 + 0.8f * Grounds.In(p)) * (Hatches.Now(Save.Clock(), Weather.Now.Rain) == Insect.None ? 1 : 2) * (1 + 2 * Lamplight.Edge(p)) * Pressure.Factor(p, Save.Clock())))
        {
            // In a hatch most come up under a cloud of them, where the flies fall: as many rises, in the place the eye already looks.
            if (Midges.Over.Count > 0 && Random.value < 0.6f)
            {
                var under = Midges.Over[Random.Range(0, Midges.Over.Count)] + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(0, 1.4f);
                if (w.Depth(under) >= Appetite.Deep) (at, deep) = (under, w.Depth(under));
            }
            Rise(at, deep); // a hatch brings them up
        }
    }

    /// Once each, the first evening a sign of tomorrow is there to see (Tomorrow; the haze is Weather's, the mist Day's).
    static void Omens(double clock)
    {
        if (clock % 24 is > 19 and < 23.5 && Weather.Now.High > 0.4f && Weather.Now.Rain == 0 && Tomorrow.Rain(clock))
            Hint.Lore("omen rain", "저녁 하늘에 엷은 구름이 번진다. 내일은 비가 오겠다");
        if (clock % 24 is > 18.5 and < 22 && Moon.Named(clock) is { } moon)
            Hint.Lore($"omen moon {(int)(clock / 24 / Moon.Month)} {moon}", moon == "그믐" ? "오늘 밤은 그믐이다. 달이 없어 메기가 얕은 데까지 나온다" : "오늘 밤은 보름이다. 물가가 환해 물고기가 사람을 일찍 알아챈다");
        if (Spawn.Tomorrow(clock) && Weather.Now.Rain == 0) Hint.Lore("omen spawn", "따뜻한 비가 그쳤다. 내일 아침 물가 갈대 사이에서 붕어들이 첨벙거리겠다");
        if (Tomorrow.Mist(clock) > 0.3f) Hint.Lore("omen mist", "고요한 저녁 물 위에 안개가 앉는다. 내일 새벽엔 깔따구가 많이 나겠다");
    }

    public void Rise(Vector3 p) => Rise(p, w.Depth(p));

    public void Rise(Vector3 p, float depth)
    {
        var spot = new Spot { waters = Wildlife.Kind(p), depth = depth, hour = Wildlife.Hour(), rain = Weather.Now.Rain, weeds = Shallows.At(p).weeds, timber = Shallows.At(p).timber };
        var who = Species.Choose(spot, () => Random.value, s => Angler.Catches.Exists(c => c.kind == s.name), out float kg, out _);
        if (who == null) return;
        Shown++;
        p.y = w.WaterAt(p);
        Appetite.Rose(p, Time.time);
        w.Get<Risers>().Show(p, who, kg);
    }
}

/// A dozen minnows over the stones of the shallows. They bolt from a shadow, a step or a splash.
public class Shoal : Creature
{
    public class Fish { public Rig body; public Vector3 at, going; public float beat, seed, fright, yaw, bend, floor; public Vector3 flee; }
    public readonly List<Fish> fish = new();
    Vector3 centre, home;
    float wait = 1, roam, scared;
    /// The water under a burning lamp they have come to, by night.
    public Vector3? Lamp { get; private set; }
    public Vector3 Centre => centre;
    readonly Glimpse sight = new();
    Material skin; // one for the whole shoal, so that glare fades all of it at once
    Color colour;
    int root, mid, rear, fin;
    MeshRenderer blots; // their shadows on the bed
    readonly Vector4[] spots = new Vector4[16], ways = new Vector4[16];
    static readonly int Spots = Shader.PropertyToID("_Blot"), Ways = Shader.PropertyToID("_BlotWay"), Sun = Shader.PropertyToID("_BlotSun");

    public override void Tick(float dt)
    {
        if (fish.Count == 0)
        {
            if (blots) blots.enabled = false;
            if ((wait -= dt) > 0) return;
            wait = 1.5f;
            if (Due && w.Feet.y < 6 && w.Hidden(6, 26, p => Good(p), 24) is Vector3 p) Settle(p);
            // Small fish come up out of the dark to a lamp by the water, and stay in its light.
            else if (Gathers && w.LampOnWater(25) is Vector3 l)
            {
                var from = l + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * 3;
                Settle(w.Depth(from) > 0.3f ? from : l);
                (home, centre, Lamp) = (l, l, l);
            }
            return;
        }
        if (Lamp != null)
        {
            Lamp = Gathers ? w.LampOnWater(45) : null;
            if (Lamp is Vector3 still) home = still;
            else if (!Due) { foreach (var f in fish) Wildlife.Discard(f.body.gameObject); fish.Clear(); return; } // the lamp went out: back into the dark
        }
        if (Flat(centre, w.Feet) > 45) { foreach (var f in fish) Wildlife.Discard(f.body.gameObject); fish.Clear(); return; }

        // The walker's shadow on the water, as a line from his feet to his head.
        var sun = w.Sunward;
        var feet = new Vector3(w.Feet.x, 0, w.Feet.z);
        var tip = sun == Vector3.zero ? feet : feet - new Vector3(sun.x, 0, sun.z) / Mathf.Max(sun.y, 0.12f) * (w.Feet.y + 1.8f);
        var lit = sun == Vector3.zero ? feet : feet - new Vector3(sun.x, 0, sun.z) / Mathf.Max(sun.y, 0.12f) * Mathf.Max(0, w.Feet.y);

        roam += dt; scared = Mathf.Max(0, scared - dt);
        // Over groundbait (Gather): the shoal goes there at its own pace and mills about over it; when no more is thrown it goes back to its own place.
        if (Gathers && Lamp == null)
        {
            bool called = Time.time - gatherCalled < 2 && gatherHow > 0 && Flat(gatherAt, home) < 40 && Flat(gatherAt, w.Feet) < 40;
            if (called && wildHome == null) wildHome = home;
            var goal = called ? gatherAt : wildHome ?? home;
            if (!called && wildHome is Vector3 back && Flat(home, back) < 0.3f) wildHome = null;
            var step = Vector3.MoveTowards(new Vector3(home.x, 0, home.z), new Vector3(goal.x, 0, goal.z), 0.3f * dt);
            if (Good(step) || w.Depth(step) > 0.15f) home = new Vector3(step.x, home.y, step.z);
            if (called && roam > 2) { roam = 0; var p = home + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(0.3f, Mathf.Lerp(2.5f, 1.0f, gatherHow)); if (w.Depth(p) > 0.25f) centre = p; }
        }
        if (roam > 5) { roam = 0; var p = home + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (Lamp != null ? Random.Range(0.2f, 0.9f) : Random.Range(0.5f, 3.5f)); if (Lamp != null ? w.Depth(p) > 0.2f : Good(p)) centre = p; }
        foreach (var f in fish)
        {
            float near = Flat(f.at, w.Feet);
            var line = tip - lit; float along = line.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(Level(f.at - lit), line) / line.sqrMagnitude) : 0;
            var closest = lit + line * along;
            bool shade = w.pace > 0.25f && sun != Vector3.zero && Flat(f.at, closest) < 0.55f;
            if (shade) Scare(f, closest); else if (near < 1.6f + w.pace * 0.45f && w.pace > 0.2f) Scare(f, w.Feet);
            Swim(f, dt);
        }
        if (skin)
        {
            var middle = fish[0].at;
            float hidden = sight.Hidden(w, middle, Wildlife.Still(middle), 0, dt);
            if (Lamp != null) hidden = Mathf.Min(hidden, 1 - w.LampLit(new Vector3(middle.x, Wildlife.Still(middle), middle.z))); // flashing silver in the lamplight
            var now = Color.Lerp(colour, new Color(0.05f, 0.1f, 0.1f), hidden);
            if (Mathf.Abs(now.g - skin.GetColor("_BaseColor").g) > 0.01f) skin.SetColor("_BaseColor", now);
        }
        if (w.blot && Many <= spots.Length) Shade(sun);
    }

    /// Their shadows (Blot.shader): too narrow for the sun's shadow map, and yet what gives small fish away over the stones. One draw for the shoal; over deep water (Smelt) none.
    void Shade(Vector3 sun)
    {
        if (!blots)
        {
            var corners = new Vector3[Many * 4]; var which = new Vector2[Many * 4]; var ids = new int[Many * 4];
            for (int i = 0; i < ids.Length; i++) (corners[i], which[i], ids[i]) = (new Vector3(i % 4 is 1 or 2 ? 1 : -1, 0, i % 4 > 1 ? 1 : -1), new Vector2(i / 4, 0), i);
            var mesh = new Mesh { name = "Blots", vertices = corners, uv = which };
            mesh.SetIndices(ids, MeshTopology.Quads, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(12, 6, 12));
            blots = new GameObject("Blots", typeof(MeshFilter)).AddComponent<MeshRenderer>();
            blots.transform.SetParent(w.transform, false);
            blots.GetComponent<MeshFilter>().sharedMesh = mesh;
            blots.sharedMaterial = new Material(w.blot);
            blots.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        blots.enabled = sun != Vector3.zero;
        if (!blots.enabled) return;
        blots.transform.position = fish[0].at;
        for (int i = 0; i < Mathf.Min(fish.Count, spots.Length); i++)
        {
            var f = fish[i]; float yaw = f.yaw * Mathf.Deg2Rad;
            spots[i] = new Vector4(f.at.x, f.at.y, f.at.z, 0.0425f * f.body.transform.localScale.x); // the model is 8.5 cm long
            ways[i] = new Vector4(Mathf.Sin(yaw), Mathf.Cos(yaw), f.floor);
        }
        var down = new Vector2(sun.x, sun.z) / 1.33f; // light runs steeper in the water
        blots.sharedMaterial.SetVectorArray(Spots, spots); blots.sharedMaterial.SetVectorArray(Ways, ways);
        blots.sharedMaterial.SetVector(Sun, new Vector4(down.x, Mathf.Sqrt(1 - down.sqrMagnitude), down.y));
    }

    static Vector3 gatherAt;
    static float gatherHow, gatherCalled = -9;
    Vector3? wildHome;

    /// Keeps the small fish of the shore about a point, `how` from 0 (as ever) to 1 (close over it): called each frame while there is something
    /// to gather for (Pouch, over groundbait). The nearest shoal within 40 m swims there at its own pace; none is ever put there. Looks only.
    public static void Gather(Vector3 at, float how) => (gatherAt, gatherHow, gatherCalled) = (at, Mathf.Clamp01(how), Time.time);

    /// The share of this shoal's fish within `reach` metres of `at`, 0 to 1: how far they have really come to a place.
    public float Here(Vector3 at, float reach = 1.5f)
    {
        if (fish.Count == 0) return 0;
        int n = 0;
        foreach (var f in fish) if (Flat(f.at, at) < reach) n++;
        return n / (float)fish.Count;
    }

    protected virtual int Many => 16;
    protected virtual Rig Kind => w.minnow;
    /// Comes to a lamp by the water at night.
    protected virtual bool Gathers => true;
    protected virtual bool Due => Wildlife.During(5, 20.5f) > 0.5f;
    /// Over the stones by the shore; a high sun sends them deeper.
    protected virtual bool Good(Vector3 p) { float g = w.GroundAt(p) + 0.9f * Appetite.Glare(Save.Clock()); return g < -0.3f && g > -1; }
    /// Height it swims at over a floor of that height; `wave` from 0 to 1 wanders.
    protected virtual float Depth(float floor, float wave) => floor + 0.1f - 0.45f * floor * wave;
    /// Over the colour of the model.
    protected virtual Color Tint => Color.white;

    public void Settle(Vector3 p)
    {
        home = centre = p;
        for (int i = 0; i < Many; i++)
        {
            var f = new Fish { body = w.Make(Kind, Random.Range(1.4f, 2.1f)), seed = Random.value * 100, yaw = Random.value * 360 };
            f.at = p + new Vector3(Random.Range(-0.7f, 0.7f), 0, Random.Range(-0.7f, 0.7f)); f.at.y = w.GroundAt(f.at) * 0.6f;
            f.going = Quaternion.Euler(0, f.yaw, 0) * Vector3.forward * 0.1f;
            root = f.body["root"]; mid = f.body["mid"]; rear = f.body["rear"]; fin = f.body["fin"];
            foreach (var r in f.body.GetComponentsInChildren<Renderer>())
            {
                if (!skin) { skin = new Material(r.sharedMaterial); colour = skin.GetColor("_BaseColor") * Tint; }
                r.sharedMaterial = skin;
            }
            fish.Add(f);
        }
    }

    public override void Startle(Vector3 where, float reach) { foreach (var f in fish) if (Flat(f.at, where) < reach) Scare(f, where); }

    void Scare(Fish f, Vector3 from)
    {
        if (f.fright > 0.5f) return;
        f.fright = 1 + Random.value * 0.3f;
        f.flee = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * Level(f.at - from).normalized;
        if (scared > 0) return;
        // The whole shoal makes for deeper water.
        scared = 3;
        for (int a = 0; a < 8; a++) { var p = home + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * 4; float g = w.GroundAt(p); if (g < -0.6f && g > -1.8f && Flat(p, from) > 4) { centre = home = p; break; } }
        Wildlife.Say(WildSound.FishScatter, f.at, 0.4f);
    }

    void Swim(Fish f, float dt)
    {
        float time = w.Now;
        f.fright = Mathf.Max(0, f.fright - dt * 1.3f);
        Vector3 wish;
        float grip;
        if (f.fright > 0.35f) { wish = f.flee * 2.6f * f.fright; grip = 16; }
        else
        {
            var to = centre - f.at; to.y = 0;
            var apart = Vector3.zero; var with = Vector3.zero;
            foreach (var o in fish) { if (o == f) continue; var d = f.at - o.at; float m = d.magnitude; if (m < 0.22f) apart += d / Mathf.Max(m, 0.02f) * (0.22f - m) * 4; else if (m < 0.8f) with += o.going; }
            // One heading for the whole shoal, that wanders slowly; each keeps to its neighbours' way, so they turn together.
            var shared = new Vector3(Wave(7, time * 0.12f), 0, Wave(11, time * 0.12f)) * 0.2f;
            wish = to * 0.22f + apart + with * 0.2f + shared + new Vector3(Wave(f.seed, time * 0.35f), 0, Wave(f.seed + 4, time * 0.35f)) * 0.04f;
            wish = Vector3.ClampMagnitude(wish, scared > 0 ? 0.6f : 0.24f);
            grip = 2.2f;
        }
        float floor = f.floor = w.GroundAt(f.at), depth = Mathf.Min(Depth(floor, 0.5f + 0.5f * Wave(f.seed + 8, time * 0.15f)), -0.1f);
        if (floor > -0.16f) wish += Level(home - f.at).normalized * 1.5f; // never onto the beach
        wish.y = (depth - f.at.y) * 2;
        f.going = Vector3.Lerp(f.going, wish, 1 - Mathf.Exp(-grip * dt));
        f.at += f.going * dt;
        float speed = new Vector2(f.going.x, f.going.z).magnitude, was = f.yaw;
        if (speed > 0.02f) f.yaw = Mathf.MoveTowardsAngle(f.yaw, Mathf.Atan2(f.going.x, f.going.z) * Mathf.Rad2Deg, (120 + speed * 500) * dt);
        f.bend = Mathf.Lerp(f.bend, Mathf.Clamp(Mathf.DeltaAngle(was, f.yaw) / Mathf.Max(dt, 1e-4f) * 0.08f, -26, 26), 1 - Mathf.Exp(-12 * dt));
        f.beat += dt * (2.2f + speed * 9) * Mathf.PI * 2;
        float amp = Mathf.Lerp(2.5f, 15, Mathf.Clamp01(speed / 1.2f));
        var r = f.body;
        float flash = Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 0.3f + f.seed)), 160); // now and then, for half a second, one turns on its side and its flank catches the sky
        r.transform.SetPositionAndRotation(f.at, Quaternion.Euler(Mathf.Clamp(-f.going.y / Mathf.Max(speed, 0.15f) * 40, -25, 25), f.yaw, 3 * Wave(f.seed + 2, time * 0.5f) + 65 * flash));
        Quaternion Side(float lag, float k) => Quaternion.Euler(0, amp * k * Mathf.Sin(f.beat - lag) - f.bend * k, 0);
        r.Set(root, Side(0, -0.35f)); r.Set(mid, Side(0.9f, 0.7f)); r.Set(rear, Side(1.8f, 1.1f)); r.Set(fin, Side(2.8f, 1.5f));
        r.Apply();
    }
}
