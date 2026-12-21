using System.Collections.Generic;
using UnityEngine;

/// What the brook, the reeds and the hollow of the tarn say where nothing happens: glides that murmur, water parting at a block, blades in the wind, wind on a ridge.
public class Waterside : MonoBehaviour
{
    public AudioClip glide, ripple, reeds, ridge;
    public AudioClip[] blades;

    class Bed { public Vector3 middle; public int count; public readonly List<Vector3> lilies = new(); }

    readonly List<Bed> beds = new();
    Transform ear;
    Stream stream;
    Shallows shallows;
    Boat boat;
    AudioSource murmur, parting, wind, over, rill;
    readonly AudioSource[] rushes = new AudioSource[2];
    readonly Vector3[] at = new Vector3[2];
    readonly float[] thick = new float[2];
    Vector3 slow, stone, rowed;
    float look, size, far = 999, tarn = 999;

    /// 0 in a smooth glide, 1 where the water is thin and quick or falls from stone to stone: the same measure by which StreamBuilder draws it ruffled.
    public static float Broken(in Brook.Node k) =>
        Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.36f, 0.24f, k.deep)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.1f, k.pace)), Mathf.Clamp01(k.drop * 3));

    /// Gusts of the moment at a place, 0 in a calm, about 1 in a fresh wind.
    static float Blow(Vector3 p) => Wind.Gust(p) * Wind.Force / Wind.Speed;

    void Start()
    {
        ear = Camera.main.transform;
        stream = FindAnyObjectByType<Stream>();
        shallows = FindAnyObjectByType<Shallows>();
        boat = FindAnyObjectByType<Boat>();
        murmur = Voices.Source("Glide", transform, glide, 1.6f);
        parting = Voices.Source("Water at a stone", transform, ripple, 0.8f);
        rill = Voices.Source("Rill into still water", transform, ripple, 1.2f);
        rill.pitch = 1.35f; // a thinner water than the brook's
        for (int i = 0; i < 2; i++) { rushes[i] = Voices.Source("Reeds " + i, transform, reeds, 2.5f); rushes[i].spread = 70; }
        over = Voices.Source("Wind on the ridge", transform, ridge, 300);
        over.spread = 100;
        if (shallows) Gather();
    }

    void Gather()
    {
        var cells = new Dictionary<Vector2Int, Bed>();
        foreach (var s in shallows.stands)
        {
            var kind = shallows.plants[s.plant].kind;
            if (kind is not (Shallows.Kind.Reed or Shallows.Kind.Sedge or Shallows.Kind.Lily)) continue;
            var key = new Vector2Int(Mathf.FloorToInt(s.at.x / 10), Mathf.FloorToInt(s.at.z / 10));
            if (!cells.TryGetValue(key, out var bed)) cells[key] = bed = new Bed();
            if (kind == Shallows.Kind.Lily) { bed.lilies.Add(s.at); continue; }
            bed.middle += s.at;
            bed.count++;
        }
        foreach (var bed in cells.Values) { if (bed.count > 0) bed.middle = bed.middle / bed.count + Vector3.up; beds.Add(bed); }
    }

    void Update()
    {
        var here = ear.position;
        float dt = Mathf.Min(Time.deltaTime, 0.1f), level = SoundLevels.Ambience;
        if ((look -= dt) < 0) { look = 0.3f; Search(here); }

        float full = Mathf.InverseLerp(0.4f, 1.7f, Stream.Flow);
        Slide(murmur, slow, dt);
        Slide(parting, stone, dt);
        Voices.Run(murmur, far > 40 ? 0 : level * Mathf.Lerp(0.25f, 0.5f, full));
        parting.pitch = Mathf.Lerp(1.25f, 0.85f, size);
        // Where a trickle runs into the lake or the tarn its rings are seen; it is heard from a few steps.
        float toRill = 999;
        foreach (var m in Rill.Mouths) if ((m - here).sqrMagnitude < toRill * toRill) (toRill, rill.transform.position) = ((m - here).magnitude, m);
        Voices.Run(rill, toRill > 30 ? 0 : level * 0.35f);
        Voices.Run(parting, far > 25 || size == 0 ? 0 : level * Mathf.Lerp(0.15f, 0.4f, size) * Mathf.Lerp(0.8f, 1.2f, full));

        for (int i = 0; i < 2; i++)
        {
            if (thick[i] == 0) { Voices.Run(rushes[i], 0); continue; }
            Slide(rushes[i], at[i], dt);
            float blow = Blow(at[i]);
            rushes[i].pitch = 0.9f + 0.15f * blow;
            // Dry blades keep whispering in the least air, and hiss when it picks up.
            Voices.Run(rushes[i], level * thick[i] * (0.05f + 0.75f * Mathf.Pow(Mathf.Clamp01(blow), 1.6f)));
        }
        Hull();

        // The hollow lies out of the wind; it is heard up on the rim it comes over, a little before the water feels it.
        if (tarn < 150)
        {
            float a = Wind.Heading * Mathf.Deg2Rad;
            var rim = new Vector3(Tarn.Centre.x, Tarn.Level + 60, Tarn.Centre.y) - new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 130;
            over.transform.position = rim;
            float blow = Blow(rim);
            over.pitch = 0.85f + 0.3f * blow;
            Voices.Run(over, level * Mathf.InverseLerp(150, 60, tarn) * (0.12f + 0.7f * Mathf.Pow(Mathf.Clamp01(blow), 1.4f)));
        }
        else Voices.Run(over, 0);
    }

    /// Voices walk along with the listener instead of jumping; far jumps happen out of hearing.
    static void Slide(AudioSource s, Vector3 to, float dt) =>
        s.transform.position = Vector3.MoveTowards(s.transform.position, to, (s.transform.position - to).sqrMagnitude > 900 ? 1e6f : 7 * dt);

    void Search(Vector3 here)
    {
        tarn = (here - new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y)).magnitude;
        float least = float.MaxValue, near = float.MaxValue;
        foreach (var k in Brook.Down)
        {
            var p = new Vector3(k.at.x, k.level, k.at.y);
            float d = (p - here).sqrMagnitude;
            if (Broken(k) < 0.25f && d < least) (least, slow) = (d, p);
        }
        far = Mathf.Sqrt(least);
        size = 0;
        if (stream && stream.rocks != null && far < 40)
            foreach (var r in stream.rocks)
            {
                if (r.y < 0.35f) continue;
                float d = (new Vector2(r.x, r.z) - new Vector2(here.x, here.z)).sqrMagnitude;
                if (d < near) (near, stone, size) = (d, new Vector3(r.x, slow.y, r.z), Mathf.Clamp01(r.y));
            }

        (thick[0], thick[1]) = (0, 0);
        float best = 0, second = 0;
        foreach (var bed in beds)
        {
            if (bed.count == 0) continue;
            float d = (bed.middle - here).sqrMagnitude;
            if (d > 60 * 60) continue;
            float dense = Mathf.Sqrt(Mathf.Min(1, bed.count / 14f)), heard = dense / (d + 9);
            if (heard > best) { (second, at[1], thick[1]) = (best, at[0], thick[0]); (best, at[0], thick[0]) = (heard, bed.middle, dense); }
            else if (heard > second) (second, at[1], thick[1]) = (heard, bed.middle, dense);
        }
    }

    /// Lily pads that a hull pushes under, sliding along the planks.
    void Hull()
    {
        if (!boat || !boat.Crewed || (boat.Sim.At - rowed).sqrMagnitude < 0.5f * 0.5f) return;
        rowed = boat.Sim.At;
        foreach (var bed in beds)
            foreach (var lily in bed.lilies)
            {
                if ((lily - rowed).sqrMagnitude > 1.7f * 1.7f) continue;
                Voices.Play(blades, lily, 0.16f, 1.5f, 0.62f, 0.12f);
                FishWater.Say(FishWater.Mark.Dimple, lily, 0.5f, 0.6f);
                return;
            }
    }
}
