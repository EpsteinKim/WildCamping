using System.Collections.Generic;
using UnityEngine;

/// A few swallows hawking insects over the water by day. In fair weather they hunt high; with rain on the way the insects keep low and so do they, skimming the water;
/// in a hatch they dip to the surface over the feeding ground, where the fish rise too. Now and then one twitters as it passes near (WildSound.SwallowCall), softer from high up.
public class Swallows : Creature
{
    class One { public Bird bird; public Vector3 to; public float dip; }
    readonly List<One> birds = new();
    Vector3 centre;
    float wait = 6, look, call = 3;

    /// How they fly just now, for pictures and the curious: height over the water in metres, and whether a hatch holds them over the feeding ground.
    public float Height { get; private set; } = 20;
    public bool Hatch { get; private set; }

    public override void Tick(float dt)
    {
        bool day = Wildlife.During(6, 19.5f) > 0.5f && !Wildlife.Raining;
        if (birds.Count == 0)
        {
            if (!day || (wait -= dt) > 0) return;
            wait = Random.Range(20f, 60f);
            if (Water(w.Feet) is Vector3 p) Come(p);
            return;
        }
        double clock = Save.Clock();
        Hatch = Hatches.Now(clock, Weather.Now.Rain) != Insect.None;
        // Before rain the air is heavy and the midges stay near the water.
        bool low = Tomorrow.Rain(clock) || Weather.Now.Cloud > 0.55f;
        Height = Mathf.MoveTowards(Height, Hatch || low ? 1.2f : 22, 3 * dt);
        if ((look -= dt) < 0)
        {
            look = 8;
            var ground = Grounds.Where(Grounds.Now);
            var feeding = new Vector3(ground.x, 0, ground.y);
            centre = Hatch && Flat(feeding, w.Feet) < 220 ? feeding : Water(w.Feet) ?? centre;
        }
        bool gone = !day || Flat(centre, w.Feet) > 300;
        float level = Wildlife.Still(centre);
        foreach (var o in birds)
        {
            var b = o.bird;
            if ((o.to - b.Place).sqrMagnitude < 9 || o.to == default) o.to = centre + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(4f, 26f);
            float up = level + Height + Wave(b.Seed, w.Now * 0.4f) * Mathf.Min(3, Height * 0.4f);
            // Down to the water now and then to snatch a fly off it.
            o.dip = Mathf.Max(0, o.dip - dt);
            if ((Hatch || Height < 3) && o.dip <= 0 && Random.value < dt * 0.25f) o.dip = 1;
            if (o.dip > 0) up = Mathf.Lerp(up, level + 0.05f, Mathf.Sin(o.dip * Mathf.PI));
            if (o.dip > 0.45f && o.dip - dt <= 0.5f) w.Get<Rings>().Drop(new Vector3(b.Place.x, level, b.Place.z), 0.12f, 0.12f);
            var wish = o.to - b.Place;
            wish.y = (up - b.Place.y) * 2;
            b.Fly(Vector3.ClampMagnitude(new Vector3(wish.x, 0, wish.z).normalized * 9 + Vector3.up * wish.y, 11), 2.6f, dt);
            // Quick beats, then a glide on swept wings.
            b.Beat = Mathf.Lerp(b.Beat, Wave(b.Seed + 3, w.Now * 0.9f) > 0.1f ? 0 : 1, Ease(6, dt));
            b.Rate = 9;
            b.Pose(dt);
        }
        // Sparingly: the nearest bird within 20 m, every few seconds at most; from high up only faintly.
        if ((call -= dt) < 0)
        {
            call = Random.Range(3f, 10f);
            One near = null; float best = 20 * 20;
            foreach (var o in birds) { float d = (o.bird.Place - w.Feet).sqrMagnitude; if (d < best) (best, near) = (d, o); }
            if (near != null) Wildlife.Say(WildSound.SwallowCall, near.bird.Place, Mathf.Lerp(1, 0.35f, Mathf.InverseLerp(3, 20, near.bird.Place.y - level)));
        }
        if (!gone) return;
        foreach (var o in birds) o.bird.Away();
        birds.Clear();
    }

    /// Open water a little way off, or the meadow if there is none.
    Vector3? Water(Vector3 near)
    {
        for (int i = 0; i < 12; i++)
        {
            var p = near + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(25f, 70f);
            if (w.Depth(p) > 0.8f) return new Vector3(p.x, Wildlife.Still(p), p.z);
        }
        return null;
    }

    /// The little flock, around a place over the water.
    public void Come(Vector3 over)
    {
        if (birds.Count > 0) return;
        centre = over;
        for (int i = 0, n = Random.Range(4, 7); i < n; i++)
        {
            var b = new Bird(w, w.songbird, Random.Range(0.78f, 0.9f), false) { Place = over + new Vector3(Random.Range(-15f, 15f), Height, Random.Range(-15f, 15f)), Going = Random.onUnitSphere * 6 };
            Swallow(b.Body);
            // Small and far: no shadow is worth its cost.
            foreach (var r in b.Body.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            birds.Add(new One { bird = b });
        }
    }

    /// The songbird made a swallow: long pointed hands and long narrow tail streamers, stretched along each bone from its parent.
    static void Swallow(Rig body)
    {
        void Stretch(string name, string from, float along, float across)
        {
            var bone = body.bones[body[name]];
            var way = bone.InverseTransformDirection(bone.position - body.bones[body[from]].position);
            int axis = Mathf.Abs(way.x) > Mathf.Abs(way.y) ? Mathf.Abs(way.x) > Mathf.Abs(way.z) ? 0 : 2 : Mathf.Abs(way.y) > Mathf.Abs(way.z) ? 1 : 2;
            var scale = Vector3.one * across;
            scale[axis] = along;
            bone.localScale = scale;
        }
        foreach (var side in new[] { "L", "R" })
        {
            Stretch("wrist" + side, "elbow" + side, 1.35f, 0.85f);
            Stretch("finger" + side, "wrist" + side, 1.9f, 0.7f);
        }
        Stretch("tail", "root", 2.1f, 0.65f);
    }

    public IEnumerable<Vector3> Places { get { foreach (var o in birds) yield return o.bird.Place; } }
}
