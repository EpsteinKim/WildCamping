using System.Collections.Generic;
using UnityEngine;

/// What the water shows of the fish in it to those who look: a swirl among the drowned trees, bubbles over the shallows, small fry that burst apart
/// between boulders, a lenok jumping at the fall. Hours and places are those of the table. The fish that stand where one can see them are in Holding.
public class Signs : Creature
{
    readonly List<(float at, Vector3 where, float reach, float force)> soon = new();
    readonly List<int> stones = new();
    Angler angler;
    Fish jumper, broad;
    /// The broad back: how long it goes by, how fast, and for how long its wake runs on when it has gone down.
    const float Lasts = 4.6f, Pace = 1, Fades = 2.6f;
    float passed = 99;
    Vector3 head, course;
    /// It is before the walker now.
    public bool Passing => passed < Lasts + Fades;
    float wait = 4, leap = 12, flown = -1;
    Vector3 from, push;

    protected override void Begin()
    {
        angler = w.walker.GetComponent<Angler>();
    }

    static bool Out(string kind, Waters waters, float depth) =>
        System.Array.Exists(Species.Of(kind).haunts, h => h.Fits(new Spot { waters = waters, depth = depth, hour = (float)(Save.Clock() % 24) }));

    /// A place on the lake before the walker whose ground lies between two depths.
    Vector3? Before(float near, float far, float shallow, float deep, float aside = 55)
    {
        for (int i = 0; i < 10; i++)
        {
            var p = w.Feet + Quaternion.Euler(0, w.eye.transform.eulerAngles.y + Random.Range(-aside, aside), 0) * Vector3.forward * Random.Range(near, far);
            float depth = -w.GroundAt(p);
            if (depth < shallow || depth > deep) continue;
            p.y = 0;
            return p;
        }
        return null;
    }

    public override void Tick(float dt)
    {
        var rings = w.Get<Rings>();
        for (int i = soon.Count - 1; i >= 0; i--)
        {
            var s = soon[i];
            if (w.Now < s.at) continue;
            soon.RemoveAt(i);
            rings.Drop(s.where, s.reach, s.force);
            if (s.force < 0.3f) Wildlife.Say(WildSound.FishDimple, s.where, 0.5f);
        }
        if (Passing) Pass(dt, rings);
        if ((wait -= dt) < 0) { wait = Random.Range(7f, 18f); Lake(); }
        Fall(dt);
        Spawning(dt);
        Breaking(dt);
    }

    /// Its wake grows from the first stroke, goes along with it, and spreads and dies where it turned down.
    void Pass(float dt, Rings rings)
    {
        bool under = passed >= Lasts;
        passed += dt;
        float swum = Mathf.Min(passed, Lasts), gone = Mathf.Clamp01((passed - Lasts) / Fades), far = Flat(head, w.Feet);
        var at = head + course * (swum * Pace);
        if (!under && passed >= Lasts) { rings.Drop(at, 3.5f, 1.4f); rings.Sheet(at, 0.55f, 0.22f, 4, 6); Wildlife.Say(WildSound.Splash, at, 0.4f); }
        // As the rings do: in a wind it stands higher, and from afar steeper, or the water's own ripples swallow it.
        float high = 0.052f * Mathf.Lerp(1, 1.4f, Mathf.InverseLerp(8, 18, far)) * (1 + 0.8f * Mathf.Clamp01((Wind.Force - 3) / 6));
        rings.Wake(at, course, Mathf.Lerp(0.7f, 1.7f, swum / 1.8f) * (1 + 0.25f * gone), Passing ? high * Mathf.Min(1, passed * 3) * (1 - gone) : 0);
    }

    // Spawning crucians thrashing in the reeds now and then show a back and its fin through the splash for half a second. (A tail was tried:
    // head down, its pale flank and belly shone through the water under the dark fin, brighter than anything round it.)
    // At most three bodies, made once and kept; nothing drawn past 40 m.
    readonly List<(Fish body, float left, Vector3 at, Vector3 go)> breaking = new();
    readonly Stack<Fish> backs = new();
    int backsMade;

    void Break(Vector3 p)
    {
        Fish b;
        if (backs.Count > 0) b = backs.Pop();
        else if (backsMade < 3) { b = Make("붕어", 0.5f); backsMade++; }
        else return;
        b.Dye(Species.Of("붕어").tint);
        b.Weigh(Random.Range(0.3f, 0.7f));
        float l = b.Length;
        var flat = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward;
        // The body's line a little under the surface, so that the back and the dorsal stand out of it, slipping on, in the middle of the splash.
        var way = flat;
        var at = new Vector3(p.x, p.y - 0.1f * l, p.z) - flat * (0.5f * l);
        b.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
        b.Veil(0);
        b.gameObject.SetActive(true);
        breaking.Add((b, Random.Range(0.45f, 0.7f), at, way * 0.45f));
    }

    void Breaking(float dt)
    {
        for (int i = breaking.Count - 1; i >= 0; i--)
        {
            var (b, left, at, go) = breaking[i];
            left -= dt;
            at += go * dt;
            if (left <= 0 || Flat(at, w.Feet) > 40) { b.gameObject.SetActive(false); if (b != broad) backs.Push(b); breaking.RemoveAt(i); continue; }
            b.Swim(at, 0.9f, dt);
            breaking[i] = (b, left, at, go);
        }
    }

    /// For the notebook: the walker saw it, though it tells nobody what it was.
    void Noted(string kind, Vector3 p, float wide = 0.9f) { if (Flat(p, w.Feet) < 30 && w.InView(p, 1)) Notebook.Glimpsed(kind, p, wide); }

    void Later(float after, Vector3 where, float reach, float force) => soon.Add((w.Now + after, where, reach, force));

    float splash = 3;
    /// The crucian spawn (Spawn): in the thick reeds before the walker, two or three fish at a time thrash through the surface with their backs out, and again a moment later.
    void Spawning(float dt)
    {
        var phase = Spawn.Now(Save.Clock());
        if (phase == Spawn.Phase.Hungry && w.Feet.y < 12 && Wildlife.Kind(w.Feet) != 0 && Out(Spawn.Kind, Waters.Lake, 1.2f))
            Hint.Lore("crucian hungry", "알을 낳은 붕어들이 얕은 곳에서 허기진 듯 먹는다. 갈대 가까이 찌를 던져 보세요");
        if (phase != Spawn.Phase.Spawning || w.Feet.y > 12 || (splash -= dt) > 0) return;
        splash = Random.Range(2.5f, 6f);
        for (int i = 0; i < 12; i++)
        {
            if (Before(6, 28, 0.25f, 1.2f) is not Vector3 p || Shallows.At(p).weeds < 0.4f) continue;
            p.y = Wildlife.Still(p);
            var rings = w.Get<Rings>();
            int fish = Random.Range(2, 4);
            for (int k = 0; k < fish; k++)
            {
                var at = p + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
                Later(k * Random.Range(0.12f, 0.3f), at, Random.Range(0.9f, 1.4f), 0.8f);
            }
            rings.Spray(p, 4 + fish, Rings.Heft(0.5f, 1));
            Later(0.9f + Random.value * 0.6f, p + new Vector3(Random.Range(-0.6f, 0.6f), 0, Random.Range(-0.6f, 0.6f)), 1, 0.6f); // and again
            Wildlife.Say(WildSound.Splash, p, 0.45f);
            if (Random.value < 0.5f && Flat(p, w.Feet) < 40) Break(p);
            if (Flat(p, w.Feet) < 25 && w.InView(p, 1)) Hint.Lore("crucian spawn", "갈대 사이에서 붕어들이 첨벙거린다. 알을 낳는 중이라 점심때까지는 물지 않는다");
            return;
        }
    }

    static bool New(string kind) => !Diary.Seen.Exists(s => s.what == "glimpse " + kind) && !Angler.Catches.Exists(c => c.kind == kind);

    void Lake()
    {
        if (w.Feet.y > 12) return;
        // They too lie still when nothing feeds, but one never seen nor met shows itself all the same: whoever is sent to look for it (Quarry) must not stand there for minutes.
        bool still = Random.value * 9 > Appetite.PerMinute(Appetite.At(Wildlife.Kind(w.Feet), 2.5f, Save.Clock()));
        bool Shows(string kind) => !still || New(kind) || Random.value < 0.3f && Quarry.Hunted(kind, Angler.Catches, Save.Clock()); // nor there again later, in its hour, before water that gives no sign of it
        var here = new Vector2(w.Feet.x, w.Feet.z);
        if (!still && Rower.Under && Landscape.ShoreDistance(here.x, here.y) < -60)
        {
            // Nobody who hears this takes it for a trout.
            if (Out(Species.Taimen, Waters.Middle, 12) && Random.value < 0.12f && Before(12, 26, 6, 99) is Vector3 far)
            {
                Noted(Species.Taimen, far);
                Later(0, far, 5, 1.3f); Later(0.5f, far + Vector3.right * 0.8f, 3.5f, 0.8f);
                w.Get<Rings>().Spray(far, 12);
                Wildlife.Say(WildSound.Splash, far, 1);
            }
            return;
        }
        if (Shows("쏘가리") && Out("쏘가리", Waters.Rocks, 2) && Random.value < 0.6f)
        {
            w.Woods.Near(w.Feet, 24, stones);
            foreach (int i in stones)
            {
                var rock = w.Woods.At(i);
                if (!w.Woods.IsRock(i) || w.Woods[i].widthScale < 0.7f || w.GroundAt(rock) > -0.15f || Flat(rock, w.Feet) < 4) continue;
                var out_ = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward;
                for (int k = 0; k < 9; k++)
                {
                    var p = rock + Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * out_ * (1.2f + k * 0.16f);
                    if (w.GroundAt(p) < -0.2f) Later(k * 0.035f + Random.value * 0.05f, p, Random.Range(0.25f, 0.5f), 0.4f);
                }
                Noted("쏘가리", rock);
                Wildlife.Say(WildSound.FishScatter, rock, 0.7f);
                return;
            }
        }
        if ((here - Sites.Bay).magnitude < 90 && Shows("잉어") && Out("잉어", Waters.Bay, 2) && Before(7, 13, 1, 4, 22) is Vector3 swirl) // where the eyes are: 44 degrees aside and 19 m off nobody saw it, and 17 m off at noon its wake was one thin line (WalkCheck.Hunt)
        {
            w.Woods.Near(swirl, 3, stones);
            if (stones.Exists(i => w.Woods.IsRock(i))) return; // before a rock of its own colour nobody finds it
            // A broad back goes by just awash, pushing the water before it, and turns down in a swirl and a splash.
            var way = Vector3.Cross(Vector3.up, swirl - w.Feet); way.y = 0;
            float side = Random.value < 0.5f ? 1 : -1;
            way = Quaternion.Euler(0, 35 * side, 0) * way.normalized * side; // slanting in towards the eye: seen straight from the side its V lies flat as one line
            if (Passing) return;
            Noted("잉어", swirl, 2.2f);
            if (!broad) broad = Make("잉어", 4);
            (passed, head, course) = (0, swirl - way * (Lasts * Pace / 2), way);
            var at = head + Vector3.down * (0.1f * broad.Length - 0.03f); // borne up by its own bow wave
            broad.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
            broad.Veil(0);
            broad.gameObject.SetActive(true);
            breaking.Add((broad, Lasts, at, way * Pace));
            for (int k = 1; k < 5; k++) Later(k * 0.9f, head + way * (k * 0.9f * Pace), 1.6f, 0.5f);
            Wildlife.Say(WildSound.FishRise, swirl, 0.5f);
            return;
        }
        if (!still && Out("붕어", Waters.Lake, 1.2f) && Spawn.Now(Save.Clock()) != Spawn.Phase.Spawning && Before(4, 20, 0.9f, 1.7f) is Vector3 feeding) // spawning, they do not feed
        {
            for (int k = 0; k < 8; k++) Later(k * 0.35f + Random.value * 0.2f, feeding + new Vector3(Random.Range(-0.3f, 0.3f), 0, k * 0.06f), 0.28f, 0.22f);
            return;
        }
        // Only when nothing else showed, so the others come as often as before: on a dark night a catfish hunting in the shallows
        // gulps something at the top, a heavy boil without spray, and the sound carries. The darker the night, the oftener (Moonlit).
        if (Shows(Species.Catfish) && Out(Species.Catfish, Waters.Lake, 1.2f) && Random.value < (New(Species.Catfish) ? 2 : 0.35f) * Moonlit.Bite(Moon.Lit(Save.Clock())) && Before(5, 22, 0.6f, 1.6f) is Vector3 gulp)
        {
            Later(0, gulp, 1.5f, 0.7f); Later(0.35f, gulp + Random.insideUnitSphere.normalized * 0.2f, 0.9f, 0.4f);
            FishWater.Say(FishWater.Mark.Slurp, gulp, 2.5f, 0.8f, true, 1.6f, "catfish"); // a heavy gulp at the top, low, carrying in the still night; not the burst a rise of this loudness would give
            bool known = Angler.Catches.Exists(c => c.kind == Species.Catfish);
            Glow.Note(known ? "메기" : "무언가", gulp, 0.8f, 8); // heard rather than seen: the guide (V) shows where
            if (!known && Flat(gulp, w.Feet) < 20) Notebook.Glimpsed(Species.Catfish, gulp);
            else if (Flat(gulp, w.Feet) < 20) Hint.Lore("catfish gulp", "밤에 묵직하게 꿀럭이는 소리는 사냥하는 메기다. 그쪽 바닥에 미끼를 놓아 보세요");
        }
    }

    Fish Make(string kind, float kg)
    {
        var f = Object.Instantiate(angler.fishes[System.Array.IndexOf(Species.Models, Species.Of(kind).model)], w.transform);
        Bounce.On(f);
        f.Weigh(kg);
        f.gameObject.SetActive(false);
        return f;
    }

    /// Out of the pool at the foot of the fall, against the water, and back.
    void Fall(float dt)
    {
        const float lasts = 1.05f;
        if (flown < 0)
        {
            if ((leap -= dt) > 0) return;
            leap = Random.Range(14f, 34f);
            if (Flat(w.Feet, Brook.Pool) > 45 || Mathf.Abs(w.Feet.y - Brook.Floor) > 12 || !Out("열목어", Waters.Fall, 2)) return;
            if (!jumper) jumper = Make("열목어", 1.6f);
            var foot = Brook.Place(Random.Range(-2.5f, 2.5f), Brook.Landing + Random.Range(1.2f, 2.2f));
            var to = Brook.Place(Random.Range(-1f, 1f), Brook.Landing - 1.2f) - foot;
            from = new Vector3(foot.x, Brook.Floor - 0.25f, foot.y);
            push = new Vector3(to.x, 0, to.y).normalized * 1.5f + Vector3.up * (0.5f * 9.81f * lasts);
            jumper.Weigh(Random.Range(1, 2.2f));
            jumper.transform.rotation = Quaternion.LookRotation(push);
            jumper.gameObject.SetActive(true);
            flown = 0;
            Noted("열목어", from);
            w.Get<Rings>().Spray(from + Vector3.up * 0.3f, 8);
        }
        flown += dt;
        jumper.Swim(from + push * flown + Vector3.down * (4.905f * flown * flown), 0.9f, dt);
        if (flown < lasts) return;
        flown = -1;
        jumper.gameObject.SetActive(false);
        var fell = jumper.transform.position; fell.y = Brook.Floor;
        w.Get<Rings>().Sheet(fell, 0.9f, 0.3f, 6, 8); // the leap's fall: a body of white, as the hooked fish's
        Wildlife.Say(WildSound.Splash, fell, 0.6f);
    }
}

/// Pond smelt off the island on a cold morning: from the boat or the rocks a glinting cloud that keeps changing its shape, with small dimples over it.
public class Smelt : Shoal
{
    float dimple;

    protected override int Many => 48;
    protected override Rig Kind => w.smelt ? w.smelt : w.minnow; // a world built before has none
    protected override bool Gathers => false; // off the island in the deep, far from any lamp
    protected override bool Due => (w.Feet - new Vector3(Island.Centre.x, 0, Island.Centre.y)).magnitude < Island.Reach + 60 && Wildlife.During(4.5f, 10.3f) > 0.5f;
    protected override bool Good(Vector3 p) => (new Vector2(p.x, p.z) - Island.Centre).magnitude < Island.Reach + 30 && w.GroundAt(p) is < -2.4f and > -9;
    // Under the deep water they can only be seen near the surface.
    protected override float Depth(float floor, float wave) => -0.16f - 0.34f * wave;

    // Darker it is lost over the deep water, brighter it glows.
    protected override Color Tint => new(0.8f, 0.88f, 0.88f);

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (fish.Count == 0 || (dimple -= dt) > 0) return;
        dimple = Random.Range(0.15f, 0.7f);
        var at = fish[Random.Range(0, fish.Count)].at;
        at.y = 0;
        w.Get<Rings>().Drop(at, Random.Range(0.2f, 0.4f), 0.2f);
        Wildlife.Say(WildSound.FishDimple, at, 0.4f);
        if (Flat(at, w.Feet) < 30 && w.InView(at, 1)) Notebook.Glimpsed("빙어", at);
    }
}
