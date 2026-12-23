using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Two dancing clouds of midges over the shore, when the sun is low enough to light them from behind, and low over the water when rain is coming.
public class Midges : Creature
{
    const int Each = 240, Clouds = 3;
    readonly Vector3[] middle = new Vector3[Clouds];
    /// Clouds over the water in a hatch, seen now: the fish rise under them (Lake).
    public static readonly List<Vector3> Over = new();
    /// The place in the last frame too, or the upscaler takes the specks for noise and wipes them out.
    struct Speck { public Matrix4x4 objectToWorld, prevObjectToWorld; }
    readonly Speck[][] at = { new Speck[Each], new Speck[Each], new Speck[Each] };
    readonly Vector3[] seeds = new Vector3[Each];
    readonly float[] shown = new float[Clouds];
    // The frame each cloud was last drawn in, its place then, and how many specks: motion vectors only from one frame to the next.
    readonly int[] drawnFrame = { -9, -9, -9 }, drawnCount = new int[Clouds];
    readonly Vector3[] drawnMiddle = new Vector3[Clouds];
    readonly int[] queued = { -1, -1, -1 };
    static int renders;
    static bool counting;
    Mesh speck;
    readonly MaterialPropertyBlock[] looks = { new(), new(), new() };
    // A midge is a small dark thing; only with the sun behind it do its wings light up, and then they glow amber.
    static readonly Color Body = new(0.06f, 0.055f, 0.05f), Backlit = new(0.95f, 0.72f, 0.42f);

    protected override void Begin()
    {
        for (int i = 0; i < Each; i++) seeds[i] = new Vector3(Random.value, Random.value, Random.value) * 100;
        // Two raised wings and a body: a lit V a few millimetres wide.
        speck = new Mesh { name = "Midge", vertices = new[] { new Vector3(0, 0, -0.5f), new Vector3(0, 0, 0.5f), new Vector3(0.8f, 0.6f, -0.2f), new Vector3(-0.8f, 0.6f, -0.2f), new Vector3(0, -0.5f, 0) }, triangles = new[] { 0, 1, 2, 1, 0, 3, 0, 4, 1 } };
        speck.RecalculateNormals();
        for (int i = 0; i < Clouds; i++) middle[i] = Vector3.down * 999;
    }

    readonly float[] look = new float[Clouds];
    readonly bool[] told = new bool[Clouds];
    readonly float[] ringUntil = new float[Clouds];

    public override void Tick(float dt)
    {
        float hour = Wildlife.Raining ? 0 : Mathf.Max(Wildlife.During(5.3f, 8.5f), Wildlife.During(16.8f, 20), Appetite.Before(Save.Clock()));
        bool hatch = Hatches.Now(Save.Clock(), Weather.Now.Rain) != Insect.None;
        Over.Clear();
        for (int c = 0; c < Clouds; c++)
        {
            float away = Flat(middle[c], w.Feet);
            if (hatch && shown[c] > 0.5f) Over.Add(middle[c]);
            if (away > 22 && hour > 0 && (look[c] -= dt) < 0) { look[c] = 0.5f; middle[c] = Find(c) ?? middle[c]; } // twice a second: away from water in a hatch none is found
            shown[c] = Mathf.MoveTowards(shown[c], away < 22 ? hour : 0, dt * 0.5f);
            // Named for the guide (V shows it with its name), and ringed for a while after the hint has spoken of it.
            var heart = middle[c] + Vector3.up * 0.6f;
            if (shown[c] > 0.3f) Glow.Note("날벌레 떼", heart, 0.9f, 0.5f);
            if (w.Now < ringUntil[c] && shown[c] > 0.3f) Glow.At(heart, 1.1f, Glow.Warm, 0.3f);
            // They are never drawn smaller than a pixel or two, so from far off the cloud would run together into one white patch.
            if (shown[c] > 0.02f && w.InView(middle[c], 1.5f) && Vector3.Distance(middle[c], w.eye.transform.position) < 30)
            {
                Draw(c);
                // Seen from the bank with any rod, once a cloud, and again when the words found no moment to be read: the notebook writes the hatch down (Met). Not before the first fish is kept: the journey begins in a hatch, and the float is learned first.
                if ((!told[c] || !Hint.Told("hatch")) && shown[c] > 0.6f && Hint.Told("notebook") && Hatches.Now(Save.Clock(), Weather.Now.Rain) != Insect.None)
                {
                    told[c] = true;
                    ringUntil[c] = w.Now + 8; // what the words speak of shows itself for a while
                    Hint.Once("hatch", "물 위에 날벌레가 떼로 난다. 물고기는 그것과 닮은 파리를 문다. 플라이 낚싯대(야영지 받침)에서 휠로 파리를 고르세요");
                }
            }
        }
    }

    Vector3? Find(int c)
    {
        for (int i = 0; i < 16; i++)
        {
            // Near the angler, where they are seen at once: one dancing a few steps off, the others further along the water.
            var p = w.Feet + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (c == 0 && i < 10 ? Random.Range(3f, 7f) : Random.Range(5f, 13f + i * 0.2f));
            bool apart = true;
            for (int o = 0; o < Clouds; o++) if (o != c && Flat(p, middle[o]) < 4) apart = false;
            float low = Appetite.Before(Save.Clock()), still = Wildlife.Still(p), g = w.GroundAt(p) - still;
            // In a hatch they come off the water itself: over it, low, where the fish rise to them.
            if (Hatches.Now(Save.Clock(), Weather.Now.Rain) != Insect.None)
            {
                if (g < -0.5f && Wildlife.Kind(p) != 0 && apart) { (shown[c], told[c]) = (0, false); return new Vector3(p.x, still + 0.9f, p.z); }
                continue;
            }
            if (g > -0.8f - 2 * low && g < 1.6f - 2 * low && apart) { shown[c] = 0; return new Vector3(p.x, still + Mathf.Max(g, 0) + 1.7f - 0.75f * low, p.z); }
        }
        return null;
    }

    void Draw(int c)
    {
        bool mayfly = Hatches.Now(Save.Clock(), Weather.Now.Rain) == Insect.Mayfly;
        float t = w.Now * (mayfly ? 0.45f : 1), pixel = 2 * Mathf.Tan(w.eye.fieldOfView * Mathf.Deg2Rad / 2) / w.eye.pixelHeight;
        var drift = w.Breeze.normalized * 0.25f * Wave(c + 9, t * 0.3f);
        int n = Mathf.RoundToInt(Each * shown[c] * (mayfly ? 0.35f : 1));
        // A cloud that is new or has moved on has no last frame to blur from: its old places would draw a streak for a frame.
        bool fresh = drawnFrame[c] != Time.frameCount - 1 || (drawnMiddle[c] - middle[c]).sqrMagnitude > 0.01f;
        int had = fresh ? 0 : drawnCount[c];
        (drawnFrame[c], drawnCount[c], drawnMiddle[c]) = (Time.frameCount, n, middle[c]);
        for (int i = 0; i < n; i++)
        {
            var s = seeds[i];
            // Each rises in a quick climb and drops back, all facing the wind.
            float bounce = Mathf.Abs(Mathf.Sin(t * (1.6f + s.x * 0.012f) + s.y));
            // A dancing column: narrow, a man's height tall, each speck climbing quickly and dropping back.
            var p = middle[c] + drift + new Vector3(Wave(s.x, t * 0.7f) * 0.6f + Wave(s.z, t * 2.3f) * 0.14f, bounce * 0.8f + Wave(s.y, t * 0.5f) * 1.0f, Wave(s.z + 5, t * 0.7f) * 0.6f + Wave(s.y + 5, t * 2.1f) * 0.14f);
            // Never thinner than a pixel or they flicker.
            // On a mayfly evening they are larger and few, and climb and drop more slowly: what a fish rises to, and the fly to match.
            float size = Mathf.Max(mayfly ? 0.012f : 0.004f, Vector3.Distance(p, w.eye.transform.position) * pixel * 4.5f);
            var before = at[c][i].objectToWorld;
            at[c][i].objectToWorld = Matrix4x4.TRS(p, Quaternion.Euler(20, s.x * 40 + t * 90 * Wave(s.y, t), 0), Vector3.one * size);
            at[c][i].prevObjectToWorld = i < had ? before : at[c][i].objectToWorld;
        }
        // Outside play a frame does not end between ticks, and editor pictures tick for seconds before they render: every draw would pile up
        // into the picture, each speck's whole path a white tangle. There one draw waits for each render.
        if (!Application.isPlaying)
        {
            if (!counting) { counting = true; UnityEngine.Rendering.RenderPipelineManager.endContextRendering += (_, _) => renders++; }
            if (queued[c] == renders) return;
            queued[c] = renders;
        }
        var look = (middle[c] - w.eye.transform.position).normalized;
        float behind = Mathf.Pow(Mathf.Max(0, Vector3.Dot(look, w.Sunward)), 3) * Weather.Now.Sun;
        looks[c].SetColor("_BaseColor", Body);
        looks[c].SetFloat("_Smoothness", 0.1f);
        looks[c].SetColor("_EmissiveColor", Backlit * (0.15f + behind * 5)); // their wings catch some light from any side, and against the low sun a cloud shimmers brighter than the haze round it
        Graphics.RenderMeshInstanced(new RenderParams(w.midge) { matProps = looks[c], worldBounds = new Bounds(middle[c], Vector3.one * 4), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, motionVectorMode = MotionVectorGenerationMode.Object }, speck, 0, at[c], n);
    }
}

/// A blue-tailed damselfly that patrols the waterline by day: hangs still, darts, hangs again.
public class Damselfly : Creature
{
    public Rig fly;
    Vector3 at, to, going;
    float wait = 2, yaw, beat, rest;
    readonly int[] wings = new int[4];
    int tail;

    public override void Tick(float dt)
    {
        bool day = !Wildlife.Raining && Wildlife.During(8.5f, 18.4f) > 0.5f;
        if (!fly)
        {
            if (!day || (wait -= dt) > 0) return;
            wait = 3;
            if (w.Hidden(5, 16, p => p.y > -0.6f && p.y < 0.7f, 20) is Vector3 p) Settle(p);
            return;
        }
        if ((!day || Flat(at, w.Feet) > 28) && !w.InView(at, 0.2f)) { Wildlife.Discard(fly.gameObject); fly = null; return; }

        if (Flat(at, w.Feet) < 1.5f) { to = at + Level(at - w.Feet).normalized * 4; wait = 1; }
        if ((wait -= dt) < 0)
        {
            wait = Random.Range(0.7f, 3.2f);
            for (int i = 0; i < 6; i++)
            {
                var p = at + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(0.5f, 3.5f);
                float g = w.GroundAt(p);
                if (g < -1.2f || g > 0.8f || Flat(p, w.Feet) > 16) continue;
                to = new Vector3(p.x, Mathf.Max(g, 0) + Random.Range(0.25f, 0.9f), p.z);
                break;
            }
        }
        var way = Vector3.ClampMagnitude((to - at) * 5, 4.5f) + new Vector3(Wave(1, w.Now * 1.7f), Wave(2, w.Now * 2.1f), Wave(3, w.Now * 1.9f)) * 0.07f;
        going = Vector3.Lerp(going, way, Ease(9, dt));
        at += going * dt;
        if (Level(going).magnitude > 0.5f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg, Ease(12, dt));
        // Fore and hind wings beat in turn, too fast for one frame, so each frame shows another part of the stroke.
        beat += dt * 31;
        fly.Clear();
        var side = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * going;
        fly.transform.SetPositionAndRotation(at, Quaternion.Euler(Mathf.Clamp(side.z * 5, -8, 18) - 4, yaw, Mathf.Clamp(-side.x * 8, -25, 25)));
        fly.Set(fly["root"], Quaternion.identity);
        fly.Set(tail, Quaternion.Euler(4 + 3 * Mathf.Sin(w.Now * 3), 0, 0));
        for (int i = 0; i < 4; i++)
        {
            float half = i < 2 ? 0 : 0.5f, g = i % 2 == 0 ? 1 : -1, stroke = Mathf.Sin((beat + half) * Mathf.PI * 2);
            // At rest the wings are folded upright along the body; this lays them out flat with the thick edge ahead.
            fly.Set(wings[i], Quaternion.Euler(0, -g * (i < 2 ? 6 : 20), 0) * Quaternion.Euler(0, 0, -g * (8 + 36 * stroke)) * Quaternion.LookRotation(g * Vector3.right, Vector3.forward));
        }
        fly.Apply();
    }

    public void Settle(Vector3 p)
    {
        at = to = new Vector3(p.x, Mathf.Max(p.y, 0) + 0.5f, p.z);
        fly = w.Make(w.damselfly);
        for (int i = 0; i < 4; i++) wings[i] = fly["wing" + i / 2 + (i % 2 == 0 ? "L" : "R")];
        tail = fly["tail"];
    }
}

/// Moths that come to a burning lamp and cannot leave it.
public class Moths : Creature
{
    class One { public Rig body; public Vector3 at, going; public float seed, beat, leave; public int left, right; }
    readonly List<One> moths = new();
    float wait = 3;
    Light lamp;

    public override void Tick(float dt)
    {
        var lit = System.Array.Find(w.lamps, l => l && l.isActiveAndEnabled);
        if (lit && Wildlife.During(20.3f, 5) > 0.3f && Flat(lit.transform.position, w.Feet) < 25)
        {
            lamp = lit;
            if (moths.Count < 4 && (wait -= dt) < 0) { wait = Random.Range(2f, 9f); Add(lit.transform.position + Random.onUnitSphere * 3 + Vector3.up * 2.5f); }
        }
        else lit = null;
        for (int i = moths.Count - 1; i >= 0; i--)
        {
            var m = moths[i];
            float t = w.Now;
            m.leave = lit ? 0 : m.leave + dt;
            // Circles that keep missing the flame, with sudden drops.
            var home = lamp.transform.position;
            float ring = 0.2f + 0.45f * Mathf.PerlinNoise(m.seed, t * 0.35f), turn = t * (3.2f + m.seed % 1.3f) * (i % 2 == 0 ? 1 : -1) + m.seed;
            var goal = home + new Vector3(Mathf.Cos(turn) * ring, 0.06f + 0.4f * Wave(m.seed + 3, t * 0.8f), Mathf.Sin(turn) * ring) + Vector3.up * m.leave * 1.5f;
            var push = (goal - m.at) * 26 - m.going * 5 + new Vector3(Wave(m.seed + 5, t * 5), Wave(m.seed + 6, t * 5), Wave(m.seed + 7, t * 5)) * 14;
            m.going = Vector3.ClampMagnitude(m.going + push * dt, 2.6f);
            m.at += m.going * dt;
            var off = m.at - home;
            if (lit && off.magnitude < 0.085f) { m.at = home + off.normalized * 0.085f; m.going = off.normalized * 1.2f; Wildlife.Say(WildSound.MothTap, m.at, 0.5f); }
            m.beat += dt * 24;
            var r = m.body;
            r.Clear();
            r.transform.SetPositionAndRotation(m.at, Quaternion.Slerp(r.transform.rotation, Quaternion.LookRotation(m.going + Vector3.up * 0.4f), Ease(14, dt)));
            float flap = 12 + 62 * Mathf.Sin(m.beat * Mathf.PI * 2);
            r.Set(0, Quaternion.identity); r.Set(m.left, Quaternion.Euler(0, 0, flap)); r.Set(m.right, Quaternion.Euler(0, 0, -flap));
            r.Apply();
            if (m.leave > 3) { Wildlife.Discard(r.gameObject); moths.RemoveAt(i); }
        }
    }

    public void Add(Vector3 p)
    {
        var b = w.Make(w.moth, Random.Range(0.8f, 1.2f));
        moths.Add(new One { body = b, at = p, seed = Random.value * 100, left = b["wingL"], right = b["wingR"] });
    }
}
