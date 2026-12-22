using System.Collections.Generic;
using UnityEngine;

/// What the brook, the reeds and the hollow of the tarn say where nothing happens: glides that murmur, water parting at a block, blades in the wind, wind on a ridge.
public class Waterside : MonoBehaviour
{
    public AudioClip glide, ripple, reeds, ridge;
    /// The fall's spray settling on the stones round the plunge pool: rain on stone is the same thing.
    public AudioClip spray;
    public AudioClip[] blades;
    /// Up at the tarn: ravens over the rim by day, a deer barking down the slope at night, each given back by the hollow.
    public AudioClip[] ravens, barks, ptarmigans;
    /// Stones knocked along the bed of a riffle when the brook runs high after rain.
    public AudioClip[] clacks;

    class Bed { public Vector3 middle; public int count; public readonly List<Vector3> lilies = new(); }

    readonly List<Bed> beds = new();
    Transform ear;
    Stream stream;
    Shallows shallows;
    Boat boat;
    AudioSource murmur, parting, wind, over, misting, legs;
    readonly AudioSource[] rushes = new AudioSource[2];
    readonly Vector3[] at = new Vector3[2];
    readonly float[] thick = new float[2];
    Vector3 slow, stone, rowed;
    float look, size, far = 999, tarn = 999, high = 40, quick = 999, rolled = 3;
    Vector3 riffle;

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
        for (int i = 0; i < 2; i++) { rushes[i] = Voices.Source("Reeds " + i, transform, reeds, 2.5f); rushes[i].spread = 70; }
        over = Voices.Source("Wind on the ridge", transform, ridge, 300);
        over.spread = 100;
        legs = Voices.Source("Water round the legs", transform, ripple, 0.8f);
        misting = Voices.Source("Spray round the plunge pool", transform, spray, 6);
        misting.spread = 90;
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
            Voices.Run(over, level * Mathf.InverseLerp(150, 60, tarn) * (0.06f + 0.35f * Mathf.Pow(Mathf.Clamp01(blow), 1.4f))); // halved: the hollow is still, the wind only passes over
        }
        else Voices.Run(over, 0);
        Heights(dt, level);
        // Standing in the brook the current parts round the legs: as loud as it is deep and quick there.
        var feet = here + Vector3.down * 1.55f;
        Brook.Push(feet, out float deep);
        float pace = Brook.Drift(feet).magnitude;
        legs.transform.position = new Vector3(feet.x, feet.y + Mathf.Max(deep, 0), feet.z);
        legs.pitch = Mathf.Lerp(1.2f, 0.85f, Mathf.InverseLerp(0.1f, 0.6f, deep));
        Voices.Run(legs, deep < 0.05f || pace < 0.1f ? 0 : level * Mathf.Lerp(0.15f, 0.55f, Mathf.InverseLerp(0.05f, 0.5f, deep)) * Mathf.InverseLerp(0.1f, 1.2f, pace));
        // Near the plunge pool the fall's spray drifts down on the stones all round: a fine patter under the roar, more when the brook runs high.
        var landing = Brook.Place(0, Brook.Landing);
        var pool = new Vector3(landing.x, Brook.Floor + 1, landing.y);
        misting.transform.position = pool;
        float wet = Mathf.InverseLerp(30, 10, Vector3.Distance(here, pool));
        Lull.Spacing = Mathf.Lerp(1, 4, Mathf.InverseLerp(70, 25, Vector3.Distance(here, pool))); // by the fall the roar is the place
        Voices.Run(misting, wet <= 0 ? 0 : level * 0.4f * wet * Mathf.InverseLerp(0.4f, 1.4f, Stream.Flow));
        // High water after rain rolls the stones of a riffle: dull knocks under the rush, the more often the higher it runs.
        float spate = Mathf.InverseLerp(1.15f, 1.7f, Stream.Flow);
        if (spate > 0 && quick < 25 && (rolled -= dt) < 0 && !Lull.Busy) // the knocks would be taken for plucks
        {
            rolled = Random.Range(1.2f, 4.5f) / Mathf.Lerp(0.6f, 1.6f, spate);
            Voices.Play(clacks, riffle + Random.insideUnitSphere * 1.5f + Vector3.down * 0.2f, level * Mathf.Lerp(0.2f, 0.5f, spate) * Random.Range(0.5f, 1), 2.5f, Random.Range(0.85f, 1.15f), 0.05f, true);
        }
    }

    /// The tarn's own life through the hours: rare, far, and answered once by the rock walls of the hollow.
    void Heights(float dt, float level)
    {
        if (tarn > 160 || (high -= dt) > 0) return;
        bool day = Ambience.Between(7, 18.5f, 0.5f) > 0.5f, night = Ambience.Between(21, 5, 0.5f) > 0.5f;
        high = day ? Random.Range(40f, 120f) : Random.Range(60f, 200f);
        if (Weather.Now.Rain > 0.2f) return;
        if (!Lull.Take()) { high = Random.Range(4f, 10f); return; }
        if (!day && !night)
        {
            // Dawn and dusk belong to the ptarmigan, croaking from the stones of the slopes round the water.
            high = Random.Range(150f, 330f); // once every few minutes: the tarn's worth is its silence
            var c = new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y);
            var w = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward;
            var slope = c + w * Random.Range(50, 120) + Vector3.up * Random.Range(10, 40);
            var call = new[] { ptarmigans[Random.Range(0, ptarmigans.Length)] };
            Voices.Play(call, slope, 0.5f, 30, Random.Range(0.95f, 1.05f), 0.02f, true);
            StartCoroutine(Echo(call, c - w * 140 + Vector3.up * 30, 0.15f, 1));
            return;
        }
        var centre = new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y);
        var way = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward;
        // A raven croaks circling above the rim; at night a deer barks somewhere below the lip of the hollow.
        var at = centre + way * (day ? Random.Range(90, 170) : Random.Range(160, 300)) + Vector3.up * (day ? Random.Range(50, 110) : -40);
        var takes = day ? ravens : barks;
        if (takes.Length == 0) return;
        takes = new[] { takes[Random.Range(0, takes.Length)] }; // the echo gives back the same call
        float pitch = day ? Random.Range(0.94f, 1.04f) : 1, loud = day ? 0.45f : 0.35f;
        Voices.Play(takes, at, loud, day ? 45 : 60, pitch, 0.04f, true);
        StartCoroutine(Echo(takes, centre - way * 140 + Vector3.up * 30, loud * 0.3f, pitch));
    }

    System.Collections.IEnumerator Echo(AudioClip[] takes, Vector3 wall, float loud, float pitch)
    {
        yield return new WaitForSeconds(Random.Range(0.6f, 0.9f));
        Voices.Play(takes, wall, loud, 50, pitch * 0.98f, 0.01f, true);
    }

    /// Voices walk along with the listener instead of jumping; far jumps happen out of hearing.
    static void Slide(AudioSource s, Vector3 to, float dt) =>
        s.transform.position = Vector3.MoveTowards(s.transform.position, to, (s.transform.position - to).sqrMagnitude > 900 ? 1e6f : 7 * dt);

    void Search(Vector3 here)
    {
        tarn = (here - new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y)).magnitude;
        float least = float.MaxValue, near = float.MaxValue, broken = float.MaxValue;
        foreach (var k in Brook.Down)
        {
            var p = new Vector3(k.at.x, k.level, k.at.y);
            float d = (p - here).sqrMagnitude;
            if (Broken(k) < 0.25f && d < least) (least, slow) = (d, p);
            if (Broken(k) > 0.5f && d < broken) (broken, riffle) = (d, p);
        }
        quick = Mathf.Sqrt(broken);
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
