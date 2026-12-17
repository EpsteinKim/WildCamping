using System.Collections.Generic;
using UnityEngine;

/// What the water shows of the fish in it to those who look: a swirl among the drowned trees, bubbles over the shallows, small fry that burst apart
/// between boulders, a lenok jumping at the fall, a trout that holds in a pool of the brook. Hours and places are those of the table.
public class Signs : Creature
{
    readonly List<(float at, Vector3 where, float reach, float force)> soon = new();
    readonly List<int> stones = new();
    readonly List<Brook.Node> pools = new();
    Angler angler;
    Fish jumper, holder;
    float wait = 4, leap = 12, look = 2, flown = -1, gone;
    Vector3 from, push, home, at;
    bool bolted;

    protected override void Begin()
    {
        angler = w.walker.GetComponent<Angler>();
        foreach (var n in Brook.Down) if (n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f && (pools.Count == 0 || n.s - pools[^1].s > 6)) pools.Add(n);
    }

    static bool Out(string kind, Waters waters, float depth) =>
        System.Array.Exists(Species.Of(kind).haunts, h => h.Fits(new Spot { waters = waters, depth = depth, hour = (float)(Save.Clock() % 24) }));

    /// A place on the lake before the walker whose ground lies between two depths.
    Vector3? Before(float near, float far, float shallow, float deep)
    {
        for (int i = 0; i < 10; i++)
        {
            var p = w.Feet + Quaternion.Euler(0, w.eye.transform.eulerAngles.y + Random.Range(-55f, 55f), 0) * Vector3.forward * Random.Range(near, far);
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
        }
        if ((wait -= dt) < 0) { wait = Random.Range(7f, 18f); Lake(); }
        Fall(dt);
        Pool(dt);
    }

    void Later(float after, Vector3 where, float reach, float force) => soon.Add((w.Now + after, where, reach, force));

    void Lake()
    {
        if (w.Feet.y > 12) return;
        var here = new Vector2(w.Feet.x, w.Feet.z);
        if (Rower.Under && Landscape.ShoreDistance(here.x, here.y) < -60)
        {
            // Nobody who hears this takes it for a trout.
            if (Out(Species.Taimen, Waters.Middle, 12) && Random.value < 0.12f && Before(12, 26, 6, 99) is Vector3 far)
            {
                Later(0, far, 5, 1.3f); Later(0.5f, far + Vector3.right * 0.8f, 3.5f, 0.8f);
                w.Get<Rings>().Spray(far, 12);
                Wildlife.Say(WildSound.Splash, far, 1);
            }
            return;
        }
        if (Out("쏘가리", Waters.Rocks, 2) && Random.value < 0.6f)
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
                Wildlife.Say(WildSound.FishScatter, rock, 0.7f);
                return;
            }
        }
        if ((here - Sites.Bay).magnitude < 90 && Out("잉어", Waters.Bay, 2) && Before(6, 24, 1, 4) is Vector3 swirl)
        {
            // A broad back turns under the surface and does not break it.
            Later(0, swirl, 2.6f, 0.45f); Later(0.7f, swirl + Vector3.forward * 0.5f, 2, 0.3f);
            Wildlife.Say(WildSound.FishRise, swirl, 0.25f);
            return;
        }
        if (Out("붕어", Waters.Lake, 1.2f) && Before(4, 20, 0.9f, 1.7f) is Vector3 feeding)
            for (int k = 0; k < 8; k++) Later(k * 0.35f + Random.value * 0.2f, feeding + new Vector3(Random.Range(-0.3f, 0.3f), 0, k * 0.06f), 0.28f, 0.22f);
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
            w.Get<Rings>().Spray(from + Vector3.up * 0.3f, 8);
        }
        flown += dt;
        jumper.Swim(from + push * flown + Vector3.down * (4.905f * flown * flown), 0.9f, dt);
        if (flown < lasts) return;
        flown = -1;
        jumper.gameObject.SetActive(false);
        var fell = jumper.transform.position; fell.y = Brook.Floor;
        w.Get<Rings>().Spray(fell, 8);
        Wildlife.Say(WildSound.Splash, fell, 0.6f);
    }

    /// One trout with its head to the current. A step or a shadow, and there is only a streak.
    void Pool(float dt)
    {
        bool day = Out("산천어", Waters.Stream, 0.6f);
        if (!holder || !holder.gameObject.activeSelf)
        {
            if ((look -= dt) > 0) return;
            look = 3;
            if (!day || w.Now < gone) return;
            var node = pools.Find(n => Vector3.Distance(new Vector3(n.at.x, n.level, n.at.y), w.Feet) is > 9 and < 26);
            if (node.half == 0) return;
            if (!holder) holder = Make("산천어", 0.22f);
            holder.Weigh(Random.Range(0.12f, 0.3f));
            home = at = new Vector3(node.at.x, node.level - node.deep * 0.5f, node.at.y);
            push = -new Vector3(node.along.x, 0, node.along.y);
            holder.transform.rotation = Quaternion.LookRotation(push);
            holder.gameObject.SetActive(true);
            bolted = false;
        }
        float away = Vector3.Distance(at, w.Feet);
        if (!bolted && away < 7 && w.pace * 3 > away - 1.5f) { bolted = true; gone = w.Now + 40; Wildlife.Say(WildSound.FishScatter, at, 0.5f); }
        if (away > 34 || bolted && (at - home).magnitude > 3.2f) { holder.gameObject.SetActive(false); return; }
        if (bolted) { at += push * (3.2f * dt); holder.Swim(at, 0.7f, dt); }
        else holder.Rest(home + new Vector3(Wave(3, w.Now * 0.3f), Wave(5, w.Now * 0.2f) * 0.3f, Wave(7, w.Now * 0.3f)) * 0.16f, push, dt);
        if (!bolted) at = holder.transform.position;
    }
}

/// Pond smelt off the island on a cold morning: from the boat or the rocks a glinting cloud that keeps changing its shape, with small dimples over it.
public class Smelt : Shoal
{
    static readonly int Tint = Shader.PropertyToID("_BaseColor");
    float dimple;

    protected override int Many => 48;
    protected override bool Due => (w.Feet - new Vector3(Island.Centre.x, 0, Island.Centre.y)).magnitude < Island.Reach + 60 && Wildlife.During(4.5f, 10.3f) > 0.5f;
    protected override bool Good(Vector3 p) => (new Vector2(p.x, p.z) - Island.Centre).magnitude < Island.Reach + 30 && w.GroundAt(p) is < -2.4f and > -9;
    // Under the deep water they can only be seen near the surface.
    protected override float Depth(float floor, float wave) => -0.16f - 0.34f * wave;

    protected override void Dress(Rig body)
    {
        // The minnow's skin is made for pale stones; over the dark it has to shine.
        var silver = new MaterialPropertyBlock();
        silver.SetColor(Tint, new Color(2.4f, 2.6f, 2.6f));
        foreach (var r in body.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(silver);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (fish.Count == 0 || (dimple -= dt) > 0) return;
        dimple = Random.Range(0.15f, 0.7f);
        var at = fish[Random.Range(0, fish.Count)].at;
        at.y = 0;
        w.Get<Rings>().Drop(at, Random.Range(0.2f, 0.4f), 0.2f);
    }
}
