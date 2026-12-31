using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Dancing columns of midges at dawn and dusk, over the water in a hatch, low when rain is coming, and one by a lantern at the water's edge at night.
/// As filmed: a loose upright column of points, each climbing quickly on the spot and sinking back; no wings to be seen.
public class Midges : Creature
{
    /// Each is in Swarm.shader too, which places, moves and lights every speck from its number.
    const int Each = 400, Clouds = 3;
    const float Glint = 0.2f; // how steeply the ripples of a calm evening throw the sky back to an eye 20 m off
    const float Low = 0.4f; // how far a column's foot hangs under its middle point
    readonly Vector3[] middle = new Vector3[Clouds];
    /// Clouds over the water in a hatch, seen now: the fish rise under them (Lake).
    public static readonly List<Vector3> Over = new();
    /// One of them is before the eyes, near enough to be found at once (Guide).
    public static bool InSight { get; private set; }
    /// The corner speaks of them, for the fly tied on is another: the outline stays until it is changed (Guide).
    public static bool Sought;
    readonly bool[] brook = new bool[Clouds]; // over a pool of the brook
    readonly float[] shown = new float[Clouds], look = new float[Clouds], lit = new float[Clouds], sunny = new float[Clouds], called = new float[Clouds];
    readonly bool[] told = new bool[Clouds], drowned = new bool[Clouds]; // drowned: after sunset, and a dark hill behind it
    readonly float[] reach = { 14, 26, 26 }, grand = { 1, 1, 1 }, stays = new float[Clouds]; // how far one may be left behind; how much larger, for those to be seen from the camp; seconds before one with a hill behind it looks for a better place again
    // Unlike one another: tall and thin, short and stout.
    static readonly float[] Tall = { 2.3f, 1.7f, 2.9f }, Wide = { 0.34f, 0.42f, 0.38f };
    readonly Vector4[] places = new Vector4[Clouds], looks = new Vector4[Clouds], leans = new Vector4[Clouds];
    Vector4 land; // for each, 1: a hill or wood behind it, and no sun on it
    Material specks;
    static readonly int Swarm = Shader.PropertyToID("_Swarm"), Look = Shader.PropertyToID("_SwarmLook"), Lean = Shader.PropertyToID("_SwarmLean"), Air = Shader.PropertyToID("_SwarmAir"), Land = Shader.PropertyToID("_SwarmLand"), LampAt = Shader.PropertyToID("_SwarmLamp"), Candela = Shader.PropertyToID("_SwarmCandela"), ByLamp = Shader.PropertyToID("_SwarmByLamp");
    bool atLamp, caddis; // caddis: few and brown, fluttering low over the brook when the evening's swarms are gone
    float asked;
    bool wanted;
    static int renders, queued = -1;
    static bool counting;

    protected override void Begin()
    {
        specks = new Material(w.midge) { hideFlags = HideFlags.HideAndDontSave };
        for (int i = 0; i < Clouds; i++) (middle[i], called[i]) = (Vector3.down * 999, -99);
    }

    public override void Tick(float dt)
    {
        float hour = Wildlife.Raining ? 0 : Mathf.Max(Wildlife.During(5.3f, 8.5f), Wildlife.During(16.8f, 20.5f), Appetite.Before(Save.Clock()));
        bool hatch = Hatches.Now(Save.Clock(), Weather.Now.Rain) != Insect.None;
        if (hatch) hour = 1; // as long as the words speak of them (Rises.Hatch, to 21): at 20:45 they were too thin to be found
        // One kind at a time: the others go before these come.
        if ((asked -= dt) < 0) (asked, wanted) = (0.5f, !hatch && !Wildlife.Raining && BaitHours.CaddisFlight(Save.Clock()) && ByBrook());
        bool leaving = wanted != caddis;
        if (leaving && System.Array.TrueForAll(shown, s => s <= 0)) (caddis, leaving) = (wanted, false);
        if (caddis) hour = 1;
        Over.Clear(); InSight = false;
        bool any = false, dim = w.Sunward == Vector3.zero;
        // Once the sun is gone one gathers in the light of a lantern set down by the water.
        Vector3? lamp = !caddis && dim && !Wildlife.Raining && Lamplight.Set && Lamplight.Lit is { } l && Flat(l.lantern.position, w.Feet) < 25 ? l.lantern.position : null;
        var wind = Vector3.ClampMagnitude(w.Breeze, 2);
        var box = new Bounds();
        for (int c = 0; c < Clouds; c++)
        {
            told[c] &= hour > 0; // the next flight is met anew, or the notebook has a hatch on the first day only
            bool byLamp = lamp != null && c == 0;
            float away = Flat(middle[c], w.Feet), much = byLamp ? 0.22f : hour;
            // Without the sun on them they are seen only before the sky, as one finds them in life: one that has a hill behind it is let go, and another dances where none is.
            // The first keeps near enough to be found without searching.
            stays[c] -= dt;
            bool lost = leaving || away > (c == 0 && !hatch ? 26 : reach[c]) || middle[c].y - w.eye.transform.position.y > 0.6f * away || // over the head of who has come near: one dances low before them instead
                drowned[c] && !byLamp && stays[c] < 0 || c == 0 && (byLamp != atLamp || byLamp && (middle[c] - Round(lamp.Value)).sqrMagnitude > 0.3f);
            if (hatch && c > 0 && shown[c] > 0.5f) Over.Add(middle[c]); // not the first: too shallow under it
            if (lost && !leaving && shown[c] <= 0 && much > 0 && (look[c] -= dt) < 0) 
            {
                look[c] = 0.5f; // twice a second: away from water in a hatch none is found
                if ((byLamp ? Round(lamp.Value) : Find(c)) is { } place)
                {
                    middle[c] = place;
                    if (c == 0) atLamp = byLamp;
                    brook[c] &= !byLamp;
                    (sunny[c], stays[c]) = (0, 10);
                    told[c] &= !byLamp; // the fish come to the light as well (Lamplight.Edge)
                }
            }
            shown[c] = Mathf.MoveTowards(shown[c], lost ? 0 : much, dt * 0.5f);
            // A hill or a wood between them and the sun puts them out: looked for once a second.
            if (shown[c] > 0 && (sunny[c] -= dt) < 0) { sunny[c] = 1; bool hill = !byLamp && !brook[c] && Hill(middle[c]); drowned[c] = dim && hill; lit[c] = Physics.Raycast(middle[c] + Vector3.up, w.Sunward, 1500) ? 0 : 1;
                land[c] = (brook[c] || hill) && (dim || lit[c] == 0) ? 1 : 0; } // over the brook the far mountains stand behind them, which no ray meets
            float tall = c == 0 && atLamp ? 0.9f : Tall[c] * grand[c], wide = c == 0 && atLamp ? 0.42f : Wide[c] * grand[c] * (Mayfly ? 1.5f : 1); if (caddis) (tall, wide) = (0.5f, 1.2f); // each keeps about a metre from the next (Swarm.shader): close together they rose and fell like the drops of a fountain
            looks[c] = new Vector4(tall, wide, c * 2.4f, Mathf.MoveTowards(looks[c].w, lit[c], dt));
            var foot = middle[c] + Vector3.down * (caddis ? Low + 0.6f : Low);
            places[c] = new Vector4(foot.x, foot.y, foot.z, shown[c] * (caddis ? 0.035f : Mayfly ? 0.42f : 1)); // of caddis fourteen
            if (shown[c] < 0.02f) continue;
            // It wanders about its place and leans with the wind, most at its top; its middle, and so the outline, goes with it.
            float t = w.Now, own = c * 2.4f, bend = 0.22f + 0.16f * Mathf.Sin(t * 0.6f + own);
            leans[c] = new Vector4(Mathf.Sin(t * 0.31f + own) * 0.14f, Mathf.Cos(t * 0.23f + own * 2) * 0.14f, wind.x * bend, wind.z * bend);
            const float half = 0.3f; // of the lean, at the middle of it
            var heart = foot + new Vector3(leans[c].x + leans[c].z * half, tall / 2 + 0.08f, leans[c].y + leans[c].w * half);
            var body = new Bounds(heart, new Vector3(2.6f, tall + 1.2f, 2.6f));
            if (any) box.Encapsulate(body); else box = body;
            any = true;
            if (shown[c] < (c == 0 && atLamp ? 0.1f : 0.3f)) continue;
            // Named for the guide (V), and outlined with its name for a while once the hint has spoken of it, and again whenever a new one is first seen.
            float round = (caddis ? 0.6f : wide) + 0.1f + 0.3f * bend * wind.magnitude;
            Glow.Note(drowned[c] || c == 0 && atLamp && away < 5 ? null : caddis ? "날도래" : "날벌레 떼", heart, round, 0.5f, Mathf.Max(0, tall * 0.48f - round), Mathf.Clamp01(Mathf.Min(w.Now - called[c], called[c] + 10 - w.Now)));
            InSight |= !(c == 0 && atLamp) && shown[c] > 0.6f && away < 24 && !drowned[c] && w.InView(heart, 0.5f);
            if (caddis)
            {
                if (told[c] || shown[c] < 0.6f || !Hint.Told("notebook") || Hint.Told("caddis") || !w.InView(heart, 0.5f)) continue;
                (told[c], called[c]) = (true, w.Now);
                Hint.Once("caddis", "밤이 되면 날도래가 개울 위를 낮게 난다. 갈색 파리를 그 밑으로 흘려 보세요");
                continue;
            }
            if (brook[c])
            {
                if (!told[c] && (Sought || Hint.Told("hatch fly"))) (told[c], called[c]) = (true, w.Now); // outlined while the guide says which fly is like them: with the corner, for by night the line of words has the lantern and the weather to tell first
                else if (told[c] && Sought) called[c] = Mathf.Max(called[c], w.Now - 5);
                continue;
            }
            // Not before the first fish is kept: the journey begins in a hatch, and the float is learned first. The notebook writes the hatch down (Met).
            if (told[c] && Hint.Told("hatch") || shown[c] < (c == 0 && atLamp ? 0.2f : 0.6f) || away > 34 || drowned[c] || c == 0 && !atLamp || !hatch && c > 0 || // not of the one over the shallows: nothing bites there
                 !Hint.Told("notebook") || !w.InView(heart, 0.5f)) continue;
            (told[c], called[c]) = (true, c == 0 && atLamp ? -99 : w.Now); // round the lamp nobody needs to be shown them
            Hint.Once("hatch", atLamp && c == 0 ? "불빛에 날벌레가 모이면 물고기도 모인다. 그 둘레의 어두운 물로 던져 보세요" : "날벌레가 떼로 춤추면 물고기가 그 밑으로 떠오른다. 먼 물 위의 떼 아래로 던져 보세요");
        }
        if (any) Draw(box);
    }

    /// The middle of the loose cloud round a lantern, not over the water before the rod.
    Vector3 Round(Vector3 lamp)
    {
        var at = lamp + Lamplight.Toward * 0.15f;
        return new Vector3(at.x, Mathf.Max(lamp.y - 0.25f, w.GroundAt(at) + 0.1f) + Low, at.z);
    }

    static bool Mayfly => Hatches.Now(Save.Clock(), Weather.Now.Rain) == Insect.Mayfly;

    Vector3? Find(int c)
    {
        float ahead = w.eye.transform.eulerAngles.y;
        var pool = Pooled(c, ahead);
        if (brook[c] = pool != null) { (told[c], reach[c], grand[c]) = (false, 26, 1); return pool; }
        if (caddis) return null;
        if (Hatches.Now(Save.Clock(), Weather.Now.Rain) != Insect.None) return Hatched(c, ahead);
        (reach[c], grand[c]) = (26, 1);
        for (int i = 0; i < 16; i++)
        {
            // Near the angler, where they are seen at once: one dancing a few steps off before the eye, the others further along the water.
            bool first = c == 0 && i < 10;
            var p = w.Feet + Quaternion.Euler(0, first ? ahead + Random.Range(-35f, 35f) : Random.value * 360, 0) * Vector3.forward * (first ? Random.Range(4.5f, 8f) : Random.Range(6f, 15f + i * 0.2f));
            bool apart = true;
            for (int o = 0; o < Clouds; o++) if (o != c && Flat(p, middle[o]) < 4) apart = false;
            float low = Appetite.Before(Save.Clock()), still = Wildlife.Still(p), g = w.GroundAt(p) - still;
            if (g > -0.8f - 2 * low && g < 1.6f - 2 * low && apart) return new Vector3(p.x, still + Mathf.Max(g, 0) + 1.7f - 0.75f * low, p.z);
        }
        return null;
    }

    bool ByBrook()
    {
        for (int i = 0; i < Brook.Down.Length; i += 2) if (Flat(new Vector3(Brook.Down[i].at.x, 0, Brook.Down[i].at.y), w.Feet) < 12) return true;
        return false;
    }

    /// By the brook they dance low over its pools, where the trout stand and look up: the nearest ahead, then the next ones. The lake lay hundreds of metres off, and a hatch was spoken of with not a fly in the air.
    Vector3? Pooled(int c, float ahead)
    {
        Vector3? found = null;
        float best = 40; bool beside = false;
        for (int i = 0; i < Brook.Down.Length; i += 2)
        {
            var k = Brook.Down[i];
            var p = new Vector3(k.at.x, (caddis ? Mathf.Max(Brook.Top(k), 0) + 0.1f : k.level) + Low + 0.7f, k.at.y); // caddis fly so low that the water's own height counts
            float far = Flat(p, w.Feet);
            beside |= far < 12;
            if (caddis ? far is < 3.5f or > 16 : k.deep < 0.55f || far is < 4.5f or > 25) continue; // caddis over any of its water, close by
            bool apart = true;
            for (int o = 0; o < Clouds; o++) if (o != c && Flat(p, middle[o]) < 4) apart = false;
            var way = p - w.Feet;
            far += Mathf.Abs(Mathf.DeltaAngle(ahead, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg)) > 40 ? 15 : 0;
            if (apart && far < best) (best, found) = (far, p);
        }
        return beside ? found : null;
    }

    /// In a hatch they come off the water itself. The first over the shallows a few steps off, where it is seen at once; the others where fish can rise under them and a float can be thrown, the nearest such water first:
    /// higher and larger the farther off, like smoke before the sky, so that they are seen from the camp too.
    Vector3? Hatched(int c, float ahead)
    {
        bool dim = w.Sunward == Vector3.zero;
        // First where the sky lies on the water: there the ring of a fish under them is a dark line, and on the image of a hill it is not seen at all.
        int open = 0;
        if (dim && c > 0)
            for (int k = 0; k < 9; k++)
            {
                var way = Quaternion.Euler(0, ahead + 8 * (k - 4), 0) * Vector3.forward;
                var off = w.Feet + way * 20; off.y = Wildlife.Still(off) + 2;
                if (!Physics.Raycast(off, way + Vector3.up * Glint, 3000)) open |= 1 << k;
            }
        Vector3? before = null; // one with a hill behind it, when no other is found
        for (int i = 0; i < 40; i++)
        {
            bool front = c == 0 ? i < 10 || i > 17 : i % 3 > 0;
            float turn = front ? ahead + Random.Range(-35f, 35f) : Random.value * 360;
            if (open != 0 && i < 26) { int k; do k = Random.Range(0, 9); while ((open >> k & 1) == 0); turn = ahead + 8 * (k - 4) + Random.Range(-4f, 4f); }
            // The nearest first; the first of them, seen from the camp, over the shallows of the bank.
            float far = c > 0 ? 14 + (i < 26 ? i : 2 * (i - 26)) + Random.Range(0, 4f) : i < 10 ? Random.Range(4.5f, 8f) : i < 18 ? Random.Range(6f, 15f) : Random.Range(18f, 34f);
            var p = w.Feet + Quaternion.Euler(0, turn, 0) * Vector3.forward * far;
            float still = Wildlife.Still(p);
            bool apart = true;
            for (int o = 0; o < Clouds; o++) if (o != c && Flat(p, middle[o]) < 4) apart = false;
            if (!apart || still - w.GroundAt(p) < (c == 0 ? 0.5f : Appetite.Deep + 0.3f) || Wildlife.Kind(p) == 0) continue;
            (told[c], reach[c], grand[c]) = (false, c == 0 && far < 15 ? 14 : 48, Mathf.Lerp(1, 1.7f, Mathf.InverseLerp(12, 28, far)));
            p.y = still + (dim ? 1.9f : 0.9f);
            if (!dim) return p;
            // As high as it takes to stand before the sky: over open water they dance up to a few metres above it.
            for (float up = 0; up < Mathf.Max(2, far / 4); up += 0.8f) if (!Hill(p + Vector3.up * up)) return p + Vector3.up * (up + (far > 14 ? 1.2f : 0)); // all of it over the ridge
            before ??= p;
        }
        return before;
    }

    /// Land stands behind the upper half of a column there, as the eye sees it.
    bool Hill(Vector3 at) { var eye = w.eye.transform.position; return Physics.Raycast(eye, at + Vector3.up * 0.8f - eye, 3000); }

    void Draw(Bounds box)
    {
        // Outside play a frame does not end between ticks, and editor pictures tick for seconds before they render: every draw would pile up in the picture.
        if (!Application.isPlaying)
        {
            if (!counting) { counting = true; UnityEngine.Rendering.RenderPipelineManager.endContextRendering += (_, _) => renders++; }
            if (queued == renders) return;
            queued = renders;
        }
        if (!GeometryUtility.TestPlanesAABB(w.View, box)) return;
        specks.SetVectorArray(Swarm, places);
        specks.SetVectorArray(Look, looks);
        specks.SetVectorArray(Lean, leans);
        specks.SetVector(Land, land);
        specks.SetVector(Air, new Vector4(w.Now, Mayfly ? 1 : 0, caddis ? 1 : 0));
        specks.SetFloat(ByLamp, atLamp ? 1 : 0);
        var lantern = Lamplight.Lit;
        specks.SetVector(LampAt, lantern ? lantern.flame.transform.position : Vector3.zero);
        specks.SetVector(Candela, lantern ? new Vector4(lantern.flame.intensity, lantern.beam ? lantern.beam.intensity : 0) : Vector4.zero);
        Graphics.RenderPrimitives(new RenderParams(specks) { worldBounds = box, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, MeshTopology.Triangles, 6 * Each * Clouds);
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
            if (moths.Count < 2 && (wait -= dt) < 0) { wait = Random.Range(2f, 9f); Add(lit.transform.position + Random.onUnitSphere * 3 + Vector3.up * 2.5f); }
        }
        else lit = null;
        for (int i = moths.Count - 1; i >= 0; i--)
        {
            var m = moths[i];
            float t = w.Now;
            m.leave = lit ? 0 : m.leave + dt;
            // Circles that keep missing the flame, with sudden drops.
            var home = lamp.transform.position;
            float ring = 0.12f + 0.3f * Mathf.PerlinNoise(m.seed, t * 0.35f), turn = t * (3.2f + m.seed % 1.3f) * (i % 2 == 0 ? 1 : -1) + m.seed;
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
        var b = w.Make(w.moth, Random.Range(0.4f, 0.7f)) /* 14 to 25 mm across the wings; at 40 they were scraps of paper in the lamplight */;
        moths.Add(new One { body = b, at = p, seed = Random.value * 100, left = b["wingL"], right = b["wingR"] });
    }
}
