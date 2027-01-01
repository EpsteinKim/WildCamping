using System.Collections.Generic;
using UnityEngine;

/// The look of a rise: how much of the fish comes through the surface, the rings and the sound. When, where and which fish is the business of Rings.
public class Risers : Creature
{
    class One { public Fish body; public string model; public Rise how; public Vector3 at, way; public float s, speed, from, to, top, round, said, kg; public int dropped; public bool first; }

    readonly List<One> all = new();
    Angler angler;

    protected override void Begin() => angler = w.walker.GetComponent<Angler>();

    /// Returns the seconds until it breaks the surface. `shown` instead of the way its kind rises just now.
    public float Show(Vector3 p, Species who, float kg, Rise? shown = null)
    {
        float after = 0;
        var how = shown ?? Rises.Of(who, kg, Save.Clock());
        var rings = w.Get<Rings>();
        if (how == Rise.Swirl) { rings.Drop(p, 2.6f, 0.45f); FishWater.Say(FishWater.Mark.Swirl, p, kg, 0.6f, true, 1, who.model); return 0; }
        // Minnows seldom come alone.
        for (int i = how == Rise.Pop ? Random.Range(1, 4) : 1; i > 0; i--)
        {
            var o = all.Find(a => a.body && !a.body.gameObject.activeSelf && a.model == who.model);
            if (o == null)
            {
                if (all.Count > 9) return 0;
                o = new One { model = who.model, body = Object.Instantiate(angler.fishes[System.Array.IndexOf(Species.Models, who.model)], w.transform) };
                Bounce.On(o.body);
                all.Add(o);
            }
            o.body.Weigh(o.kg = kg);
            o.body.Dye(who.tint);
            o.body.Veil(0, 0, 9, how == Rise.Roll ? -0.7f : 0); // a wet back against the water is dark; in the colours of its flank it was one more stone
            float l = o.body.Length;
            (o.how, o.dropped, o.said, o.first) = (how, 0, 0, i == 1); // one sound for them all
            o.at = how == Rise.Pop ? p + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f)) : p;
            // Rather across the view than towards it, where a back is only a dot.
            var aside = Vector3.Cross(Vector3.up, Level(p - w.Feet)).normalized * (Random.value < 0.5f ? -1 : 1);
            o.way = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * (aside == Vector3.zero ? Vector3.forward : aside);
            // The snout runs along an arch whose top is `top` over the water; the rounder, the steeper the fish goes down again.
            (o.top, o.round, o.speed) = how switch
            {
                Rise.Sip => (0.09f * l, 0.5f * l, 0.28f),
                Rise.Roll => (0.04f * l, 0.8f * l, 0.75f * l + 0.15f), // head, back and tail over a tight arch: never the whole fish at once
                Rise.Splash => (0.22f * l, 0.9f * l, 2.4f),
                Rise.Pop => (0.35f * l, 0.5f * l, 0.8f),
                Rise.Back => (-0.07f * l, 2.6f * l, 0.5f * l + 0.1f),
                _ => (0.12f * l, 1.7f * l, 1.1f),
            };
            // From as deep as it cannot be seen to as deep again; a pop waits a moment for the one before it.
            o.from = -Mathf.Sqrt(2 * o.round * (o.top + 0.35f + 0.2f * l)) - (how == Rise.Pop ? i * 0.35f : 0);
            o.to = how == Rise.Sip ? 0.12f * l : l + Mathf.Sqrt(2 * o.round * (o.top + 0.3f + 0.2f * l));
            o.s = o.from;
            after = -o.from / o.speed;
            o.body.gameObject.SetActive(true);
        }
        Glow.Note("물고기", p, 0.5f, 8); // where it rose, for the guide (V)
        if (how is Rise.Sip or Rise.Roll && Flat(p, w.Feet) < 25 && w.InView(p, 1)) Hint.Lore("rises", "조용한 고리는 날벌레를 먹는 물고기, 튀는 물보라는 작은 물고기를 쫓는 물고기입니다");
        return after;
    }

    static Vector3 On(One o, float s) => o.at + o.way * s + Vector3.up * (o.top - s * s / (2 * o.round));

    public override void Tick(float dt)
    {
        foreach (var o in all)
        {
            if (!o.body || !o.body.gameObject.activeSelf) continue;
            float l = o.body.Length;
            o.s += o.speed * dt;
            if (o.s > o.to)
            {
                // A nose does not go over: it slides back the way it came.
                if (o.how != Rise.Sip || (o.said += dt) > 0.9f) { o.body.gameObject.SetActive(false); continue; }
                o.s = o.to;
            }
            Vector3 snout = On(o, o.s), along = snout - On(o, o.s - l);
            if (o.how == Rise.Sip)
            {
                along = o.way * 0.75f + Vector3.up;
                snout.y -= o.said * o.said * 0.6f;
            }
            o.body.Swim(snout, o.how is Rise.Splash or Rise.Slap ? 0.8f : 0.1f, dt);
            o.body.transform.rotation = Quaternion.LookRotation(along);
            Wet(o, l);
        }
    }

    /// Rings where the snout comes through, and where the tail goes down.
    void Wet(One o, float l)
    {
        var rings = w.Get<Rings>();
        void Drop(float s, float reach, float force) { var p = o.at + o.way * s; rings.Drop(p, reach, force); }
        if (o.dropped == 0 && o.s > -0.1f * l)
        {
            o.dropped = 1;
            switch (o.how)
            {
                case Rise.Sip: Drop(0, 0.9f, 0.4f); FishWater.Say(FishWater.Mark.Sip, o.at, o.kg, 0.8f, true, 1, o.model); break;
                case Rise.Roll: Drop(0, 1.3f, 0.5f); FishWater.Say(FishWater.Mark.Roll, o.at, o.kg, 0.6f, true, 1, o.model); break;
                case Rise.Splash: Drop(0, 1.5f + l, 1); White(Rise.Splash, o.at, l); FishWater.Crash(o.at, o.kg, 0.9f, true, o.model); break;
                case Rise.Pop: Drop(0, 0.45f, 0.4f); if (o.first) FishWater.Say(FishWater.Mark.Pop, o.at, o.kg, 0.6f, true, 1, o.model); break;
                case Rise.Back: Drop(0, 1.4f, 0.3f); FishWater.Say(FishWater.Mark.Swirl, o.at, o.kg, 0.6f, true, 1, o.model); break;
                case Rise.Slap: Drop(0, 4, 1.1f); FishWater.Crash(o.at, o.kg, 1, true, o.model); break;
            }
        }
        if (o.dropped != 1 || o.s < 0.9f * l) return;
        o.dropped = 2;
        var tail = o.at + o.way * (0.2f * l);
        switch (o.how)
        {
            case Rise.Roll: Drop(0.2f * l, 0.9f, 0.35f); break;
            case Rise.Splash: rings.Spray(tail, 4, Rings.Heft(o.kg, 0.6f)); Drop(l, 1.2f, 0.6f); break;
            case Rise.Back: Drop(0.6f * l, 2, 0.3f); break;
            case Rise.Slap: White(Rise.Slap, tail, l); Drop(0.3f * l, 3.2f, 1.3f); FishWater.Crash(tail, o.kg, Mathf.Lerp(0.35f, 1, Mathf.InverseLerp(0.3f, 2.2f, Rings.Heft(o.kg, 1.5f))), true, o.model); break; // as loud as its spray is high
        }
    }

    /// The white of a splashy rise and of a tail slap, by the fish's length `l`, as the hooked fish's (Rings.Sheet): a free fish's splash smaller and shorter, a slap
    /// wider and flatter. The quiet rises (sip, roll, pop, back) throw none. Seen by day from 15 to 40 m, as a fish breaking the surface tells where to cast.
    public void White(Rise how, Vector3 at, float l)
    {
        var rings = w.Get<Rings>();
        if (how == Rise.Splash) { float wide = Mathf.Max(0.25f, 1.0f * l); rings.Sheet(at, wide, wide * 0.4f, 4, 6, 0.8f); }
        else if (how == Rise.Slap) { float wide = Mathf.Max(0.45f, 2.2f * l); rings.Sheet(at, wide, wide * 0.22f, 6, 10, 1.2f); }
    }
}
